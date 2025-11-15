using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Edit;

public partial class EditCertificatePage : ContentPage
{
    private readonly Func<Certificate, Task<bool>> onUpdate;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl; // Current/new blob storage URL
    private readonly Certificate _existingCertificate;
    private readonly string? _originalImageUrl; // Store original image URL to delete if changed
    private bool _isSaving = false;
    private bool _imageChanged = false; // Track if image was modified

    public EditCertificatePage(Certificate certificate, Func<Certificate, Task<bool>> onUpdateCallback)
    {
        InitializeComponent();
        
        _existingCertificate = certificate ?? throw new ArgumentNullException(nameof(certificate));
        onUpdate = onUpdateCallback ?? throw new ArgumentNullException(nameof(onUpdateCallback));
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        // Store the original image URL
        var imageElement = _existingCertificate.Elements?.OfType<ImageElement>().FirstOrDefault();
        if (imageElement != null && !string.IsNullOrEmpty(imageElement.ImageUrl))
        {
            _originalImageUrl = imageElement.ImageUrl;
            uploadedImageUrl = imageElement.ImageUrl;
        }
        
        LoadCertificateData();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
        // If we're not saving and the image was changed, clean up the new upload
        if (!_isSaving && _imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
            uploadedImageUrl != _originalImageUrl)
        {
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Page closing without save, cleaning up new image: {uploadedImageUrl}");
            
            // Fire and forget cleanup
            _ = Task.Run(async () =>
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    System.Diagnostics.Debug.WriteLine("[EditCertificatePage] Successfully cleaned up new image");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to cleanup new image: {ex.Message}");
                }
            });
        }
        
        // If we're not saving and the page is still in the navigation stack, remove it
        // This prevents the page from reappearing when navigating back
        if (!_isSaving && Navigation.NavigationStack.Contains(this))
        {
            System.Diagnostics.Debug.WriteLine("[EditCertificatePage] Removing page from navigation stack");
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    Navigation.RemovePage(this);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to remove page: {ex.Message}");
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
            TakePhotoButton.Text = "?? Change Photo";
            PickPhotoButton.Text = "??? Change Image";
        }
    }

    private async void OnTakePhotoClicked(object sender, EventArgs e)
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await DisplayAlert("Not Supported", "Camera capture is not supported on this device.", "OK");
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
            await DisplayAlert("Error", $"Unable to take photo: {ex.Message}", "OK");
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
            await DisplayAlert("Error", $"Unable to pick photo: {ex.Message}", "OK");
        }
    }

    private async Task ProcessSelectedImage(FileResult photo)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Processing selected image: {photo.FileName}");
            
            // Check authentication
            var token = await _authService.GetAuthTokenAsync();
            if (string.IsNullOrEmpty(token))
            {
                await DisplayAlert("Authentication Required", "Please sign in to upload images.", "OK");
                return;
            }
            
            // If there's a previously uploaded NEW image (not the original), delete it
            if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
            {
                System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Deleting previous new image: {uploadedImageUrl}");
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to delete previous new image: {deleteEx.Message}");
                }
            }
            
            // Show loading
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading image...";
            
            // Save to local cache
            var newFile = Path.Combine(FileSystem.CacheDirectory, photo.FileName);
            using (var stream = await photo.OpenReadAsync())
            using (var newStream = File.OpenWrite(newFile))
            {
                await stream.CopyToAsync(newStream);
            }
            selectedImagePath = newFile;

            // Upload to blob storage
            System.Diagnostics.Debug.WriteLine("[EditCertificatePage] Uploading to blob storage...");
            using (var uploadStream = File.OpenRead(newFile))
            {
                uploadedImageUrl = await _blobStorageService.UploadImageAsync(uploadStream, photo.FileName);
            }
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Image uploaded to: {uploadedImageUrl}");
            
            _imageChanged = true; // Mark that image has been changed
            
            UploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);
            
            // Hide loading
            LoadingIndicator.IsVisible = false;

            // Update preview with new image - disable cache
            var uriWithTimestamp = new Uri($"{uploadedImageUrl}?t={DateTime.UtcNow.Ticks}");
            PreviewImage.Source = new UriImageSource
            {
                Uri = uriWithTimestamp,
                CachingEnabled = false
            };
            
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;
            TakePhotoButton.Text = "?? Change Photo";
            PickPhotoButton.Text = "??? Change Image";
        }
        catch (UnauthorizedAccessException authEx)
        {
            LoadingIndicator.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Authentication error: {authEx.Message}");
            await DisplayAlert("Authentication Required", authEx.Message, "OK");
        }
        catch (Exception ex)
        {
            LoadingIndicator.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Error processing image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to process image: {ex.Message}", "OK");
        }
    }

    private async void OnRemoveImageClicked(object sender, EventArgs e)
    {
        try
        {
            // If there's a new uploaded image (not the original), delete it
            if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
            {
                System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Deleting new uploaded image: {uploadedImageUrl}");
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
            }
            
            // Mark that we want to remove the image (will delete original on save if needed)
            selectedImagePath = null;
            uploadedImageUrl = null;
            _imageChanged = true; // Mark as changed (to remove image)
            PreviewImage.Source = null;
            ImagePreviewFrame.IsVisible = false;
            RemoveImageButton.IsVisible = false;

            TakePhotoButton.Text = "?? Take Photo";
            PickPhotoButton.Text = "??? Gallery";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Error removing image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to remove image: {ex.Message}", "OK");
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            string.IsNullOrWhiteSpace(CertificateNumberEntry.Text) ||
            string.IsNullOrWhiteSpace(HolderNameEntry.Text) ||
            string.IsNullOrWhiteSpace(IssuingAuthorityEntry.Text) ||
            CertificateTypePicker.SelectedIndex == -1)
        {
            await DisplayAlert("Validation", "Please fill in all required fields (Title, Certificate Number, Certificate Type, Holder Name, Issuing Authority).", "OK");
            return;
        }

        if (ExpirationDatePicker.Date <= IssueDatePicker.Date)
        {
            await DisplayAlert("Validation", "Expiration Date must be after Issue Date.", "OK");
            return;
        }

        try
        {
            _isSaving = true; // Mark that we're saving
            
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to update a certificate.", "OK");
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

            // Handle image updates
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                // Add the new/existing image element
                var imageElement = new ImageElement
                {
                    ImageUrl = uploadedImageUrl,
                    Order = 0
                };
                certificate.AddElement(imageElement);
            }
            
            // If image was changed and there was an original, delete the original
            if (_imageChanged && !string.IsNullOrEmpty(_originalImageUrl) && 
                uploadedImageUrl != _originalImageUrl)
            {
                System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Deleting original image after successful update: {_originalImageUrl}");
                try
                {
                    await _blobStorageService.DeleteFileAsync(_originalImageUrl);
                    System.Diagnostics.Debug.WriteLine("[EditCertificatePage] Original image deleted successfully");
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to delete original image: {deleteEx.Message}");
                    // Don't fail the save if we can't delete the old image
                }
            }

            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Attempting to update certificate: {certificate.Title}");
            bool success = await onUpdate(certificate);
            
            if (!success)
            {
                System.Diagnostics.Debug.WriteLine("[EditCertificatePage] Failed to update certificate");
                _isSaving = false;
                
                // If save failed and we uploaded a new image, try to clean it up
                if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
                    uploadedImageUrl != _originalImageUrl)
                {
                    try
                    {
                        await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    }
                    catch (Exception cleanupEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to cleanup new image after failed save: {cleanupEx.Message}");
                    }
                }
                
                await DisplayAlert("Error", "Failed to update certificate. Please try again.", "OK");
                return;
            }
            
            System.Diagnostics.Debug.WriteLine("[EditCertificatePage] Successfully updated certificate");
            await DisplayAlert("Success", "Certificate updated successfully!", "OK");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Exception: {ex.Message}");
            
            // Cleanup on exception
            if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
                uploadedImageUrl != _originalImageUrl)
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception cleanupEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to cleanup after exception: {cleanupEx.Message}");
                }
            }
            
            await DisplayAlert("Error", $"An error occurred while updating the certificate: {ex.Message}", "OK");
        }
    }
}
