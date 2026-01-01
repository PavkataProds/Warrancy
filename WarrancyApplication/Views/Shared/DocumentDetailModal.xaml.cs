using System.ComponentModel;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Shared;

public partial class DocumentDetailModal : ContentPage, INotifyPropertyChanged
{
    private readonly object _originalDocument;
    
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
        }
    }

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
        
        // Setup document type icon in upper left corner
        SetupDocumentTypeIcon();
        
        // Populate summary based on document type
        PopulateSummary();
        
        // Setup image section if image exists (at bottom)
        SetupImageSection();
        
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
                WidthRequest = 56,
                HeightRequest = 56,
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

    private void SetupImageSection()
    {
        var imageUrl = GetImageUrl();
        if (!string.IsNullOrEmpty(imageUrl))
        {
            var imageSection = ImageSection;
            var documentImage = DocumentImage;
            var documentImageBorder = DocumentImageBorder;
            
            if (imageSection != null && documentImage != null && documentImageBorder != null)
            {
                // Show image section
                imageSection.IsVisible = true;
                
                // Set image source
                documentImage.Source = imageUrl;
                
                // Make image clickable for fullscreen
                var tapGesture = new TapGestureRecognizer();
                tapGesture.Tapped += async (s, e) => await OpenImageFullscreen(imageUrl);
                documentImageBorder.GestureRecognizers.Add(tapGesture);
            }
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
                AddSummaryField(container, "Product Name", warranty.ProductName);
                AddSummaryField(container, "Serial Number", warranty.SerialNumber ?? "N/A");
                AddSummaryField(container, "Category", warranty.Category);
                AddSummaryField(container, "Warranty Start", warranty.WarrantyStart.ToString("MMM dd, yyyy"));
                AddSummaryField(container, "Warranty End", warranty.ExpirationDate.ToString("MMM dd, yyyy"));
                AddSummaryField(container, "Progress", $"{warranty.Progress:F1}%");
                break;

            case Contract contract:
                AddSummaryField(container, "Contract Number", contract.ContractNumber);
                AddSummaryField(container, "Contract Type", contract.ContractType);
                AddSummaryField(container, "Party A", contract.PartyA);
                AddSummaryField(container, "Party B", contract.PartyB);
                AddSummaryField(container, "Start Date", contract.StartDate.ToString("MMM dd, yyyy"));
                AddSummaryField(container, "End Date", contract.EndDate.ToString("MMM dd, yyyy"));
                if (contract.ContractValue.HasValue)
                    AddSummaryField(container, "Value", $"{contract.ContractValue:N2} {contract.Currency ?? "USD"}");
                if (!string.IsNullOrEmpty(contract.Status))
                    AddSummaryField(container, "Status", contract.Status);
                if (!string.IsNullOrEmpty(contract.Description))
                    AddSummaryField(container, "Description", contract.Description);
                break;

            case Invoice invoice:
                AddSummaryField(container, "Invoice Number", invoice.InvoiceNumber);
                AddSummaryField(container, "Supplier", invoice.SupplierName);
                AddSummaryField(container, "Customer", invoice.CustomerName);
                AddSummaryField(container, "Issue Date", invoice.IssueDate.ToString("MMM dd, yyyy"));
                AddSummaryField(container, "Due Date", invoice.DueDate.ToString("MMM dd, yyyy"));
                AddSummaryField(container, "Total Amount", $"{invoice.TotalAmount:N2} {invoice.Currency}");
                if (invoice.TaxAmount.HasValue)
                    AddSummaryField(container, "Tax Amount", $"{invoice.TaxAmount:N2} {invoice.Currency}");
                if (invoice.NetAmount.HasValue)
                    AddSummaryField(container, "Net Amount", $"{invoice.NetAmount:N2} {invoice.Currency}");
                if (!string.IsNullOrEmpty(invoice.Status))
                    AddSummaryField(container, "Payment Status", invoice.Status);
                if (invoice.PaymentDate.HasValue)
                    AddSummaryField(container, "Payment Date", invoice.PaymentDate.Value.ToString("MMM dd, yyyy"));
                if (!string.IsNullOrEmpty(invoice.Description))
                    AddSummaryField(container, "Description", invoice.Description);
                break;

            case Certificate certificate:
                AddSummaryField(container, "Certificate Number", certificate.CertificateNumber);
                AddSummaryField(container, "Certificate Type", certificate.CertificateType);
                AddSummaryField(container, "Holder Name", certificate.HolderName);
                AddSummaryField(container, "Issuing Authority", certificate.IssuingAuthority);
                AddSummaryField(container, "Issue Date", certificate.IssueDate.ToString("MMM dd, yyyy"));
                AddSummaryField(container, "Expiration Date", certificate.ExpirationDate.ToString("MMM dd, yyyy"));
                if (!string.IsNullOrEmpty(certificate.Scope))
                    AddSummaryField(container, "Scope", certificate.Scope);
                if (!string.IsNullOrEmpty(certificate.StandardReference))
                    AddSummaryField(container, "Standard", certificate.StandardReference);
                if (!string.IsNullOrEmpty(certificate.Status))
                    AddSummaryField(container, "Status", certificate.Status);
                if (!string.IsNullOrEmpty(certificate.Description))
                    AddSummaryField(container, "Description", certificate.Description);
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
            Stroke = Color.FromArgb("#3d4f6a"),
            Padding = new Thickness(16, 14),
            Margin = new Thickness(0)
        };

        // Enhanced gradient background for better depth
        fieldCard.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#2a3648"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#1f2a3a"), Offset = 1.0f }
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
            TextColor = Color.FromArgb("#7c8ba8"),
            VerticalOptions = LayoutOptions.Start
        };

        var valueView = new Label
        {
            Text = value,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#f0f4ff"),
            LineBreakMode = LineBreakMode.WordWrap,
            VerticalOptions = LayoutOptions.Start,
            LineHeight = 1.3
        };

        grid.Add(labelView, 0, 0);
        grid.Add(valueView, 1, 0);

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

            // Pinch to zoom image
            var image = new Image
            {
                Source = imageUrl,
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
        try
        {
            var imageUrl = GetImageUrl();
            if (string.IsNullOrEmpty(imageUrl))
            {
                await ToastService.ShowErrorAsync("No image available to download.");
                return;
            }

            // Show loading indicator
            var downloadButton = DownloadButton;
            if (downloadButton != null)
            {
                downloadButton.IsEnabled = false;
                downloadButton.Opacity = 0.6;
            }

            // Download the image
            using var httpClient = new HttpClient();
            var imageBytes = await httpClient.GetByteArrayAsync(imageUrl);

            // Get the file name from the URL or generate one
            var fileName = System.IO.Path.GetFileName(new Uri(imageUrl).LocalPath);
            if (string.IsNullOrEmpty(fileName) || !fileName.Contains('.'))
            {
                fileName = $"document_image_{DateTime.Now:yyyyMMdd_HHmmss}.jpg";
            }

            // Save the file using platform-specific file saving
            var filePath = System.IO.Path.Combine(FileSystem.CacheDirectory, fileName);
            await File.WriteAllBytesAsync(filePath, imageBytes);

            // Share/Save the file using MAUI's Share API
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Save Image",
                File = new ShareFile(filePath)
            });

            // Restore button state
            if (downloadButton != null)
            {
                downloadButton.IsEnabled = true;
                downloadButton.Opacity = 1.0;
            }

            await ToastService.ShowSuccessAsync("Image has been saved successfully!");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DocumentDetailModal] Error downloading image: {ex.Message}");
            
            // Restore button state
            var downloadButton = DownloadButton;
            if (downloadButton != null)
            {
                downloadButton.IsEnabled = true;
                downloadButton.Opacity = 1.0;
            }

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
        // Use colors from Colors.xaml
        switch (documentType)
        {
            case "Warranty":
                IconGradientStart = (Color)Application.Current!.Resources["WarrantyChartStart"];
                IconGradientEnd = (Color)Application.Current!.Resources["WarrantyChartEnd"];
                break;
            case "Contract":
                IconGradientStart = (Color)Application.Current!.Resources["ContractChartStart"];
                IconGradientEnd = (Color)Application.Current!.Resources["ContractChartEnd"];
                break;
            case "Invoice":
                IconGradientStart = (Color)Application.Current!.Resources["InvoiceChartStart"];
                IconGradientEnd = (Color)Application.Current!.Resources["InvoiceChartEnd"];
                break;
            case "Certificate":
                IconGradientStart = (Color)Application.Current!.Resources["CertificateChartStart"];
                IconGradientEnd = (Color)Application.Current!.Resources["CertificateChartEnd"];
                break;
            default:
                IconGradientStart = (Color)Application.Current!.Resources["Gray600"];
                IconGradientEnd = (Color)Application.Current!.Resources["Gray700"];
                break;
        }
    }

    private void UpdateStatusColors()
    {
        // Use colors from Colors.xaml
        switch (Status.ToLower())
        {
            case "active":
                StatusGradientStart = (Color)Application.Current!.Resources["StatusActiveStart"];
                StatusGradientEnd = (Color)Application.Current!.Resources["StatusActiveEnd"];
                StatusColor = (Color)Application.Current!.Resources["StatusActiveStart"];
                break;
            case "expiring":
            case "due soon":
                StatusGradientStart = (Color)Application.Current!.Resources["StatusExpiringStart"];
                StatusGradientEnd = (Color)Application.Current!.Resources["StatusExpiringEnd"];
                StatusColor = (Color)Application.Current!.Resources["StatusExpiringStart"];
                break;
            case "expired":
            case "overdue":
                StatusGradientStart = (Color)Application.Current!.Resources["StatusExpiredStart"];
                StatusGradientEnd = (Color)Application.Current!.Resources["StatusExpiredEnd"];
                StatusColor = (Color)Application.Current!.Resources["StatusExpiredStart"];
                break;
            default:
                StatusGradientStart = (Color)Application.Current!.Resources["Gray500"];
                StatusGradientEnd = (Color)Application.Current!.Resources["Gray600"];
                StatusColor = (Color)Application.Current!.Resources["Gray500"];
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
}
