using Microsoft.Maui.Storage;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Add;

public partial class AddInvoicePage : ContentPage
{
    private readonly Func<Invoice, Task<bool>> onAdd;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl; // Blob storage URL
    private bool _isSaving = false; // Track if we're in the save process
    private bool _hasUnsavedChanges = false;

    public AddInvoicePage(Func<Invoice, Task<bool>> onAddCallback)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        // Track changes
        TitleEntry.TextChanged += OnFieldChanged;
        InvoiceNumberEntry.TextChanged += OnFieldChanged;
        SupplierNameEntry.TextChanged += OnFieldChanged;
        CustomerNameEntry.TextChanged += OnFieldChanged;
        TotalAmountEntry.TextChanged += OnFieldChanged;
        TaxAmountEntry.TextChanged += OnFieldChanged;
        NetAmountEntry.TextChanged += OnFieldChanged;
        DescriptionEditor.TextChanged += OnFieldChanged;
        PaymentMethodPicker.SelectedIndexChanged += OnFieldChanged;
        StatusPicker.SelectedIndexChanged += OnFieldChanged;
        CurrencyPicker.SelectedIndexChanged += OnFieldChanged;
        IssueDatePicker.DateSelected += OnFieldChanged;
        DueDatePicker.DateSelected += OnFieldChanged;
        PaymentDatePicker.DateSelected += OnFieldChanged;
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
            await AddInvoiceAsync();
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
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Navigation error: {ex.Message}");
            // Last resort: try Shell navigation
            try
            {
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception shellEx)
            {
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Shell navigation error: {shellEx.Message}");
            }
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
        // If we're not in the save process and we have an uploaded image, clean it up
        if (!_isSaving && !string.IsNullOrEmpty(uploadedImageUrl))
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Page closing without save, cleaning up orphaned image: {uploadedImageUrl}");
            
            // Fire and forget cleanup - we don't want to block navigation
            _ = Task.Run(async () =>
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    System.Diagnostics.Debug.WriteLine("[AddInvoicePage] Successfully cleaned up orphaned image");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Failed to cleanup orphaned image: {ex.Message}");
                }
            });
        }
        
        // If we're not saving and the page is still in the navigation stack, remove it
        // This prevents the page from reappearing when navigating back
        if (!_isSaving && Navigation.NavigationStack.Contains(this))
        {
            System.Diagnostics.Debug.WriteLine("[AddInvoicePage] Removing page from navigation stack");
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    Navigation.RemovePage(this);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Failed to remove page: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Processing selected image: {photo.FileName}");
            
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
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Deleting old image before upload: {uploadedImageUrl}");
                try
                {
                    var deleted = await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    if (deleted)
                    {
                        System.Diagnostics.Debug.WriteLine("[AddInvoicePage] Old image deleted successfully");
                    }
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Failed to delete old image: {deleteEx.Message}");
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
            System.Diagnostics.Debug.WriteLine("[AddInvoicePage] Uploading to blob storage...");
            using (var uploadStream = File.OpenRead(newFile))
            {
                uploadedImageUrl = await _blobStorageService.UploadImageAsync(uploadStream, photo.FileName);
            }
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Image uploaded to: {uploadedImageUrl}");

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
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Authentication error: {authEx.Message}");
            await DisplayAlert("Authentication Required", authEx.Message, "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Error processing image: {ex.Message}");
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
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Deleting image from blob storage: {uploadedImageUrl}");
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
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Error removing image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to remove image: {ex.Message}", "OK");
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        await AddInvoiceAsync();
    }

    private async Task AddInvoiceAsync()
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
            
            // Get authenticated user ID
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to add an invoice.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddInvoicePage] No authenticated user found");
                _isSaving = false;
                return;
            }

            var invoice = new Invoice
            {
                Id = Guid.Empty,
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

            // Add image element if an image was uploaded to blob storage
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Adding image element with blob URL: {uploadedImageUrl}");
                var imageElement = new ImageElement
                {
                    ImageUrl = uploadedImageUrl, // Store blob storage URL
                    Order = 0
                };
                invoice.AddElement(imageElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Attempting to add invoice: {invoice.Title} for user: {userId}");
                bool success = await onAdd(invoice);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine("[AddInvoicePage] Failed to add invoice");
                    _isSaving = false;
                    
                    // If save failed and we uploaded an image, delete it
                    if (!string.IsNullOrEmpty(uploadedImageUrl))
                    {
                        System.Diagnostics.Debug.WriteLine("[AddInvoicePage] Save failed, cleaning up uploaded image");
                        try
                        {
                            await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                        }
                        catch (Exception cleanupEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Failed to cleanup image after failed save: {cleanupEx.Message}");
                        }
                    }
                    
                    await DisplayAlert("Error", "Failed to save invoice. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine("[AddInvoicePage] Successfully added invoice");
            }
            
            await NavigateBack();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Stack trace: {ex.StackTrace}");
            
            // If there was an exception and we uploaded an image, delete it
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine("[AddInvoicePage] Exception occurred, cleaning up uploaded image");
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception cleanupEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Failed to cleanup image after exception: {cleanupEx.Message}");
                }
            }
            
            await DisplayAlert("Error", $"An error occurred while saving the invoice: {ex.Message}", "OK");
        }
    }
}