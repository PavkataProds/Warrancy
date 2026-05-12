using Microsoft.Maui.Storage;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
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
    private bool _isSaving = false; // Track if we're in the save process
    private bool _isPickingMedia = false; // Prevents OnDisappearing cleanup when camera/gallery is active
    private bool _hasUnsavedChanges = false;
    private readonly List<(string localPath, string blobUrl)> _uploadedImages = new();
    
    // Document attachments tracking
    private readonly List<(string fileName, string fileUrl)> _uploadedDocuments = new();

    private Dictionary<string, string>? _pendingScanFields;
    private string? _pendingScanImagePath;

    private static readonly List<string> _invStatusKeys = new()
        { "Draft", "Sent", "Paid", "Overdue", "Cancelled" };
    private static readonly List<string> _invMethodKeys = new()
        { "BankTransfer", "CreditCard", "Cash", "Cheque", "PayPal", "Other" };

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
        DescriptionEditor.TextChanged += OnFieldChanged;
        PaymentMethodPicker.SelectedIndexChanged += OnFieldChanged;
        StatusPicker.SelectedIndexChanged += OnFieldChanged;
        CurrencyPicker.SelectedIndexChanged += OnFieldChanged;
        IssueDatePicker.DateSelected += OnFieldChanged;
        DueDatePicker.DateSelected += OnFieldChanged;
        PaymentDatePicker.DateSelected += OnFieldChanged;

        var loc = LocalizationService.Instance;
        loc.LanguageChanged += ApplyLocalizationInvoice;
        ApplyLocalizationInvoice();
    }

    private void ApplyLocalizationInvoice()
    {
        var loc = LocalizationService.Instance;
        PageTitleLabel.Text = loc["Form_CreateInvoice"];
        PageSubtitleLabel.Text = loc["Form_CreateInvoiceSub"];
        SaveButtonLabel.Text = loc["Form_SaveInvoice"];
        BasicInfoLabel.Text = loc["Form_BasicInfo"];
        TitleFieldLabel.Text = loc["Form_TitleRequired"];
        InvoiceNumberFieldLabel.Text = loc["Form_InvoiceNumberRequired"];
        ItemStatusLabel.Text = loc["Form_StatusField"];
        PaymentMethodFieldLabel.Text = loc["Form_PaymentMethod"];
        InvoicePartiesSectionLabel.Text = loc["Form_InvoiceParties"];
        SupplierFieldLabel.Text = loc["Form_SupplierRequired"];
        CustomerFieldLabel.Text = loc["Form_CustomerRequired"];
        AmountsSectionLabel.Text = loc["Form_Amounts"];
        TotalAmountFieldLabel.Text = loc["Form_TotalAmountRequired"];
        CurrencyLabel.Text = loc["Form_Currency"];
        TaxAmountLabel.Text = loc["Form_TaxAmount"];
        DatesSectionLabel.Text = loc["Form_Dates"];
        IssueDateFieldLabel.Text = loc["Form_IssueDateRequired"];
        DueDateFieldLabel.Text = loc["Form_DueDateRequired"];
        PaymentDateFieldLabel.Text = loc["Form_PaymentDate"];
        DescriptionSectionLabel.Text = loc["Form_Description"];
        AttachmentsSectionLabel.Text = loc["Form_Attachments"];
        AttachmentHintLabel.Text = loc["Form_AttachmentHintInvoice"];
        TakePhotoButton.Text = loc["Form_Camera"];
        PickPhotoButton.Text = loc["Form_Gallery"];
        AddDocLabel.Text = loc["Form_AddDoc"];
        RequiredFieldsLabel.Text = loc["Form_RequiredFields"];
        DocumentUploadStatusLabel.Text = loc["Form_UploadingDoc"];
        TitleEntry.Placeholder = loc["Form_Placeholder_InvoiceTitle"];
        InvoiceNumberEntry.Placeholder = loc["Form_Placeholder_InvoiceRef"];
        SupplierNameEntry.Placeholder = loc["Form_Placeholder_Supplier"];
        CustomerNameEntry.Placeholder = loc["Form_Placeholder_Customer"];
        TotalAmountEntry.Placeholder = loc["Form_Placeholder_Amount"];
        TaxAmountEntry.Placeholder = loc["Form_Placeholder_Amount"];
        DescriptionEditor.Placeholder = loc["Form_Placeholder_InvoiceDesc"];

        StatusPicker.Title = loc["Form_SelectStatus"];
        var savedStatusIdx = StatusPicker.SelectedIndex;
        StatusPicker.ItemsSource = _invStatusKeys.Select(k => loc[$"InvStatus_{k}"]).ToList();
        StatusPicker.SelectedIndex = savedStatusIdx;

        PaymentMethodPicker.Title = loc["Form_SelectMethod"];
        var savedMethodIdx = PaymentMethodPicker.SelectedIndex;
        PaymentMethodPicker.ItemsSource = _invMethodKeys.Select(k => loc[$"InvMethod_{k}"]).ToList();
        PaymentMethodPicker.SelectedIndex = savedMethodIdx;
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
                try
                {
                    await ShowUnsavedChangesDialog();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Back button dialog error: {ex.Message}");
                }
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
        var loc = LocalizationService.Instance;
        var discard = await DisplayAlert(
            loc["Form_DiscardTitle"],
            loc["Form_DiscardMsg"],
            loc["Form_Discard"],
            loc["Form_ContinueEditing"]);

        if (discard)
        {
            // Cleanup uploaded images if discarding
            foreach (var img in _uploadedImages.ToList())
            {
                try { await _blobStorageService.DeleteFileAsync(img.blobUrl); }
                catch { }
            }
            
            // Cleanup uploaded documents if discarding
            foreach (var doc in _uploadedDocuments.ToList())
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(doc.fileUrl);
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
            if (Navigation != null && Navigation.NavigationStack.Count > 1)
            {
                await Navigation.PopAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Navigation error: {ex.Message}");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_isPickingMedia) return; // Camera/gallery is active — not a real navigation away
        
        // If we're not in the save process and we have uploaded images, clean them up
        if (!_isSaving && _uploadedImages.Any())
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Page closing without save, cleaning up {_uploadedImages.Count} orphaned image(s)");
            var imagesToClean = _uploadedImages.Select(i => i.blobUrl).ToList();
            _ = Task.Run(async () =>
            {
                foreach (var url in imagesToClean)
                    try { await _blobStorageService.DeleteFileAsync(url); } catch { }
            });
        }
        
        // Clean up orphaned documents
        if (!_isSaving && _uploadedDocuments.Any())
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Page closing without save, cleaning up {_uploadedDocuments.Count} orphaned document(s)");
            var docsToClean = _uploadedDocuments.ToList();
            _ = CleanupOrphanedDocumentsAsync(docsToClean);
        }
        
    }

    private async Task CleanupOrphanedFileAsync(string fileUrl, string label)
    {
        try
        {
            await _blobStorageService.DeleteFileAsync(fileUrl);
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Successfully cleaned up orphaned {label}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Failed to cleanup orphaned {label}: {ex.Message}");
        }
    }

    private async Task CleanupOrphanedDocumentsAsync(List<(string fileName, string fileUrl)> docs)
    {
        foreach (var doc in docs)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Cleaned up orphaned document: {doc.fileName}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Failed to cleanup document {doc.fileName}: {ex.Message}");
            }
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ProcessPendingScanImageAsync();
    }

    private async Task ProcessPendingScanImageAsync()
    {
        if (string.IsNullOrEmpty(_pendingScanImagePath) || !File.Exists(_pendingScanImagePath))
            return;

        var imagePath = _pendingScanImagePath;
        _pendingScanImagePath = null;

        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Uploading scanned image: {imagePath}");

            using var stream = File.OpenRead(imagePath);
            var fileName = System.IO.Path.GetFileName(imagePath);
            var blobUrl = await _blobStorageService.UploadImageAsync(stream, fileName);

            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Scanned image uploaded: {blobUrl}");
            _uploadedImages.Add((imagePath, blobUrl));
            _hasUnsavedChanges = true;
            await UpdateImagesList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Error uploading scanned image: {ex.Message}");
        }
    }

    private async void OnTakePhotoClicked(object sender, EventArgs e)
    {
        if (!await PhotoPermissionHelper.CheckCameraPermissionAsync(this)) return;
        _isPickingMedia = true;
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
                await ProcessSelectedImage(result, fromCamera: true);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Unable to take photo: {ex.Message}", "OK");
        }
        finally
        {
            _isPickingMedia = false;
        }
    }

    private async void OnPickPhotoClicked(object sender, EventArgs e)
    {
        if (!await PhotoPermissionHelper.CheckPhotoPermissionAsync(this)) return;
        _isPickingMedia = true;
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
        finally
        {
            _isPickingMedia = false;
        }
    }

    private async Task ProcessSelectedImage(FileResult photo, bool fromCamera = false)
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
            
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading image...";

            // Upload to Azure Blob Storage
            System.Diagnostics.Debug.WriteLine("[AddInvoicePage] Uploading to blob storage...");
            using var stream = await photo.OpenReadAsync();
            var blobUrl = await _blobStorageService.UploadImageAsync(stream, photo.FileName);
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Image uploaded to: {blobUrl}");

            _uploadedImages.Add((photo.FullPath ?? string.Empty, blobUrl));
            _hasUnsavedChanges = true;

            UploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);
            LoadingIndicator.IsVisible = false;

            await UpdateImagesList();
        }
        catch (UnauthorizedAccessException authEx)
        {
            LoadingIndicator.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Authentication error: {authEx.Message}");
            await DisplayAlert("Authentication Required", authEx.Message, "OK");
        }
        catch (Exception ex)
        {
            LoadingIndicator.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Error processing image: {ex.Message}");
            await DisplayAlert("Upload Error", $"Unable to process image: {ex.Message}", "OK");
        }
    }

    private async Task UpdateImagesList()
    {
        AttachedImagesList.Children.Clear();
        foreach (var img in _uploadedImages)
            AttachedImagesList.Children.Add(await CreateImageListItemAsync(img.localPath, img.blobUrl));
    }

    private async Task<Border> CreateImageListItemAsync(string localPath, string blobUrl)
    {
        var card = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Stroke = Color.FromArgb("#2d1f5e"),
            StrokeThickness = 1,
            HeightRequest = 160,
            BackgroundColor = Color.FromArgb("#0a0e1a")
        };

        ImageSource? imageSource = (!string.IsNullOrEmpty(localPath) && File.Exists(localPath))
            ? ImageSource.FromFile(localPath)
            : await ImageUrlResolver.ResolveImageSourceAsync(blobUrl, _blobStorageService);

        var image = new Image { Source = imageSource, Aspect = Aspect.AspectFill };
        image.Clip = new RoundRectangleGeometry { Rect = new Rect(0, 0, 5000, 160), CornerRadius = 12 };

        var removeXPath = new Microsoft.Maui.Controls.Shapes.Path
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString("M 8,8 L 16,16 M 16,8 L 8,16"),
            Stroke = Colors.White,
            StrokeThickness = 2.5,
            StrokeLineCap = PenLineCap.Round,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Aspect = Stretch.Uniform,
            HeightRequest = 14,
            WidthRequest = 14
        };
        var removeBtn = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            StrokeThickness = 2,
            Stroke = Color.FromArgb("#55ffffff"),
            WidthRequest = 36,
            HeightRequest = 36,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 8, 8, 0),
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop { Color = Color.FromArgb("#30ffffff"), Offset = 0.0f },
                    new GradientStop { Color = Color.FromArgb("#20ffffff"), Offset = 1.0f }
                }
            },
            Shadow = new Shadow { Brush = Colors.Black, Offset = new Point(0, 4), Radius = 14, Opacity = 0.5f },
            Content = removeXPath
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, e) => await RemoveImage(blobUrl);
        removeBtn.GestureRecognizers.Add(tap);

        var grid = new Grid();
        grid.Children.Add(image);
        grid.Children.Add(removeBtn);
        card.Content = grid;
        return card;
    }

    private async Task RemoveImage(string blobUrl)
    {
        try
        {
            await _blobStorageService.DeleteFileAsync(blobUrl);
            _uploadedImages.RemoveAll(i => i.blobUrl == blobUrl);
            _hasUnsavedChanges = true;
            await UpdateImagesList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Error removing image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to remove image: {ex.Message}", "OK");
        }
    }

    private async void OnPickDocumentClicked(object sender, EventArgs e)
    {
        try
        {
            var customFileType = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.iOS, new[] { "public.pdf", "com.adobe.pdf", "public.composite-content", "com.microsoft.word.doc", "org.openxmlformats.wordprocessingml.document" } },
                { DevicePlatform.Android, new[] { "application/pdf", "application/msword", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" } },
                { DevicePlatform.WinUI, new[] { ".pdf", ".doc", ".docx" } },
                { DevicePlatform.MacCatalyst, new[] { "pdf", "doc", "docx" } }
            });

            var options = new PickOptions
            {
                PickerTitle = "Select a document (PDF or Word)",
                FileTypes = customFileType
            };

            var result = await FilePicker.Default.PickAsync(options);
            if (result != null)
            {
                await ProcessSelectedDocument(result);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Error picking document: {ex.Message}");
            await DisplayAlert("Error", $"Unable to pick document: {ex.Message}", "OK");
        }
    }

    private async Task ProcessSelectedDocument(FileResult document)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Processing selected document: {document.FileName}");

            // Show loading indicator
            DocumentLoadingIndicator.IsVisible = true;
            DocumentUploadStatusLabel.Text = $"Uploading {document.FileName}...";

            // Upload document to blob storage
            using var stream = await document.OpenReadAsync();
            var uploadedUrl = await _blobStorageService.UploadDocumentAsync(stream, document.FileName);

            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Document uploaded successfully: {uploadedUrl}");

            // Add to uploaded documents list
            _uploadedDocuments.Add((document.FileName, uploadedUrl));

            // Mark as having unsaved changes
            _hasUnsavedChanges = true;

            // Update UI
            DocumentUploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);

            // Hide loading and refresh document list
            DocumentLoadingIndicator.IsVisible = false;
            UpdateDocumentsList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Error processing document: {ex.Message}");
            DocumentLoadingIndicator.IsVisible = false;

            await DisplayAlert("Upload Error",
                $"Unable to upload document: {ex.Message}",
                "OK");
        }
    }

    private void UpdateDocumentsList()
    {
        AttachedDocumentsList.Children.Clear();

        if (!_uploadedDocuments.Any())
        {
            AttachedDocumentsList.IsVisible = false;
            return;
        }

        AttachedDocumentsList.IsVisible = true;

        foreach (var doc in _uploadedDocuments)
        {
            var docItem = CreateDocumentListItem(doc.fileName, doc.fileUrl);
            AttachedDocumentsList.Children.Add(docItem);
        }
    }

    private Border CreateDocumentListItem(string fileName, string fileUrl)
    {
        var border = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Stroke = Color.FromArgb("#4c5d7a"),
            StrokeThickness = 1,
            Padding = new Thickness(12, 10),
            BackgroundColor = Color.FromArgb("#15ffffff")
        };

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto }
            },
            ColumnSpacing = 10
        };

        // File icon and name
        var fileLabel = new Label
        {
            Text = $"?? {fileName}",
            FontSize = 14,
            TextColor = Color.FromArgb("#e0e7ff"),
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation
        };
        Grid.SetColumn(fileLabel, 0);

        // Remove button
        var removeButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            BackgroundColor = Color.FromArgb("#30ef4444"),
            Stroke = Color.FromArgb("#ef4444"),
            StrokeThickness = 1,
            Padding = new Thickness(10, 6),
            WidthRequest = 32,
            HeightRequest = 32
        };

        var removeLabel = new Label
        {
            Text = "?",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#ef4444"),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        removeButton.Content = removeLabel;
        Grid.SetColumn(removeButton, 1);

        var tapGesture = new TapGestureRecognizer();
        tapGesture.Tapped += async (s, e) =>
        {
            await RemoveDocument(fileName, fileUrl);
        };
        removeButton.GestureRecognizers.Add(tapGesture);

        grid.Children.Add(fileLabel);
        grid.Children.Add(removeButton);
        border.Content = grid;

        return border;
    }

    private async Task RemoveDocument(string fileName, string fileUrl)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Removing document: {fileName}");

            // Delete from blob storage
            await _blobStorageService.DeleteFileAsync(fileUrl);

            // Remove from list
            _uploadedDocuments.RemoveAll(d => d.fileUrl == fileUrl);

            // Mark as having unsaved changes
            _hasUnsavedChanges = true;

            // Update UI
            UpdateDocumentsList();

            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Document removed successfully");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Error removing document: {ex.Message}");
            await DisplayAlert("Error", $"Unable to remove document: {ex.Message}", "OK");
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        await AddInvoiceAsync();
    }

    private async Task AddInvoiceAsync()
    {
        if (_isSaving) return;

        var loc = LocalizationService.Instance;

        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            string.IsNullOrWhiteSpace(SupplierNameEntry.Text) ||
            string.IsNullOrWhiteSpace(TotalAmountEntry.Text) ||
            !decimal.TryParse(TotalAmountEntry.Text, out decimal totalAmount))
        {
            await this.ShowStyledAlertAsync(loc["Form_ValidationTitle"], loc["Form_ValidationInvoiceRequired"], loc["Alert_OK"]);
            return;
        }

        if (DueDatePicker.Date <= IssueDatePicker.Date)
        {
            await this.ShowStyledAlertAsync(loc["Form_ValidationTitle"], loc["Form_ValidationInvoiceDateOrder"], loc["Alert_OK"]);
            return;
        }

        try
        {
            _isSaving = true; // Mark that we're saving
            SaveButtonLabel.Text = "Saving...";
            SaveButtonSpinner.IsVisible = true;
            
            // Get authenticated user ID
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to add an invoice.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddInvoicePage] No authenticated user found");
                _isSaving = false;
                SaveButtonLabel.Text = "Save Invoice";
                SaveButtonSpinner.IsVisible = false;
                return;
            }

            var invoice = new Invoice
            {
                Id = Guid.Empty,
                Title = TitleEntry.Text,
                InvoiceNumber = string.IsNullOrWhiteSpace(InvoiceNumberEntry.Text) ? null : InvoiceNumberEntry.Text,
                SupplierName = SupplierNameEntry.Text,
                CustomerName = string.IsNullOrWhiteSpace(CustomerNameEntry.Text) ? null : CustomerNameEntry.Text,
                IssueDate = IssueDatePicker.Date.Date,
                DueDate = DueDatePicker.Date.Date,
                TotalAmount = totalAmount,
                Currency = CurrencyPicker.SelectedItem?.ToString() ?? "USD",
                Status = (_invStatusKeys.ElementAtOrDefault(StatusPicker.SelectedIndex) ?? "Pending"),
                PaymentMethod = _invMethodKeys.ElementAtOrDefault(PaymentMethodPicker.SelectedIndex),
                Description = string.IsNullOrWhiteSpace(DescriptionEditor.Text) ? null : DescriptionEditor.Text,
                OwnerId = userId.Value // Use authenticated user ID
            };

            // Parse tax amount if provided
            if (!string.IsNullOrWhiteSpace(TaxAmountEntry.Text) && 
                decimal.TryParse(TaxAmountEntry.Text, out decimal taxAmount))
            {
                invoice.TaxAmount = taxAmount;
            }

            // Set payment date if status is paid
            if (invoice.Status == "Paid")
            {
                invoice.PaymentDate = PaymentDatePicker.Date.Date;
            }

            // Add image elements for all uploaded images
            var imageOrder = 0;
            foreach (var img in _uploadedImages)
            {
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Adding image element: {img.blobUrl}");
                invoice.AddElement(new ImageElement { ImageUrl = img.blobUrl, Order = imageOrder++ });
            }
            
            // Add document elements if documents were uploaded
            var documentOrder = 1;
            foreach (var doc in _uploadedDocuments)
            {
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Adding document element: {doc.fileName} -> {doc.fileUrl}");
                var fileElement = new FileElement
                {
                    FileName = doc.fileName,
                    FileUrl = doc.fileUrl,
                    Order = documentOrder++
                };
                invoice.AddElement(fileElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Attempting to add invoice: {invoice.Title} for user: {userId}");
                bool success = await onAdd(invoice);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine("[AddInvoicePage] Failed to add invoice");
                    _isSaving = false;
                    SaveButtonLabel.Text = "Save Invoice";
                    SaveButtonSpinner.IsVisible = false;
                    
                    // If save failed and we uploaded images, delete them
                    foreach (var img in _uploadedImages.ToList())
                    {
                        try { await _blobStorageService.DeleteFileAsync(img.blobUrl); }
                        catch (Exception cleanupEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Failed to cleanup image after failed save: {cleanupEx.Message}");
                        }
                    }
                    
                    // Clean up uploaded documents
                    foreach (var doc in _uploadedDocuments.ToList())
                    {
                        try { await _blobStorageService.DeleteFileAsync(doc.fileUrl); }
                        catch { }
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
            SaveButtonLabel.Text = "Save Invoice";
            SaveButtonSpinner.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Stack trace: {ex.StackTrace}");
            
            // Clean up uploaded images on exception
            foreach (var img in _uploadedImages.ToList())
            {
                try { await _blobStorageService.DeleteFileAsync(img.blobUrl); }
                catch (Exception cleanupEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddInvoicePage] Failed to cleanup image after exception: {cleanupEx.Message}");
                }
            }
            
            // Clean up uploaded documents
            foreach (var doc in _uploadedDocuments.ToList())
            {
                try { await _blobStorageService.DeleteFileAsync(doc.fileUrl); }
                catch { }
            }
            
            await DisplayAlert("Error", $"An error occurred while saving the invoice: {ex.Message}", "OK");
        }
    }

    /// <summary>
    /// Pre-fills form fields from AI-extracted scan data. Call after construction, before navigation.
    /// </summary>
    public void PopulateFromScanData(Dictionary<string, string> fields, string? imageFilePath)
    {
        _pendingScanFields = fields;
        _pendingScanImagePath = imageFilePath;

        if (fields.TryGetValue("Title", out var title))
            TitleEntry.Text = title;
        if (fields.TryGetValue("InvoiceNumber", out var invoiceNum))
            InvoiceNumberEntry.Text = invoiceNum;
        if (fields.TryGetValue("SupplierName", out var supplier))
            SupplierNameEntry.Text = supplier;
        if (fields.TryGetValue("CustomerName", out var customer))
            CustomerNameEntry.Text = customer;
        if (fields.TryGetValue("TotalAmount", out var total))
            TotalAmountEntry.Text = total;
        if (fields.TryGetValue("TaxAmount", out var tax))
            TaxAmountEntry.Text = tax;
        if (fields.TryGetValue("Currency", out var currency))
            SelectPickerItem(CurrencyPicker, currency);
        if (fields.TryGetValue("IssueDate", out var issueDateStr) && DateTime.TryParse(issueDateStr, out var issueDate))
            IssueDatePicker.Date = issueDate;
        if (fields.TryGetValue("DueDate", out var dueDateStr) && DateTime.TryParse(dueDateStr, out var dueDate))
            DueDatePicker.Date = dueDate;

        if (!string.IsNullOrEmpty(imageFilePath) && File.Exists(imageFilePath))
        {
            // Image will be uploaded and shown when OnAppearing calls ProcessPendingScanImageAsync
        }

        _hasUnsavedChanges = true;
    }

    private static void SelectPickerItem(Picker picker, string value)
    {
        if (picker.ItemsSource is IList<string> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i], value, StringComparison.OrdinalIgnoreCase))
                {
                    picker.SelectedIndex = i;
                    return;
                }
            }
        }
    }
}