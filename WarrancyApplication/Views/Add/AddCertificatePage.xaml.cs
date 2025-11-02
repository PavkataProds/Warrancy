using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Add;

public partial class AddCertificatePage : ContentPage
{
    private readonly Func<Certificate, Task<bool>> onAdd;
    private readonly AuthenticationService _authService;
    private string? selectedImagePath;
    private readonly Certificate? _existingCertificate;
    private readonly bool _isEditMode;

    public AddCertificatePage(Func<Certificate, Task<bool>> onAddCallback, Certificate? existingCertificate = null)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _existingCertificate = existingCertificate;
        _isEditMode = existingCertificate != null;

        if (_isEditMode)
        {
            Title = "Edit Certificate";
            LoadExistingCertificateData();
        }
    }

    private void LoadExistingCertificateData()
    {
        if (_existingCertificate == null) return;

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

        // Load image if available
        var imageElement = _existingCertificate.Elements?.OfType<ImageElement>().FirstOrDefault();
        if (imageElement != null && !string.IsNullOrEmpty(imageElement.ImageUrl))
        {
            selectedImagePath = imageElement.ImageUrl;
            PreviewImage.Source = ImageSource.FromFile(imageElement.ImageUrl);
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
            // Get authenticated user ID
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to add a certificate.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddCertificatePage] No authenticated user found");
                return;
            }

            var certificate = new Certificate
            {
                Id = _isEditMode ? _existingCertificate!.Id : Guid.Empty,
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
                OwnerId = userId.Value // Use authenticated user ID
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
                System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Attempting to {(_isEditMode ? "update" : "add")} certificate: {certificate.Title} for user: {userId}");
                bool success = await onAdd(certificate);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Failed to {(_isEditMode ? "update" : "add")} certificate");
                    await DisplayAlert("Error", $"Failed to {(_isEditMode ? "update" : "save")} certificate. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Successfully {(_isEditMode ? "updated" : "added")} certificate");
            }
            
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Stack trace: {ex.StackTrace}");
            await DisplayAlert("Error", $"An error occurred while saving the certificate: {ex.Message}", "OK");
        }
    }
}