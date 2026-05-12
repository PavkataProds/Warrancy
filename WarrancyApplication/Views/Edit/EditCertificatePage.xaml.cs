using Microsoft.Maui.Storage;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Edit;

public partial class EditCertificatePage : ContentPage
{
    private readonly Func<Certificate, Task<bool>> onUpdate;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private readonly Certificate _existingCertificate;
    private bool _isSaving = false;
    private bool _isPickingMedia = false; // Prevents OnDisappearing cleanup when camera/gallery is active
    private bool _hasUnsavedChanges = false;
    private readonly List<(string localPath, string blobUrl)> _uploadedImages = new();
    private readonly List<string> _originalImageUrls = new();
    private readonly List<string> _imagesToDelete = new();
    
    // Document attachments tracking
    private readonly List<(string fileName, string fileUrl)> _uploadedDocuments = new();
    private readonly List<(string fileName, string fileUrl)> _originalDocuments = new();
    private readonly List<string> _documentsToDelete = new();

    private static readonly List<string> _certTypeKeys = new()
        { "ISO", "Quality", "Safety", "Environmental", "Professional", "Academic", "Product", "Other" };
    private static readonly List<string> _certStatusKeys = new()
        { "Active", "Expired", "Pending", "Revoked", "Suspended" };

    public EditCertificatePage(Certificate certificate, Func<Certificate, Task<bool>> onUpdateCallback)
    {
        NavigationPage.SetHasNavigationBar(this, false);
        
        InitializeComponent();
        
        _existingCertificate = certificate ?? throw new ArgumentNullException(nameof(certificate));
        onUpdate = onUpdateCallback ?? throw new ArgumentNullException(nameof(onUpdateCallback));
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        var imageElements = _existingCertificate.Elements?.OfType<ImageElement>() ?? Enumerable.Empty<ImageElement>();
        foreach (var img in imageElements.Where(e => !string.IsNullOrEmpty(e.ImageUrl)))
        {
            _uploadedImages.Add((string.Empty, img.ImageUrl!));
            _originalImageUrls.Add(img.ImageUrl!);
        }
        
        var loc = LocalizationService.Instance;
        loc.LanguageChanged += ApplyLocalizationEdit;
        ApplyLocalizationEdit();

        LoadCertificateData();
        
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
    }

