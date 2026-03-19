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
    private string? selectedImagePath;
    private string? uploadedImageUrl; // Blob storage URL
    private bool _isSaving = false; // Track if we're in the save process
    private bool _hasUnsavedChanges = false;
    
    // Document attachments tracking
    private readonly List<(string fileName, string fileUrl)> _uploadedDocuments = new();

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
            selectedImagePath = imageFilePath;
            PreviewImage.Source = ImageSource.FromFile(imageFilePath);
            ImagePreviewFrame.IsVisible = true;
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
            // Cleanup uploaded image if discarding
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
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
        
        // If we're not in the save process and we have an uploaded image, clean it up
        if (!_isSaving && !string.IsNullOrEmpty(uploadedImageUrl))
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Page closing without save, cleaning up orphaned image: {uploadedImageUrl}");
            var imageUrlToDelete = uploadedImageUrl;
            _ = CleanupOrphanedFileAsync(imageUrlToDelete, "image");
        }
        
        // Clean up orphaned documents
        if (!_isSaving && _uploadedDocuments.Any())
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Page closing without save, cleaning up {_uploadedDocuments.Count} orphaned document(s)");
            var docsToClean = _uploadedDocuments.ToList();
            _ = CleanupOrphanedDocumentsAsync(docsToClean);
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

    private async Task CleanupOrphanedDocumentsAsync(List<(string fileName, string fileUrl)> docs)
    {
        foreach (var doc in docs)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Cleaned up orphaned document: {doc.fileName}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Failed to cleanup document {doc.fileName}: {ex.Message}");
            }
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
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Processing selected image: {photo.FileName}");

            // Delete old image if one exists (replacing previous selection)
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Deleting old image before upload: {uploadedImageUrl}");
                try
                {
                    var deleted = await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    if (deleted)
                    {
                        System.Diagnostics.Debug.WriteLine("[AddWarrantyPage] Old image deleted successfully");
                    }
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Failed to delete old image: {deleteEx.Message}");
                }
                
                uploadedImageUrl = null;
            }

            // Show loading indicator
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading image...";
            UploadStatusLabel.IsVisible = true;

            // Upload new image to blob storage
            using var stream = await photo.OpenReadAsync();
            uploadedImageUrl = await _blobStorageService.UploadImageAsync(stream, photo.FileName);

            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Image uploaded successfully: {uploadedImageUrl}");

            // Mark as having unsaved changes
            _hasUnsavedChanges = true;

            // Update UI
            selectedImagePath = photo.FullPath;
            UploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000); // Show success message briefly

            // Hide loading and update preview
            LoadingIndicator.IsVisible = false;
            UploadStatusLabel.IsVisible = false;

            // Show image preview
            PreviewImage.Source = ImageSource.FromFile(selectedImagePath);
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;
            
            // Update button text to indicate image is loaded
            if (fromCamera) TakePhotoButton.Text = "Retake Photo";
            PickPhotoButton.Text = "Change Image";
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

    private async void OnRemoveImageClicked(object sender, EventArgs e)
    {
        try
        {
            // Delete from blob storage if it was uploaded
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Deleting image from blob storage: {uploadedImageUrl}");
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
            }
            
            // Mark as having unsaved changes
            _hasUnsavedChanges = true;
            
            // Clear local state
            selectedImagePath = null;
            uploadedImageUrl = null;
            PreviewImage.Source = null;
            ImagePreviewFrame.IsVisible = false;
            RemoveImageButton.IsVisible = false;

            // Reset button text
            TakePhotoButton.Text = "Camera";
            PickPhotoButton.Text = "Gallery";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Error removing image: {ex.Message}");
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
                OwnerId = userId.Value // Use authenticated user ID
            };

            // Add image element if an image was uploaded to blob storage
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Adding image element with blob URL: {uploadedImageUrl}");
                var imageElement = new ImageElement
                {
                    ImageUrl = uploadedImageUrl, // Store blob storage URL
                    Order = 0
                };
                warranty.AddElement(imageElement);
            }
            
            // Add document elements if documents were uploaded
            var documentOrder = 1;
            foreach (var doc in _uploadedDocuments)
            {
                System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Adding document element: {doc.fileName} -> {doc.fileUrl}");
                var fileElement = new FileElement
                {
                    FileName = doc.fileName,
                    FileUrl = doc.fileUrl,
                    Order = documentOrder++
                };
                warranty.AddElement(fileElement);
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
                    
                    // If save failed and we uploaded an image, delete it
                    if (!string.IsNullOrEmpty(uploadedImageUrl))
                    {
                        System.Diagnostics.Debug.WriteLine("[AddWarrantyPage] Save failed, cleaning up uploaded image");
                        try
                        {
                            await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                        }
                        catch (Exception cleanupEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Failed to cleanup image after failed save: {cleanupEx.Message}");
                        }
                    }
                    
                    // Clean up uploaded documents
                    foreach (var doc in _uploadedDocuments.ToList())
                    {
                        try
                        {
                            await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                        }
                        catch { }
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
            
            // If there was an exception and we uploaded an image, delete it
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine("[AddWarrantyPage] Exception occurred, cleaning up uploaded image");
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception cleanupEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddWarrantyPage] Failed to cleanup image after exception: {cleanupEx.Message}");
                }
            }
            
            // Clean up uploaded documents
            foreach (var doc in _uploadedDocuments.ToList())
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                }
                catch { }
            }
            
            await DisplayAlert("Error", $"An error occurred while saving the warranty: {ex.Message}", "OK");
        }
    }
}