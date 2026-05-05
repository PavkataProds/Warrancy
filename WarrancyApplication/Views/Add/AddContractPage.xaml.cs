using Microsoft.Maui.Storage;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Add;

public partial class AddContractPage : ContentPage
{
    private readonly Func<Contract, Task<bool>> onAdd;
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

    public AddContractPage(Func<Contract, Task<bool>> onAddCallback)
    {
        InitializeComponent();
        onAdd = onAddCallback;
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();
        
        // Track changes
        TitleEntry.TextChanged += OnFieldChanged;
        ContractNumberEntry.TextChanged += OnFieldChanged;
        PartyAEntry.TextChanged += OnFieldChanged;
        PartyBEntry.TextChanged += OnFieldChanged;
        ContractValueEntry.TextChanged += OnFieldChanged;
        DescriptionEditor.TextChanged += OnFieldChanged;
        ContractTypePicker.SelectedIndexChanged += OnFieldChanged;
        StatusPicker.SelectedIndexChanged += OnFieldChanged;
        CurrencyPicker.SelectedIndexChanged += OnFieldChanged;
        StartDatePicker.DateSelected += OnFieldChanged;
        EndDatePicker.DateSelected += OnFieldChanged;

        var loc = LocalizationService.Instance;
        loc.LanguageChanged += ApplyLocalizationContract;
        ApplyLocalizationContract();
    }

    private void ApplyLocalizationContract()
    {
        var loc = LocalizationService.Instance;
        PageTitleLabel.Text = loc["Form_CreateContract"];
        PageSubtitleLabel.Text = loc["Form_CreateContractSub"];
        SaveButtonLabel.Text = loc["Form_SaveContract"];
        BasicInfoLabel.Text = loc["Form_BasicInfo"];
        TitleFieldLabel.Text = loc["Form_TitleRequired"];
        ContractNumberFieldLabel.Text = loc["Form_ContractNumberRequired"];
        ContractTypeFieldLabel.Text = loc["Form_ContractTypeRequired"];
        StatusFieldLabel.Text = loc["Form_StatusField"];
        PartiesValueSectionLabel.Text = loc["Form_PartiesValue"];
        PartyAFieldLabel.Text = loc["Form_PartyA"];
        PartyBFieldLabel.Text = loc["Form_PartyB"];
        ContractValueFieldLabel.Text = loc["Form_ContractValue"];
        CurrencyLabel.Text = loc["Form_Currency"];
        ContractPeriodSectionLabel.Text = loc["Form_ContractPeriod"];
        StartDateFieldLabel.Text = loc["Form_StartDateRequired"];
        EndDateFieldLabel.Text = loc["Form_EndDateRequired"];
        DescriptionSectionLabel.Text = loc["Form_Description"];
        AttachmentsSectionLabel.Text = loc["Form_Attachments"];
        AttachmentHintLabel.Text = loc["Form_AttachmentHintContract"];
        TakePhotoButton.Text = loc["Form_Camera"];
        PickPhotoButton.Text = loc["Form_Gallery"];
        AddDocLabel.Text = loc["Form_AddDoc"];
        RequiredFieldsLabel.Text = loc["Form_RequiredFields"];
        DocumentUploadStatusLabel.Text = loc["Form_UploadingDoc"];
        TitleEntry.Placeholder = loc["Form_Placeholder_ContractTitle"];
        ContractNumberEntry.Placeholder = loc["Form_Placeholder_ContractRef"];
        PartyAEntry.Placeholder = loc["Form_Placeholder_FirstParty"];
        PartyBEntry.Placeholder = loc["Form_Placeholder_SecondParty"];
        ContractValueEntry.Placeholder = loc["Form_Placeholder_Amount"];
        DescriptionEditor.Placeholder = loc["Form_Placeholder_ContractDesc"];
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
                    System.Diagnostics.Debug.WriteLine($"[AddContractPage] Back button dialog error: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Navigation error: {ex.Message}");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
        // If we're not in the save process and we have an uploaded image, clean it up
        if (!_isSaving && !string.IsNullOrEmpty(uploadedImageUrl))
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Page closing without save, cleaning up orphaned image: {uploadedImageUrl}");
            var imageUrlToDelete = uploadedImageUrl;
            _ = CleanupOrphanedFileAsync(imageUrlToDelete, "image");
        }
        
