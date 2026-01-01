using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Edit;

public partial class EditInvoicePage : ContentPage
{
    private readonly Func<Invoice, Task<bool>> onUpdate;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl;
    private readonly Invoice _existingInvoice;
    private readonly string? _originalImageUrl;
    private bool _isSaving = false;
    private bool _imageChanged = false;
    private bool _hasUnsavedChanges = false;

    public EditInvoicePage(Invoice invoice, Func<Invoice, Task<bool>> onUpdateCallback)
    {
        // Hide navigation bar BEFORE InitializeComponent
        NavigationPage.SetHasNavigationBar(this, false);
        
        InitializeComponent();
        
        _existingInvoice = invoice ?? throw new ArgumentNullException(nameof(invoice));
        onUpdate = onUpdateCallback ?? throw new ArgumentNullException(nameof(onUpdateCallback));
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        var imageElement = _existingInvoice.Elements?.OfType<ImageElement>().FirstOrDefault();
        if (imageElement != null && !string.IsNullOrEmpty(imageElement.ImageUrl))
        {
            _originalImageUrl = imageElement.ImageUrl;
            uploadedImageUrl = imageElement.ImageUrl;
        }
        
        LoadInvoiceData();
        
        // Track changes on all input fields
        TitleEntry.TextChanged += OnFieldChanged;
        InvoiceNumberEntry.TextChanged += OnFieldChanged;
        SupplierNameEntry.TextChanged += OnFieldChanged;
        CustomerNameEntry.TextChanged += OnFieldChanged;
        TotalAmountEntry.TextChanged += OnFieldChanged;
        TaxAmountEntry.TextChanged += OnFieldChanged;
        NetAmountEntry.TextChanged += OnFieldChanged;
        DescriptionEditor.TextChanged += OnFieldChanged;
        CurrencyPicker.SelectedIndexChanged += OnFieldChanged;
        StatusPicker.SelectedIndexChanged += OnFieldChanged;
        PaymentMethodPicker.SelectedIndexChanged += OnFieldChanged;
        IssueDatePicker.DateSelected += OnFieldChanged;
        DueDatePicker.DateSelected += OnFieldChanged;
        PaymentDatePicker.DateSelected += OnFieldChanged;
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
                System.Diagnostics.Debug.WriteLine("[EditInvoicePage] Cleaned up unsaved image");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Failed to cleanup image: {ex.Message}");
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
                    System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Cleanup failed: {ex.Message}");
                }
            });
        }
    }

    private void LoadInvoiceData()
    {
        TitleEntry.Text = _existingInvoice.Title;
        InvoiceNumberEntry.Text = _existingInvoice.InvoiceNumber;
        SupplierNameEntry.Text = _existingInvoice.SupplierName;
        CustomerNameEntry.Text = _existingInvoice.CustomerName;
        IssueDatePicker.Date = _existingInvoice.IssueDate;
        DueDatePicker.Date = _existingInvoice.DueDate;
        TotalAmountEntry.Text = _existingInvoice.TotalAmount.ToString();
        
        if (_existingInvoice.TaxAmount.HasValue)
        {
            TaxAmountEntry.Text = _existingInvoice.TaxAmount.Value.ToString();
        }
        
        if (_existingInvoice.NetAmount.HasValue)
        {
            NetAmountEntry.Text = _existingInvoice.NetAmount.Value.ToString();
        }
        
        DescriptionEditor.Text = _existingInvoice.Description;

        // Set currency
        var currencyIndex = -1;
        for (int i = 0; i < CurrencyPicker.Items.Count; i++)
        {
            if (CurrencyPicker.Items[i] == _existingInvoice.Currency)
            {
                currencyIndex = i;
                break;
            }
        }
        if (currencyIndex >= 0)
        {
            CurrencyPicker.SelectedIndex = currencyIndex;
        }

        // Set status
        var statusIndex = -1;
        for (int i = 0; i < StatusPicker.Items.Count; i++)
        {
            if (StatusPicker.Items[i] == _existingInvoice.Status)
            {
                statusIndex = i;
                break;
            }
        }
        if (statusIndex >= 0)
        {
            StatusPicker.SelectedIndex = statusIndex;
        }

        // Set payment method if available
        if (!string.IsNullOrEmpty(_existingInvoice.PaymentMethod))
        {
            var methodIndex = -1;
            for (int i = 0; i < PaymentMethodPicker.Items.Count; i++)
            {
                if (PaymentMethodPicker.Items[i] == _existingInvoice.PaymentMethod)
                {
                    methodIndex = i;
                    break;
                }
            }
            if (methodIndex >= 0)
            {
                PaymentMethodPicker.SelectedIndex = methodIndex;
            }
        }

        // Set payment date if status is paid and payment date exists
        if (_existingInvoice.Status == "Paid" && _existingInvoice.PaymentDate.HasValue)
        {
            PaymentDatePicker.Date = _existingInvoice.PaymentDate.Value;
        }

        // Load existing image if available - Use UriImageSource to avoid caching issues
        if (!string.IsNullOrEmpty(_originalImageUrl))
        {
            System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Loading original image: {_originalImageUrl}");
            
            // Add timestamp to URL to bypass cache
            var uriWithTimestamp = new Uri($"{_originalImageUrl}?t={DateTime.UtcNow.Ticks}");
            
            PreviewImage.Source = new UriImageSource
            {
                Uri = uriWithTimestamp,
                CachingEnabled = false // Disable caching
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
            System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Processing selected image: {photo.FileName}");
            
            // If there's a previously uploaded NEW image (not the original), delete it
            if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
            {
                System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Deleting previous new image: {uploadedImageUrl}");
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Failed to delete previous new image: {deleteEx.Message}");
                }
            }
            
            // Show loading
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading image...";
            
            // Upload new image to blob storage
            using var stream = await photo.OpenReadAsync();
            uploadedImageUrl = await _blobStorageService.UploadImageAsync(stream, photo.FileName);
            
            System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Image uploaded to: {uploadedImageUrl}");
            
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
            // If there's a new uploaded image (not the original), delete it
            if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
            {
                System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Deleting new uploaded image: {uploadedImageUrl}");
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
            }
            
            // Mark that we want to remove the image (will delete original on save if needed)
            selectedImagePath = null;
            uploadedImageUrl = null;
            _imageChanged = true; // Mark as changed (to remove image)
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
            string.IsNullOrWhiteSpace(InvoiceNumberEntry.Text) ||
            string.IsNullOrWhiteSpace(SupplierNameEntry.Text) ||
            string.IsNullOrWhiteSpace(CustomerNameEntry.Text) ||
            string.IsNullOrWhiteSpace(TotalAmountEntry.Text) ||
            !decimal.TryParse(TotalAmountEntry.Text, out decimal totalAmount))
        {
            await ToastService.ShowWarningAsync("Please fill in all required fields", "Validation");
            return;
        }

        if (DueDatePicker.Date <= IssueDatePicker.Date)
        {
            await ToastService.ShowWarningAsync("Due Date must be after Issue Date", "Validation");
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

            var invoice = new Invoice
            {
                Id = _existingInvoice.Id,
                Title = TitleEntry.Text,
                InvoiceNumber = InvoiceNumberEntry.Text,
                SupplierName = SupplierNameEntry.Text,
                CustomerName = CustomerNameEntry.Text,
                IssueDate = IssueDatePicker.Date.Date,
                DueDate = DueDatePicker.Date.Date,
                TotalAmount = totalAmount,
                Currency = CurrencyPicker.SelectedItem?.ToString() ?? "USD",
                Status = StatusPicker.SelectedItem?.ToString() ?? "Pending",
                PaymentMethod = PaymentMethodPicker.SelectedItem?.ToString(),
                Description = string.IsNullOrWhiteSpace(DescriptionEditor.Text) ? null : DescriptionEditor.Text,
                OwnerId = userId.Value
            };

            if (!string.IsNullOrWhiteSpace(TaxAmountEntry.Text) && 
                decimal.TryParse(TaxAmountEntry.Text, out decimal taxAmount))
            {
                invoice.TaxAmount = taxAmount;
            }

            if (!string.IsNullOrWhiteSpace(NetAmountEntry.Text) && 
                decimal.TryParse(NetAmountEntry.Text, out decimal netAmount))
            {
                invoice.NetAmount = netAmount;
            }

            if (invoice.Status == "Paid")
            {
                invoice.PaymentDate = PaymentDatePicker.Date.Date;
            }

            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                invoice.AddElement(new ImageElement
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

            bool success = await onUpdate(invoice);
            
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
                await ToastService.ShowErrorAsync("Failed to update invoice");
                return;
            }
            
            await ToastService.ShowSuccessAsync("Invoice updated successfully!");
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
