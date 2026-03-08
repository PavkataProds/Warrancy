using Microsoft.Maui.Storage;
using Microsoft.Maui.Controls.Shapes;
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
    private string? selectedImagePath;
    private string? uploadedImageUrl;
    private readonly Warranty _existingWarranty;
    private readonly string? _originalImageUrl;
    private bool _isSaving = false;
    private bool _imageChanged = false;
    private bool _hasUnsavedChanges = false;
    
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
        
        // Store the original image URL
        var imageElement = _existingWarranty.Elements?.OfType<ImageElement>().FirstOrDefault();
        if (imageElement != null && !string.IsNullOrEmpty(imageElement.ImageUrl))
        {
            _originalImageUrl = imageElement.ImageUrl;
            uploadedImageUrl = imageElement.ImageUrl;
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
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        
        // Double-check navigation bar is hidden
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
        if (_isSaving || (!_hasUnsavedChanges && !_imageChanged))
        {
            await Navigation.PopAsync();
            return;
        }

        // Show unsaved changes dialog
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
            await DiscardChanges();
    }

    private async Task SaveChanges()
    {
        await OnSaveClickedInternal();
    }

    private async Task DiscardChanges()
    {
        // Clean up any uploaded images if they weren't saved
        if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && uploadedImageUrl != _originalImageUrl)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                System.Diagnostics.Debug.WriteLine("[EditWarrantyPage] Cleaned up unsaved image");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditWarrantyPage] Failed to cleanup image: {ex.Message}");
            }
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
        
        // Cleanup orphaned images — avoid Task.Run to keep SynchronizationContext
        if (!_isSaving && _imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
            uploadedImageUrl != _originalImageUrl)
        {
            var imageUrlToDelete = uploadedImageUrl;
            _ = CleanupOrphanedFileAsync(imageUrlToDelete);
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
            TakePhotoButton.Text = "Camera";
            PickPhotoButton.Text = "Gallery";
        }
        
        // Display existing documents
        UpdateDocumentsList();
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
                catch { }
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
            TakePhotoButton.Text = "Camera";
            PickPhotoButton.Text = "Gallery";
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
            
            uploadedImageUrl = null;
            _imageChanged = true;
            _hasUnsavedChanges = true;
            PreviewImage.Source = null;
            ImagePreviewFrame.IsVisible = false;
            RemoveImageButton.IsVisible = false;
            TakePhotoButton.Text = "Camera";
            PickPhotoButton.Text = "Gallery";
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
            SaveButtonLabel.Text = "Saving...";
            SaveButtonSpinner.IsVisible = true;
            
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await ToastService.ShowErrorAsync("You must be logged in", "Authentication Required");
                _isSaving = false;
                SaveButtonLabel.Text = "Update Warranty";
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

            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                warranty.AddElement(new ImageElement
                {
                    ImageUrl = uploadedImageUrl,
                    Order = 0
                });
            }
            
            // Add document elements
            var documentOrder = 1;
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
            
            if (_imageChanged && !string.IsNullOrEmpty(_originalImageUrl) && 
                uploadedImageUrl != _originalImageUrl)
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(_originalImageUrl);
                }
                catch { }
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
                SaveButtonLabel.Text = "Update Warranty";
                SaveButtonSpinner.IsVisible = false;
                if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
                    uploadedImageUrl != _originalImageUrl)
                {
                    try
                    {
                        await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    }
                    catch { }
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
            
            await ToastService.ShowSuccessAsync("Warranty updated successfully!");
            await Task.Delay(500);
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            SaveButtonLabel.Text = "Update Warranty";
            SaveButtonSpinner.IsVisible = false;
            if (_imageChanged && !string.IsNullOrEmpty(uploadedImageUrl) && 
                uploadedImageUrl != _originalImageUrl)
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch { }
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
