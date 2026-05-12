using Microsoft.Maui.Storage;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Add;

public partial class AddCertificatePage : ContentPage
{
    private readonly Func<Certificate, Task<bool>> onAdd;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private bool _isSaving = false; // Track if we're in the save process
    private bool _isPickingMedia = false; // Prevents OnDisappearing cleanup when camera/gallery is active
    private bool _hasUnsavedChanges = false;
    
    // Image attachments (multiple images supported)
    private readonly List<(string localPath, string blobUrl)> _uploadedImages = new();
    
    // Document attachments tracking
    private readonly List<(string fileName, string fileUrl)> _uploadedDocuments = new();

    private static readonly List<string> _certTypeKeys = new()
        { "ISO", "Quality", "Safety", "Environmental", "Professional", "Academic", "Product", "Other" };
    private static readonly List<string> _certStatusKeys = new()
        { "Active", "Expired", "Pending", "Revoked", "Suspended" };

    private Dictionary<string, string>? _pendingScanFields;
    private string? _pendingScanImagePath;

    public AddCertificatePage(Func<Certificate, Task<bool>> onAddCallback)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        // Track changes
        TitleEntry.TextChanged += OnFieldChanged;
        CertificateNumberEntry.TextChanged += OnFieldChanged;
        HolderNameEntry.TextChanged += OnFieldChanged;
        IssuingAuthorityEntry.TextChanged += OnFieldChanged;
        ScopeEntry.TextChanged += OnFieldChanged;
        StandardReferenceEntry.TextChanged += OnFieldChanged;
        DescriptionEditor.TextChanged += OnFieldChanged;
        CertificateTypePicker.SelectedIndexChanged += OnFieldChanged;
        StatusPicker.SelectedIndexChanged += OnFieldChanged;
        IssueDatePicker.DateSelected += OnFieldChanged;
        ExpirationDatePicker.DateSelected += OnFieldChanged;

