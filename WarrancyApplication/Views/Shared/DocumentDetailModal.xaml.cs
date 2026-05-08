using System.ComponentModel;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Edit;
using WarrancyApplication;

namespace WarrancyApplication.Views.Shared;

public partial class DocumentDetailModal : ContentPage, INotifyPropertyChanged
{
    private readonly object _originalDocument;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private static readonly HttpClient _downloadClient = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };

    private string _icon = "";
    public string Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            OnPropertyChanged(nameof(Icon));
        }
    }

    private string _title = "";
    public new string Title
    {
        get => _title;
        set
        {
            _title = value;
            OnPropertyChanged(nameof(Title));
        }
    }

    private string _subtitle = "";
    public string Subtitle
    {
        get => _subtitle;
        set
        {
            _subtitle = value;
            OnPropertyChanged(nameof(Subtitle));
        }
    }

    private string _documentType = "";
    public string DocumentType
    {
        get => _documentType;
        set
        {
            _documentType = value;
            OnPropertyChanged(nameof(DocumentType));
            OnPropertyChanged(nameof(DocumentTypeDisplay));
        }
    }

    public string DocumentTypeDisplay => DocumentType switch
    {
        "TemplatedDocument" => _loc["Doc_Custom"],
        "SimpleFileDocument" => _loc["Doc_File"],
        "Warranty" => _loc["Doc_Warranty"],
        "Contract" => _loc["Doc_Contract"],
        "Invoice" => _loc["Doc_Invoice"],
        "Certificate" => _loc["Doc_Certificate"],
        _ => DocumentType
    };

    // Returns localized status text; Status is kept in English for color logic
    public string StatusDisplay => Status.ToLower() switch
    {
        "active" => _loc["Status_Active"],
        "expiring" => _loc["Status_Expiring"],
        "expired" => _loc["Status_Expired"],
        "overdue" => _loc["Status_Overdue"],
        _ => Status
    };

    private string _status = "";
    public string Status
    {
        get => _status;
        set
        {
            _status = value;
            OnPropertyChanged(nameof(Status));
            UpdateStatusColors();
        }
    }

    private string _expirationText = "";
    public string ExpirationText
    {
        get => _expirationText;
        set
        {
            _expirationText = value;
            OnPropertyChanged(nameof(ExpirationText));
        }
    }

    private string _daysLeftText = "";
    public string DaysLeftText
    {
        get => _daysLeftText;
        set
        {
            _daysLeftText = value;
            OnPropertyChanged(nameof(DaysLeftText));
        }
    }

    private Color _iconGradientStart = Colors.Gray;
    public Color IconGradientStart
    {
        get => _iconGradientStart;
        set
        {
            _iconGradientStart = value;
            OnPropertyChanged(nameof(IconGradientStart));
        }
    }

    private Color _iconGradientEnd = Colors.Gray;
    public Color IconGradientEnd
    {
        get => _iconGradientEnd;
        set
        {
            _iconGradientEnd = value;
            OnPropertyChanged(nameof(IconGradientEnd));
        }
    }

    private Color _statusGradientStart = Colors.Gray;
    public Color StatusGradientStart
    {
        get => _statusGradientStart;
        set
        {
            _statusGradientStart = value;
            OnPropertyChanged(nameof(StatusGradientStart));
        }
    }

    private Color _statusGradientEnd = Colors.Gray;
    public Color StatusGradientEnd
    {
        get => _statusGradientEnd;
        set
        {
            _statusGradientEnd = value;
            OnPropertyChanged(nameof(StatusGradientEnd));
        }
    }

    private Color _statusColor = Colors.Gray;
    public Color StatusColor
    {
        get => _statusColor;
        set
        {
            _statusColor = value;
            OnPropertyChanged(nameof(StatusColor));
        }
    }

    private Color _statusBackgroundColor = Color.FromArgb("#141b26");
    public Color StatusBackgroundColor
    {
        get => _statusBackgroundColor;
        set
        {
            _statusBackgroundColor = value;
            OnPropertyChanged(nameof(StatusBackgroundColor));
        }
    }

    public DocumentDetailModal(string icon, string title, string subtitle, string documentType, 
                               string status, string expirationText, string daysLeftText,
                               Color iconBackgroundColor, object originalDocument)
    {
        InitializeComponent();
        
        _originalDocument = originalDocument;
        Icon = icon;
        Title = title;
        Subtitle = subtitle;
        DocumentType = documentType;
        Status = status;
        ExpirationText = expirationText;
        DaysLeftText = daysLeftText;
        
        // Set icon gradient based on document type (using Colors.xaml colors)
        SetIconGradient(documentType);
        
        BindingContext = this;
        
        // Localize static section headers
        if (DetailsHeaderLabel != null) DetailsHeaderLabel.Text = _loc["Detail_Details"];
        if (StatusHeaderLabel != null) StatusHeaderLabel.Text = _loc["Detail_StatusHeader"];
        if (ExpirationHeaderLabel != null) ExpirationHeaderLabel.Text = _loc["Detail_ExpirationHeader"];
        if (SummaryHeaderLabel != null) SummaryHeaderLabel.Text = _loc["Detail_Summary"];
        if (AttachmentsHeaderLabel != null) AttachmentsHeaderLabel.Text = _loc["Detail_Attachments"];
        
        // Setup document type icon in upper left corner
        SetupDocumentTypeIcon();
        
        // Populate summary based on document type
        PopulateSummary();
        
        // Setup image section if image exists (at bottom, resolves SAS URLs async)
        _ = SetupImageSectionAsync();
        
        // Setup document attachments section if documents exist
        SetupDocumentAttachmentsSection();
        
        // Animate modal entrance
        Loaded += OnPageLoaded;
    }

    private void SetupDocumentTypeIcon()
    {
        var iconContainer = DocumentIconContainer;
        if (iconContainer == null) return;

        // Always use document icon template from DocumentIcons.xaml (never use uploaded image here)
        var iconTemplate = GetDocumentIconTemplate();
        if (iconTemplate != null)
        {
            var contentView = new ContentView
            {
                ControlTemplate = iconTemplate,
                WidthRequest = 44,
                HeightRequest = 44,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            
            // Clear background since template has its own
            iconContainer.BackgroundColor = Colors.Transparent;
            iconContainer.StrokeThickness = 0;
            iconContainer.Shadow = null;
            
            iconContainer.Content = contentView;
        }
        else
        {
            // Fallback to text icon if template not found
            var label = new Label
            {
                Text = Icon,
                FontSize = 28,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#ffffff"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            iconContainer.Content = label;
        }
    }

    private async Task SetupImageSectionAsync()
    {
        var allImages = GetAllImageUrls();
        if (!allImages.Any()) return;

        var imageSection = ImageSection;
        var imagesContainer = ImagesContainer;
        if (imageSection == null || imagesContainer == null) return;

        imageSection.IsVisible = true;
        imagesContainer.Children.Clear();

        foreach (var img in allImages)
        {
            var resolvedSource = await ImageUrlResolver.ResolveImageSourceAsync(img.url);
            imagesContainer.Children.Add(CreateImageCardForDetail(img.url, resolvedSource));
        }
    }

    private List<(string url, string category)> GetAllImageUrls()
    {
        var imageElements = _originalDocument switch
        {
            Warranty warranty => warranty.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>(),
            Contract contract => contract.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>(),
            Invoice invoice => invoice.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>(),
            Certificate certificate => certificate.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>(),
            _ => null
        };
        return imageElements?
            .Where(e => !string.IsNullOrEmpty(e.ImageUrl))
            .Select(e => (e.ImageUrl, e.AttachmentCategory))
            .ToList() ?? new List<(string, string)>();
    }

    private View CreateImageCardForDetail(string imageUrl, ImageSource? resolvedSource = null)
    {
        var imageBorder = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            StrokeThickness = 2.5,
            HeightRequest = 180
        };
        imageBorder.Stroke = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#312e81"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#1e1b4b"), Offset = 1.0f }
            }
        };
        imageBorder.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#1a1040"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#140c2e"), Offset = 1.0f }
            }
        };
        imageBorder.Shadow = new Shadow { Brush = Color.FromArgb("#312e81"), Offset = new Point(0, 6), Radius = 24, Opacity = 0.5f };

        var image = new Image { Aspect = Aspect.AspectFill };
        image.Clip = new RoundRectangleGeometry { Rect = new Rect(0, 0, 500, 180), CornerRadius = 18 };
        image.Source = resolvedSource ?? imageUrl;

        var downloadBtn = new Border
        {
            WidthRequest = 40,
            HeightRequest = 40,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            StrokeThickness = 2,
            Stroke = Color.FromArgb("#55ffffff"),
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(16)
        };
        downloadBtn.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#30ffffff"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#20ffffff"), Offset = 1.0f }
            }
        };
        downloadBtn.Shadow = new Shadow { Brush = Colors.Black, Offset = new Point(0, 4), Radius = 14, Opacity = 0.5f };
        downloadBtn.Content = new Microsoft.Maui.Controls.Shapes.Path
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString("M 12 7 L 12 15 M 9 12 L 12 15 L 15 12 M 8 17 L 16 17"),
            Stroke = Colors.White,
            StrokeThickness = 2.5f,
            StrokeLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Aspect = Stretch.Uniform,
            HeightRequest = 16,
            WidthRequest = 16
        };
        var capturedUrl = imageUrl;
        var dlTap = new TapGestureRecognizer();
        dlTap.Tapped += async (s, e) => await DownloadImage(capturedUrl, downloadBtn);
        downloadBtn.GestureRecognizers.Add(dlTap);

        var overlayGrid = new Grid();
        overlayGrid.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Colors.Transparent, Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#50000000"), Offset = 1.0f }
            }
        };
        overlayGrid.Children.Add(downloadBtn);

        var outerGrid = new Grid();
        outerGrid.Children.Add(image);
        outerGrid.Children.Add(overlayGrid);
        imageBorder.Content = outerGrid;

        var fullscreenTap = new TapGestureRecognizer();
        fullscreenTap.Tapped += async (s, e) => await OpenImageFullscreen(capturedUrl);
        imageBorder.GestureRecognizers.Add(fullscreenTap);

        return imageBorder;
    }

    private void SetupDocumentAttachmentsSection()
    {
        var documents = GetDocumentAttachments();
        if (documents.Any())
        {
            var documentAttachmentsSection = DocumentAttachmentsSection;
            var attachedDocumentsContainer = AttachedDocumentsContainer;
            
            if (documentAttachmentsSection != null && attachedDocumentsContainer != null)
            {
                documentAttachmentsSection.IsVisible = true;
                attachedDocumentsContainer.Children.Clear();
                
                foreach (var doc in documents)
                {
                    var docItem = CreateDocumentAttachmentItem(doc.fileName, doc.fileUrl);
                    attachedDocumentsContainer.Children.Add(docItem);
                }
                
                System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Loaded {documents.Count} document attachment(s)");
            }
        }
    }

    private List<(string fileName, string fileUrl)> GetDocumentAttachments()
    {
        var fileElements = _originalDocument switch
        {
            Warranty warranty => warranty.Elements?.OfType<WarrancyApplication.Models.Element.FileElement>(),
            Contract contract => contract.Elements?.OfType<WarrancyApplication.Models.Element.FileElement>(),
            Invoice invoice => invoice.Elements?.OfType<WarrancyApplication.Models.Element.FileElement>(),
            Certificate certificate => certificate.Elements?.OfType<WarrancyApplication.Models.Element.FileElement>(),
            _ => null
        };
        
        return fileElements?
            .Where(f => !string.IsNullOrEmpty(f.FileUrl))
            .Select(f => (f.FileName, f.FileUrl))
            .ToList() ?? new List<(string, string)>();
    }

    private Border CreateDocumentAttachmentItem(string fileName, string fileUrl)
    {
        var border = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Stroke = Color.FromArgb("#2d1f5e"),
            StrokeThickness = 1.5,
            Padding = new Thickness(14, 12),
            Margin = new Thickness(0)
        };

        // Enhanced gradient background matching purple theme
        border.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#1a1040"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#140c2e"), Offset = 1.0f }
            }
        };

        // Enhanced shadow
        border.Shadow = new Shadow
        {
            Brush = Colors.Black,
            Offset = new Point(0, 3),
            Radius = 10,
            Opacity = 0.4f
        };

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto }
            },
            ColumnSpacing = 12
        };

        // File icon and name
        var fileLabel = new Label
        {
            Text = $"?? {fileName}",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#e0e7ff"),
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation
        };
        Grid.SetColumn(fileLabel, 0);

        // Download button with premium styling
        var downloadButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 0,
            Padding = new Thickness(12, 8),
            HorizontalOptions = LayoutOptions.End
        };

        downloadButton.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#206366f1"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#304f46e5"), Offset = 1.0f }
            }
        };

        downloadButton.Shadow = new Shadow
        {
            Brush = Color.FromArgb("#6366f1"),
            Offset = new Point(0, 3),
            Radius = 8,
            Opacity = 0.4f
        };

        // Download icon using Path (like the image download button)
        var downloadIcon = new Microsoft.Maui.Controls.Shapes.Path
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString("M 12 7 L 12 15 M 9 12 L 12 15 L 15 12 M 8 17 L 16 17"),
            Stroke = Colors.White,
            StrokeThickness = 2,
            StrokeLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Aspect = Stretch.Uniform,
            HeightRequest = 14,
            WidthRequest = 14
        };
        
        downloadButton.Content = downloadIcon;

        var tapGesture = new TapGestureRecognizer();
        tapGesture.Tapped += async (s, e) => await DownloadDocument(fileName, fileUrl, downloadButton);
        downloadButton.GestureRecognizers.Add(tapGesture);

        Grid.SetColumn(downloadButton, 1);
        grid.Children.Add(fileLabel);
        grid.Children.Add(downloadButton);
        border.Content = grid;

        return border;
    }

    private async Task DownloadDocument(string fileName, string fileUrl, Border downloadButton)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Downloading document: {fileName}");
            
            // Show loading state
            SetDownloadButtonLoadingState(downloadButton, true);

            // Resolve SAS token for private blob storage URLs before downloading
            var resolvedFileUrl = await ImageUrlResolver.ResolveAsync(fileUrl);

            // Download the file
            var fileBytes = await _downloadClient.GetByteArrayAsync(resolvedFileUrl);

            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Downloaded {fileBytes.Length} bytes");

            // Platform-specific file saving
            string savedPath = null;
            
