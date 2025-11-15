using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;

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

    public EditInvoicePage(Invoice invoice, Func<Invoice, Task<bool>> onUpdateCallback)
    {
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
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
        if (!_isSaving && _imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
            uploadedImageUrl != _originalImageUrl)
        {
            System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Page closing without save, cleaning up new image: {uploadedImageUrl}");
            
            _ = Task.Run(async () =>
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    System.Diagnostics.Debug.WriteLine("[EditInvoicePage] Successfully cleaned up new image");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Failed to cleanup new image: {ex.Message}");
                }
            });
        }
        
        // If we're not saving and the page is still in the navigation stack, remove it
        // This prevents the page from reappearing when navigating back
        if (!_isSaving && Navigation.NavigationStack.Contains(this))
        {
            System.Diagnostics.Debug.WriteLine("[EditInvoicePage] Removing page from navigation stack");
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    Navigation.RemovePage(this);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Failed to remove page: {ex.Message}");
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
            TakePhotoButton.Text = "?? Change Photo";
            PickPhotoButton.Text = "??? Change Image";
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
            TakePhotoButton.Text = "?? Change Photo";
            PickPhotoButton.Text = "??? Change Image";
        }
        catch (Exception ex)
        {
            LoadingIndicator.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Error processing image: {ex.Message}");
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

            TakePhotoButton.Text = "?? Take Photo";
            PickPhotoButton.Text = "??? Gallery";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Error removing image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to remove image: {ex.Message}", "OK");
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            string.IsNullOrWhiteSpace(InvoiceNumberEntry.Text) ||
            string.IsNullOrWhiteSpace(SupplierNameEntry.Text) ||
            string.IsNullOrWhiteSpace(CustomerNameEntry.Text) ||
            string.IsNullOrWhiteSpace(TotalAmountEntry.Text) ||
            !decimal.TryParse(TotalAmountEntry.Text, out decimal totalAmount))
        {
            await DisplayAlert("Validation", "Please fill in all required fields with valid data (Title, Invoice Number, Supplier Name, Customer Name, Total Amount).", "OK");
            return;
        }

        if (DueDatePicker.Date <= IssueDatePicker.Date)
        {
            await DisplayAlert("Validation", "Due Date must be after Issue Date.", "OK");
            return;
        }

        try
        {
            _isSaving = true; // Mark that we're saving
            
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to update an invoice.", "OK");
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

            // Parse tax amount if provided
            if (!string.IsNullOrWhiteSpace(TaxAmountEntry.Text) && 
                decimal.TryParse(TaxAmountEntry.Text, out decimal taxAmount))
            {
                invoice.TaxAmount = taxAmount;
            }

            // Parse net amount if provided
            if (!string.IsNullOrWhiteSpace(NetAmountEntry.Text) && 
                decimal.TryParse(NetAmountEntry.Text, out decimal netAmount))
            {
                invoice.NetAmount = netAmount;
            }

            // Set payment date if status is paid
            if (invoice.Status == "Paid")
            {
                invoice.PaymentDate = PaymentDatePicker.Date.Date;
            }

            // Handle image updates
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                // Add the new/existing image element
                var imageElement = new ImageElement
                {
                    ImageUrl = uploadedImageUrl,
                    Order = 0
                };
                invoice.AddElement(imageElement);
            }
            
            // If image was changed and there was an original, delete the original
            if (_imageChanged && !string.IsNullOrEmpty(_originalImageUrl) && 
                uploadedImageUrl != _originalImageUrl)
            {
                System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Deleting original image after successful update: {_originalImageUrl}");
                try
                {
                    await _blobStorageService.DeleteFileAsync(_originalImageUrl);
                    System.Diagnostics.Debug.WriteLine("[EditInvoicePage] Original image deleted successfully");
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Failed to delete original image: {deleteEx.Message}");
                    // Don't fail the save if we can't delete the old image
                }
            }

            System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Attempting to update invoice: {invoice.Title}");
            bool success = await onUpdate(invoice);
            
            if (!success)
            {
                System.Diagnostics.Debug.WriteLine("[EditInvoicePage] Failed to update invoice");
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
                        System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Failed to cleanup new image after failed save: cleanupEx.Message");
                    }
                }
                
                await DisplayAlert("Error", "Failed to update invoice. Please try again.", "OK");
                return;
            }
            
            System.Diagnostics.Debug.WriteLine("[EditInvoicePage] Successfully updated invoice");
            await DisplayAlert("Success", "Invoice updated successfully!", "OK");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Exception: {ex.Message}");
            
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
                    System.Diagnostics.Debug.WriteLine($"[EditInvoicePage] Failed to cleanup after exception: {cleanupEx.Message}");
                }
            }
            
            await DisplayAlert("Error", $"An error occurred while updating the invoice: {ex.Message}", "OK");
        }
    }
}
