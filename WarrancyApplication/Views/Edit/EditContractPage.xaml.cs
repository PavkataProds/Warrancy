using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Edit;

public partial class EditContractPage : ContentPage
{
    private readonly Func<Contract, Task<bool>> onUpdate;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl;
    private readonly Contract _existingContract;
    private readonly string? _originalImageUrl;
    private bool _isSaving = false;
    private bool _imageChanged = false;
    private bool _hasUnsavedChanges = false;

    public EditContractPage(Contract contract, Func<Contract, Task<bool>> onUpdateCallback)
    {
        NavigationPage.SetHasNavigationBar(this, false);
        
        InitializeComponent();
        
        _existingContract = contract ?? throw new ArgumentNullException(nameof(contract));
        onUpdate = onUpdateCallback ?? throw new ArgumentNullException(nameof(onUpdateCallback));
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        var imageElement = _existingContract.Elements?.OfType<ImageElement>().FirstOrDefault();
        if (imageElement != null && !string.IsNullOrEmpty(imageElement.ImageUrl))
        {
            _originalImageUrl = imageElement.ImageUrl;
            uploadedImageUrl = imageElement.ImageUrl;
        }
        
        LoadContractData();
        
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

    protected override void OnAppearing()
    {
        base.OnAppearing();
        NavigationPage.SetHasNavigationBar(this, false);
    }

    private void OnFieldChanged(object sender, EventArgs e)
    {
        _hasUnsavedChanges = true;
    }

    protected override bool OnBackButtonPressed()
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await HandleBackNavigation();
        });
        return true;
    }

    private async Task HandleBackNavigation()
    {
        if (_isSaving || (!_hasUnsavedChanges && !_imageChanged))
        {
            await Navigation.PopAsync();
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
            await SaveChanges();
        }
        else
        {
            await DiscardChanges();
        }
    }

    private async Task SaveChanges()
    {
        await OnSaveClickedInternal();
    }

    private async Task DiscardChanges()
    {
        if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                System.Diagnostics.Debug.WriteLine("[EditContractPage] Cleaned up unsaved image");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditContractPage] Failed to cleanup image: {ex.Message}");
            }
        }
        
        await Navigation.PopAsync();
    }

    private async void OnBackButtonClicked(object sender, EventArgs e)
    {
        await HandleBackNavigation();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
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
                    System.Diagnostics.Debug.WriteLine($"[EditContractPage] Cleanup failed: {ex.Message}");
                }
            });
        }
    }

    private void LoadContractData()
    {
        TitleEntry.Text = _existingContract.Title;
        ContractNumberEntry.Text = _existingContract.ContractNumber;
        PartyAEntry.Text = _existingContract.PartyA;
        PartyBEntry.Text = _existingContract.PartyB;
        StartDatePicker.Date = _existingContract.StartDate;
        EndDatePicker.Date = _existingContract.EndDate;
        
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

        if (_existingContract.ContractValue.HasValue)
        {
            ContractValueEntry.Text = _existingContract.ContractValue.Value.ToString();
        }
        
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
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditContractPage] Failed to delete previous new image: {deleteEx.Message}");
                }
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
            
            selectedImagePath = null;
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
            string.IsNullOrWhiteSpace(ContractNumberEntry.Text) ||
            string.IsNullOrWhiteSpace(PartyAEntry.Text) ||
            string.IsNullOrWhiteSpace(PartyBEntry.Text) ||
            ContractTypePicker.SelectedIndex == -1)
        {
            await ToastService.ShowWarningAsync("Please fill in all required fields", "Validation");
            return;
        }

        if (EndDatePicker.Date <= StartDatePicker.Date)
        {
            await ToastService.ShowWarningAsync("End Date must be after Start Date", "Validation");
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

            var contract = new Contract
            {
                Id = _existingContract.Id,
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
                OwnerId = userId.Value
            };

            if (!string.IsNullOrWhiteSpace(ContractValueEntry.Text) && 
                decimal.TryParse(ContractValueEntry.Text, out decimal contractValue))
            {
                contract.ContractValue = contractValue;
            }

            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                contract.AddElement(new ImageElement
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

            bool success = await onUpdate(contract);
            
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
                
                await ToastService.ShowErrorAsync("Failed to update contract");
                return;
            }
            
            await ToastService.ShowSuccessAsync("Contract updated successfully!");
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
