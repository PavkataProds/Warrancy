using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models;

namespace WarrancyApplication.Views.Add;

public partial class AddContractPage : ContentPage
{
    private readonly Func<Contract, Task<bool>> onAdd;
    private string? selectedImagePath;

    public AddContractPage(Func<Contract, Task<bool>> onAddCallback)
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
            string.IsNullOrWhiteSpace(ContractNumberEntry.Text) ||
            string.IsNullOrWhiteSpace(PartyAEntry.Text) ||
            string.IsNullOrWhiteSpace(PartyBEntry.Text) ||
            ContractTypePicker.SelectedIndex == -1)
        {
            await DisplayAlert("Validation", "Please fill in all required fields (Title, Contract Number, Contract Type, Party A, Party B).", "OK");
            return;
        }

        if (EndDatePicker.Date <= StartDatePicker.Date)
        {
            await DisplayAlert("Validation", "End Date must be after Start Date.", "OK");
            return;
        }

        try
        {
            var contract = new Contract
            {
                Title = TitleEntry.Text,
                ContractNumber = ContractNumberEntry.Text,
                ContractType = ContractTypePicker.SelectedItem?.ToString() ?? "Other",
                PartyA = PartyAEntry.Text,
                PartyB = PartyBEntry.Text,
                StartDate = StartDatePicker.Date.Date,
                EndDate = EndDatePicker.Date.Date,
                Status = StatusPicker.SelectedItem?.ToString() ?? "Active",
                Currency = CurrencyPicker.SelectedItem?.ToString() ?? "USD",
                Description = string.IsNullOrWhiteSpace(DescriptionEditor.Text) ? null : DescriptionEditor.Text,
                OwnerId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000") // Temporary default owner ID
            };

            // Parse contract value if provided
            if (!string.IsNullOrWhiteSpace(ContractValueEntry.Text) && 
                decimal.TryParse(ContractValueEntry.Text, out decimal contractValue))
            {
                contract.ContractValue = contractValue;
            }

            // Add image element if an image was selected
            if (!string.IsNullOrEmpty(selectedImagePath))
            {
                var imageElement = new ImageElement
                {
                    ImageUrl = selectedImagePath,
                    Order = 0
                };
                contract.AddElement(imageElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Attempting to add contract: {contract.Title}");
                bool success = await onAdd(contract);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine("[AddContractPage] Failed to add contract");
                    await DisplayAlert("Error", "Failed to save contract. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine("[AddContractPage] Successfully added contract");
            }
            
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Exception: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while saving the contract. Please try again.", "OK");
        }
    }
}