    private void ApplyLocalizationEdit()
    {
        var loc = LocalizationService.Instance;
        PageTitleLabel.Text = loc["Form_EditCertificate"];
        SaveButtonLabel.Text = loc["Form_UpdateCertificate"];
        TitleEntry.Placeholder = loc["Form_Placeholder_CertTitle"];
        CertificateNumberEntry.Placeholder = loc["Form_Placeholder_CertRef"];
        HolderNameEntry.Placeholder = loc["Form_Placeholder_CertHolder"];
        IssuingAuthorityEntry.Placeholder = loc["Form_Placeholder_Issuer"];
        ScopeEntry.Placeholder = loc["Form_Placeholder_CertScope"];
        StandardReferenceEntry.Placeholder = loc["Form_Placeholder_CertStandard"];
        DescriptionEditor.Placeholder = loc["Form_Placeholder_InvoiceDesc"];
        var savedTypeIdx = CertificateTypePicker.SelectedIndex;
        CertificateTypePicker.Title = loc["Form_SelectType"];
        CertificateTypePicker.ItemsSource = _certTypeKeys.Select(k => loc[$"CertType_{k}"]).ToList();
        CertificateTypePicker.SelectedIndex = savedTypeIdx;
        var savedStatusIdx = StatusPicker.SelectedIndex;
        StatusPicker.Title = loc["Form_SelectStatus"];
        StatusPicker.ItemsSource = _certStatusKeys.Select(k => loc[$"CertStatus_{k}"]).ToList();
        StatusPicker.SelectedIndex = savedStatusIdx;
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
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                await HandleBackNavigation();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Back button error: {ex.Message}");
            }
        });
        return true;
    }

    private async Task HandleBackNavigation()
    {
        if (_isSaving || !_hasUnsavedChanges)
        {
            await Navigation.PopAsync();
            return;
        }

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
        foreach (var img in _uploadedImages.Where(i => !_originalImageUrls.Contains(i.blobUrl)))
        {
            try { await _blobStorageService.DeleteFileAsync(img.blobUrl); }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to cleanup image: {ex.Message}");
            }
        }
        
        // Delete newly uploaded documents
        var newDocs = _uploadedDocuments.Except(_originalDocuments);
        foreach (var doc in newDocs)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Cleaned up new document: {doc.fileName}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to cleanup document: {ex.Message}");
            }
        }
        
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
        
        if (!_isSaving)
        {
            var newImages = _uploadedImages
                .Where(i => !_originalImageUrls.Contains(i.blobUrl))
                .Select(i => i.blobUrl).ToList();
            if (newImages.Any())
            {
                _ = Task.Run(async () =>
                {
                    foreach (var url in newImages)
                        try { await _blobStorageService.DeleteFileAsync(url); } catch { }
                });
            }
        }
        
        if (!_isSaving && _uploadedDocuments.Any())
        {
            var newDocs = _uploadedDocuments.Except(_originalDocuments).ToList();
            if (newDocs.Any())
            {
                _ = CleanupOrphanedDocumentsAsync(newDocs);
            }
        }
    }

    private async Task CleanupOrphanedDocumentsAsync(List<(string fileName, string fileUrl)> docs)
    {
        foreach (var doc in docs)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(doc.fileUrl);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Failed to cleanup document {doc.fileName}: {ex.Message}");
            }
        }
    }

    private void LoadCertificateData()
    {
        TitleEntry.Text = _existingCertificate.Title;
        CertificateNumberEntry.Text = _existingCertificate.CertificateNumber;
        HolderNameEntry.Text = _existingCertificate.HolderName;
        IssuingAuthorityEntry.Text = _existingCertificate.IssuingAuthority;
        IssueDatePicker.Date = _existingCertificate.IssueDate;
        ExpirationDatePicker.Date = _existingCertificate.ExpirationDate;
        ScopeEntry.Text = _existingCertificate.Scope;
        StandardReferenceEntry.Text = _existingCertificate.StandardReference;
        DescriptionEditor.Text = _existingCertificate.Description;

        // Set certificate type - match by raw English key
        var typeIndex = _certTypeKeys.FindIndex(k =>
            string.Equals(k, _existingCertificate.CertificateType, StringComparison.OrdinalIgnoreCase));
        if (typeIndex >= 0)
            CertificateTypePicker.SelectedIndex = typeIndex;

        // Set status - match by raw English key
        var statusIndex = _certStatusKeys.FindIndex(k =>
            string.Equals(k, _existingCertificate.Status, StringComparison.OrdinalIgnoreCase));
        if (statusIndex >= 0)
            StatusPicker.SelectedIndex = statusIndex;

        // Load existing images and show them
        if (_uploadedImages.Any())
        {
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Loading {_uploadedImages.Count} existing image(s)");
            _ = UpdateImagesList();
        }
        
        // Load existing documents
        var fileElements = _existingCertificate.Elements?.OfType<FileElement>();
        if (fileElements != null)
        {
            _originalDocuments.Clear();
            _uploadedDocuments.Clear();
            
            foreach (var file in fileElements)
            {
                var doc = (file.FileName, file.FileUrl);
                _originalDocuments.Add(doc);
                _uploadedDocuments.Add(doc);
            }
            
            UpdateDocumentsList();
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
            
            _uploadedImages.Add((photo.FullPath ?? string.Empty, blobUrl));
            _hasUnsavedChanges = true;
            
            UploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);
            LoadingIndicator.IsVisible = false;

            await UpdateImagesList();
        }
        catch (Exception ex)
        {
            LoadingIndicator.IsVisible = false;
            await ToastService.ShowErrorAsync($"Unable to process image: {ex.Message}");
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
            if (_originalImageUrls.Contains(blobUrl))
                _imagesToDelete.Add(blobUrl);
            else
                await _blobStorageService.DeleteFileAsync(blobUrl);
            _uploadedImages.RemoveAll(i => i.blobUrl == blobUrl);
            _hasUnsavedChanges = true;
            await UpdateImagesList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Error removing image: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Error picking document: {ex.Message}");
            await ToastService.ShowErrorAsync($"Unable to pick document: {ex.Message}");
        }
    }

    private async Task ProcessSelectedDocument(FileResult document)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Processing selected document: {document.FileName}");

            DocumentLoadingIndicator.IsVisible = true;
            DocumentUploadStatusLabel.Text = $"Uploading {document.FileName}...";

            using var stream = await document.OpenReadAsync();
            var uploadedUrl = await _blobStorageService.UploadDocumentAsync(stream, document.FileName);

            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Document uploaded successfully: {uploadedUrl}");

            _uploadedDocuments.Add((document.FileName, uploadedUrl));
            _hasUnsavedChanges = true;

            DocumentUploadStatusLabel.Text = "Upload complete!";
            await Task.Delay(1000);

            DocumentLoadingIndicator.IsVisible = false;
            UpdateDocumentsList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Error processing document: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Removing document: {fileName}");

            if (_originalDocuments.Any(d => d.fileUrl == fileUrl))
            {
                _documentsToDelete.Add(fileUrl);
            }
            else
            {
                await _blobStorageService.DeleteFileAsync(fileUrl);
            }

            _uploadedDocuments.RemoveAll(d => d.fileUrl == fileUrl);
            _hasUnsavedChanges = true;

            UpdateDocumentsList();

            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Document removed successfully");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Error removing document: {ex.Message}");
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
            string.IsNullOrWhiteSpace(CertificateNumberEntry.Text) ||
            string.IsNullOrWhiteSpace(HolderNameEntry.Text) ||
            string.IsNullOrWhiteSpace(IssuingAuthorityEntry.Text) ||
            CertificateTypePicker.SelectedIndex == -1)
        {
            await ToastService.ShowWarningAsync("Please fill in all required fields", "Validation");
            return;
        }

        if (ExpirationDatePicker.Date <= IssueDatePicker.Date)
        {
            await ToastService.ShowWarningAsync("Expiration Date must be after Issue Date", "Validation");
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
                SaveButtonLabel.Text = _loc["Form_UpdateCertificate"];
                SaveButtonSpinner.IsVisible = false;
                return;
            }

            var certificate = new Certificate
            {
                Id = _existingCertificate.Id,
                Title = TitleEntry.Text,
                CertificateNumber = CertificateNumberEntry.Text,
                CertificateType = (_certTypeKeys.ElementAtOrDefault(CertificateTypePicker.SelectedIndex) ?? "Other"),
                HolderName = HolderNameEntry.Text,
                IssuingAuthority = IssuingAuthorityEntry.Text,
                IssueDate = IssueDatePicker.Date.Date,
                ExpirationDate = ExpirationDatePicker.Date.Date,
                Status = (_certStatusKeys.ElementAtOrDefault(StatusPicker.SelectedIndex) ?? "Active"),
                Scope = string.IsNullOrWhiteSpace(ScopeEntry.Text) ? null : ScopeEntry.Text,
                StandardReference = string.IsNullOrWhiteSpace(StandardReferenceEntry.Text) ? null : StandardReferenceEntry.Text,
                Description = string.IsNullOrWhiteSpace(DescriptionEditor.Text) ? null : DescriptionEditor.Text,
                OwnerId = userId.Value
            };

            var imageOrder = 0;
            foreach (var img in _uploadedImages)
            {
                certificate.AddElement(new ImageElement { ImageUrl = img.blobUrl, Order = imageOrder++ });
            }
            
            // Add document elements
            var documentOrder = 1;
            foreach (var doc in _uploadedDocuments)
            {
                System.Diagnostics.Debug.WriteLine($"[EditCertificatePage] Adding document element: {doc.fileName} -> {doc.fileUrl}");
                var fileElement = new FileElement
                {
                    FileName = doc.fileName,
                    FileUrl = doc.fileUrl,
                    Order = documentOrder++
                };
                certificate.AddElement(fileElement);
            }
            
            // Delete deferred original images that were removed
            foreach (var url in _imagesToDelete)
            {
                try { await _blobStorageService.DeleteFileAsync(url); }
                catch { }
            }

            bool success = await onUpdate(certificate);
            
            if (!success)
            {
                _isSaving = false;
                SaveButtonLabel.Text = _loc["Form_UpdateCertificate"];
                SaveButtonSpinner.IsVisible = false;
                foreach (var img in _uploadedImages.Where(i => !_originalImageUrls.Contains(i.blobUrl)))
                {
                    try { await _blobStorageService.DeleteFileAsync(img.blobUrl); }
                    catch { }
                }
                await ToastService.ShowErrorAsync("Failed to update certificate");
                return;
            }
            
            // Delete old documents that were removed
            foreach (var docUrl in _documentsToDelete)
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(docUrl);
                }
                catch { }
            }
            
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            SaveButtonLabel.Text = _loc["Form_UpdateCertificate"];
            SaveButtonSpinner.IsVisible = false;
            foreach (var img in _uploadedImages.Where(i => !_originalImageUrls.Contains(i.blobUrl)))
            {
                try { await _blobStorageService.DeleteFileAsync(img.blobUrl); }
                catch { }
            }
            await ToastService.ShowErrorAsync($"An error occurred: {ex.Message}");
        }
    }
}