#if ANDROID
            // Request permission and save to Downloads
            savedPath = await SaveToAndroidDownloads(fileName, fileBytes, downloadButton);
            if (savedPath == null) return; // Permission denied or error
            
#elif WINDOWS
            // Windows: Use file picker to let user choose location
            var savePicker = new Windows.Storage.Pickers.FileSavePicker();
            savePicker.SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.Downloads;
            savePicker.SuggestedFileName = fileName;
            
            // Get file extension
            var extension = System.IO.Path.GetExtension(fileName).ToLower();
            if (extension == ".pdf")
            {
                savePicker.FileTypeChoices.Add("PDF Document", new List<string>() { ".pdf" });
            }
            else if (extension == ".docx" || extension == ".doc")
            {
                savePicker.FileTypeChoices.Add("Word Document", new List<string>() { ".docx", ".doc" });
            }
            else
            {
                savePicker.FileTypeChoices.Add("All Files", new List<string>() { extension });
            }
            
            // Get the current window handle
            var hwnd = ((MauiWinUIWindow)Application.Current.Windows[0].Handler.PlatformView).WindowHandle;
            WinRT.Interop.InitializeWithWindow.Initialize(savePicker, hwnd);
            
            var file = await savePicker.PickSaveFileAsync();
            if (file != null)
            {
                await Windows.Storage.FileIO.WriteBytesAsync(file, fileBytes);
                savedPath = file.Path;
                await ToastService.ShowSuccessAsync($"Saved to {file.Name}");
            }
            else
            {
                // User cancelled
                SetDownloadButtonLoadingState(downloadButton, false);
                return;
            }
            