        var loc = LocalizationService.Instance;
        loc.LanguageChanged += ApplyLocalizationCertificate;
        ApplyLocalizationCertificate();
    }

    private void ApplyLocalizationCertificate()
    {
        var loc = LocalizationService.Instance;
        var savedTypeIdx = CertificateTypePicker.SelectedIndex;
        CertificateTypePicker.Title = loc["Form_SelectType"];
        CertificateTypePicker.ItemsSource = _certTypeKeys.Select(k => loc[$"CertType_{k}"]).ToList();
        CertificateTypePicker.SelectedIndex = savedTypeIdx;
        var savedStatusIdx = StatusPicker.SelectedIndex;
        StatusPicker.Title = loc["Form_SelectStatus"];
        StatusPicker.ItemsSource = _certStatusKeys.Select(k => loc[$"CertStatus_{k}"]).ToList();
        StatusPicker.SelectedIndex = savedStatusIdx;
        PageTitleLabel.Text = loc["Form_CreateCertificate"];
        PageSubtitleLabel.Text = loc["Form_CreateCertificateSub"];
        SaveButtonLabel.Text = loc["Form_SaveCertificate"];
        BasicInfoLabel.Text = loc["Form_BasicInfo"];
        TitleFieldLabel.Text = loc["Form_TitleRequired"];
        CertNumberFieldLabel.Text = loc["Form_CertificateNumberRequired"];
        CertTypeFieldLabel.Text = loc["Form_CertificateTypeRequired"];
        ItemStatusLabel.Text = loc["Form_StatusField"];
        AuthorityScopeSectionLabel.Text = loc["Form_AuthorityScope"];
        HolderNameFieldLabel.Text = loc["Form_HolderName"];
        IssuingAuthorityFieldLabel.Text = loc["Form_IssuingAuthority"];
        ScopeFieldLabel.Text = loc["Form_Scope"];
        StandardRefFieldLabel.Text = loc["Form_StandardReference"];
        ValidityPeriodSectionLabel.Text = loc["Form_ValidityPeriod"];
        IssueDateFieldLabel.Text = loc["Form_IssueDateRequired"];
        ExpirationDateFieldLabel.Text = loc["Form_ExpirationDateRequired"];
        DescriptionSectionLabel.Text = loc["Form_Description"];
        AttachmentsSectionLabel.Text = loc["Form_Attachments"];
        AttachmentHintLabel.Text = loc["Form_AttachmentHintCertificate"];
        TakePhotoButton.Text = loc["Form_Camera"];
        PickPhotoButton.Text = loc["Form_Gallery"];
        AddDocLabel.Text = loc["Form_AddDoc"];
        RequiredFieldsLabel.Text = loc["Form_RequiredFields"];
        DocumentUploadStatusLabel.Text = loc["Form_UploadingDoc"];
        TitleEntry.Placeholder = loc["Form_Placeholder_CertTitle"];
        CertificateNumberEntry.Placeholder = loc["Form_Placeholder_CertRef"];
        HolderNameEntry.Placeholder = loc["Form_Placeholder_CertHolder"];
        IssuingAuthorityEntry.Placeholder = loc["Form_Placeholder_Issuer"];
        ScopeEntry.Placeholder = loc["Form_Placeholder_CertScope"];
        StandardReferenceEntry.Placeholder = loc["Form_Placeholder_CertStandard"];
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
                    System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Back button dialog error: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Navigation error: {ex.Message}");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_isPickingMedia) return; // Camera/gallery is active — not a real navigation away
        
        if (!_isSaving && _uploadedImages.Any())
        {
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Page closing without save, cleaning up {_uploadedImages.Count} orphaned image(s)");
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
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Page closing without save, cleaning up {_uploadedDocuments.Count} orphaned document(s)");
            var docsToClean = _uploadedDocuments.ToList();
            _ = CleanupOrphanedDocumentsAsync(docsToClean);
        }
        
    }

    private async Task CleanupOrphanedFileAsync(string fileUrl, string label)
    {
        try
        {
            await _blobStorageService.DeleteFileAsync(fileUrl);
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Successfully cleaned up orphaned {label}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Failed to cleanup orphaned {label}: {ex.Message}");
        }
    }

    private async Task CleanupOrphanedDocumentsAsync(List<(string fileName, string fileUrl)> docs)
    {
        foreach (var doc in docs)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Cleaned up orphaned document: {doc.fileName}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Failed to cleanup document {doc.fileName}: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Uploading scanned image: {imagePath}");
            using var stream = File.OpenRead(imagePath);
            var fileName = System.IO.Path.GetFileName(imagePath);
            var blobUrl = await _blobStorageService.UploadImageAsync(stream, fileName);
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Scanned image uploaded: {blobUrl}");
            _uploadedImages.Add((imagePath, blobUrl));
            _hasUnsavedChanges = true;
            await UpdateImagesList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Error uploading scanned image: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Processing selected image: {photo.FileName}");
            
            var token = await _authService.GetAuthTokenAsync();
            if (string.IsNullOrEmpty(token))
            {
                await DisplayAlert("Authentication Required", "Please sign in to upload images.", "OK");
                return;
            }
            
            LoadingIndicator.IsVisible = true;
            UploadStatusLabel.Text = "Uploading image...";

            using var stream = await photo.OpenReadAsync();
            var blobUrl = await _blobStorageService.UploadImageAsync(stream, photo.FileName);
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Image uploaded to: {blobUrl}");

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
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Authentication error: {authEx.Message}");
            await DisplayAlert("Authentication Required", authEx.Message, "OK");
        }
        catch (Exception ex)
        {
            LoadingIndicator.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Error processing image: {ex.Message}");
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
            Stroke = Colors.White, StrokeThickness = 2.5, StrokeLineCap = PenLineCap.Round,
            HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
            Aspect = Stretch.Uniform, HeightRequest = 14, WidthRequest = 14
        };
        var removeBtn = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 18 }, StrokeThickness = 2,
            Stroke = Color.FromArgb("#55ffffff"), WidthRequest = 36, HeightRequest = 36,
            HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 8, 8, 0),
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0), EndPoint = new Point(1, 1),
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
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Error removing image: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Error picking document: {ex.Message}");
            await DisplayAlert("Error", $"Unable to pick document: {ex.Message}", "OK");
        }
    }

    private async Task ProcessSelectedDocument(FileResult document)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Processing selected document: {document.FileName}");

            DocumentLoadingIndicator.IsVisible = true;
            DocumentUploadStatusLabel.Text = $"Uploading {document.FileName}...";

            using var stream = await document.OpenReadAsync();
            var uploadedUrl = await _blobStorageService.UploadDocumentAsync(stream, document.FileName);

            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Document uploaded successfully: {uploadedUrl}");

            _uploadedDocuments.Add((document.FileName, uploadedUrl));
            _hasUnsavedChanges = true;

            DocumentUploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);

            DocumentLoadingIndicator.IsVisible = false;
            UpdateDocumentsList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Error processing document: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Removing document: {fileName}");

            await _blobStorageService.DeleteFileAsync(fileUrl);

            _uploadedDocuments.RemoveAll(d => d.fileUrl == fileUrl);
            _hasUnsavedChanges = true;

            UpdateDocumentsList();

            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Document removed successfully");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Error removing document: {ex.Message}");
            await DisplayAlert("Error", $"Unable to remove document: {ex.Message}", "OK");
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        await AddCertificateAsync();
    }

    private async Task AddCertificateAsync()
    {
        if (_isSaving) return;

        var loc = LocalizationService.Instance;

        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            string.IsNullOrWhiteSpace(IssuingAuthorityEntry.Text) ||
            CertificateTypePicker.SelectedIndex == -1)
        {
            await this.ShowStyledAlertAsync(loc["Form_ValidationTitle"], loc["Form_ValidationCertificateRequired"], loc["Alert_OK"]);
            return;
        }

        if (ExpirationDatePicker.Date <= IssueDatePicker.Date)
        {
            await this.ShowStyledAlertAsync(loc["Form_ValidationTitle"], loc["Form_ValidationCertificateDateOrder"], loc["Alert_OK"]);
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
                await DisplayAlert("Error", "You must be logged in to add a certificate.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddCertificatePage] No authenticated user found");
                _isSaving = false;
                SaveButtonLabel.Text = "Save Certificate";
                SaveButtonSpinner.IsVisible = false;
                return;
            }

            var certificate = new Certificate
            {
                Id = Guid.Empty,
                Title = TitleEntry.Text,
                CertificateNumber = string.IsNullOrWhiteSpace(CertificateNumberEntry.Text) ? null : CertificateNumberEntry.Text,
                CertificateType = (_certTypeKeys.ElementAtOrDefault(CertificateTypePicker.SelectedIndex) ?? "Other"),
                HolderName = string.IsNullOrWhiteSpace(HolderNameEntry.Text) ? null : HolderNameEntry.Text,
                IssuingAuthority = IssuingAuthorityEntry.Text,
                IssueDate = IssueDatePicker.Date.Date,
                ExpirationDate = ExpirationDatePicker.Date.Date,
                Status = (_certStatusKeys.ElementAtOrDefault(StatusPicker.SelectedIndex) ?? "Active"),
                Scope = string.IsNullOrWhiteSpace(ScopeEntry.Text) ? null : ScopeEntry.Text,
                StandardReference = string.IsNullOrWhiteSpace(StandardReferenceEntry.Text) ? null : StandardReferenceEntry.Text,
                Description = string.IsNullOrWhiteSpace(DescriptionEditor.Text) ? null : DescriptionEditor.Text,
                OwnerId = userId.Value // Use authenticated user ID
            };

            // Add image elements for each uploaded image
            var imageOrder = 0;
            foreach (var img in _uploadedImages)
            {
                System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Adding image element with blob URL: {img.blobUrl}");
                certificate.AddElement(new ImageElement { ImageUrl = img.blobUrl, Order = imageOrder++ });
            }
            
            // Add document elements if documents were uploaded
            var documentOrder = 1;
            foreach (var doc in _uploadedDocuments)
            {
                System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Adding document element: {doc.fileName} -> {doc.fileUrl}");
                var fileElement = new FileElement
                {
                    FileName = doc.fileName,
                    FileUrl = doc.fileUrl,
                    Order = documentOrder++
                };
                certificate.AddElement(fileElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Attempting to add certificate: {certificate.Title} for user: {userId}");
                bool success = await onAdd(certificate);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine("[AddCertificatePage] Failed to add certificate");
                    _isSaving = false;
                    SaveButtonLabel.Text = "Save Certificate";
                    SaveButtonSpinner.IsVisible = false;
                    
                    // If save failed and we uploaded images, delete them
                    foreach (var img in _uploadedImages.ToList())
                    {
                        try { await _blobStorageService.DeleteFileAsync(img.blobUrl); }
                        catch (Exception cleanupEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Failed to cleanup image after failed save: {cleanupEx.Message}");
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
                    
                    await DisplayAlert("Error", "Failed to save certificate. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine("[AddCertificatePage] Successfully added certificate");
            }
            
            await NavigateBack();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            SaveButtonLabel.Text = "Save Certificate";
            SaveButtonSpinner.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Stack trace: {ex.StackTrace}");
            
            // If there was an exception and we uploaded images, delete them
            foreach (var img in _uploadedImages.ToList())
            {
                try { await _blobStorageService.DeleteFileAsync(img.blobUrl); }
                catch (Exception cleanupEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddCertificatePage] Failed to cleanup image after exception: {cleanupEx.Message}");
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
            
            await DisplayAlert("Error", $"An error occurred while saving the certificate: {ex.Message}", "OK");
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
        if (fields.TryGetValue("CertificateNumber", out var certNum))
            CertificateNumberEntry.Text = certNum;
        if (fields.TryGetValue("HolderName", out var holder))
            HolderNameEntry.Text = holder;
        if (fields.TryGetValue("IssuingAuthority", out var authority))
            IssuingAuthorityEntry.Text = authority;
        if (fields.TryGetValue("Scope", out var scope))
            ScopeEntry.Text = scope;
        if (fields.TryGetValue("StandardReference", out var stdRef))
            StandardReferenceEntry.Text = stdRef;
        if (fields.TryGetValue("CertificateType", out var certType))
            SelectPickerItem(CertificateTypePicker, certType);
        if (fields.TryGetValue("IssueDate", out var issueDateStr) && DateTime.TryParse(issueDateStr, out var issueDate))
            IssueDatePicker.Date = issueDate;
        if (fields.TryGetValue("ExpirationDate", out var expDateStr) && DateTime.TryParse(expDateStr, out var expDate))
            ExpirationDatePicker.Date = expDate;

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