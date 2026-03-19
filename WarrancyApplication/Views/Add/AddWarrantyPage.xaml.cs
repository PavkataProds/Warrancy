using Microsoft.Maui.Storage;
using Microsoft.Maui.Controls.Shapes;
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
    private bool _hasUnsavedChanges = false;
    
    // Multi-image tracking: product photos and document photos
    private readonly List<(string localPath, string blobUrl)> _productImages = new();
    private readonly List<(string localPath, string blobUrl)> _documentImages = new();
    
    // Document attachments tracking (product files and document files)
    private readonly List<(string fileName, string fileUrl, string category)> _uploadedDocuments = new();
    
    // Tracks which category the user is currently adding to
    private string _currentAttachmentCategory = "document";

    private Dictionary<string, string>? _pendingScanFields;
    private string? _pendingScanImagePath;

    public AddWarrantyPage(Func<Warranty, Task<bool>> onAddCallback)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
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
            var items = CategoryPicker.ItemsSource as IList<string>;
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (string.Equals(items[i], category, StringComparison.OrdinalIgnoreCase))
                    {
                        CategoryPicker.SelectedIndex = i;
                        break;
                    }
                }
            }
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
        var discard = await DisplayAlert(
            "Discard Changes",
            "Are you sure you want to discard your changes?",
            "Discard",
            "Continue Editing");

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

    private async void OnTakePhotoClicked(object sender, EventArgs e)
    {
        // Ask which category
        var category = await DisplayActionSheet("Photo category", "Cancel", null, "Product Photo", "Document Photo");
        if (category == "Cancel" || category == null) return;
        _currentAttachmentCategory = category == "Product Photo" ? "product" : "document";
        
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
    }

    private async void OnPickPhotoClicked(object sender, EventArgs e)
    {
        // Ask which category
        var category = await DisplayActionSheet("Photo category", "Cancel", null, "Product Photo", "Document Photo");
        if (category == "Cancel" || category == null) return;
        _currentAttachmentCategory = category == "Product Photo" ? "product" : "document";
        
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

            await DisplayAlert("Upload Error",
                $"Unable to process image: {ex.Message}",
                "OK");
        }
    }

    private void UpdateImagesList()
    {
        ProductImagesList.Children.Clear();
        DocumentImagesList.Children.Clear();

        ProductImagesSection.IsVisible = _productImages.Any();
        DocumentImagesSection.IsVisible = _documentImages.Any();

        foreach (var img in _productImages)
        {
            ProductImagesList.Children.Add(CreateImageListItem(img.localPath, img.blobUrl, "product"));
        }

        foreach (var img in _documentImages)
        {
            DocumentImagesList.Children.Add(CreateImageListItem(img.localPath, img.blobUrl, "document"));
        }
    }

    private Border CreateImageListItem(string localPath, string blobUrl, string category)
    {
        var border = new Border
        {
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            Stroke = Color.FromArgb("#2d1f5e"),
            StrokeThickness = 1,
            Padding = new Thickness(4),
            BackgroundColor = Color.FromArgb("#0a0e1a"),
            HeightRequest = 100
        };

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(100) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto }
            },
            ColumnSpacing = 8
        };

        var image = new Image
        {
            Source = !string.IsNullOrEmpty(localPath) && File.Exists(localPath)
                ? ImageSource.FromFile(localPath)
                : ImageSource.FromUri(new Uri(blobUrl)),
            Aspect = Aspect.AspectFill,
            HeightRequest = 92,
            WidthRequest = 92
        };
        var imgBorder = new Border
        {
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
            StrokeThickness = 0,
            Content = image
        };
        Grid.SetColumn(imgBorder, 0);

        var categoryLabel = new Label
        {
            Text = category == "product" ? "Product Photo" : "Document Photo",
            FontSize = 12,
            TextColor = Color.FromArgb("#94a3b8"),
            VerticalOptions = LayoutOptions.Center
        };
        Grid.SetColumn(categoryLabel, 1);

        var removeBtn = new Border
        {
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
            BackgroundColor = Color.FromArgb("#30ef4444"),
            Stroke = Color.FromArgb("#ef4444"),
            StrokeThickness = 1,
            Padding = new Thickness(8, 4),
            WidthRequest = 32,
            HeightRequest = 32,
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = "?",
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#ef4444"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
        Grid.SetColumn(removeBtn, 2);

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, e) => await RemoveImage(blobUrl, category);
        removeBtn.GestureRecognizers.Add(tap);

        grid.Children.Add(imgBorder);
        grid.Children.Add(categoryLabel);
        grid.Children.Add(removeBtn);
        border.Content = grid;
        return border;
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
            await DisplayAlert("Error", $"Unable to remove image: {ex.Message}", "OK");
        }
    }

    private async void OnPickDocumentClicked(object sender, EventArgs e)
    {
        // Ask which category
        var category = await DisplayActionSheet("Document category", "Cancel", null, "Product Document", "Warranty Document");
        if (category == "Cancel" || category == null) return;
        _currentAttachmentCategory = category == "Product Document" ? "product" : "document";
        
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
            await DisplayAlert("Error", $"Unable to pick document: {ex.Message}", "OK");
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
            await DisplayAlert("Error", $"Unable to remove document: {ex.Message}", "OK");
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
            await DisplayAlert("Validation", "Please enter valid data. Title, Product Name, Category, and Warranty Length are required.", "OK");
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
                await DisplayAlert("Error", "You must be logged in to add a warranty.", "OK");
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
                Category = CategoryPicker.SelectedItem?.ToString() ?? "Uncategorized",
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
                    
                    await DisplayAlert("Error", "Failed to save warranty. Please try again.", "OK");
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
            
            await DisplayAlert("Error", $"An error occurred while saving the warranty: {ex.Message}", "OK");
        }
    }
}