#elif IOS || MACCATALYST
            // iOS/Mac: Save to app's Documents folder and show Files app
            var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            savedPath = System.IO.Path.Combine(documentsPath, fileName);
            await File.WriteAllBytesAsync(savedPath, fileBytes);
            
            // Use Share sheet to let user save to Files app
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Save Document",
                File = new ShareFile(savedPath)
            });
            
            await ToastService.ShowSuccessAsync($"File ready to save: {fileName}");
#else
            // Fallback for other platforms - save to cache and use share
            var filePath = System.IO.Path.Combine(FileSystem.CacheDirectory, fileName);
            await File.WriteAllBytesAsync(filePath, documentBytes);
            
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Save Document",
                File = new ShareFile(filePath)
            });
            
            await ToastService.ShowSuccessAsync($"File ready: {fileName}");
#endif

            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Saved to: {savedPath}");
            
            // Show success checkmark animation
            await ShowSuccessCheckmark(downloadButton);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Error downloading document: {ex.Message}");
            await ToastService.ShowErrorAsync("Failed to download document. Please try again.");
        }
        finally
        {
            // Restore button state
            SetDownloadButtonLoadingState(downloadButton, false);
        }
    }

    private ControlTemplate? GetDocumentIconTemplate()
    {
        try
        {
            var resourceKey = DocumentType switch
            {
                "Warranty" => "WarrantyIconTemplate",
                "Contract" => "ContractIconTemplate",
                "Invoice" => "InvoiceIconTemplate",
                "Certificate" => "CertificateIconTemplate",
                "SimpleFileDocument" => "SimpleFileDocumentIconTemplate",
                "TemplatedDocument" => "TemplatedDocumentIconTemplate",
                _ => null
            };

            if (resourceKey != null && Application.Current?.Resources.TryGetValue(resourceKey, out var template) == true)
            {
                return template as ControlTemplate;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Error loading icon template: {ex.Message}");
        }

        return null;
    }

    private void PopulateSummary()
    {
        var container = SummaryContainer;
        container.Children.Clear();

        // Add document-specific fields based on type (NO IMAGE HERE - moved to bottom)
        switch (_originalDocument)
        {
            case Warranty warranty:
                AddSummaryField(container, _loc["Field_ProductName"], warranty.ProductName);
                if (!string.IsNullOrEmpty(warranty.SerialNumber))
                    AddSummaryField(container, _loc["Field_SerialNumber"], warranty.SerialNumber);
                AddSummaryField(container, _loc["Field_Category"], string.IsNullOrEmpty(warranty.Category) ? "" : _loc[$"Cat_{warranty.Category}"]);
                if (!string.IsNullOrEmpty(warranty.StoreName))
                    AddSummaryField(container, _loc["Field_StoreRetailer"], warranty.StoreName);
                AddSummaryField(container, _loc["Field_WarrantyStart"], warranty.WarrantyStart.ToString("dd.MM.yyyy"));
                AddSummaryField(container, _loc["Field_WarrantyEnd"], warranty.ExpirationDate.ToString("dd.MM.yyyy"));
                AddSummaryField(container, _loc["Field_Progress"], $"{warranty.Progress:F1}%");
                if (!string.IsNullOrEmpty(warranty.Notes))
                    AddSummaryField(container, _loc["Field_Notes"], warranty.Notes);
                break;

            case Contract contract:
                if (!string.IsNullOrEmpty(contract.ContractNumber))
                    AddSummaryField(container, _loc["Field_ContractNumber"], contract.ContractNumber);
                AddSummaryField(container, _loc["Field_ContractType"], contract.ContractType);
                if (!string.IsNullOrEmpty(contract.PartyA))
                    AddSummaryField(container, _loc["Field_PartyA"], contract.PartyA);
                if (!string.IsNullOrEmpty(contract.PartyB))
                    AddSummaryField(container, _loc["Field_PartyB"], contract.PartyB);
                AddSummaryField(container, _loc["Field_StartDate"], contract.StartDate.ToString("dd.MM.yyyy"));
                AddSummaryField(container, _loc["Field_EndDate"], contract.EndDate.ToString("dd.MM.yyyy"));
                if (contract.ContractValue.HasValue)
                    AddSummaryField(container, _loc["Field_Value"], $"{contract.ContractValue:N2} {contract.Currency ?? "USD"}");
                if (!string.IsNullOrEmpty(contract.Status))
                    AddSummaryField(container, _loc["Field_StatusField"], contract.Status);
                if (!string.IsNullOrEmpty(contract.Description))
                    AddSummaryField(container, _loc["Field_Description"], contract.Description);
                if (!string.IsNullOrEmpty(contract.Notes))
                    AddSummaryField(container, _loc["Field_Notes"], contract.Notes);
                break;

            case Invoice invoice:
                if (!string.IsNullOrEmpty(invoice.InvoiceNumber))
                    AddSummaryField(container, _loc["Field_InvoiceNumber"], invoice.InvoiceNumber);
                AddSummaryField(container, _loc["Field_Supplier"], invoice.SupplierName);
                if (!string.IsNullOrEmpty(invoice.CustomerName))
                    AddSummaryField(container, _loc["Field_Customer"], invoice.CustomerName);
                AddSummaryField(container, _loc["Field_IssueDate"], invoice.IssueDate.ToString("dd.MM.yyyy"));
                AddSummaryField(container, _loc["Field_DueDate"], invoice.DueDate.ToString("dd.MM.yyyy"));
                AddSummaryField(container, _loc["Field_TotalAmount"], $"{invoice.TotalAmount:N2} {invoice.Currency}");
                if (invoice.TaxAmount.HasValue)
                    AddSummaryField(container, _loc["Field_TaxAmount"], $"{invoice.TaxAmount:N2} {invoice.Currency}");
                if (!string.IsNullOrEmpty(invoice.Status))
                    AddSummaryField(container, _loc["Field_PaymentStatus"], invoice.Status);
                if (invoice.PaymentDate.HasValue)
                    AddSummaryField(container, _loc["Field_PaymentDate"], invoice.PaymentDate.Value.ToString("dd.MM.yyyy"));
                if (!string.IsNullOrEmpty(invoice.Description))
                    AddSummaryField(container, _loc["Field_Description"], invoice.Description);
                if (!string.IsNullOrEmpty(invoice.Notes))
                    AddSummaryField(container, _loc["Field_Notes"], invoice.Notes);
                break;

            case Certificate certificate:
                if (!string.IsNullOrEmpty(certificate.CertificateNumber))
                    AddSummaryField(container, _loc["Field_CertificateNumber"], certificate.CertificateNumber);
                AddSummaryField(container, _loc["Field_CertificateType"], certificate.CertificateType);
                if (!string.IsNullOrEmpty(certificate.HolderName))
                    AddSummaryField(container, _loc["Field_HolderName"], certificate.HolderName);
                AddSummaryField(container, _loc["Field_IssuingAuthority"], certificate.IssuingAuthority);
                AddSummaryField(container, _loc["Field_IssueDate"], certificate.IssueDate.ToString("dd.MM.yyyy"));
                AddSummaryField(container, _loc["Field_ExpirationDate"], certificate.ExpirationDate.ToString("dd.MM.yyyy"));
                if (!string.IsNullOrEmpty(certificate.Scope))
                    AddSummaryField(container, _loc["Field_Scope"], certificate.Scope);
                if (!string.IsNullOrEmpty(certificate.StandardReference))
                    AddSummaryField(container, _loc["Field_Standard"], certificate.StandardReference);
                if (!string.IsNullOrEmpty(certificate.Status))
                    AddSummaryField(container, _loc["Field_StatusField"], certificate.Status);
                if (!string.IsNullOrEmpty(certificate.Description))
                    AddSummaryField(container, _loc["Field_Description"], certificate.Description);
                if (!string.IsNullOrEmpty(certificate.Notes))
                    AddSummaryField(container, _loc["Field_Notes"], certificate.Notes);
                break;

            case TemplatedDocument templatedDoc:
                // Hide status/expiration since custom documents don't have these
                StatusExpirationGrid.IsVisible = false;

                AddSummaryField(container, _loc["Field_Template"], templatedDoc.TemplateName);
                AddSummaryField(container, _loc["Field_Created"], templatedDoc.CreatedAt.ToString("dd.MM.yyyy"));

                if (templatedDoc.FieldValues != null && templatedDoc.FieldValues.Count > 0)
                {
                    // Try to resolve field labels from the cached template
                    DocumentTemplate? template = null;
                    if (templatedDoc.TemplateId.HasValue)
                    {
                        template = TemplateRepository.Templates
                            .FirstOrDefault(t => t.Id == templatedDoc.TemplateId.Value);
                    }

                    int imageCount = 0, fileCount = 0;
                    foreach (var kvp in templatedDoc.FieldValues)
                    {
                        var fieldLabel = kvp.Key;
                        FieldType? fieldType = null;

                        // Resolve the Guid key to a human-readable label if we have the template
                        if (template != null && Guid.TryParse(kvp.Key, out var fieldId))
                        {
                            var field = template.Fields.FirstOrDefault(f => f.Id == fieldId);
                            if (field != null)
                            {
                                fieldLabel = field.FieldLabel;
                                fieldType = field.Type;
                            }
                        }

                        var fieldValue = kvp.Value?.ToString() ?? "N/A";

                        // When the template isn't cached, the key is a raw GUID — give it a
                        // friendlier fallback label based on what the URL suggests.
                        if (fieldLabel == kvp.Key && Guid.TryParse(kvp.Key, out _))
                        {
                            if (IsImageUrl(fieldValue))
                                fieldLabel = imageCount++ == 0 ? "Image" : $"Image {imageCount}";
                            else if (IsFileUrl(fieldValue))
                                fieldLabel = fileCount++ == 0 ? "File" : $"File {fileCount}";
                        }

                        // Check if this is an Image or File field and render accordingly.
                        // When fieldType is null (template not yet loaded into cache), fall back
                        // to heuristics based on the blob storage container name in the URL.
                        var isImageField = fieldType == FieldType.Image
                            || (fieldType == null && IsImageUrl(fieldValue));
                        var isFileField = fieldType == FieldType.File
                            || (fieldType == null && IsFileUrl(fieldValue));

                        if (isImageField && IsUrl(fieldValue))
                        {
                            AddImageSummaryField(container, fieldLabel, fieldValue);
                        }
                        else if (isFileField && IsUrl(fieldValue))
                        {
                            AddFileSummaryField(container, fieldLabel, fieldValue);
                        }
                        else
                        {
                            AddSummaryField(container, fieldLabel, fieldValue);
                        }
                    }
                }
                break;
        }
    }

    private void AddSummaryField(StackLayout container, string label, string value)
    {
        // Create enhanced card with better gradients
        var fieldCard = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            StrokeThickness = 1.5,
            Stroke = Color.FromArgb("#2d1f5e"),
            Padding = new Thickness(16, 14),
            Margin = new Thickness(0)
        };

        // Enhanced gradient background matching purple theme
        fieldCard.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#1a1040"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#140c2e"), Offset = 1.0f }
            }
        };

        // Enhanced shadow for more depth
        fieldCard.Shadow = new Shadow
        {
            Brush = Colors.Black,
            Offset = new Point(0, 3),
            Radius = 10,
            Opacity = 0.4f
        };

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = new GridLength(120) },
                new ColumnDefinition { Width = GridLength.Star }
            },
            RowSpacing = 4
        };

        var labelView = new Label
        {
            Text = label,
            FontSize = 11,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#94a3b8"),
            VerticalOptions = LayoutOptions.Start
        };

        var valueView = new Label
        {
            Text = value,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#e0e7ff"),
            LineBreakMode = LineBreakMode.WordWrap,
            VerticalOptions = LayoutOptions.Start,
            LineHeight = 1.3
        };

        grid.Add(labelView, 0, 0);
        grid.Add(valueView, 1, 0);

        fieldCard.Content = grid;
        container.Children.Add(fieldCard);
    }

    private static bool IsUrl(string value)
    {
        return !string.IsNullOrEmpty(value) &&
               (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
    }

    // Heuristic: blob images container or common image extensions
    private static bool IsImageUrl(string value) =>
        IsUrl(value) && (IsBlobStorageUrl(value) && value.Contains("/warrancy-images/", StringComparison.OrdinalIgnoreCase) ||
                         value.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                         value.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                         value.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                         value.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) ||
                         value.EndsWith(".webp", StringComparison.OrdinalIgnoreCase));

    // Heuristic: blob files container
    private static bool IsFileUrl(string value) =>
        IsUrl(value) && IsBlobStorageUrl(value) && value.Contains("/warrancy-files/", StringComparison.OrdinalIgnoreCase);

    private static bool IsBlobStorageUrl(string value) =>
        value.Contains(".blob.core.windows.net", StringComparison.OrdinalIgnoreCase);

    private void AddImageSummaryField(StackLayout container, string label, string imageUrl)
    {
        var fieldCard = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            StrokeThickness = 1.5,
            Stroke = Color.FromArgb("#2d1f5e"),
            Padding = new Thickness(16, 14),
            Margin = new Thickness(0)
        };

        fieldCard.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#1a1040"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#140c2e"), Offset = 1.0f }
            }
        };

        fieldCard.Shadow = new Shadow
        {
            Brush = Colors.Black,
            Offset = new Point(0, 3),
            Radius = 10,
            Opacity = 0.4f
        };

        var stack = new StackLayout { Spacing = 8 };

        stack.Children.Add(new Label
        {
            Text = label,
            FontSize = 11,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#94a3b8")
        });

        var imageBorder = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 0,
            HeightRequest = 180,
            BackgroundColor = Color.FromArgb("#0d0a1a")
        };

        var image = new Image
        {
            Source = imageUrl,
            Aspect = Aspect.AspectFit,
            HeightRequest = 180
        };

        imageBorder.Content = image;

        var tapGesture = new TapGestureRecognizer();
        tapGesture.Tapped += async (s, e) => await OpenImageFullscreen(imageUrl);
        imageBorder.GestureRecognizers.Add(tapGesture);

        stack.Children.Add(imageBorder);

        fieldCard.Content = stack;
        container.Children.Add(fieldCard);
    }

    private void AddFileSummaryField(StackLayout container, string label, string fileUrl)
    {
        var fieldCard = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            StrokeThickness = 1.5,
            Stroke = Color.FromArgb("#2d1f5e"),
            Padding = new Thickness(16, 14),
            Margin = new Thickness(0)
        };

        fieldCard.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#1a1040"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#140c2e"), Offset = 1.0f }
            }
        };

        fieldCard.Shadow = new Shadow
        {
            Brush = Colors.Black,
            Offset = new Point(0, 3),
            Radius = 10,
            Opacity = 0.4f
        };

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            },
            RowDefinitions = new RowDefinitionCollection
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto }
            },
            RowSpacing = 6,
            ColumnSpacing = 12
        };

        grid.Add(new Label
        {
            Text = label,
            FontSize = 11,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#94a3b8")
        }, 0, 0);

        // Extract file name from URL
        var fileName = "Attached file";
        try
        {
            fileName = System.IO.Path.GetFileName(new Uri(fileUrl).LocalPath);
            // Remove the GUID prefix if present (format: guid_filename)
            var underscoreIndex = fileName.IndexOf('_');
            if (underscoreIndex > 30)
                fileName = fileName[(underscoreIndex + 1)..];
        }
        catch { }

        grid.Add(new Label
        {
            Text = fileName,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#e0e7ff"),
            LineBreakMode = LineBreakMode.TailTruncation,
            VerticalOptions = LayoutOptions.Center
        }, 0, 1);

        // Download button
        var downloadButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 0,
            Padding = new Thickness(12, 8),
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center
        };

        downloadButton.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#206366f1"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#304f46e5"), Offset = 1.0f }
            }
        };

        var downloadIcon = new Microsoft.Maui.Controls.Shapes.Path
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString("M 12 7 L 12 15 M 9 12 L 12 15 L 15 12 M 8 17 L 16 17"),
            Stroke = Colors.White,
            StrokeThickness = 2,
            StrokeLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Aspect = Stretch.Uniform,
            HeightRequest = 14,
            WidthRequest = 14
        };

        downloadButton.Content = downloadIcon;

        var tapGesture = new TapGestureRecognizer();
        tapGesture.Tapped += async (s, e) => await DownloadDocument(fileName, fileUrl, downloadButton);
        downloadButton.GestureRecognizers.Add(tapGesture);

        Grid.SetRowSpan(downloadButton, 2);
        grid.Add(downloadButton, 1, 0);

        fieldCard.Content = grid;
        container.Children.Add(fieldCard);
    }

    private async Task OpenImageFullscreen(string imageUrl)
    {
        try
        {
            // Create fullscreen image modal
            var fullscreenPage = new ContentPage
            {
                BackgroundColor = Color.FromArgb("#ee000000") // Almost black
            };

            var grid = new Grid();
            
            // Background tap to close
            var bgTap = new TapGestureRecognizer();
            bgTap.Tapped += async (s, e) => await Navigation.PopModalAsync();
            grid.GestureRecognizers.Add(bgTap);

            // Resolve SAS URL before displaying (blob URLs require a token)
            var resolvedSource = await ImageUrlResolver.ResolveImageSourceAsync(imageUrl);

            // Pinch to zoom image
            var image = new Image
            {
                Source = resolvedSource ?? ImageSource.FromUri(new Uri(imageUrl)),
                Aspect = Aspect.AspectFit,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            };

            // Add pinch gesture for zoom
            var pinchGesture = new PinchGestureRecognizer();
            double startScale = 1;
            pinchGesture.PinchUpdated += (s, e) =>
            {
                if (e.Status == GestureStatus.Started)
                {
                    startScale = image.Scale;
                }
                else if (e.Status == GestureStatus.Running)
                {
                    var currentScale = startScale * e.Scale;
                    image.Scale = Math.Max(1, Math.Min(currentScale, 5)); // Limit between 1x and 5x
                }
            };
            image.GestureRecognizers.Add(pinchGesture);

            grid.Children.Add(image);

            // Close button matching DocumentDetailModal style
            var closeButton = new Border
            {
                WidthRequest = 40,
                HeightRequest = 40,
                StrokeShape = new RoundRectangle { CornerRadius = 20 },
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start,
                Margin = new Thickness(20),
                StrokeThickness = 2,
                Stroke = Color.FromArgb("#55ffffff")
            };

            closeButton.Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop { Color = Color.FromArgb("#30ffffff"), Offset = 0.0f },
                    new GradientStop { Color = Color.FromArgb("#20ffffff"), Offset = 1.0f }
                }
            };

            closeButton.Shadow = new Shadow
            {
                Brush = Colors.Black,
                Offset = new Point(0, 4),
                Radius = 14,
                Opacity = 0.5f
            };

            var closeTap = new TapGestureRecognizer();
            closeTap.Tapped += async (s, e) => await Navigation.PopModalAsync();
            closeButton.GestureRecognizers.Add(closeTap);

            // X icon using Path (fully qualified to avoid ambiguity with System.IO.Path)
            var closePath = new Microsoft.Maui.Controls.Shapes.Path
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

            closePath.Shadow = new Shadow
            {
                Brush = Colors.Black,
                Offset = new Point(0, 2),
                Radius = 4,
                Opacity = 0.6f
            };

            closeButton.Content = closePath;

            grid.Children.Add(closeButton);

            fullscreenPage.Content = grid;

            await Navigation.PushModalAsync(fullscreenPage, true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Error opening fullscreen image: {ex.Message}");
            await DisplayAlert("Error", "Failed to open image in fullscreen.", "OK");
        }
    }

    private async void OnDownloadImageTapped(object sender, TappedEventArgs e)
    {
        // DownloadButton was removed from XAML; downloads are handled per image card.
    }

    private async Task DownloadImage(string imageUrl, Border downloadButton)
    {
        try
        {
            SetDownloadButtonLoadingState(downloadButton, true);

            // Resolve SAS token for private blob storage URLs before downloading
            var resolvedImageUrl = await ImageUrlResolver.ResolveAsync(imageUrl);

            var imageBytes = await _downloadClient.GetByteArrayAsync(resolvedImageUrl);

            var fileName = System.IO.Path.GetFileName(new Uri(resolvedImageUrl).LocalPath);
            if (string.IsNullOrEmpty(fileName) || !fileName.Contains('.'))
                fileName = $"document_image_{DateTime.Now:yyyyMMdd_HHmmss}.jpg";

            string savedPath = null;

#if ANDROID
            savedPath = await SaveToAndroidDownloads(fileName, imageBytes, downloadButton, isImage: true);
            if (savedPath == null) return;

#elif WINDOWS
            var savePicker = new Windows.Storage.Pickers.FileSavePicker();
            savePicker.SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.Downloads;
            savePicker.SuggestedFileName = fileName;
            var extension = System.IO.Path.GetExtension(fileName).ToLower();
            if (extension == ".jpg" || extension == ".jpeg")
                savePicker.FileTypeChoices.Add("JPEG Image", new List<string>() { ".jpg", ".jpeg" });
            else if (extension == ".png")
                savePicker.FileTypeChoices.Add("PNG Image", new List<string>() { ".png" });
            else
                savePicker.FileTypeChoices.Add("Image", new List<string>() { extension });
            var hwnd = ((MauiWinUIWindow)Application.Current.Windows[0].Handler.PlatformView).WindowHandle;
            WinRT.Interop.InitializeWithWindow.Initialize(savePicker, hwnd);
            var file = await savePicker.PickSaveFileAsync();
            if (file != null)
            {
                await Windows.Storage.FileIO.WriteBytesAsync(file, imageBytes);
                savedPath = file.Path;
                await ToastService.ShowSuccessAsync($"Image saved to {file.Name}");
            }
            else
            {
                downloadButton.IsEnabled = true;
                downloadButton.Opacity = 1.0;
                return;
            }

#elif IOS || MACCATALYST
            var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            savedPath = System.IO.Path.Combine(documentsPath, fileName);
            await File.WriteAllBytesAsync(savedPath, imageBytes);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Save Image",
                File = new ShareFile(savedPath)
            });
            await ToastService.ShowSuccessAsync($"Image ready to save: {fileName}");
