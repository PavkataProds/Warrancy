using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Edit;

public partial class EditWarrantyPage : ContentPage
{
    private readonly Func<Warranty, Task<bool>> onUpdate;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl; // Current/new blob storage URL
    private readonly Warranty _existingWarranty;
    private readonly string? _originalImageUrl; // Store original image URL to delete if changed
    private bool _isSaving = false;
    private bool _imageChanged = false; // Track if image was modified

    public EditWarrantyPage(Warranty warranty, Func<Warranty, Task<bool>> onUpdateCallback)
    {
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
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
        // If we're not saving and the image was changed, clean up the new upload
        if (!_isSaving && _imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
            uploadedImageUrl != _originalImageUrl)
        {
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Page closing without save, cleaning up new image: {uploadedImageUrl}");
            
            // Fire and forget cleanup
            _ = Task.Run(async () =>
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    System.Diagnostics.Debug.WriteLine("[EditWarrantyPage] Successfully cleaned up new image");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to cleanup new image: {ex.Message}");
                }
            });
        }
        
        // If we're not saving and the page is still in the navigation stack, remove it
        // This prevents the page from reappearing when navigating back
        if (!_isSaving && Navigation.NavigationStack.Contains(this))
        {
            System.Diagnostics.Debug.WriteLine("[EditWarrantyPage] Removing page from navigation stack");
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    Navigation.RemovePage(this);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to remove page: {ex.Message}");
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
        
        // Calculate warranty length in months
        var warrantyMonths = (_existingWarranty.ExpirationDate.Year - _existingWarranty.WarrantyStart.Year) * 12 +
                             (_existingWarranty.ExpirationDate.Month - _existingWarranty.WarrantyStart.Month);
        WarrantyLengthEntry.Text = warrantyMonths.ToString();

        // Set category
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

        // Load existing image if available - Use UriImageSource to avoid caching issues
        if (!string.IsNullOrEmpty(_originalImageUrl))
        {
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Loading original image: {_originalImageUrl}");
            
            // Add timestamp to URL to bypass cache
            var uriWithTimestamp = new Uri($"{_originalImageUrl}?t={DateTime.UtcNow.Ticks}");
            
            PreviewImage.Source = new UriImageSource
            {
                Uri = uriWithTimestamp,
                CachingEnabled = false // Disable caching
            };
            
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;
            TakePhotoButton.Text = "&#x1F4F8; Change Photo";
            PickPhotoButton.Text = "&#x1F5BC; Change Image";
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
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Processing selected image: {photo.FileName}");
            
            // If there's a previously uploaded NEW image (not the original), delete it
            if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
            {
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Deleting previous new image: {uploadedImageUrl}");
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to delete previous new image: {deleteEx.Message}");
                }
            }
            
            // Show loading
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading image...";
            
            // Upload new image to blob storage
            using var stream = await photo.OpenReadAsync();
            uploadedImageUrl = await _blobStorageService.UploadImageAsync(stream, photo.FileName);
            
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Image uploaded to: {uploadedImageUrl}");
            
            _imageChanged = true; // Mark that image has been changed
            
            UploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);
            
            // Hide loading
            LoadingIndicator.IsVisible = false;

            // Update preview with new image - disable cache
            selectedImagePath = photo.FullPath;
            var uriWithTimestamp = new Uri($"{uploadedImageUrl}?t={DateTime.UtcNow.Ticks}");
            PreviewImage.Source = new UriImageSource
            {
                Uri = uriWithTimestamp,
                CachingEnabled = false
            };
            
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;
            TakePhotoButton.Text = "&#x1F4F8; Change Photo";
            PickPhotoButton.Text = "&#x1F5BC; Change Image";
        }
        catch (Exception ex)
        {
            LoadingIndicator.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Error processing image: {ex.Message}");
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
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Deleting new uploaded image: {uploadedImageUrl}");
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
            }
            
            // Mark that we want to remove the image (will delete original on save if needed)
            selectedImagePath = null;
            uploadedImageUrl = null;
            _imageChanged = true; // Mark as changed (to remove image)
            PreviewImage.Source = null;
            ImagePreviewFrame.IsVisible = false;
            RemoveImageButton.IsVisible = false;

            TakePhotoButton.Text = "&#x1F4F8; Take Photo";
            PickPhotoButton.Text = "&#x1F5BC; Gallery";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Error removing image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to remove image: {ex.Message}", "OK");
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            string.IsNullOrWhiteSpace(ProductNameEntry.Text) ||
            string.IsNullOrWhiteSpace(WarrantyLengthEntry.Text) ||
            CategoryPicker.SelectedIndex == -1)
        {
            await DisplayAlert("Validation", "Please fill in all required fields (Title, Product Name, Warranty Length, Category).", "OK");
            return;
        }

        if (!int.TryParse(WarrantyLengthEntry.Text, out int warrantyLength) || warrantyLength <= 0)
        {
            await DisplayAlert("Validation", "Please enter a valid warranty length (positive number of months).", "OK");
            return;
        }

        try
        {
            _isSaving = true;
            
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to update a warranty.", "OK");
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

            // Handle image updates
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                // Add the new/existing image element
                var imageElement = new ImageElement
                {
                    ImageUrl = uploadedImageUrl,
                    Order = 0
                };
                warranty.AddElement(imageElement);
            }
            
            // If image was changed and there was an original, delete the original
            if (_imageChanged && !string.IsNullOrEmpty(_originalImageUrl) && 
                uploadedImageUrl != _originalImageUrl)
            {
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Deleting original image after successful update: {_originalImageUrl}");
                try
                {
                    await _blobStorageService.DeleteFileAsync(_originalImageUrl);
                    System.Diagnostics.Debug.WriteLine("[EditWarrantyPage] Original image deleted successfully");
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to delete original image: {deleteEx.Message}");
                    // Don't fail the save if we can't delete the old image
                }
            }

            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Attempting to update warranty: {warranty.Title}");
            bool success = await onUpdate(warranty);
            
            if (!success)
            {
                System.Diagnostics.Debug.WriteLine("[EditWarrantyPage] Failed to update warranty");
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
                        System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to cleanup new image after failed save: {cleanupEx.Message}");
                    }
                }
                
                await DisplayAlert("Error", "Failed to update warranty. Please try again.", "OK");
                return;
            }
            
            System.Diagnostics.Debug.WriteLine("[EditWarrantyPage] Successfully updated warranty");
            await DisplayAlert("Success", "Warranty updated successfully!", "OK");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Exception: {ex.Message}");
            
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
                    System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to cleanup after exception: {cleanupEx.Message}");
                }
            }
            
            await DisplayAlert("Error", $"An error occurred while updating the warranty: {ex.Message}", "OK");
        }
    }
}
