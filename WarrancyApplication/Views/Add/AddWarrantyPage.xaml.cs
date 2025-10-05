using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;

namespace WarrancyApplication.Views.Add;

public partial class AddWarrantyPage : ContentPage
{
    private readonly Func<Warranty, Task<bool>> onAdd;
    private string? selectedImagePath;

    public AddWarrantyPage(Func<Warranty, Task<bool>> onAddCallback)
    {
        InitializeComponent();
        onAdd = onAddCallback;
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
            // Save the image to local app data
            var newFile = Path.Combine(FileSystem.CacheDirectory, photo.FileName);
            
            using (var stream = await photo.OpenReadAsync())
            using (var newStream = File.OpenWrite(newFile))
            {
                await stream.CopyToAsync(newStream);
            }

            selectedImagePath = newFile;

            // Update UI
            PreviewImage.Source = ImageSource.FromFile(newFile);
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;

            // Update button text to indicate image is selected
            TakePhotoButton.Text = "Retake Photo";
            PickPhotoButton.Text = "Change Image";
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Unable to process image: {ex.Message}", "OK");
        }
    }

    private void OnRemoveImageClicked(object sender, EventArgs e)
    {
        // Clear the selected image
        selectedImagePath = null;
        PreviewImage.Source = null;
        ImagePreviewFrame.IsVisible = false;
        RemoveImageButton.IsVisible = false;

        // Reset button text
        TakePhotoButton.Text = "Take Photo";
        PickPhotoButton.Text = "Gallery";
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
            var warrantyStart = PurchaseDatePicker.Date.Date;
            var expirationDate = warrantyStart.AddMonths(warrantyMonths);
            var warranty = new Warranty
            {
                Title = TitleEntry.Text,
                ProductName = ProductNameEntry.Text,
                SerialNumber = string.IsNullOrWhiteSpace(SerialNumberEntry.Text) ? null : SerialNumberEntry.Text,
                WarrantyStart = warrantyStart,
                ExpirationDate = expirationDate,
                Category = CategoryPicker.SelectedItem?.ToString() ?? "Uncategorized",
                OwnerId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000") // Temporary default owner ID
            };

            // Add image element if an image was selected
            if (!string.IsNullOrEmpty(selectedImagePath))
            {
                var imageElement = new ImageElement
                {
                    ImageUrl = selectedImagePath,
                    Order = 0
                };
                warranty.AddElement(imageElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Attempting to add warranty: {warranty.Title}");
                bool success = await onAdd(warranty);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine("[AddWarrantyPage] Failed to add warranty");
                    await DisplayAlert("Error", "Failed to save warranty. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine("[AddWarrantyPage] Successfully added warranty");
            }
            
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Exception: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while saving the warranty. Please try again.", "OK");
            System.Diagnostics.Debug.WriteLine($"Error in OnAddClicked: {ex.Message}");
        }
    }
}