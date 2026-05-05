using Microsoft.Maui.Storage;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Add;

public partial class AddSimpleFilePage : ContentPage
{
    private readonly Func<SimpleFileDocument, Task<bool>> onAdd;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private string? selectedImagePath;
    private string? uploadedImageUrl;
    private bool _isSaving = false;
    private bool _hasUnsavedChanges = false;
    
    // Document attachments tracking
    private readonly List<(string fileName, string fileUrl)> _uploadedDocuments = new();

    private static readonly List<string> _fileCategoryKeys = new()
        { "Document", "Report", "Contract", "Receipt", "Manual", "Photo", "Spreadsheet", "Other" };

    public AddSimpleFilePage(Func<SimpleFileDocument, Task<bool>> onAddCallback)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        // Track changes
        TitleEntry.TextChanged += OnFieldChanged;
        CategoryPicker.SelectedIndexChanged += OnFieldChanged;
        FileDatePicker.DateSelected += OnFieldChanged;
        TagsEntry.TextChanged += OnFieldChanged;
        DescriptionEditor.TextChanged += OnFieldChanged;

        var loc = LocalizationService.Instance;
        loc.LanguageChanged += ApplyLocalizationSimpleFile;
        ApplyLocalizationSimpleFile();
    }

    private void ApplyLocalizationSimpleFile()
    {
        var loc = LocalizationService.Instance;
        PageTitleLabel.Text = loc["Form_CreateFile"];
        PageSubtitleLabel.Text = loc["Form_CreateFileSub"];
        SaveButtonLabel.Text = loc["Form_SaveFile"];
        BasicInfoLabel.Text = loc["Form_BasicInfo"];
        TitleFieldLabel.Text = loc["Form_TitleRequired"];
        CategoryLabel.Text = loc["Form_Category"];
        CategoryPicker.Title = loc["Form_SelectCategory"];
        var savedCatIndex = CategoryPicker.SelectedIndex;
        CategoryPicker.ItemsSource = _fileCategoryKeys.Select(k => loc[$"Cat_{k}"]).ToList();
        CategoryPicker.SelectedIndex = savedCatIndex;
        FileDateFieldLabel.Text = loc["Form_FileDate"];
        TagsFieldLabel.Text = loc["Form_Tags"];
        DescriptionSectionLabel.Text = loc["Form_Description"];
        AttachmentsSectionLabel.Text = loc["Form_Attachments"];
        AttachmentHintLabel.Text = loc["Form_AttachmentHintFile"];
        TakePhotoButton.Text = loc["Form_Camera"];
        PickPhotoButton.Text = loc["Form_Gallery"];
        AddDocLabel.Text = loc["Form_AddDoc"];
        RequiredFieldsLabel.Text = loc["Form_RequiredFields"];
        DocumentUploadStatusLabel.Text = loc["Form_UploadingDoc"];
        TitleEntry.Placeholder = loc["Form_Placeholder_FileTitle"];
        TagsEntry.Placeholder = loc["Form_Placeholder_Tags"];
        DescriptionEditor.Placeholder = loc["Form_Placeholder_InvoiceDesc"];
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
                    System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Back button dialog error: {ex.Message}");
                }
            });
            return true;
        }
        return base.OnBackButtonPressed();
    }

    public void PopulateFromScanData(string imageFilePath)
    {
        if (!string.IsNullOrEmpty(imageFilePath) && File.Exists(imageFilePath))
        {
            selectedImagePath = imageFilePath;
            PreviewImage.Source = ImageSource.FromFile(imageFilePath);
            _hasUnsavedChanges = true;
        }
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
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Navigation error: {ex.Message}");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
        if (!_isSaving && !string.IsNullOrEmpty(uploadedImageUrl))
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Page closing without save, cleaning up orphaned image: {uploadedImageUrl}");
            var imageUrlToDelete = uploadedImageUrl;
            _ = CleanupOrphanedFileAsync(imageUrlToDelete, "image");
        }
        
        if (!_isSaving && _uploadedDocuments.Any())
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Page closing without save, cleaning up {_uploadedDocuments.Count} orphaned document(s)");
            var docsToClean = _uploadedDocuments.ToList();
            _ = CleanupOrphanedDocumentsAsync(docsToClean);
        }
        
    }

    private async Task CleanupOrphanedFileAsync(string fileUrl, string label)
    {
        try
        {
            await _blobStorageService.DeleteFileAsync(fileUrl);
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Successfully cleaned up orphaned {label}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Failed to cleanup orphaned {label}: {ex.Message}");
        }
    }

    private async Task CleanupOrphanedDocumentsAsync(List<(string fileName, string fileUrl)> docs)
    {
        foreach (var doc in docs)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Cleaned up orphaned document: {doc.fileName}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Failed to cleanup document {doc.fileName}: {ex.Message}");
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
        if (string.IsNullOrEmpty(selectedImagePath) || !File.Exists(selectedImagePath))
            return;

        if (!string.IsNullOrEmpty(uploadedImageUrl))
            return;

        var imagePath = selectedImagePath;

        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Uploading scanned image: {imagePath}");

            using var stream = File.OpenRead(imagePath);
            var fileName = System.IO.Path.GetFileName(imagePath);
            uploadedImageUrl = await _blobStorageService.UploadImageAsync(stream, fileName);

            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Scanned image uploaded: {uploadedImageUrl}");

            var resolvedSource = await ImageUrlResolver.ResolveImageSourceAsync(uploadedImageUrl, _blobStorageService);
            PreviewImage.Source = resolvedSource;
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Error uploading scanned image: {ex.Message}");
        }
    }

    private async void OnTakePhotoClicked(object sender, EventArgs e)
    {
        if (!await PhotoPermissionHelper.CheckCameraPermissionAsync(this)) return;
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
    }

    private async void OnPickPhotoClicked(object sender, EventArgs e)
    {
        if (!await PhotoPermissionHelper.CheckPhotoPermissionAsync(this)) return;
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
    }

    private async Task ProcessSelectedImage(FileResult photo, bool fromCamera = false)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Processing selected image: {photo.FileName}");
            
            var token = await _authService.GetAuthTokenAsync();
            if (string.IsNullOrEmpty(token))
            {
                await this.ShowStyledAlertAsync("Authentication Required", "Please sign in to upload images.", "OK");
                return;
            }
            
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Deleting old image before upload: {uploadedImageUrl}");
                try
                {
                    var deleted = await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    if (deleted)
                    {
                        System.Diagnostics.Debug.WriteLine("[AddSimpleFilePage] Old image deleted successfully");
                    }
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Failed to delete old image: {deleteEx.Message}");
                }
                
                uploadedImageUrl = null;
            }
            
            var newFile = System.IO.Path.Combine(FileSystem.CacheDirectory, photo.FileName);
            
            using (var stream = await photo.OpenReadAsync())
            using (var newStream = File.OpenWrite(newFile))
            {
                await stream.CopyToAsync(newStream);
            }

            selectedImagePath = newFile;

            System.Diagnostics.Debug.WriteLine("[AddSimpleFilePage] Uploading to blob storage...");
            using (var uploadStream = File.OpenRead(newFile))
            {
                uploadedImageUrl = await _blobStorageService.UploadImageAsync(uploadStream, photo.FileName);
            }
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Image uploaded to: {uploadedImageUrl}");

            var resolvedSource = await ImageUrlResolver.ResolveImageSourceAsync(uploadedImageUrl, _blobStorageService);
            PreviewImage.Source = resolvedSource;
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;

            if (fromCamera) TakePhotoButton.Text = "Retake Photo";
            PickPhotoButton.Text = LocalizationService.Instance["Form_Gallery"];
            
            _hasUnsavedChanges = true;
        }
        catch (UnauthorizedAccessException authEx)
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Authentication error: {authEx.Message}");
            await this.ShowStyledAlertAsync("Authentication Required", authEx.Message, "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Error processing image: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"Unable to process image: {ex.Message}", "OK");
        }
    }

    private async void OnRemoveImageClicked(object sender, EventArgs e)
    {
        try
        {
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Deleting image from blob storage: {uploadedImageUrl}");
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
            }
            
            selectedImagePath = null;
            uploadedImageUrl = null;
            PreviewImage.Source = null;
            ImagePreviewFrame.IsVisible = false;
            RemoveImageButton.IsVisible = false;

            var loc = LocalizationService.Instance;
            TakePhotoButton.Text = loc["Form_Camera"];
            PickPhotoButton.Text = loc["Form_Gallery"];
            
            _hasUnsavedChanges = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Error removing image: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"Unable to remove image: {ex.Message}", "OK");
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
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Error picking document: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"Unable to pick document: {ex.Message}", "OK");
        }
    }

    private async Task ProcessSelectedDocument(FileResult document)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Processing selected document: {document.FileName}");

            DocumentLoadingIndicator.IsVisible = true;
            DocumentUploadStatusLabel.Text = $"Uploading {document.FileName}...";

            using var stream = await document.OpenReadAsync();
            var uploadedUrl = await _blobStorageService.UploadDocumentAsync(stream, document.FileName);

            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Document uploaded successfully: {uploadedUrl}");

            _uploadedDocuments.Add((document.FileName, uploadedUrl));
            _hasUnsavedChanges = true;

            DocumentUploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);

            DocumentLoadingIndicator.IsVisible = false;
            UpdateDocumentsList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Error processing document: {ex.Message}");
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

        var fileLabel = new Label
        {
            Text = $"?? {fileName}",
            FontSize = 14,
            TextColor = Color.FromArgb("#e0e7ff"),
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation
        };
        Grid.SetColumn(fileLabel, 0);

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
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Removing document: {fileName}");

            await _blobStorageService.DeleteFileAsync(fileUrl);

            _uploadedDocuments.RemoveAll(d => d.fileUrl == fileUrl);
            _hasUnsavedChanges = true;

            UpdateDocumentsList();

            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Document removed successfully");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Error removing document: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"Unable to remove document: {ex.Message}", "OK");
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        await AddFileDocumentAsync();
    }

    private async Task AddFileDocumentAsync()
    {
        if (_isSaving) return;

        var loc = LocalizationService.Instance;

        // Validate required fields
        if (string.IsNullOrWhiteSpace(TitleEntry.Text))
        {
            await this.ShowStyledAlertAsync(loc["Form_ValidationTitle"], loc["Form_ValidationFileTitleRequired"], loc["Alert_OK"]);
            return;
        }

        if (!_uploadedDocuments.Any())
        {
            await this.ShowStyledAlertAsync(loc["Form_ValidationTitle"], loc["Form_ValidationFileAttachmentRequired"], loc["Alert_OK"]);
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
                await this.ShowStyledAlertAsync("Error", "You must be logged in to add a file document.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddSimpleFilePage] No authenticated user found");
                _isSaving = false;
                SaveButtonLabel.Text = "Save File";
                SaveButtonSpinner.IsVisible = false;
                return;
            }

            var fileDocument = new SimpleFileDocument
            {
                Id = Guid.Empty,
                Title = TitleEntry.Text,
                Category = _fileCategoryKeys.ElementAtOrDefault(CategoryPicker.SelectedIndex),
                FileDate = FileDatePicker.Date.Date,
                Tags = string.IsNullOrWhiteSpace(TagsEntry.Text) ? null : TagsEntry.Text,
                Description = string.IsNullOrWhiteSpace(DescriptionEditor.Text) ? null : DescriptionEditor.Text,
                OwnerId = userId.Value
            };

            // Add image element if an image was uploaded
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Adding image element with blob URL: {uploadedImageUrl}");
                var imageElement = new ImageElement
                {
                    ImageUrl = uploadedImageUrl,
                    Order = 0
                };
                fileDocument.AddElement(imageElement);
            }
            
            // Add document elements (REQUIRED)
            var documentOrder = 1;
            foreach (var doc in _uploadedDocuments)
            {
                System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Adding document element: {doc.fileName} -> {doc.fileUrl}");
                var fileElement = new FileElement
                {
                    FileName = doc.fileName,
                    FileUrl = doc.fileUrl,
                    Order = documentOrder++
                };
                fileDocument.AddElement(fileElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Attempting to add file document: {fileDocument.Title} for user: {userId}");
                bool success = await onAdd(fileDocument);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine("[AddSimpleFilePage] Failed to add file document");
                    _isSaving = false;
                    SaveButtonLabel.Text = "Save File";
                    SaveButtonSpinner.IsVisible = false;
                    
                    // Cleanup on failure
                    if (!string.IsNullOrEmpty(uploadedImageUrl))
                    {
                        System.Diagnostics.Debug.WriteLine("[AddSimpleFilePage] Save failed, cleaning up uploaded image");
                        try
                        {
                            await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                        }
                        catch (Exception cleanupEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Failed to cleanup image after failed save: {cleanupEx.Message}");
                        }
                    }
                    
                    foreach (var doc in _uploadedDocuments.ToList())
                    {
                        try
                        {
                            await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                        }
                        catch { }
                    }
                    
                    await this.ShowStyledAlertAsync("Error", "Failed to save file document. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine("[AddSimpleFilePage] Successfully added file document");
            }
            
            await NavigateBack();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            SaveButtonLabel.Text = "Save File";
            SaveButtonSpinner.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Stack trace: {ex.StackTrace}");
            
            // Cleanup on exception
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine("[AddSimpleFilePage] Exception occurred, cleaning up uploaded image");
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception cleanupEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddSimpleFilePage] Failed to cleanup image after exception: {cleanupEx.Message}");
                }
            }
            
            foreach (var doc in _uploadedDocuments.ToList())
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                }
                catch { }
            }
            
            await this.ShowStyledAlertAsync("Error", $"An error occurred while saving the file document: {ex.Message}", "OK");
        }
    }
}
