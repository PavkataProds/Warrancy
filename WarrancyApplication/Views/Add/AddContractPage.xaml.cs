using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Add;

public partial class AddContractPage : ContentPage
{
    private readonly Func<Contract, Task<bool>> onAdd;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl; // Blob storage URL
    private readonly Contract? _existingContract;
    private readonly bool _isEditMode;

    public AddContractPage(Func<Contract, Task<bool>> onAddCallback, Contract? existingContract = null)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        _existingContract = existingContract;
        _isEditMode = existingContract != null;

        if (_isEditMode)
        {
            Title = "Edit Contract";
            LoadExistingContractData();
        }
    }

    private void LoadExistingContractData()
    {
        if (_existingContract == null) return;

        TitleEntry.Text = _existingContract.Title;
        ContractNumberEntry.Text = _existingContract.ContractNumber;
        PartyAEntry.Text = _existingContract.PartyA;
        PartyBEntry.Text = _existingContract.PartyB;
        StartDatePicker.Date = _existingContract.StartDate;
        EndDatePicker.Date = _existingContract.EndDate;
        
        // Set contract type
        var typeIndex = -1;
        for (int i = 0; i < ContractTypePicker.Items.Count; i++)
        {
            if (ContractTypePicker.Items[i] == _existingContract.ContractType)
            {
                typeIndex = i;
                break;
            }
        }
        if (typeIndex >= 0)
        {
            ContractTypePicker.SelectedIndex = typeIndex;
        }

        // Set status
        var statusIndex = -1;
        for (int i = 0; i < StatusPicker.Items.Count; i++)
        {
            if (StatusPicker.Items[i] == _existingContract.Status)
            {
                statusIndex = i;
                break;
            }
        }
        if (statusIndex >= 0)
        {
            StatusPicker.SelectedIndex = statusIndex;
        }

        // Set optional fields
        if (_existingContract.ContractValue.HasValue)
        {
            ContractValueEntry.Text = _existingContract.ContractValue.Value.ToString();
        }
        
        // Set currency
        if (!string.IsNullOrEmpty(_existingContract.Currency))
        {
            var currencyIndex = -1;
            for (int i = 0; i < CurrencyPicker.Items.Count; i++)
            {
                if (CurrencyPicker.Items[i] == _existingContract.Currency)
                {
                    currencyIndex = i;
                    break;
                }
            }
            if (currencyIndex >= 0)
            {
                CurrencyPicker.SelectedIndex = currencyIndex;
            }
        }

        DescriptionEditor.Text = _existingContract.Description;

        // Load image if available (from blob storage)
        var imageElement = _existingContract.Elements?.OfType<ImageElement>().FirstOrDefault();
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
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Processing selected image: {photo.FileName}");
            
            // Check if user is authenticated first
            var token = await _authService.GetAuthTokenAsync();
            if (string.IsNullOrEmpty(token))
            {
                await DisplayAlert("Authentication Required", "Please sign in to upload images.", "OK");
                return;
            }
            
            // STEP 1: Delete old image if one exists (whether in edit mode or just replacing a previously selected image)
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Deleting old image before upload: {uploadedImageUrl}");
                try
                {
                    var deleted = await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    if (deleted)
                    {
                        System.Diagnostics.Debug.WriteLine("[AddContractPage] Old image deleted successfully");
                    }
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to delete old image: {deleteEx.Message}");
                    // Continue anyway - new upload is more important
                }
                
                // Clear the old URL
                uploadedImageUrl = null;
            }
            
            // STEP 2: Save to local cache for temporary storage
            var newFile = Path.Combine(FileSystem.CacheDirectory, photo.FileName);
            
            using (var stream = await photo.OpenReadAsync())
            using (var newStream = File.OpenWrite(newFile))
            {
                await stream.CopyToAsync(newStream);
            }

            selectedImagePath = newFile;

            // STEP 3: Upload to Azure Blob Storage
            System.Diagnostics.Debug.WriteLine("[AddContractPage] Uploading to blob storage...");
            using (var uploadStream = File.OpenRead(newFile))
            {
                uploadedImageUrl = await _blobStorageService.UploadImageAsync(uploadStream, photo.FileName);
            }
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Image uploaded to: {uploadedImageUrl}");

            // STEP 4: Update UI with uploaded image
            PreviewImage.Source = ImageSource.FromUri(new Uri(uploadedImageUrl));
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;

            TakePhotoButton.Text = "Retake Photo";
            PickPhotoButton.Text = "Change Image";
        }
        catch (UnauthorizedAccessException authEx)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Authentication error: {authEx.Message}");
            await DisplayAlert("Authentication Required", authEx.Message, "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Error processing image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to process image: {ex.Message}", "OK");
        }
    }

    private async void OnRemoveImageClicked(object sender, EventArgs e)
    {
        try
        {
            // Delete from blob storage if it was uploaded
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Deleting image from blob storage: {uploadedImageUrl}");
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
            }
            
            selectedImagePath = null;
            uploadedImageUrl = null;
            PreviewImage.Source = null;
            ImagePreviewFrame.IsVisible = false;
            RemoveImageButton.IsVisible = false;

            TakePhotoButton.Text = "Take Photo";
            PickPhotoButton.Text = "Gallery";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Error removing image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to remove image: {ex.Message}", "OK");
        }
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
            // Get authenticated user ID
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to add a contract.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddContractPage] No authenticated user found");
                return;
            }

            var contract = new Contract
            {
                Id = _isEditMode ? _existingContract!.Id : Guid.Empty,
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
                OwnerId = userId.Value // Use authenticated user ID
            };

            // Parse contract value if provided
            if (!string.IsNullOrWhiteSpace(ContractValueEntry.Text) && 
                decimal.TryParse(ContractValueEntry.Text, out decimal contractValue))
            {
                contract.ContractValue = contractValue;
            }

            // Add image element if an image was uploaded to blob storage
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Adding image element with blob URL: {uploadedImageUrl}");
                var imageElement = new ImageElement
                {
                    ImageUrl = uploadedImageUrl, // Store blob storage URL
                    Order = 0
                };
                contract.AddElement(imageElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Attempting to {(_isEditMode ? "update" : "add")} contract: {contract.Title} for user: {userId}");
                bool success = await onAdd(contract);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to {(_isEditMode ? "update" : "add")} contract");
                    await DisplayAlert("Error", $"Failed to {(_isEditMode ? "update" : "save")} contract. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Successfully {(_isEditMode ? "updated" : "added")} contract");
            }
            
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Stack trace: {ex.StackTrace}");
            await DisplayAlert("Error", $"An error occurred while saving the contract: {ex.Message}", "OK");
        }
    }
}