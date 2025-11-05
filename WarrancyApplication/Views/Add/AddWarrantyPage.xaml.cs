using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Add;

public partial class AddWarrantyPage : ContentPage
{
    private readonly Func<Warranty, Task<bool>> onAdd;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl; // Blob storage URL
    private readonly Warranty? _existingWarranty;
    private readonly bool _isEditMode;

    public AddWarrantyPage(Func<Warranty, Task<bool>> onAddCallback, Warranty? existingWarranty = null)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        _existingWarranty = existingWarranty;
        _isEditMode = existingWarranty != null;

        if (_isEditMode)
        {
            Title = "Edit Warranty";
            LoadExistingWarrantyData();
        }
    }

    private void LoadExistingWarrantyData()
    {
        if (_existingWarranty == null) return;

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

        // Load image if available (from blob storage)
        var imageElement = _existingWarranty.Elements?.OfType<ImageElement>().FirstOrDefault();
        if (imageElement != null && !string.IsNullOrEmpty(imageElement.ImageUrl))
        {
            uploadedImageUrl = imageElement.ImageUrl;
            PreviewImage.Source = ImageSource.FromUri(new Uri(imageElement.ImageUrl));
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;
            TakePhotoButton.Text = "Retake Photo";
            PickPhotoButton.Text = "Change Image";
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
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Processing selected image: {photo.FileName}");

            // STEP 1: Delete old image if one exists (whether in edit mode or just replacing a previously selected image)
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Deleting old image before upload: {uploadedImageUrl}");
                try
                {
                    var deleted = await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    if (deleted)
                    {
                        System.Diagnostics.Debug.WriteLine("[AddWarrantyPage] Old image deleted successfully");
                    }
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Failed to delete old image: {deleteEx.Message}");
                    // Continue anyway - new upload is more important
                }
                
                // Clear the old URL
                uploadedImageUrl = null;
            }

            // STEP 2: Show loading indicator
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading image...";
            UploadStatusLabel.IsVisible = true;

            // STEP 3: Upload new image to blob storage
            using var stream = await photo.OpenReadAsync();
            uploadedImageUrl = await _blobStorageService.UploadImageAsync(stream, photo.FileName);

            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Image uploaded successfully: {uploadedImageUrl}");

            // STEP 4: Update UI
            selectedImagePath = photo.FullPath;
            UploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000); // Show success message briefly

            // STEP 5: Hide loading and update preview
            LoadingIndicator.IsVisible = false;
            UploadStatusLabel.IsVisible = false;

            // STEP 6: Show image preview
            PreviewImage.Source = ImageSource.FromFile(selectedImagePath);
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;
            
            // STEP 7: Update button text to indicate image is loaded
            TakePhotoButton.Text = "Retake Photo";
            PickPhotoButton.Text = "Change Image";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Error processing image: {ex.Message}");
            LoadingIndicator.IsVisible = false;
            UploadStatusLabel.IsVisible = false;

            await DisplayAlert("Upload Error",
                $"Unable to process image: {ex.Message}",
                "OK");
        }
    }

    private async void OnRemoveImageClicked(object sender, EventArgs e)
    {
        try
        {
            // Delete from blob storage if it was uploaded
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Deleting image from blob storage: {uploadedImageUrl}");
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
            }
            
            // Clear local state
            selectedImagePath = null;
            uploadedImageUrl = null;
            PreviewImage.Source = null;
            ImagePreviewFrame.IsVisible = false;
            RemoveImageButton.IsVisible = false;

            // Reset button text
            TakePhotoButton.Text = "Take Photo";
            PickPhotoButton.Text = "Gallery";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Error removing image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to remove image: {ex.Message}", "OK");
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            string.IsNullOrWhiteSpace(ProductNameEntry.Text) ||
            CategoryPicker.SelectedIndex == -1 ||
            string.IsNullOrWhiteSpace(WarrantyLengthEntry.Text) ||
            !int.TryParse(WarrantyLengthEntry.Text, out int warrantyMonths) ||
            warrantyMonths <= 0)
        {
            await DisplayAlert("Validation", "Please enter valid data. Title, Product Name, Category, and Warranty Length are required.", "OK");
            return;
        }

        try
        {
            // Get authenticated user ID
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to add a warranty.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddWarrantyPage] No authenticated user found");
                return;
            }

            var warrantyStart = PurchaseDatePicker.Date.Date;
            var expirationDate = warrantyStart.AddMonths(warrantyMonths);
            var warranty = new Warranty
            {
                Id = _isEditMode ? _existingWarranty!.Id : Guid.Empty,
                Title = TitleEntry.Text,
                ProductName = ProductNameEntry.Text,
                SerialNumber = string.IsNullOrWhiteSpace(SerialNumberEntry.Text) ? null : SerialNumberEntry.Text,
                WarrantyStart = warrantyStart,
                ExpirationDate = expirationDate,
                Category = CategoryPicker.SelectedItem?.ToString() ?? "Uncategorized",
                OwnerId = userId.Value // Use authenticated user ID
            };

            // Add image element if an image was uploaded to blob storage
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Adding image element with blob URL: {uploadedImageUrl}");
                var imageElement = new ImageElement
                {
                    ImageUrl = uploadedImageUrl, // Store blob storage URL
                    Order = 0
                };
                warranty.AddElement(imageElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Attempting to {(_isEditMode ? "update" : "add")} warranty: {warranty.Title} for user: {userId}");
                bool success = await onAdd(warranty);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Failed to {(_isEditMode ? "update" : "add")} warranty");
                    await DisplayAlert("Error", $"Failed to {(_isEditMode ? "update" : "save")} warranty. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Successfully {(_isEditMode ? "updated" : "added")} warranty");
            }
            
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Stack trace: {ex.StackTrace}");
            await DisplayAlert("Error", $"An error occurred while saving the warranty: {ex.Message}", "OK");
        }
    }
}