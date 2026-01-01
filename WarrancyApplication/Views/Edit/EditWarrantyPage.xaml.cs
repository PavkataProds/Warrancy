using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Edit;

public partial class EditWarrantyPage : ContentPage
{
    private readonly Func<Warranty, Task<bool>> onUpdate;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl;
    private readonly Warranty _existingWarranty;
    private readonly string? _originalImageUrl;
    private bool _isSaving = false;
    private bool _imageChanged = false;
    private bool _hasUnsavedChanges = false;

    public EditWarrantyPage(Warranty warranty, Func<Warranty, Task<bool>> onUpdateCallback)
    {
        // Hide navigation bar BEFORE InitializeComponent
        NavigationPage.SetHasNavigationBar(this, false);
        
        InitializeComponent();
        
        _existingWarranty = warranty ?? throw new ArgumentNullException(nameof(warranty));
        onUpdate = onUpdateCallback ?? throw new ArgumentNullException(nameof(onUpdateCallback));
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        // Store the original image URL
        var imageElement = _existingWarranty.Elements?.OfType<ImageElement>().FirstOrDefault();
        if (imageElement != null && !string.IsNullOrEmpty(imageElement.ImageUrl))
        {
            _originalImageUrl = imageElement.ImageUrl;
            uploadedImageUrl = imageElement.ImageUrl;
        }
        
        LoadWarrantyData();
        
        // Track changes on all input fields
        TitleEntry.TextChanged += OnFieldChanged;
        ProductNameEntry.TextChanged += OnFieldChanged;
        SerialNumberEntry.TextChanged += OnFieldChanged;
        WarrantyLengthEntry.TextChanged += OnFieldChanged;
        CategoryPicker.SelectedIndexChanged += OnFieldChanged;
        PurchaseDatePicker.DateSelected += OnFieldChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        
        // Double-check navigation bar is hidden
        NavigationPage.SetHasNavigationBar(this, false);
    }

    private void OnFieldChanged(object sender, EventArgs e)
    {
        _hasUnsavedChanges = true;
    }

    protected override bool OnBackButtonPressed()
    {
        // Handle hardware back button (Android)
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await HandleBackNavigation();
        });
        return true; // Always prevent default back navigation
    }

    private async Task HandleBackNavigation()
    {
        // If saving or no changes, allow navigation
        if (_isSaving || (!_hasUnsavedChanges && !_imageChanged))
        {
            await Navigation.PopAsync();
            return;
        }

        // Show unsaved changes dialog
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
            // User wants to save
            await SaveChanges();
        }
        else
        {
            // User wants to discard
            await DiscardChanges();
        }
    }

    private async Task SaveChanges()
    {
        await OnSaveClickedInternal();
    }

    private async Task DiscardChanges()
    {
        // Clean up any uploaded images if they weren't saved
        if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                System.Diagnostics.Debug.WriteLine("[EditWarrantyPage] Cleaned up unsaved image");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to cleanup image: {ex.Message}");
            }
        }
        
        // Navigate back
        await Navigation.PopAsync();
    }

    private async void OnBackButtonClicked(object sender, EventArgs e)
    {
        await HandleBackNavigation();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
        // Cleanup orphaned images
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
                    System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Cleanup failed: {ex.Message}");
                }
            });
        }
    }

    private void LoadWarrantyData()
    {
        TitleEntry.Text = _existingWarranty.Title;
        ProductNameEntry.Text = _existingWarranty.ProductName;
        SerialNumberEntry.Text = _existingWarranty.SerialNumber;
        PurchaseDatePicker.Date = _existingWarranty.WarrantyStart;
        
        var warrantyMonths = (_existingWarranty.ExpirationDate.Year - _existingWarranty.WarrantyStart.Year) * 12 +
                             (_existingWarranty.ExpirationDate.Month - _existingWarranty.WarrantyStart.Month);
        WarrantyLengthEntry.Text = warrantyMonths.ToString();

        var categoryIndex = -1;
        for (int i = 0; i < CategoryPicker.Items.Count; i++)
        {
            if (CategoryPicker.Items[i] == _existingWarranty.Category)
            {
                categoryIndex = i;
                break;
            }
        }
        if (categoryIndex >= 0)
        {
            CategoryPicker.SelectedIndex = categoryIndex;
        }

        if (!string.IsNullOrEmpty(_originalImageUrl))
        {
            var uriWithTimestamp = new Uri($"{_originalImageUrl}?t={DateTime.UtcNow.Ticks}");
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
                catch { }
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
            string.IsNullOrWhiteSpace(ProductNameEntry.Text) ||
            string.IsNullOrWhiteSpace(WarrantyLengthEntry.Text) ||
            CategoryPicker.SelectedIndex == -1)
        {
            await ToastService.ShowWarningAsync("Please fill in all required fields", "Validation");
            return;
        }

        if (!int.TryParse(WarrantyLengthEntry.Text, out int warrantyLength) || warrantyLength <= 0)
        {
            await ToastService.ShowWarningAsync("Please enter a valid warranty length", "Validation");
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

            var warrantyStart = PurchaseDatePicker.Date.Date;
            var expirationDate = warrantyStart.AddMonths(warrantyLength);
            
            var warranty = new Warranty
            {
                Id = _existingWarranty.Id,
                Title = TitleEntry.Text,
                ProductName = ProductNameEntry.Text,
                SerialNumber = string.IsNullOrWhiteSpace(SerialNumberEntry.Text) ? null : SerialNumberEntry.Text,
                WarrantyStart = warrantyStart,
                ExpirationDate = expirationDate,
                Category = CategoryPicker.SelectedItem?.ToString() ?? "Uncategorized",
                OwnerId = userId.Value
            };

            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                warranty.AddElement(new ImageElement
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

            bool success = await onUpdate(warranty);
            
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
                await ToastService.ShowErrorAsync("Failed to update warranty");
                return;
            }
            
            await ToastService.ShowSuccessAsync("Warranty updated successfully!");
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
