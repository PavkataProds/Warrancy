using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Edit;

public partial class EditCertificatePage : ContentPage
{
    private readonly Func<Certificate, Task<bool>> onUpdate;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl;
    private readonly Certificate _existingCertificate;
    private readonly string? _originalImageUrl;
    private bool _isSaving = false;
    private bool _imageChanged = false;
    private bool _hasUnsavedChanges = false;

    public EditCertificatePage(Certificate certificate, Func<Certificate, Task<bool>> onUpdateCallback)
    {
        NavigationPage.SetHasNavigationBar(this, false);
        
        InitializeComponent();
        
        _existingCertificate = certificate ?? throw new ArgumentNullException(nameof(certificate));
        onUpdate = onUpdateCallback ?? throw new ArgumentNullException(nameof(onUpdateCallback));
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        var imageElement = _existingCertificate.Elements?.OfType<ImageElement>().FirstOrDefault();
        if (imageElement != null && !string.IsNullOrEmpty(imageElement.ImageUrl))
        {
            _originalImageUrl = imageElement.ImageUrl;
            uploadedImageUrl = imageElement.ImageUrl;
        }
        
        LoadCertificateData();
        
        // Track changes
        TitleEntry.TextChanged += OnFieldChanged;
        CertificateNumberEntry.TextChanged += OnFieldChanged;
        HolderNameEntry.TextChanged += OnFieldChanged;
        IssuingAuthorityEntry.TextChanged += OnFieldChanged;
        ScopeEntry.TextChanged += OnFieldChanged;
        StandardReferenceEntry.TextChanged += OnFieldChanged;
        DescriptionEditor.TextChanged += OnFieldChanged;
        CertificateTypePicker.SelectedIndexChanged += OnFieldChanged;
        StatusPicker.SelectedIndexChanged += OnFieldChanged;
        IssueDatePicker.DateSelected += OnFieldChanged;
        ExpirationDatePicker.DateSelected += OnFieldChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        NavigationPage.SetHasNavigationBar(this, false);
    }

    private void OnFieldChanged(object sender, EventArgs e)
    {
        _hasUnsavedChanges = true;
    }

