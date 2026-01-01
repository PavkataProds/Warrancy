using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Add;

public partial class AddContractPage : ContentPage
{
    private readonly Func<Contract, Task<bool>> onAdd;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl; // Blob storage URL
    private bool _isSaving = false; // Track if we're in the save process
    private bool _hasUnsavedChanges = false;

    public AddContractPage(Func<Contract, Task<bool>> onAddCallback)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        // Track changes
        TitleEntry.TextChanged += OnFieldChanged;
        ContractNumberEntry.TextChanged += OnFieldChanged;
        PartyAEntry.TextChanged += OnFieldChanged;
        PartyBEntry.TextChanged += OnFieldChanged;
        ContractValueEntry.TextChanged += OnFieldChanged;
        DescriptionEditor.TextChanged += OnFieldChanged;
        ContractTypePicker.SelectedIndexChanged += OnFieldChanged;
        StatusPicker.SelectedIndexChanged += OnFieldChanged;
        CurrencyPicker.SelectedIndexChanged += OnFieldChanged;
        StartDatePicker.DateSelected += OnFieldChanged;
        EndDatePicker.DateSelected += OnFieldChanged;
    }

    private void OnFieldChanged(object sender, EventArgs e)
    {
        _hasUnsavedChanges = true;
    }

    protected override bool OnBackButtonPressed()
    {
        if (_hasUnsavedChanges && !_isSaving)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await ShowUnsavedChangesDialog();
            });
            return true; // Prevent default back behavior to show our dialog first
        }
        return base.OnBackButtonPressed();
    }

    private async void OnBackButtonClicked(object sender, EventArgs e)
    {
        if (!_hasUnsavedChanges || _isSaving)
        {
            await NavigateBack();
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
            await AddContractAsync();
        }
        else
        {
            // Cleanup uploaded image if discarding
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch { }
            }
            
            _hasUnsavedChanges = false;
            await NavigateBack();
        }
    }

    private async Task NavigateBack()
    {
        try
        {
            // Try Navigation.PopAsync first
            if (Navigation != null && Navigation.NavigationStack.Count > 1)
            {
                await Navigation.PopAsync();
            }
            // Fallback to Shell.GoToAsync
            else
            {
                await Shell.Current.GoToAsync("..");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Navigation error: {ex.Message}");
            // Last resort: try Shell navigation
            try
            {
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception shellEx)
            {
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Shell navigation error: {shellEx.Message}");
            }
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
        // If we're not in the save process and we have an uploaded image, clean it up
        if (!_isSaving && !string.IsNullOrEmpty(uploadedImageUrl))
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Page closing without save, cleaning up orphaned image: {uploadedImageUrl}");
            
            // Fire and forget cleanup - we don't want to block navigation
            _ = Task.Run(async () =>
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    System.Diagnostics.Debug.WriteLine("[AddContractPage] Successfully cleaned up orphaned image");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to cleanup orphaned image: {ex.Message}");
                }
            });
        }
        
        // If we're not saving and the page is still in the navigation stack, remove it
        // This prevents the page from reappearing when navigating back
        if (!_isSaving && Navigation.NavigationStack.Contains(this))
        {
            System.Diagnostics.Debug.WriteLine("[AddContractPage] Removing page from navigation stack");
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    Navigation.RemovePage(this);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to remove page: {ex.Message}");
                }
            });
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
            
            // Delete old image if one exists (replacing previous selection)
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
                }
                
                uploadedImageUrl = null;
            }
            
            // Save to local cache
            var newFile = Path.Combine(FileSystem.CacheDirectory, photo.FileName);
            
            using (var stream = await photo.OpenReadAsync())
            using (var newStream = File.OpenWrite(newFile))
            {
                await stream.CopyToAsync(newStream);
            }

            selectedImagePath = newFile;

            // Upload to Azure Blob Storage
            System.Diagnostics.Debug.WriteLine("[AddContractPage] Uploading to blob storage...");
            using (var uploadStream = File.OpenRead(newFile))
            {
                uploadedImageUrl = await _blobStorageService.UploadImageAsync(uploadStream, photo.FileName);
            }
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Image uploaded to: {uploadedImageUrl}");

            // Mark as having unsaved changes
            _hasUnsavedChanges = true;

            // Update UI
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
            
            // Mark as having unsaved changes
            _hasUnsavedChanges = true;
            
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
        await AddContractAsync();
    }

    private async Task AddContractAsync()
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
            _isSaving = true; // Mark that we're saving
            
            // Get authenticated user ID
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to add a contract.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddContractPage] No authenticated user found");
                _isSaving = false;
                return;
            }

            var contract = new Contract
            {
                Id = Guid.Empty,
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
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Attempting to add contract: {contract.Title} for user: {userId}");
                bool success = await onAdd(contract);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine("[AddContractPage] Failed to add contract");
                    _isSaving = false;
                    
                    // If save failed and we uploaded an image, delete it
                    if (!string.IsNullOrEmpty(uploadedImageUrl))
                    {
                        System.Diagnostics.Debug.WriteLine("[AddContractPage] Save failed, cleaning up uploaded image");
                        try
                        {
                            await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                        }
                        catch (Exception cleanupEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to cleanup image after failed save: {cleanupEx.Message}");
                        }
                    }
                    
                    await DisplayAlert("Error", "Failed to save contract. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine("[AddContractPage] Successfully added contract");
            }
            
            await NavigateBack();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Stack trace: {ex.StackTrace}");
            
            // If there was an exception and we uploaded an image, delete it
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine("[AddContractPage] Exception occurred, cleaning up uploaded image");
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception cleanupEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to cleanup image after exception: {cleanupEx.Message}");
                }
            }
            
            await DisplayAlert("Error", $"An error occurred while saving the contract: {ex.Message}", "OK");
        }
    }
}