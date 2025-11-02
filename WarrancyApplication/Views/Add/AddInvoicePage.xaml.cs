using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Add;

public partial class AddInvoicePage : ContentPage
{
    private readonly Func<Invoice, Task<bool>> onAdd;
    private readonly AuthenticationService _authService;
    private string? selectedImagePath;
    private readonly Invoice? _existingInvoice;
    private readonly bool _isEditMode;

    public AddInvoicePage(Func<Invoice, Task<bool>> onAddCallback, Invoice? existingInvoice = null)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _existingInvoice = existingInvoice;
        _isEditMode = existingInvoice != null;

        if (_isEditMode)
        {
            Title = "Edit Invoice";
            LoadExistingInvoiceData();
        }
    }

    private void LoadExistingInvoiceData()
    {
        if (_existingInvoice == null) return;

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

        // Load image if available
        var imageElement = _existingInvoice.Elements?.OfType<ImageElement>().FirstOrDefault();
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
            // Get authenticated user ID
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to add an invoice.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddInvoicePage] No authenticated user found");
                return;
            }

            var invoice = new Invoice
            {
                Id = _isEditMode ? _existingInvoice!.Id : Guid.Empty,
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
                OwnerId = userId.Value // Use authenticated user ID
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

            // Add image element if an image was selected
            if (!string.IsNullOrEmpty(selectedImagePath))
            {
                var imageElement = new ImageElement
                {
                    ImageUrl = selectedImagePath,
                    Order = 0
                };
                invoice.AddElement(imageElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Attempting to {(_isEditMode ? "update" : "add")} invoice: {invoice.Title} for user: {userId}");
                bool success = await onAdd(invoice);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Failed to {(_isEditMode ? "update" : "add")} invoice");
                    await DisplayAlert("Error", $"Failed to {(_isEditMode ? "update" : "save")} invoice. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Successfully {(_isEditMode ? "updated" : "added")} invoice");
            }
            
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Stack trace: {ex.StackTrace}");
            await DisplayAlert("Error", $"An error occurred while saving the invoice: {ex.Message}", "OK");
        }
    }
}