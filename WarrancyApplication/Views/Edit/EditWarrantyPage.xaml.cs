using Microsoft.Maui.Storage;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Edit;

public partial class EditWarrantyPage : ContentPage
{
    private readonly Func<Warranty, Task<bool>> onUpdate;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private readonly Warranty _existingWarranty;
    private bool _isSaving = false;
    private bool _isPickingMedia = false; // Prevents OnDisappearing cleanup when camera/gallery is active
    private bool _hasUnsavedChanges = false;
    private string _currentAttachmentCategory = "product";
    private readonly List<(string localPath, string blobUrl)> _productImages = new();
    private readonly List<(string localPath, string blobUrl)> _documentImages = new();
    private readonly List<string> _originalImageUrls = new();
    
    // Document attachments tracking
    private readonly List<(string fileName, string fileUrl)> _uploadedDocuments = new();
    private readonly List<(string fileName, string fileUrl)> _originalDocuments = new();
    private readonly List<string> _documentsToDelete = new();

    public EditWarrantyPage(Warranty warranty, Func<Warranty, Task<bool>> onUpdateCallback)
    {
        // Hide navigation bar BEFORE InitializeComponent
        NavigationPage.SetHasNavigationBar(this, false);
        
        InitializeComponent();
        
        _existingWarranty = warranty ?? throw new ArgumentNullException(nameof(warranty));
        onUpdate = onUpdateCallback ?? throw new ArgumentNullException(nameof(onUpdateCallback));
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        // Load all existing images
        var existingImages = _existingWarranty.Elements?.OfType<ImageElement>() ?? Enumerable.Empty<ImageElement>();
        foreach (var img in existingImages)
        {
            if (!string.IsNullOrEmpty(img.ImageUrl))
            {
                _originalImageUrls.Add(img.ImageUrl);
                _productImages.Add((string.Empty, img.ImageUrl));
            }
        }
        
        // Load existing documents
        var fileElements = _existingWarranty.Elements?.OfType<FileElement>() ?? Enumerable.Empty<FileElement>();
        foreach (var fileElement in fileElements)
        {
            if (!string.IsNullOrEmpty(fileElement.FileUrl))
            {
                _originalDocuments.Add((fileElement.FileName, fileElement.FileUrl));
                _uploadedDocuments.Add((fileElement.FileName, fileElement.FileUrl));
            }
        }
        
        LoadWarrantyData();
        
        // Track changes on all input fields
        TitleEntry.TextChanged += OnFieldChanged;
        ProductNameEntry.TextChanged += OnFieldChanged;
        SerialNumberEntry.TextChanged += OnFieldChanged;
        WarrantyLengthEntry.TextChanged += OnFieldChanged;
        CategoryPicker.SelectedIndexChanged += OnFieldChanged;
        PurchaseDatePicker.DateSelected += OnFieldChanged;

        var loc = LocalizationService.Instance;
        PageTitleLabel.Text = loc["Form_EditWarranty"];
        SaveButtonLabel.Text = loc["Form_UpdateWarranty"];
        TitleEntry.Placeholder = loc["Form_Placeholder_TitleWarranty"];
        ProductNameEntry.Placeholder = loc["Form_Placeholder_ProductName"];
        SerialNumberEntry.Placeholder = loc["Form_Placeholder_SerialNumber"];
        WarrantyLengthEntry.Placeholder = loc["Form_Placeholder_WarrantyLength"];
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
        // Handle hardware back button (Android)
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                await HandleBackNavigation();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Back button error: {ex.Message}");
            }
        });
        return true; // Always prevent default back navigation
    }

    private async Task HandleBackNavigation()
    {
        // If saving or no changes, allow navigation
        if (_isSaving || !_hasUnsavedChanges)
        {
            await Navigation.PopAsync();
            return;
        }

        // Show unsaved changes dialog
        await ShowUnsavedChangesDialog();
    }

    private async Task ShowUnsavedChangesDialog()
    {
        var loc = Services.LocalizationService.Instance;
        var discard = await this.ShowStyledConfirmAsync(
            loc["Form_DiscardTitle"],
            loc["Form_DiscardMsg"],
            loc["Form_Discard"],
            loc["Form_ContinueEditing"],
            isDangerous: true);

        if (discard)
            await DiscardChanges();
    }

    private async Task SaveChanges()
    {
        await OnSaveClickedInternal();
    }

    private async Task DiscardChanges()
    {
        // Clean up any newly uploaded images (not in original list)
        foreach (var img in _productImages.Concat(_documentImages)
            .Where(i => !_originalImageUrls.Contains(i.blobUrl)))
        {
            try { await _blobStorageService.DeleteFileAsync(img.blobUrl); } catch { }
        }
        
        // Clean up newly uploaded documents that aren't in the original list
        foreach (var doc in _uploadedDocuments.Where(d => !_originalDocuments.Any(o => o.fileUrl == d.fileUrl)).ToList())
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Cleaned up unsaved document: {doc.fileName}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to cleanup document {doc.fileName}: {ex.Message}");
            }
        }
        
        // Navigate back
        await Navigation.PopAsync();
    }

    private async void OnBackButtonClicked(object sender, EventArgs e)
    {
        await HandleBackNavigation();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_isPickingMedia) return; // Camera/gallery is active — not a real navigation away
        
        // Cleanup orphaned images (newly uploaded, not saved)
        if (!_isSaving)
        {
            var newImages = _productImages.Concat(_documentImages)
                .Where(i => !_originalImageUrls.Contains(i.blobUrl))
                .Select(i => i.blobUrl).ToList();
            foreach (var url in newImages)
                _ = CleanupOrphanedFileAsync(url);
        }
        
        // Cleanup orphaned documents (newly uploaded but not saved)
        if (!_isSaving)
        {
            var orphanedDocs = _uploadedDocuments.Where(d => !_originalDocuments.Any(o => o.fileUrl == d.fileUrl)).ToList();
            if (orphanedDocs.Any())
            {
                _ = CleanupOrphanedDocumentsAsync(orphanedDocs);
            }
        }
    }

    private async Task CleanupOrphanedFileAsync(string fileUrl)
    {
        try
        {
            await _blobStorageService.DeleteFileAsync(fileUrl);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Cleanup failed: {ex.Message}");
        }
    }

    private async Task CleanupOrphanedDocumentsAsync(List<(string fileName, string fileUrl)> docs)
    {
        foreach (var doc in docs)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Cleaned up orphaned document: {doc.fileName}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to cleanup document {doc.fileName}: {ex.Message}");
            }
        }
    }

    private void LoadWarrantyData()
    {
        TitleEntry.Text = _existingWarranty.Title;
        ProductNameEntry.Text = _existingWarranty.ProductName;
        SerialNumberEntry.Text = _existingWarranty.SerialNumber;
        PurchaseDatePicker.Date = _existingWarranty.WarrantyStart;
        
        var warrantyMonths = (_existingWarranty.ExpirationDate.Year - _existingWarranty.WarrantyStart.Year) * 12 +
                             (_existingWarranty.ExpirationDate.Month - _existingWarranty.WarrantyStart.Month);
        WarrantyLengthEntry.Text = warrantyMonths.ToString();

        var categoryIndex = -1;
        for (int i = 0; i < CategoryPicker.Items.Count; i++)
        {
            if (CategoryPicker.Items[i] == _existingWarranty.Category)
            {
                categoryIndex = i;
                break;
            }
        }
        if (categoryIndex >= 0)
        {
            CategoryPicker.SelectedIndex = categoryIndex;
        }

        UpdateImagesList();
        
        // Display existing documents
        UpdateDocumentsList();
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
            await ToastService.ShowErrorAsync($"Unable to pick photo: {ex.Message}");
        }
        finally
        {
            _isPickingMedia = false;
        }
    }

    private async Task ProcessSelectedImage(FileResult photo)
    {
        try
        {
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading image...";

            using var stream = await photo.OpenReadAsync();
            var blobUrl = await _blobStorageService.UploadImageAsync(stream, photo.FileName);

            _hasUnsavedChanges = true;

            var targetList = _currentAttachmentCategory == "product" ? _productImages : _documentImages;
            targetList.Add((photo.FullPath, blobUrl));

            UploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);
            LoadingIndicator.IsVisible = false;

            UpdateImagesList();
        }
        catch (Exception ex)
        {
            LoadingIndicator.IsVisible = false;
            await ToastService.ShowErrorAsync($"Unable to process image: {ex.Message}");
        }
    }

    private async void UpdateImagesList()
    {
        ProductImagesList.Children.Clear();
        DocumentImagesList.Children.Clear();

        ProductImagesSection.IsVisible = _productImages.Any();
        DocumentImagesSection.IsVisible = _documentImages.Any();

        foreach (var img in _productImages)
            ProductImagesList.Children.Add(await CreateImageListItemAsync(img.localPath, img.blobUrl, "product"));

        foreach (var img in _documentImages)
            DocumentImagesList.Children.Add(await CreateImageListItemAsync(img.localPath, img.blobUrl, "document"));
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
            if (!_originalImageUrls.Contains(blobUrl))
                await _blobStorageService.DeleteFileAsync(blobUrl);
            else
                _originalImageUrls.Remove(blobUrl); // mark as removed

            var targetList = category == "product" ? _productImages : _documentImages;
            targetList.RemoveAll(i => i.blobUrl == blobUrl);
            _hasUnsavedChanges = true;
            UpdateImagesList();
        }
        catch (Exception ex)
        {
            await ToastService.ShowErrorAsync($"Unable to remove image: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Error picking document: {ex.Message}");
            await ToastService.ShowErrorAsync($"Unable to pick document: {ex.Message}");
        }
    }

    private async Task ProcessSelectedDocument(FileResult document)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Processing selected document: {document.FileName}");

            // Show loading indicator
            DocumentLoadingIndicator.IsVisible = true;
            DocumentUploadStatusLabel.Text = $"Uploading {document.FileName}...";

            // Upload document to blob storage
            using var stream = await document.OpenReadAsync();
            var uploadedUrl = await _blobStorageService.UploadDocumentAsync(stream, document.FileName);

            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Document uploaded successfully: {uploadedUrl}");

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
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Error processing document: {ex.Message}");
            DocumentLoadingIndicator.IsVisible = false;

            await ToastService.ShowErrorAsync($"Unable to upload document: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Removing document: {fileName}");

            // If this was an original document, mark it for deletion on save
            if (_originalDocuments.Any(d => d.fileUrl == fileUrl))
            {
                _documentsToDelete.Add(fileUrl);
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Marked original document for deletion: {fileName}");
            }
            else
            {
                // If it's a newly uploaded document, delete it immediately
                await _blobStorageService.DeleteFileAsync(fileUrl);
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Deleted newly uploaded document: {fileName}");
            }

            // Remove from current list
            _uploadedDocuments.RemoveAll(d => d.fileUrl == fileUrl);

            // Mark as having unsaved changes
            _hasUnsavedChanges = true;

            // Update UI
            UpdateDocumentsList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Error removing document: {ex.Message}");
            await ToastService.ShowErrorAsync($"Unable to remove document: {ex.Message}");
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        await OnSaveClickedInternal();
    }

    private async Task OnSaveClickedInternal()
    {
        if (_isSaving) return;

        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            string.IsNullOrWhiteSpace(ProductNameEntry.Text) ||
            string.IsNullOrWhiteSpace(WarrantyLengthEntry.Text) ||
            CategoryPicker.SelectedIndex == -1)
        {
            await ToastService.ShowWarningAsync("Please fill in all required fields", "Validation");
            return;
        }

        if (!int.TryParse(WarrantyLengthEntry.Text, out int warrantyLength) || warrantyLength <= 0)
        {
            await ToastService.ShowWarningAsync("Please enter a valid warranty length", "Validation");
            return;
        }

        try
        {
            _isSaving = true;
            SaveButtonLabel.Text = _loc["Form_Saving"];
            SaveButtonSpinner.IsVisible = true;
            
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await ToastService.ShowErrorAsync("You must be logged in", "Authentication Required");
                _isSaving = false;
                SaveButtonLabel.Text = _loc["Form_UpdateWarranty"];
                SaveButtonSpinner.IsVisible = false;
                return;
            }

            var warrantyStart = PurchaseDatePicker.Date.Date;
            var expirationDate = warrantyStart.AddMonths(warrantyLength);
            
            var warranty = new Warranty
            {
                Id = _existingWarranty.Id,
                Title = TitleEntry.Text,
                ProductName = ProductNameEntry.Text,
                SerialNumber = string.IsNullOrWhiteSpace(SerialNumberEntry.Text) ? null : SerialNumberEntry.Text,
                WarrantyStart = warrantyStart,
                ExpirationDate = expirationDate,
                Category = CategoryPicker.SelectedItem?.ToString() ?? "Uncategorized",
                OwnerId = userId.Value
            };

            var order = 0;
            foreach (var img in _productImages)
                warranty.AddElement(new ImageElement { ImageUrl = img.blobUrl, AttachmentCategory = "product", Order = order++ });
            foreach (var img in _documentImages)
                warranty.AddElement(new ImageElement { ImageUrl = img.blobUrl, AttachmentCategory = "document", Order = order++ });

            // Add document elements
            var documentOrder = order;
            foreach (var doc in _uploadedDocuments)
            {
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Adding document element: {doc.fileName} -> {doc.fileUrl}");
                warranty.AddElement(new FileElement
                {
                    FileName = doc.fileName,
                    FileUrl = doc.fileUrl,
                    Order = documentOrder++
                });
            }
            
            // Delete images removed by user
            var currentUrls = _productImages.Concat(_documentImages).Select(i => i.blobUrl).ToHashSet();
            foreach (var url in _originalImageUrls.Where(u => !currentUrls.Contains(u)))
            {
                try { await _blobStorageService.DeleteFileAsync(url); } catch { }
            }
            
            // Delete documents that were marked for deletion
            foreach (var docUrl in _documentsToDelete)
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(docUrl);
                    System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Deleted removed document: {docUrl}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to delete document: {ex.Message}");
                }
            }

            bool success = await onUpdate(warranty);
            
                if (!success)
                {
                    _isSaving = false;
                    SaveButtonLabel.Text = _loc["Form_UpdateWarranty"];
                    SaveButtonSpinner.IsVisible = false;
                    // Clean up newly uploaded images on save failure
                    var savedUrls = _productImages.Concat(_documentImages).Select(i => i.blobUrl).ToHashSet();
                    foreach (var url in savedUrls.Where(u => !_originalImageUrls.Contains(u)))
                    {
                        try { await _blobStorageService.DeleteFileAsync(url); } catch { }
                    }
                
                // Clean up newly uploaded documents
                foreach (var doc in _uploadedDocuments.Where(d => !_originalDocuments.Any(o => o.fileUrl == d.fileUrl)).ToList())
                {
                    try
                    {
                        await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                    }
                    catch { }
                }
                
                await ToastService.ShowErrorAsync("Failed to update warranty");
                return;
            }
            
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            SaveButtonLabel.Text = _loc["Form_UpdateWarranty"];
            SaveButtonSpinner.IsVisible = false;
            // Clean up newly uploaded images on exception
            var newUrls = _productImages.Concat(_documentImages)
                .Where(i => !_originalImageUrls.Contains(i.blobUrl))
                .Select(i => i.blobUrl).ToList();
            foreach (var url in newUrls)
            {
                try { await _blobStorageService.DeleteFileAsync(url); } catch { }
            }
            
            // Clean up newly uploaded documents
            foreach (var doc in _uploadedDocuments.Where(d => !_originalDocuments.Any(o => o.fileUrl == d.fileUrl)).ToList())
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                }
                catch { }
            }
            
            await ToastService.ShowErrorAsync($"An error occurred: {ex.Message}");
        }
    }
}