    protected override bool OnBackButtonPressed()
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await HandleBackNavigation();
        });
        return true;
    }

    private async Task HandleBackNavigation()
    {
        if (_isSaving || (!_hasUnsavedChanges && !_imageChanged))
        {
            await Navigation.PopAsync();
            return;
        }

        await ShowUnsavedChangesDialog();
    }

    private async Task ShowUnsavedChangesDialog()
    {
        var dialog = new UnsavedChangesDialog();
        await Navigation.PushModalAsync(dialog, animated: false);
        
        var shouldSave = await dialog.ShowAsync();
        await Navigation.PopModalAsync(animated: false);
        
        if (shouldSave)
        {
            await SaveChanges();
        }
        else
        {
            await DiscardChanges();
        }
    }

    private async Task SaveChanges()
    {
        await OnSaveClickedInternal();
    }

    private async Task DiscardChanges()
    {
        if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                System.Diagnostics.Debug.WriteLine("[EditCertificatePage] Cleaned up unsaved image");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to cleanup image: {ex.Message}");
            }
        }
        
        await Navigation.PopAsync();
    }

    private async void OnBackButtonClicked(object sender, EventArgs e)
    {
        await HandleBackNavigation();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
        if (!_isSaving && _imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
            uploadedImageUrl != _originalImageUrl)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Cleanup failed: {ex.Message}");
                }
            });
        }
    }

    private void LoadCertificateData()
    {
        TitleEntry.Text = _existingCertificate.Title;
        CertificateNumberEntry.Text = _existingCertificate.CertificateNumber;
        HolderNameEntry.Text = _existingCertificate.HolderName;
        IssuingAuthorityEntry.Text = _existingCertificate.IssuingAuthority;
        IssueDatePicker.Date = _existingCertificate.IssueDate;
        ExpirationDatePicker.Date = _existingCertificate.ExpirationDate;
        ScopeEntry.Text = _existingCertificate.Scope;
        StandardReferenceEntry.Text = _existingCertificate.StandardReference;
        DescriptionEditor.Text = _existingCertificate.Description;

        // Set certificate type
        var typeIndex = -1;
        for (int i = 0; i < CertificateTypePicker.Items.Count; i++)
        {
            if (CertificateTypePicker.Items[i] == _existingCertificate.CertificateType)
            {
                typeIndex = i;
                break;
            }
        }
        if (typeIndex >= 0)
        {
            CertificateTypePicker.SelectedIndex = typeIndex;
        }

        // Set status
        var statusIndex = -1;
        for (int i = 0; i < StatusPicker.Items.Count; i++)
        {
            if (StatusPicker.Items[i] == _existingCertificate.Status)
            {
                statusIndex = i;
                break;
            }
        }
        if (statusIndex >= 0)
        {
            StatusPicker.SelectedIndex = statusIndex;
        }

        // Load existing image if available - Use UriImageSource to avoid caching issues
        if (!string.IsNullOrEmpty(_originalImageUrl))
        {
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Loading original image: {_originalImageUrl}");
            
            // Add timestamp to URL to bypass cache
            var imageUri = new Uri(_originalImageUrl);
            var uriWithTimestamp = new Uri($"{_originalImageUrl}?t={DateTime.UtcNow.Ticks}");
            
            PreviewImage.Source = new UriImageSource
            {
                Uri = uriWithTimestamp,
                CachingEnabled = false // Disable caching
            };
            
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;
            TakePhotoButton.Text = "Change Photo";
            PickPhotoButton.Text = "Change Image";
        }
    }

    private async void OnTakePhotoClicked(object sender, EventArgs e)
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await ToastService.ShowErrorAsync("Camera not supported", "Not Supported");
                return;
            }

            var result = await MediaPicker.Default.CapturePhotoAsync();
            if (result != null)
            {
                await ProcessSelectedImage(result);
            }
        }
        catch (Exception ex)
        {
            await ToastService.ShowErrorAsync($"Unable to take photo: {ex.Message}");
        }
    }

    private async void OnPickPhotoClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync();
            if (result != null)
            {
                await ProcessSelectedImage(result);
            }
        }
        catch (Exception ex)
        {
            await ToastService.ShowErrorAsync($"Unable to pick photo: {ex.Message}");
        }
    }

    private async Task ProcessSelectedImage(FileResult photo)
    {
        try
        {
            if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to delete previous new image: {deleteEx.Message}");
                }
            }
            
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading image...";
            
            using var stream = await photo.OpenReadAsync();
            uploadedImageUrl = await _blobStorageService.UploadImageAsync(stream, photo.FileName);
            
            _imageChanged = true;
            _hasUnsavedChanges = true;
            
            UploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);
            LoadingIndicator.IsVisible = false;

            var uriWithTimestamp = new Uri($"{uploadedImageUrl}?t={DateTime.UtcNow.Ticks}");
            PreviewImage.Source = new UriImageSource
            {
                Uri = uriWithTimestamp,
                CachingEnabled = false
            };
            
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;
            TakePhotoButton.Text = "Change Photo";
            PickPhotoButton.Text = "Change Image";
        }
        catch (Exception ex)
        {
            LoadingIndicator.IsVisible = false;
            await ToastService.ShowErrorAsync($"Unable to process image: {ex.Message}");
        }
    }

    private async void OnRemoveImageClicked(object sender, EventArgs e)
    {
        try
        {
            if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
            {
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
            }
            
            selectedImagePath = null;
            uploadedImageUrl = null;
            _imageChanged = true;
            _hasUnsavedChanges = true;
            PreviewImage.Source = null;
            ImagePreviewFrame.IsVisible = false;
            RemoveImageButton.IsVisible = false;
            TakePhotoButton.Text = "Take Photo";
            PickPhotoButton.Text = "Gallery";
        }
        catch (Exception ex)
        {
            await ToastService.ShowErrorAsync($"Unable to remove image: {ex.Message}");
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        await OnSaveClickedInternal();
    }

    private async Task OnSaveClickedInternal()
    {
        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            string.IsNullOrWhiteSpace(CertificateNumberEntry.Text) ||
            string.IsNullOrWhiteSpace(HolderNameEntry.Text) ||
            string.IsNullOrWhiteSpace(IssuingAuthorityEntry.Text) ||
            CertificateTypePicker.SelectedIndex == -1)
        {
            await ToastService.ShowWarningAsync("Please fill in all required fields", "Validation");
            return;
        }

        if (ExpirationDatePicker.Date <= IssueDatePicker.Date)
        {
            await ToastService.ShowWarningAsync("Expiration Date must be after Issue Date", "Validation");
            return;
        }

        try
        {
            _isSaving = true;
            
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await ToastService.ShowErrorAsync("You must be logged in", "Authentication Required");
                _isSaving = false;
                return;
            }

            var certificate = new Certificate
            {
                Id = _existingCertificate.Id,
                Title = TitleEntry.Text,
                CertificateNumber = CertificateNumberEntry.Text,
                CertificateType = CertificateTypePicker.SelectedItem?.ToString() ?? "Other",
                HolderName = HolderNameEntry.Text,
                IssuingAuthority = IssuingAuthorityEntry.Text,
                IssueDate = IssueDatePicker.Date.Date,
                ExpirationDate = ExpirationDatePicker.Date.Date,
                Status = StatusPicker.SelectedItem?.ToString() ?? "Active",
                Scope = string.IsNullOrWhiteSpace(ScopeEntry.Text) ? null : ScopeEntry.Text,
                StandardReference = string.IsNullOrWhiteSpace(StandardReferenceEntry.Text) ? null : StandardReferenceEntry.Text,
                Description = string.IsNullOrWhiteSpace(DescriptionEditor.Text) ? null : DescriptionEditor.Text,
                OwnerId = userId.Value
            };

            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                certificate.AddElement(new ImageElement
                {
                    ImageUrl = uploadedImageUrl,
                    Order = 0
                });
            }
            
            if (_imageChanged && !string.IsNullOrEmpty(_originalImageUrl) && 
                uploadedImageUrl != _originalImageUrl)
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(_originalImageUrl);
                }
                catch { }
            }

            bool success = await onUpdate(certificate);
            
            if (!success)
            {
                _isSaving = false;
                
                if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
                    uploadedImageUrl != _originalImageUrl)
                {
                    try
                    {
                        await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    }
                    catch { }
                }
                
                await ToastService.ShowErrorAsync("Failed to update certificate");
                return;
            }
            
            await ToastService.ShowSuccessAsync("Certificate updated successfully!");
            await Task.Delay(500);
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            
            if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
                uploadedImageUrl != _originalImageUrl)
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch { }
            }
            
            await ToastService.ShowErrorAsync($"An error occurred: {ex.Message}");
        }
    }
}
