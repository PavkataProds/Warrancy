using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models;

namespace WarrancyApplication.Views.Add;

public partial class AddCertificatePage : ContentPage
{
    private readonly Func<Certificate, Task<bool>> onAdd;
    private string? selectedImagePath;

    public AddCertificatePage(Func<Certificate, Task<bool>> onAddCallback)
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
            var newFile = Path.Combine(FileSystem.CacheDirectory, photo.FileName);
            
            using (var stream = await photo.OpenReadAsync())
            using (var newStream = File.OpenWrite(newFile))
            {
                await stream.CopyToAsync(newStream);
            }

            selectedImagePath = newFile;

            PreviewImage.Source = ImageSource.FromFile(newFile);
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;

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
        selectedImagePath = null;
        PreviewImage.Source = null;
        ImagePreviewFrame.IsVisible = false;
        RemoveImageButton.IsVisible = false;

        TakePhotoButton.Text = "Take Photo";
        PickPhotoButton.Text = "Gallery";
    }

    private async void OnAddClicked(object sender, EventArgs e)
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
            var certificate = new Certificate
            {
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
                certificate.AddElement(imageElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Attempting to add certificate: {certificate.Title}");
                bool success = await onAdd(certificate);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine("[AddCertificatePage] Failed to add certificate");
                    await DisplayAlert("Error", "Failed to save certificate. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine("[AddCertificatePage] Successfully added certificate");
            }
            
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Exception: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while saving the certificate. Please try again.", "OK");
        }
    }
}