#else
            var filePath = System.IO.Path.Combine(FileSystem.CacheDirectory, fileName);
            await File.WriteAllBytesAsync(filePath, imageBytes);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Save Image",
                File = new ShareFile(filePath)
            });
            await ToastService.ShowSuccessAsync($"Image ready: {fileName}");
#endif

            await ShowSuccessCheckmark(downloadButton);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Error downloading image: {ex.Message}");
            SetDownloadButtonLoadingState(downloadButton, false);
            await ToastService.ShowErrorAsync("Failed to download image. Please try again.");
        }
    }

    private string? GetImageUrl()
    {
        return _originalDocument switch
        {
            Warranty warranty => warranty.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault()?.ImageUrl,
            Contract contract => contract.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault()?.ImageUrl,
            Invoice invoice => invoice.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault()?.ImageUrl,
            Certificate certificate => certificate.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault()?.ImageUrl,
            _ => null
        };
    }

    private void SetIconGradient(string documentType)
    {
        switch (documentType)
        {
            case "Warranty":
                // Matches WarrantyIconTemplate: #312e81 → #4338ca → #1e1b4b
                IconGradientStart = Color.FromArgb("#4338ca");
                IconGradientEnd = Color.FromArgb("#312e81");
                break;
            case "Contract":
                // Matches ContractIconTemplate: #3b0764 → #5b21b6 → #1e1b4b
                IconGradientStart = Color.FromArgb("#5b21b6");
                IconGradientEnd = Color.FromArgb("#3b0764");
                break;
            case "Invoice":
                // Matches InvoiceIconTemplate: #4c1d95 → #7c3aed → #2e1065
                IconGradientStart = Color.FromArgb("#7c3aed");
                IconGradientEnd = Color.FromArgb("#4c1d95");
                break;
            case "Certificate":
                // Matches CertificateIconTemplate: #5b21b6 → #8b5cf6 → #3b0764
                IconGradientStart = Color.FromArgb("#8b5cf6");
                IconGradientEnd = Color.FromArgb("#5b21b6");
                break;
            case "SimpleFileDocument":
                // Matches SimpleFileDocumentIconTemplate: #1e1b4b → #4338ca → #312e81
                IconGradientStart = Color.FromArgb("#6366f1");
                IconGradientEnd = Color.FromArgb("#312e81");
                break;
            case "TemplatedDocument":
                // Rich gold → deep purple for premium feel
                IconGradientStart = Color.FromArgb("#d4a843");
                IconGradientEnd = Color.FromArgb("#7a4f10");
                break;
            default:
                IconGradientStart = Color.FromArgb("#4b5563");
                IconGradientEnd = Color.FromArgb("#374151");
                break;
        }
    }

    private Color ResolveColor(string key, string fallbackHex)
    {
        if (Application.Current!.Resources.TryGetValue(key, out var value) && value is Color color)
            return color;
        return Color.FromArgb(fallbackHex);
    }

    private void UpdateStatusColors()
    {
        switch (Status.ToLower())
        {
            case "active":
                StatusGradientStart = ResolveColor("StatusActiveStart", "#34d399");
                StatusGradientEnd = ResolveColor("StatusActiveEnd", "#059669");
                StatusColor = ResolveColor("StatusActiveStart", "#34d399");
                StatusBackgroundColor = Color.FromArgb("#0d1f16");
                break;
            case "expiring":
            case "due soon":
                StatusGradientStart = ResolveColor("StatusExpiringStart", "#fb923c");
                StatusGradientEnd = ResolveColor("StatusExpiringEnd", "#ea580c");
                StatusColor = ResolveColor("StatusExpiringStart", "#fb923c");
                StatusBackgroundColor = Color.FromArgb("#1f1402");
                break;
            case "expired":
            case "overdue":
                StatusGradientStart = ResolveColor("StatusExpiredStart", "#f87171");
                StatusGradientEnd = ResolveColor("StatusExpiredEnd", "#dc2626");
                StatusColor = ResolveColor("StatusExpiredStart", "#f87171");
                StatusBackgroundColor = Color.FromArgb("#1f0a0a");
                break;
            default:
                StatusGradientStart = ResolveColor("Gray500", "#6b7280");
                StatusGradientEnd = ResolveColor("Gray600", "#4b5563");
                StatusColor = ResolveColor("Gray500", "#6b7280");
                StatusBackgroundColor = Color.FromArgb("#141b26");
                break;
        }
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        if (DetailBorder != null)
        {
            DetailBorder.TranslationY = 500;
            DetailBorder.Opacity = 0;
            DetailBorder.Scale = 0.95;
            
            await Task.WhenAll(
                DetailBorder.TranslateTo(0, 0, 400, Easing.CubicOut),
                DetailBorder.FadeTo(1, 350, Easing.CubicIn),
                DetailBorder.ScaleTo(1.0, 400, Easing.SpringOut)
            );
        }
    }

    private async void OnEditTapped(object sender, TappedEventArgs e)
    {
        // Build the edit page BEFORE closing the modal
        ContentPage? editPage = null;
        try
        {
            editPage = BuildEditPage();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Error building edit page: {ex.Message}");
            return;
        }
        
        if (editPage == null) return;

        // Get the parent navigation BEFORE popping (the modal's navigation proxy becomes
        // unreliable once the page is removed from the visual tree)
        var parentNav = GetParentNavigation();

        await CloseModalWithAnimation();

        if (parentNav != null)
        {
            try
            {
                await parentNav.PushAsync(editPage);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Error pushing edit page: {ex.Message}");
            }
        }
    }

    private ContentPage? BuildEditPage()
    {
        switch (_documentType)
        {
            case "Warranty":
                if (_originalDocument is Warranty warranty)
                    return new EditWarrantyPage(warranty, async (updated) =>
                        await WarrantyRepository.UpdateWarrantyAsync(updated));
                break;

            case "Contract":
                if (_originalDocument is Contract contract)
                    return new EditContractPage(contract, async (updated) =>
                        await ContractRepository.UpdateContractAsync(updated));
                break;

            case "Invoice":
                if (_originalDocument is Invoice invoice)
                    return new EditInvoicePage(invoice, async (updated) =>
                        await InvoiceRepository.UpdateInvoiceAsync(updated));
                break;

            case "Certificate":
                if (_originalDocument is Certificate certificate)
                    return new EditCertificatePage(certificate, async (updated) =>
                        await CertificateRepository.UpdateCertificateAsync(updated));
                break;

            case "SimpleFileDocument":
                if (_originalDocument is SimpleFileDocument fileDoc)
                    return new EditSimpleFilePage(fileDoc, async (updated) =>
                        await SimpleFileDocumentRepository.UpdateSimpleFileDocumentAsync(updated));
                break;

            case "TemplatedDocument":
                if (_originalDocument is TemplatedDocument templatedDoc)
                    return new EditTemplatedDocumentPage(templatedDoc, async (updated) =>
                        await TemplatedDocumentRepository.UpdateTemplatedDocumentAsync(updated));
                break;
        }
        return null;
    }

    private static INavigation? GetParentNavigation()
    {
        var mainPage = Application.Current?.MainPage;
        return mainPage switch
        {
            Shell shell => shell.Navigation,
            TabbedPage tabbedPage when tabbedPage.CurrentPage is NavigationPage np => np.Navigation,
            TabbedPage tabbedPage => tabbedPage.CurrentPage?.Navigation,
            NavigationPage navPage => navPage.Navigation,
            _ => mainPage?.Navigation
        };
    }

    private async void OnCloseTapped(object sender, TappedEventArgs e)
    {
        await CloseModalWithAnimation();
    }

    private async void OnBackgroundTapped(object sender, TappedEventArgs e)
    {
        await CloseModalWithAnimation();
    }

    private async Task CloseModalWithAnimation()
    {
        if (DetailBorder != null)
        {
            await Task.WhenAll(
                DetailBorder.TranslateTo(0, 500, 350, Easing.CubicIn),
                DetailBorder.FadeTo(0, 300, Easing.CubicIn),
                DetailBorder.ScaleTo(0.95, 350, Easing.CubicIn)
            );
        }
        
        await Navigation.PopModalAsync(false);
    }

    public new event PropertyChangedEventHandler? PropertyChanged;

    protected new void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Shows a success checkmark animation on the download button
    /// </summary>
    private async Task ShowSuccessCheckmark(Border downloadButton)
    {
        if (downloadButton == null) return;

        try
        {
            // Create checkmark icon
            var checkmark = new Microsoft.Maui.Controls.Shapes.Path
            {
                Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString("M 6 12 L 10 16 L 18 8"),
                Stroke = Color.FromArgb("#10b981"), // Green color
                StrokeThickness = 2.5,
                StrokeLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Aspect = Stretch.Uniform,
                HeightRequest = 16,
                WidthRequest = 16,
                Scale = 0,
                Opacity = 0
            };

            // Change button background to green
            var originalBackground = downloadButton.Background;
            downloadButton.Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop { Color = Color.FromArgb("#2010b981"), Offset = 0.0f },
                    new GradientStop { Color = Color.FromArgb("#30059669"), Offset = 1.0f }
                }
            };

            downloadButton.Content = checkmark;

            // Animate checkmark appearing with bounce
            await Task.WhenAll(
                checkmark.ScaleTo(1.2, 200, Easing.SpringOut),
                checkmark.FadeTo(1, 200, Easing.CubicOut)
            );

            await checkmark.ScaleTo(1.0, 100, Easing.SpringIn);

            // Hold for a moment so user sees it
            await Task.Delay(1200);

            // Fade out checkmark
            await checkmark.FadeTo(0, 150, Easing.CubicIn);

            // Restore original background
            downloadButton.Background = originalBackground;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Error showing checkmark: {ex.Message}");
        }
    }