        // Clean up orphaned documents
        if (!_isSaving && _uploadedDocuments.Any())
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Page closing without save, cleaning up {_uploadedDocuments.Count} orphaned document(s)");
            var docsToClean = _uploadedDocuments.ToList();
            _ = CleanupOrphanedDocumentsAsync(docsToClean);
        }
        
    }

    private async Task CleanupOrphanedFileAsync(string fileUrl, string label)
    {
        try
        {
            await _blobStorageService.DeleteFileAsync(fileUrl);
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Successfully cleaned up orphaned {label}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to cleanup orphaned {label}: {ex.Message}");
        }
    }

    private async Task CleanupOrphanedDocumentsAsync(List<(string fileName, string fileUrl)> docs)
    {
        foreach (var doc in docs)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(doc.fileUrl);
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Cleaned up orphaned document: {doc.fileName}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to cleanup document {doc.fileName}: {ex.Message}");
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

        // Only upload if not already uploaded
        if (!string.IsNullOrEmpty(uploadedImageUrl))
            return;

        var imagePath = _pendingScanImagePath;
        _pendingScanImagePath = null;

        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Uploading scanned image: {imagePath}");

            using var stream = File.OpenRead(imagePath);
            var fileName = System.IO.Path.GetFileName(imagePath);
            uploadedImageUrl = await _blobStorageService.UploadImageAsync(stream, fileName);

            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Scanned image uploaded: {uploadedImageUrl}");

            var resolvedSource = await ImageUrlResolver.ResolveImageSourceAsync(uploadedImageUrl, _blobStorageService);
            PreviewImage.Source = resolvedSource;
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Error uploading scanned image: {ex.Message}");
        }
    }

    private async void OnTakePhotoClicked(object sender, EventArgs e)
    {
        if (!await PhotoPermissionHelper.CheckCameraPermissionAsync(this)) return;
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
            await DisplayAlert("Error", $"Unable to pick photo: {ex.Message}", "OK");
        }
    }

    private async Task ProcessSelectedImage(FileResult photo, bool fromCamera = false)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Processing selected image: {photo.FileName}");
            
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
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Deleting old image before upload: {uploadedImageUrl}");
                try
                {
                    var deleted = await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                    if (deleted)
                    {
                        System.Diagnostics.Debug.WriteLine("[AddContractPage] Old image deleted successfully");
                    }
                }
                catch (Exception deleteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to delete old image: {deleteEx.Message}");
                }
                
                uploadedImageUrl = null;
            }
            
            // Save to local cache
            var newFile = System.IO.Path.Combine(FileSystem.CacheDirectory, photo.FileName);
            
            using (var stream = await photo.OpenReadAsync())
            using (var newStream = File.OpenWrite(newFile))
            {
                await stream.CopyToAsync(newStream);
            }

            selectedImagePath = newFile;

            // Upload to Azure Blob Storage
            System.Diagnostics.Debug.WriteLine("[AddContractPage] Uploading to blob storage...");
            using (var uploadStream = File.OpenRead(newFile))
            {
                uploadedImageUrl = await _blobStorageService.UploadImageAsync(uploadStream, photo.FileName);
            }
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Image uploaded to: {uploadedImageUrl}");

            // Mark as having unsaved changes
            _hasUnsavedChanges = true;

            // Update UI
            var resolvedSource = await ImageUrlResolver.ResolveImageSourceAsync(uploadedImageUrl, _blobStorageService);
            PreviewImage.Source = resolvedSource;
            ImagePreviewFrame.IsVisible = true;
            RemoveImageButton.IsVisible = true;

            if (fromCamera) TakePhotoButton.Text = "Retake Photo";
            PickPhotoButton.Text = LocalizationService.Instance["Form_Gallery"];
        }
        catch (UnauthorizedAccessException authEx)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Authentication error: {authEx.Message}");
            await DisplayAlert("Authentication Required", authEx.Message, "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Error processing image: {ex.Message}");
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
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Deleting image from blob storage: {uploadedImageUrl}");
                await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
            }
            
            // Mark as having unsaved changes
            _hasUnsavedChanges = true;
            
            selectedImagePath = null;
            uploadedImageUrl = null;
            PreviewImage.Source = null;
            ImagePreviewFrame.IsVisible = false;
            RemoveImageButton.IsVisible = false;

            var loc = LocalizationService.Instance;
            TakePhotoButton.Text = loc["Form_Camera"];
            PickPhotoButton.Text = loc["Form_Gallery"];
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Error removing image: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Error picking document: {ex.Message}");
            await DisplayAlert("Error", $"Unable to pick document: {ex.Message}", "OK");
        }
    }

    private async Task ProcessSelectedDocument(FileResult document)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Processing selected document: {document.FileName}");

            // Show loading indicator
            DocumentLoadingIndicator.IsVisible = true;
            DocumentUploadStatusLabel.Text = $"Uploading {document.FileName}...";

            // Upload document to blob storage
            using var stream = await document.OpenReadAsync();
            var uploadedUrl = await _blobStorageService.UploadDocumentAsync(stream, document.FileName);

            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Document uploaded successfully: {uploadedUrl}");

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
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Error processing document: {ex.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Removing document: {fileName}");

            // Delete from blob storage
            await _blobStorageService.DeleteFileAsync(fileUrl);

            // Remove from list
            _uploadedDocuments.RemoveAll(d => d.fileUrl == fileUrl);

            // Mark as having unsaved changes
            _hasUnsavedChanges = true;

            // Update UI
            UpdateDocumentsList();

            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Document removed successfully");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Error removing document: {ex.Message}");
            await DisplayAlert("Error", $"Unable to remove document: {ex.Message}", "OK");
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        await AddContractAsync();
    }

    private async Task AddContractAsync()
    {
        if (_isSaving) return;

        var loc = LocalizationService.Instance;

        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            ContractTypePicker.SelectedIndex == -1)
        {
            await this.ShowStyledAlertAsync(loc["Form_ValidationTitle"], loc["Form_ValidationContractRequired"], loc["Alert_OK"]);
            return;
        }

        if (EndDatePicker.Date <= StartDatePicker.Date)
        {
            await this.ShowStyledAlertAsync(loc["Form_ValidationTitle"], loc["Form_ValidationContractDateOrder"], loc["Alert_OK"]);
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
                await DisplayAlert("Error", "You must be logged in to add a contract.", "OK");
                System.Diagnostics.Debug.WriteLine("[AddContractPage] No authenticated user found");
                _isSaving = false;
                SaveButtonLabel.Text = "Save Contract";
                SaveButtonSpinner.IsVisible = false;
                return;
            }

            var contract = new Contract
            {
                Id = Guid.Empty,
                Title = TitleEntry.Text,
                ContractNumber = string.IsNullOrWhiteSpace(ContractNumberEntry.Text) ? null : ContractNumberEntry.Text,
                ContractType = ContractTypePicker.SelectedItem?.ToString() ?? "Other",
                PartyA = string.IsNullOrWhiteSpace(PartyAEntry.Text) ? null : PartyAEntry.Text,
                PartyB = string.IsNullOrWhiteSpace(PartyBEntry.Text) ? null : PartyBEntry.Text,
                StartDate = StartDatePicker.Date.Date,
                EndDate = EndDatePicker.Date.Date,
                Status = StatusPicker.SelectedItem?.ToString() ?? "Active",
                Currency = CurrencyPicker.SelectedItem?.ToString() ?? "USD",
                Description = string.IsNullOrWhiteSpace(DescriptionEditor.Text) ? null : DescriptionEditor.Text,
                OwnerId = userId.Value // Use authenticated user ID
            };

            // Parse contract value if provided
            if (!string.IsNullOrWhiteSpace(ContractValueEntry.Text) && 
                decimal.TryParse(ContractValueEntry.Text, out decimal contractValue))
            {
                contract.ContractValue = contractValue;
            }

            // Add image element if an image was uploaded to blob storage
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Adding image element with blob URL: {uploadedImageUrl}");
                var imageElement = new ImageElement
                {
                    ImageUrl = uploadedImageUrl, // Store blob storage URL
                    Order = 0
                };
                contract.AddElement(imageElement);
            }
            
            // Add document elements if documents were uploaded
            var documentOrder = 1;
            foreach (var doc in _uploadedDocuments)
            {
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Adding document element: {doc.fileName} -> {doc.fileUrl}");
                var fileElement = new FileElement
                {
                    FileName = doc.fileName,
                    FileUrl = doc.fileUrl,
                    Order = documentOrder++
                };
                contract.AddElement(fileElement);
            }

            if (onAdd != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddContractPage] Attempting to add contract: {contract.Title} for user: {userId}");
                bool success = await onAdd(contract);
                if (!success)
                {
                    System.Diagnostics.Debug.WriteLine("[AddContractPage] Failed to add contract");
                    _isSaving = false;
                    SaveButtonLabel.Text = "Save Contract";
                    SaveButtonSpinner.IsVisible = false;
                    
                    // If save failed and we uploaded an image, delete it
                    if (!string.IsNullOrEmpty(uploadedImageUrl))
                    {
                        System.Diagnostics.Debug.WriteLine("[AddContractPage] Save failed, cleaning up uploaded image");
                        try
                        {
                            await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                        }
                        catch (Exception cleanupEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to cleanup image after failed save: {cleanupEx.Message}");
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
                    
                    await DisplayAlert("Error", "Failed to save contract. Please try again.", "OK");
                    return;
                }
                System.Diagnostics.Debug.WriteLine("[AddContractPage] Successfully added contract");
            }
            
            await NavigateBack();
        }
        catch (Exception ex)
        {
            _isSaving = false;
            SaveButtonLabel.Text = "Save Contract";
            SaveButtonSpinner.IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AddContractPage] Stack trace: {ex.StackTrace}");
            
            // If there was an exception and we uploaded an image, delete it
            if (!string.IsNullOrEmpty(uploadedImageUrl))
            {
                System.Diagnostics.Debug.WriteLine("[AddContractPage] Exception occurred, cleaning up uploaded image");
                try
                {
                    await _blobStorageService.DeleteFileAsync(uploadedImageUrl);
                }
                catch (Exception cleanupEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[AddContractPage] Failed to cleanup image after exception: {cleanupEx.Message}");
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
            
            await DisplayAlert("Error", $"An error occurred while saving the contract: {ex.Message}", "OK");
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
        if (fields.TryGetValue("ContractNumber", out var contractNum))
            ContractNumberEntry.Text = contractNum;
        if (fields.TryGetValue("PartyA", out var partyA))
            PartyAEntry.Text = partyA;
        if (fields.TryGetValue("PartyB", out var partyB))
            PartyBEntry.Text = partyB;
        if (fields.TryGetValue("ContractValue", out var value))
            ContractValueEntry.Text = value;
        if (fields.TryGetValue("ContractType", out var contractType))
            SelectPickerItem(ContractTypePicker, contractType);
        if (fields.TryGetValue("Currency", out var currency))
            SelectPickerItem(CurrencyPicker, currency);
        if (fields.TryGetValue("StartDate", out var startStr) && DateTime.TryParse(startStr, out var startDate))
            StartDatePicker.Date = startDate;
        if (fields.TryGetValue("EndDate", out var endStr) && DateTime.TryParse(endStr, out var endDate))
            EndDatePicker.Date = endDate;

        if (!string.IsNullOrEmpty(imageFilePath) && File.Exists(imageFilePath))
        {
            selectedImagePath = imageFilePath;
            PreviewImage.Source = ImageSource.FromFile(imageFilePath);
            ImagePreviewFrame.IsVisible = true;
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