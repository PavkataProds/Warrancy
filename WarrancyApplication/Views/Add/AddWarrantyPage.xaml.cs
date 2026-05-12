using Microsoft.Maui.Storage;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Add;

public partial class AddWarrantyPage : ContentPage
{
    private readonly Func<Warranty, Task<bool>> onAdd;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private bool _isSaving = false; // Track if we're in the save process
    private bool _isPickingMedia = false; // Prevents OnDisappearing cleanup when camera/gallery is active
    private bool _hasUnsavedChanges = false;
    
    // Multi-image tracking: product photos and document photos
    private readonly List<(string localPath, string blobUrl)> _productImages = new();
    private readonly List<(string localPath, string blobUrl)> _documentImages = new();
    
    // Document attachments tracking (product files and document files)
    private readonly List<(string fileName, string fileUrl, string category)> _uploadedDocuments = new();
    
    // Tracks which category the user is currently adding to
    private string _currentAttachmentCategory = "document";

    private static readonly List<string> _warrantyCategoryKeys = new()
        { "Electronics", "Appliances", "Fashion", "Health", "Home", "Sports", "Other" };

    private Dictionary<string, string>? _pendingScanFields;
    private string? _pendingScanImagePath;

    public AddWarrantyPage(Func<Warranty, Task<bool>> onAddCallback)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();