#if ANDROID
/// <summary>
/// Helper method to set download button loading state
/// </summary>
private void SetDownloadButtonLoadingState(Border downloadButton, bool isLoading)
{
    if (downloadButton == null) return;

    downloadButton.IsEnabled = !isLoading;
    downloadButton.Opacity = isLoading ? 0.6 : 1.0;

    if (isLoading)
    {
        downloadButton.Content = new ActivityIndicator
        {
            IsRunning = true,
            Color = Colors.White,
            HeightRequest = 14,
            WidthRequest = 14,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
    }
    else
    {
        downloadButton.Content = CreateDownloadIcon();
    }
}

/// <summary>
/// Creates a download icon Path element
/// </summary>
    private Microsoft.Maui.Controls.Shapes.Path CreateDownloadIcon()
    {
        return new Microsoft.Maui.Controls.Shapes.Path
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString("M 12 7 L 12 15 M 9 12 L 12 15 L 15 12 M 8 17 L 16 17"),
            Stroke = Colors.White,
            StrokeThickness = 2,
            StrokeLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Aspect = Stretch.Uniform,
            HeightRequest = 14,
            WidthRequest = 14
        };
    }

    /// <summary>
    /// Saves file to Android Downloads folder using MediaStore API or legacy method
    /// </summary>
    /// <param name="fileName">Name of the file to save</param>
    /// <param name="fileBytes">File content as byte array</param>
    /// <param name="downloadButton">Download button to restore on error</param>
    /// <param name="isImage">Whether the file is an image (for notification message)</param>
    /// <returns>Path where file was saved, or null if failed</returns>
    private async Task<string?> SaveToAndroidDownloads(string fileName, byte[] fileBytes, Border downloadButton, bool isImage = false)
    {
        // WRITE_EXTERNAL_STORAGE is required only on Android 9 and below; MediaStore API (API 29+) is self-permissioned
        if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.Q)
        {
            var status = await Permissions.RequestAsync<Permissions.StorageWrite>();
            if (status != PermissionStatus.Granted)
            {
                SetDownloadButtonLoadingState(downloadButton, false);
                await ToastService.ShowErrorAsync($"Storage permission is required to download {(isImage ? "images" : "files")}.");
                return null;
            }
        }

        string savedPath = null;
        var fileType = isImage ? "Image" : "File";

        // For Android 10+ (API 29+), use MediaStore API
        if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Q)
        {
            var contentResolver = Android.App.Application.Context.ContentResolver;
            var contentValues = new Android.Content.ContentValues();
            contentValues.Put(Android.Provider.MediaStore.IMediaColumns.DisplayName, fileName);
            contentValues.Put(Android.Provider.MediaStore.IMediaColumns.MimeType, GetMimeType(fileName));
            // Images go to Pictures so they appear in the Gallery app; other files go to Downloads
            Android.Net.Uri? collectionUri;
            if (isImage)
            {
                contentValues.Put(Android.Provider.MediaStore.IMediaColumns.RelativePath, Android.OS.Environment.DirectoryPictures);
                collectionUri = Android.Provider.MediaStore.Images.Media.ExternalContentUri;
            }
            else
            {
                contentValues.Put(Android.Provider.MediaStore.IMediaColumns.RelativePath, Android.OS.Environment.DirectoryDownloads);
                collectionUri = Android.Provider.MediaStore.Downloads.ExternalContentUri;
            }

            var uri = contentResolver.Insert(collectionUri, contentValues);
            if (uri != null)
            {
                using (var outputStream = contentResolver.OpenOutputStream(uri))
                {
                    if (outputStream != null)
                    {
                        outputStream.Write(fileBytes, 0, fileBytes.Length);
                        outputStream.Flush();
                    }
                }
                savedPath = uri.ToString();

                System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] {fileType} saved to: {savedPath} ({fileBytes.Length} bytes)");

                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await ToastService.ShowSuccessAsync(isImage
                            ? $"Image saved to Pictures/{fileName}"
                            : $"Downloaded to Downloads/{fileName}");
                });
            }
            else
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await ToastService.ShowErrorAsync($"Failed to save {(isImage ? "image" : "file")}.");
                });
                return null;
            }
        }
        else
        {
            // For Android 9 and below
            var downloadsPath = Android.OS.Environment.GetExternalStoragePublicDirectory(Android.OS.Environment.DirectoryDownloads).AbsolutePath;
            savedPath = System.IO.Path.Combine(downloadsPath, fileName);

            await File.WriteAllBytesAsync(savedPath, fileBytes);

            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] {fileType} saved to: {savedPath}");

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await ToastService.ShowSuccessAsync($"{(isImage ? "Image downloaded to" : "Downloaded to")} Downloads/{fileName}");
            });
        }

        return savedPath;
    }

    /// <summary>
    /// Gets MIME type for a file based on its extension
    /// </summary>
    private string GetMimeType(string fileName)
    {
        var extension = System.IO.Path.GetExtension(fileName).ToLower();
        return extension switch
        {
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".txt" => "text/plain",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => "application/octet-stream"
        };
    }
#else
    /// <summary>
    /// Helper method to set download button loading state (non-Android platforms)
    /// </summary>
    private void SetDownloadButtonLoadingState(Border downloadButton, bool isLoading)
    {
        if (downloadButton == null) return;

        downloadButton.IsEnabled = !isLoading;
        downloadButton.Opacity = isLoading ? 0.6 : 1.0;

        if (isLoading)
        {
            downloadButton.Content = new ActivityIndicator
            {
                IsRunning = true,
                Color = Colors.White,
                HeightRequest = 14,
                WidthRequest = 14,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
        }
        else
        {
            downloadButton.Content = CreateDownloadIcon();
        }
    }

    /// <summary>
    /// Creates a download icon Path element (non-Android platforms)
    /// </summary>
    private Microsoft.Maui.Controls.Shapes.Path CreateDownloadIcon()
    {
        return new Microsoft.Maui.Controls.Shapes.Path
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString("M 12 7 L 12 15 M 9 12 L 12 15 L 15 12 M 8 17 L 16 17"),
            Stroke = Colors.White,
            StrokeThickness = 2,
            StrokeLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Aspect = Stretch.Uniform,
            HeightRequest = 14,
            WidthRequest = 14
        };
    }
#endif
}