        var loc = LocalizationService.Instance;
        loc.LanguageChanged += ApplyLocalizationWarranty;
        ApplyLocalizationWarranty();
    }

    private void ApplyLocalizationWarranty()
    {
        var loc = LocalizationService.Instance;
        PageTitleLabel.Text = loc["Form_CreateWarranty"];
        PageSubtitleLabel.Text = loc["Form_CreateWarrantySub"];
        BasicInfoLabel.Text = loc["Form_BasicInfo"];
        WarrantyPeriodLabel.Text = loc["Form_WarrantyPeriod"];
        AttachmentsLabel.Text = loc["Form_Attachments"];
        RequiredFieldsLabel.Text = loc["Form_RequiredFields"];
        SaveButtonLabel.Text = loc["Form_SaveWarranty"];
        TitleFieldLabel.Text = loc["Form_TitleRequired"];
        ProductNameFieldLabel.Text = loc["Form_ProductNameRequired"];
        SerialNumberFieldLabel.Text = loc["Form_SerialNumber"];
        CategoryFieldLabel.Text = loc["Form_CategoryRequired"];
        var savedIndex = CategoryPicker.SelectedIndex;
        CategoryPicker.ItemsSource = _warrantyCategoryKeys.Select(k => loc[$"Cat_{k}"]).ToList();
        CategoryPicker.SelectedIndex = savedIndex;
        StoreFieldLabel.Text = loc["Form_StoreOptional"];
        NotesFieldLabel.Text = loc["Form_NotesOptional"];
        WarrantyStartLabel.Text = loc["Form_WarrantyStart"];
        WarrantyLengthLabel.Text = loc["Form_WarrantyLength"];
        TakePhotoButton.Text = loc["Form_Camera"];
        PickPhotoButton.Text = loc["Form_Gallery"];
        AddDocLabel.Text = loc["Form_AddDoc"];
        AttachmentHintLabel.Text = loc["Form_AttachmentHint"];
        UploadStatusLabel.Text = loc["Form_UploadingImage"];
        DocumentUploadStatusLabel.Text = loc["Form_UploadingDoc"];
        TitleEntry.Placeholder = loc["Form_Placeholder_TitleWarranty"];
        ProductNameEntry.Placeholder = loc["Form_Placeholder_ProductName"];
        SerialNumberEntry.Placeholder = loc["Form_Placeholder_SerialNumber"];
        StoreNameEntry.Placeholder = loc["Form_Placeholder_Store"];
        WarrantyLengthEntry.Placeholder = loc["Form_Placeholder_WarrantyLength"];
        NotesEditor.Placeholder = loc["Form_Placeholder_Notes"];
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
        if (fields.TryGetValue("ProductName", out var product))
            ProductNameEntry.Text = product;
        if (fields.TryGetValue("SerialNumber", out var serial))
            SerialNumberEntry.Text = serial;
        if (fields.TryGetValue("WarrantyLengthMonths", out var months))
            WarrantyLengthEntry.Text = months;
        if (fields.TryGetValue("StoreName", out var store))
            StoreNameEntry.Text = store;
        if (fields.TryGetValue("PurchaseDate", out var dateStr) && DateTime.TryParse(dateStr, out var date))
            PurchaseDatePicker.Date = date;
        if (fields.TryGetValue("Category", out var category))
        {
            var idx = _warrantyCategoryKeys.FindIndex(k => string.Equals(k, category, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0) CategoryPicker.SelectedIndex = idx;
        }

        // Schedule image upload for when the page appears
        if (!string.IsNullOrEmpty(imageFilePath) && File.Exists(imageFilePath))
        {
            // Scanned images go to the "document" category by default
            _pendingScanImagePath = imageFilePath;
        }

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
                    System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Back button dialog error: {ex.Message}");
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
        var discard = await this.ShowStyledConfirmAsync(
            loc["Form_DiscardTitle"],
            loc["Form_DiscardMsg"],
            loc["Form_Discard"],
            loc["Form_ContinueEditing"],
            isDangerous: true);

        if (discard)
        {
            // Cleanup uploaded images if discarding
            foreach (var img in _productImages.Concat(_documentImages))
            {
                try { await _blobStorageService.DeleteFileAsync(img.blobUrl); } catch { }
            }
            
            // Cleanup uploaded documents if discarding
            foreach (var doc in _uploadedDocuments.ToList())
            {
                try { await _blobStorageService.DeleteFileAsync(doc.fileUrl); } catch { }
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
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Navigation error: {ex.Message}");
        }
    }

    private void OnEntryTextChanged(object sender, TextChangedEventArgs e)
    {
        _hasUnsavedChanges = true;
    }

    private void OnPickerSelectedIndexChanged(object sender, EventArgs e)
    {
        _hasUnsavedChanges = true;
    }

    private void OnDateSelected(object sender, DateChangedEventArgs e)
    {
        _hasUnsavedChanges = true;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_isPickingMedia) return; // Camera/gallery is active — not a real navigation away
        
        // If we're not in the save process, clean up uploaded images
        if (!_isSaving)
        {
            var allImages = _productImages.Concat(_documentImages).ToList();
            if (allImages.Any())
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Page closing without save, cleaning up {allImages.Count} orphaned image(s)");
                foreach (var img in allImages)
                    _ = CleanupOrphanedFileAsync(img.blobUrl, "image");
            }
            
            // Clean up orphaned documents
            if (_uploadedDocuments.Any())
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Page closing without save, cleaning up {_uploadedDocuments.Count} orphaned document(s)");
                foreach (var doc in _uploadedDocuments.ToList())
                    _ = CleanupOrphanedFileAsync(doc.fileUrl, "document");
            }
        }
    }

    private async Task CleanupOrphanedFileAsync(string fileUrl, string label)
    {
        try
        {
            await _blobStorageService.DeleteFileAsync(fileUrl);
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Successfully cleaned up orphaned {label}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Failed to cleanup orphaned {label}: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Uploading scanned image: {imagePath}");
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading scanned image...";
            UploadStatusLabel.IsVisible = true;

            using var stream = File.OpenRead(imagePath);
            var fileName = System.IO.Path.GetFileName(imagePath);
            var blobUrl = await _blobStorageService.UploadImageAsync(stream, fileName);

            _documentImages.Add((localPath: imagePath, blobUrl: blobUrl));
            _hasUnsavedChanges = true;

            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Scanned image uploaded: {blobUrl}");

            UploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);
            LoadingIndicator.IsVisible = false;
            UploadStatusLabel.IsVisible = false;

            UpdateImagesList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Error uploading scanned image: {ex.Message}");
            LoadingIndicator.IsVisible = false;
            UploadStatusLabel.IsVisible = false;
        }
    }

    private async void OnTakePhotoClicked(object sender, EventArgs e)
    {
        if (!await PhotoPermissionHelper.CheckCameraPermissionAsync(this)) return;
        _currentAttachmentCategory = "product";
        _isPickingMedia = true;
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await this.ShowStyledAlertAsync("Not Supported", "Camera capture is not supported on this device.", "OK");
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
            await this.ShowStyledAlertAsync("Error", $"Unable to take photo: {ex.Message}", "OK");
        }
        finally
        {
            _isPickingMedia = false;
        }
    }

    private async void OnPickPhotoClicked(object sender, EventArgs e)
    {
        if (!await PhotoPermissionHelper.CheckPhotoPermissionAsync(this)) return;
        _currentAttachmentCategory = "product";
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
            await this.ShowStyledAlertAsync("Error", $"Unable to pick photo: {ex.Message}", "OK");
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
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Processing selected image: {photo.FileName} (category: {_currentAttachmentCategory})");

            // Show loading indicator
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading image...";
            UploadStatusLabel.IsVisible = true;

            // Upload new image to blob storage
            using var stream = await photo.OpenReadAsync();
            var blobUrl = await _blobStorageService.UploadImageAsync(stream, photo.FileName);

            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Image uploaded successfully: {blobUrl}");

            // Add to the appropriate list based on current category
            var targetList = _currentAttachmentCategory == "product" ? _productImages : _documentImages;
            targetList.Add((photo.FullPath, blobUrl));

            // Mark as having unsaved changes
            _hasUnsavedChanges = true;

            // Update UI
            UploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);

            // Hide loading
            LoadingIndicator.IsVisible = false;
            UploadStatusLabel.IsVisible = false;

            // Refresh the images list UI
            UpdateImagesList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Error processing image: {ex.Message}");
            LoadingIndicator.IsVisible = false;
            UploadStatusLabel.IsVisible = false;

            await this.ShowStyledAlertAsync("Upload Error",
                $"Unable to process image: {ex.Message}",
                "OK");
        }
    }

    private async void UpdateImagesList()
    {
        ProductImagesList.Children.Clear();
        DocumentImagesList.Children.Clear();

        ProductImagesSection.IsVisible = _productImages.Any();
        DocumentImagesSection.IsVisible = _documentImages.Any();

        foreach (var img in _productImages)
        {
            ProductImagesList.Children.Add(await CreateImageListItemAsync(img.localPath, img.blobUrl, "product"));
        }

        foreach (var img in _documentImages)
        {
            DocumentImagesList.Children.Add(await CreateImageListItemAsync(img.localPath, img.blobUrl, "document"));
        }
    }

    private async Task<Border> CreateImageListItemAsync(string localPath, string blobUrl, string category)
    {
        var card = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Stroke = Color.FromArgb("#2d1f5e"),
            StrokeThickness = 1,
            HeightRequest = 160,
            BackgroundColor = Color.FromArgb("#0a0e1a")
        };

        ImageSource? imageSource;
        if (!string.IsNullOrEmpty(localPath) && File.Exists(localPath))
        {
            imageSource = ImageSource.FromFile(localPath);
        }
        else
        {
            imageSource = await ImageUrlResolver.ResolveImageSourceAsync(blobUrl, _blobStorageService);
        }

        var image = new Image
        {
            Source = imageSource,
            Aspect = Aspect.AspectFill
        };
        image.Clip = new RoundRectangleGeometry
        {
            Rect = new Rect(0, 0, 5000, 160),
            CornerRadius = 12
        };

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
            Shadow = new Shadow
            {
                Brush = Colors.Black,
                Offset = new Point(0, 4),
                Radius = 14,
                Opacity = 0.5f
            },
            Content = removeXPath
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, e) => await RemoveImage(blobUrl, category);
        removeBtn.GestureRecognizers.Add(tap);

        var grid = new Grid();
        grid.Children.Add(image);
        grid.Children.Add(removeBtn);
        card.Content = grid;
        return card;
    }

    private async Task RemoveImage(string blobUrl, string category)
    {
        try
        {
            await _blobStorageService.DeleteFileAsync(blobUrl);
            var targetList = category == "product" ? _productImages : _documentImages;
            targetList.RemoveAll(i => i.blobUrl == blobUrl);
            _hasUnsavedChanges = true;
            UpdateImagesList();
        }
        catch (Exception ex)
        {
            await this.ShowStyledAlertAsync("Error", $"Unable to remove image: {ex.Message}", "OK");
        }
    }

    private async void OnPickDocumentClicked(object sender, EventArgs e)
    {
        _currentAttachmentCategory = "document";
        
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
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Error picking document: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"Unable to pick document: {ex.Message}", "OK");
        }
    }

    private async Task ProcessSelectedDocument(FileResult document)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Processing selected document: {document.FileName}");

            // Show loading indicator
            DocumentLoadingIndicator.IsVisible = true;
            DocumentUploadStatusLabel.Text = $"Uploading {document.FileName}...";

            // Upload document to blob storage
            using var stream = await document.OpenReadAsync();
            var uploadedUrl = await _blobStorageService.UploadDocumentAsync(stream, document.FileName);

            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Document uploaded successfully: {uploadedUrl}");

            // Add to uploaded documents list
            _uploadedDocuments.Add((document.FileName, uploadedUrl, _currentAttachmentCategory));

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
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Error processing document: {ex.Message}");
            DocumentLoadingIndicator.IsVisible = false;

            await this.ShowStyledAlertAsync("Upload Error",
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
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Removing document: {fileName}");

            // Delete from blob storage
            await _blobStorageService.DeleteFileAsync(fileUrl);

            // Remove from list
            _uploadedDocuments.RemoveAll(d => d.fileUrl == fileUrl);

            // Mark as having unsaved changes
            _hasUnsavedChanges = true;

            // Update UI
            UpdateDocumentsList();

            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Document removed successfully");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Error removing document: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"Unable to remove document: {ex.Message}", "OK");
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        // Handle both Button click and TapGestureRecognizer
        await AddWarrantyAsync();
    }

    private async Task AddWarrantyAsync()
    {
        if (_isSaving) return;

        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            string.IsNullOrWhiteSpace(ProductNameEntry.Text) ||
            CategoryPicker.SelectedIndex == -1 ||
            string.IsNullOrWhiteSpace(WarrantyLengthEntry.Text) ||
            !int.TryParse(WarrantyLengthEntry.Text, out int warrantyMonths) ||
            warrantyMonths <= 0)
        {
            var loc = LocalizationService.Instance;
            await this.ShowStyledAlertAsync(loc["Form_ValidationTitle"], loc["Form_ValidationWarrantyRequired"], loc["Alert_OK"]);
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
                await this.ShowStyledAlertAsync("Error", "You must be logged in to add a warranty.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddWarrantyPage] No authenticated user found");
                _isSaving = false;
                SaveButtonLabel.Text = "Save Warranty";
                SaveButtonSpinner.IsVisible = false;
                return;
            }

            var warrantyStart = PurchaseDatePicker.Date.Date;
            var expirationDate = warrantyStart.AddMonths(warrantyMonths);
            var warranty = new Warranty
            {
                Id = Guid.Empty,
                Title = TitleEntry.Text,
                ProductName = ProductNameEntry.Text,
                SerialNumber = string.IsNullOrWhiteSpace(SerialNumberEntry.Text) ? null : SerialNumberEntry.Text,
                WarrantyStart = warrantyStart,
                ExpirationDate = expirationDate,
                Category = (_warrantyCategoryKeys.ElementAtOrDefault(CategoryPicker.SelectedIndex) ?? "Other"),
                StoreName = string.IsNullOrWhiteSpace(StoreNameEntry.Text) ? null : StoreNameEntry.Text,
                Notes = string.IsNullOrWhiteSpace(NotesEditor.Text) ? null : NotesEditor.Text,
                OwnerId = userId.Value // Use authenticated user ID
            };

            // Add product image elements
            var order = 0;
            foreach (var img in _productImages)
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Adding product image element: {img.blobUrl}");
                warranty.AddElement(new ImageElement { ImageUrl = img.blobUrl, AttachmentCategory = "product", Order = order++ });
            }
            
            // Add document image elements
            foreach (var img in _documentImages)
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Adding document image element: {img.blobUrl}");
                warranty.AddElement(new ImageElement { ImageUrl = img.blobUrl, AttachmentCategory = "document", Order = order++ });
            }
            
            // Add file elements with category
            foreach (var doc in _uploadedDocuments)
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Adding file element: {doc.fileName} -> {doc.fileUrl} ({doc.category})");
                warranty.AddElement(new FileElement { FileName = doc.fileName, FileUrl = doc.fileUrl, AttachmentCategory = doc.category, Order = order++ });
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Attempting to add warranty: {warranty.Title} for user: {userId}");
                bool success = await onAdd(warranty);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine("[AddWarrantyPage] Failed to add warranty");
                    _isSaving = false;
                    SaveButtonLabel.Text = "Save Warranty";
                    SaveButtonSpinner.IsVisible = false;
                    
                    // If save failed, clean up uploaded images
                    foreach (var img in _productImages.Concat(_documentImages))
                    {
                        try { await _blobStorageService.DeleteFileAsync(img.blobUrl); } catch { }
                    }
                    
                    // Clean up uploaded documents
                    foreach (var doc in _uploadedDocuments.ToList())
                    {
                        try { await _blobStorageService.DeleteFileAsync(doc.fileUrl); } catch { }
                    }
                    
                    await this.ShowStyledAlertAsync("Error", "Failed to save warranty. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine("[AddWarrantyPage] Successfully added warranty");
            }
            
            await NavigateBack();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            SaveButtonLabel.Text = "Save Warranty";
            SaveButtonSpinner.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Stack trace: {ex.StackTrace}");
            
            // If there was an exception, clean up uploaded images
            foreach (var img in _productImages.Concat(_documentImages))
            {
                try { await _blobStorageService.DeleteFileAsync(img.blobUrl); } catch { }
            }
            
            // Clean up uploaded documents
            foreach (var doc in _uploadedDocuments.ToList())
            {
                try { await _blobStorageService.DeleteFileAsync(doc.fileUrl); } catch { }
            }
            
            await this.ShowStyledAlertAsync("Error", $"An error occurred while saving the warranty: {ex.Message}", "OK");
        }
    }
}