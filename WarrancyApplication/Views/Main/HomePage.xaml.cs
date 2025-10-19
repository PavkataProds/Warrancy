using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Graphics;

namespace WarrancyApplication.Views.Main;

public partial class HomePage : ContentPage, INotifyPropertyChanged
{
    private readonly Guid _userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000");
    
    // Storage threshold for membership (in MB) - lowered for demo visibility
    private const double FREE_STORAGE_LIMIT_MB = 100;
    
    // Data collections
    private List<Warranty> _warranties = new();
    private List<Contract> _contracts = new();
    private List<Invoice> _invoices = new();
    private List<Certificate> _certificates = new();

    // UI properties
    private string _greetingMessage = "Good Morning!";
    private string _totalDocumentsCount = "0";
    private string _thisMonthCount = "0";
    private string _activeCount = "0";
    private string _expiredCount = "0";
    private string _storageSize = "0MB";
    
    // Document type counts
    private string _warrantiesCount = "0";
    private string _contractsCount = "0";
    private string _invoicesCount = "0";
    private string _certificatesCount = "0";
    
    // Chart drawable
    private DonutChartDrawable _chartDrawable;
    
    // Tab state
    private bool _isHistoryTabSelected = true;
    private bool _isExpiringTabSelected = false;
    private Color _historyTabBackground = Color.FromArgb("#30ffffff");
    private Color _expiringTabBackground = Colors.Transparent;
    private Color _historyTabTextColor = Colors.White;
    private Color _expiringTabTextColor = Color.FromArgb("#9ca3af");

    // Properties
    public string GreetingMessage
    {
        get => _greetingMessage;
        set => SetProperty(ref _greetingMessage, value);
    }

    public string TotalDocumentsCount
    {
        get => _totalDocumentsCount;
        set => SetProperty(ref _totalDocumentsCount, value);
    }

    public string ThisMonthCount
    {
        get => _thisMonthCount;
        set => SetProperty(ref _thisMonthCount, value);
    }

    public string ActiveCount
    {
        get => _activeCount;
        set => SetProperty(ref _activeCount, value);
    }

    public string ExpiredCount
    {
        get => _expiredCount;
        set => SetProperty(ref _expiredCount, value);
    }

    public string StorageSize
    {
        get => _storageSize;
        set => SetProperty(ref _storageSize, value);
    }

    // Document type count properties
    public string WarrantiesCount
    {
        get => _warrantiesCount;
        set => SetProperty(ref _warrantiesCount, value);
    }

    public string ContractsCount
    {
        get => _contractsCount;
        set => SetProperty(ref _contractsCount, value);
    }

    public string InvoicesCount
    {
        get => _invoicesCount;
        set => SetProperty(ref _invoicesCount, value);
    }

    public string CertificatesCount
    {
        get => _certificatesCount;
        set => SetProperty(ref _certificatesCount, value);
    }

    public DonutChartDrawable ChartDrawable
    {
        get => _chartDrawable;
        set => SetProperty(ref _chartDrawable, value);
    }

    // Tab properties
    public bool IsHistoryTabSelected
    {
        get => _isHistoryTabSelected;
        set => SetProperty(ref _isHistoryTabSelected, value);
    }

    public bool IsExpiringTabSelected
    {
        get => _isExpiringTabSelected;
        set => SetProperty(ref _isExpiringTabSelected, value);
    }

    public Color HistoryTabBackground
    {
        get => _historyTabBackground;
        set => SetProperty(ref _historyTabBackground, value);
    }

    public Color ExpiringTabBackground
    {
        get => _expiringTabBackground;
        set => SetProperty(ref _expiringTabBackground, value);
    }

    public Color HistoryTabTextColor
    {
        get => _historyTabTextColor;
        set => SetProperty(ref _historyTabTextColor, value);
    }

    public Color ExpiringTabTextColor
    {
        get => _expiringTabTextColor;
        set => SetProperty(ref _expiringTabTextColor, value);
    }

    public ObservableCollection<DocumentItem> RecentDocuments { get; set; } = new();
    public ObservableCollection<ExpiringDocumentItem> ExpiringDocuments { get; set; } = new();

    public HomePage()
    {
        InitializeComponent();
        _chartDrawable = new DonutChartDrawable();
        BindingContext = this;
        SetGreetingMessage();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDashboardData();
    }

    private void SetGreetingMessage()
    {
        var hour = DateTime.Now.Hour;
        var userName = "John"; // This would come from user settings/profile
        
        string greeting = hour switch
        {
            < 12 => "Good Morning",
            < 17 => "Good Afternoon",
            _ => "Good Evening"
        };
        
        GreetingMessage = $"{greeting}, {userName}!";
    }

    private async Task LoadDashboardData()
    {
        try
        {
            await Task.WhenAll(
                LoadWarranties(),
                LoadContracts(),
                LoadInvoices(),
                LoadCertificates()
            );

            UpdateStatistics();
            LoadRecentDocuments();
            LoadExpiringDocuments();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading dashboard data: {ex.Message}");
            await DisplayAlert("Error", "Failed to load dashboard data. Please check your connection.", "OK");
        }
    }

    private async Task LoadWarranties()
    {
        try
        {
            await WarrantyRepository.LoadUserWarrantiesAsync(_userId);
            _warranties = WarrantyRepository.Warranties.ToList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading warranties: {ex.Message}");
        }
    }

    private async Task LoadContracts()
    {
        try
        {
            await ContractRepository.LoadUserContractsAsync(_userId);
            _contracts = ContractRepository.Contracts.ToList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading contracts: {ex.Message}");
        }
    }

    private async Task LoadInvoices()
    {
        try
        {
            await InvoiceRepository.LoadUserInvoicesAsync(_userId);
            _invoices = InvoiceRepository.Invoices.ToList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading invoices: {ex.Message}");
        }
    }

    private async Task LoadCertificates()
    {
        try
        {
            await CertificateRepository.LoadUserCertificatesAsync(_userId);
            _certificates = CertificateRepository.Certificates.ToList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading certificates: {ex.Message}");
        }
    }

    private void UpdateStatistics()
    {
        var now = DateTime.Now;
        var oneMonthAgo = now.AddMonths(-1);

        // Document type counts (all documents)
        var warrantiesCount = _warranties.Count;
        var contractsCount = _contracts.Count;
        var invoicesCount = _invoices.Count;
        var certificatesCount = _certificates.Count;

        // Total documents
        var totalDocs = warrantiesCount + contractsCount + invoicesCount + certificatesCount;
        TotalDocumentsCount = totalDocs.ToString();

        // Created this month
        var thisMonthDocs = _warranties.Where(w => w.CreatedAt >= oneMonthAgo).Count() +
                           _contracts.Where(c => c.CreatedAt >= oneMonthAgo).Count() +
                           _invoices.Where(i => i.CreatedAt >= oneMonthAgo).Count() +
                           _certificates.Where(c => c.CreatedAt >= oneMonthAgo).Count();
        ThisMonthCount = thisMonthDocs.ToString();

        // Active documents (warranties and contracts with future expiry dates)
        var activeDocs = _warranties.Where(w => w.ExpirationDate >= now).Count() +
                        _contracts.Where(c => c.EndDate >= now).Count();
        ActiveCount = activeDocs.ToString();

        // Expired documents
        var expiredDocs = _warranties.Where(w => w.ExpirationDate < now).Count() +
                         _contracts.Where(c => c.EndDate < now).Count();
        ExpiredCount = expiredDocs.ToString();

        // Calculate storage size (simulated - in a real app, you'd check actual file sizes)
        double totalSizeMB = CalculateStorageSize();
        StorageSize = FormatStorageSize(totalSizeMB);

        // Document type counts
        WarrantiesCount = warrantiesCount.ToString();
        ContractsCount = contractsCount.ToString();
        InvoicesCount = invoicesCount.ToString();
        CertificatesCount = certificatesCount.ToString();

        // Update donut chart
        ChartDrawable.UpdateData(warrantiesCount, contractsCount, invoicesCount, certificatesCount);
        DonutChart?.Invalidate();
    }

    private double CalculateStorageSize()
    {
        // Simulated storage calculation
        // In a real app, you would:
        // 1. Get actual file sizes from Elements (ImageElement, etc.)
        // 2. Sum up all attached files/images
        // For now, we'll estimate: ~2MB per document with attachments, 0.1MB without
        
        var documentsWithAttachments = _warranties.Count(w => w.Elements.Any()) +
                                      _contracts.Count(c => c.Elements.Any()) +
                                      _invoices.Count(i => i.Elements.Any()) +
                                      _certificates.Count(c => c.Elements.Any());
        
        var documentsWithoutAttachments = _warranties.Count(w => !w.Elements.Any()) +
                                         _contracts.Count(c => !c.Elements.Any()) +
                                         _invoices.Count(i => !i.Elements.Any()) +
                                         _certificates.Count(c => !c.Elements.Any());
        
        return (documentsWithAttachments * 2.0) + (documentsWithoutAttachments * 0.1);
    }

    private string FormatStorageSize(double sizeMB)
    {
        if (sizeMB < 1)
        {
            return $"{(int)(sizeMB * 1024)}KB";
        }
        else if (sizeMB < 1024)
        {
            return $"{(int)sizeMB}MB";
        }
        else
        {
            return $"{(sizeMB / 1024):F1}GB";
        }
    }

    private void LoadRecentDocuments()
    {
        RecentDocuments.Clear();
        var recentItems = new List<DocumentItem>();

        // Recent warranties
        foreach (var warranty in _warranties.OrderByDescending(w => w.CreatedAt).Take(5))
        {
            recentItems.Add(new DocumentItem
            {
                Icon = "???",
                Title = warranty.ProductName,
                Subtitle = "Warranty",
                Date = GetTimeAgo(warranty.CreatedAt)
            });
        }

        // Recent contracts
        foreach (var contract in _contracts.OrderByDescending(c => c.CreatedAt).Take(3))
        {
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = contract.ContractNumber,
                Subtitle = "Contract",
                Date = GetTimeAgo(contract.CreatedAt)
            });
        }

        // Recent invoices
        foreach (var invoice in _invoices.OrderByDescending(i => i.CreatedAt).Take(3))
        {
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = invoice.InvoiceNumber,
                Subtitle = "Invoice",
                Date = GetTimeAgo(invoice.CreatedAt)
            });
        }

        // Recent certificates
        foreach (var certificate in _certificates.OrderByDescending(c => c.CreatedAt).Take(3))
        {
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = certificate.CertificateNumber,
                Subtitle = "Certificate",
                Date = GetTimeAgo(certificate.CreatedAt)
            });
        }

        // Add sorted by date
        foreach (var item in recentItems.OrderByDescending(i => i.Date).Take(10))
        {
            RecentDocuments.Add(item);
        }
    }

    private void LoadExpiringDocuments()
    {
        ExpiringDocuments.Clear();
        var now = DateTime.Now;
        var thirtyDaysFromNow = now.AddDays(30);

        // Expiring warranties
        var expiringWarranties = _warranties
            .Where(w => w.ExpirationDate > now && w.ExpirationDate <= thirtyDaysFromNow)
            .OrderBy(w => w.ExpirationDate)
            .Select(w => new ExpiringDocumentItem
            {
                Icon = "???",
                Title = w.ProductName,
                Subtitle = $"Expires on {w.ExpirationDate:MMM dd, yyyy}",
                DaysLeft = $"{(w.ExpirationDate - now).Days}d"
            });

        // Expiring contracts
        var expiringContracts = _contracts
            .Where(c => c.EndDate > now && c.EndDate <= thirtyDaysFromNow)
            .OrderBy(c => c.EndDate)
            .Select(c => new ExpiringDocumentItem
            {
                Icon = "??",
                Title = c.ContractNumber,
                Subtitle = $"Expires on {c.EndDate:MMM dd, yyyy}",
                DaysLeft = $"{(c.EndDate - now).Days}d"
            });

        foreach (var item in expiringWarranties.Concat(expiringContracts).Take(10))
        {
            ExpiringDocuments.Add(item);
        }
    }

    private string GetTimeAgo(DateTime date)
    {
        var timeSpan = DateTime.Now - date;
        
        if (timeSpan.Days > 0)
            return timeSpan.Days == 1 ? "1d ago" : $"{timeSpan.Days}d ago";
        if (timeSpan.Hours > 0)
            return timeSpan.Hours == 1 ? "1h ago" : $"{timeSpan.Hours}h ago";
        if (timeSpan.Minutes > 0)
            return timeSpan.Minutes == 1 ? "1m ago" : $"{timeSpan.Minutes}m ago";
        
        return "now";
    }

    // Tab handlers
    private void OnHistoryTabClicked(object sender, EventArgs e)
    {
        IsHistoryTabSelected = true;
        IsExpiringTabSelected = false;
        HistoryTabBackground = Color.FromArgb("#30ffffff");
        ExpiringTabBackground = Colors.Transparent;
        HistoryTabTextColor = Colors.White;
        ExpiringTabTextColor = Color.FromArgb("#9ca3af");
    }

    private void OnExpiringTabClicked(object sender, EventArgs e)
    {
        IsHistoryTabSelected = false;
        IsExpiringTabSelected = true;
        HistoryTabBackground = Colors.Transparent;
        ExpiringTabBackground = Color.FromArgb("#30ffffff");
        HistoryTabTextColor = Color.FromArgb("#9ca3af");
        ExpiringTabTextColor = Colors.White;
    }

    // Quick action handlers
    private async void OnAddDocumentClicked(object sender, EventArgs e)
    {
        try
        {
            var page = new Views.Shared.DocumentTypeSelectionPage(async () =>
            {
                await LoadDashboardData();
            });
            await Navigation.PushAsync(page);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Unable to open document selection: {ex.Message}", "OK");
        }
    }

    private async void OnScanDocumentClicked(object sender, EventArgs e)
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.Camera>();
            }

            if (status == PermissionStatus.Granted)
            {
                bool useCamera = await DisplayAlert("Document Scanner", 
                    "Choose how you'd like to add your document:", 
                    "Take Photo", "Choose from Gallery");
                
                if (useCamera)
                {
                    await TakePhotoAsync();
                }
                else
                {
                    await PickPhotoAsync();
                }
            }
            else
            {
                await DisplayAlert("Camera Permission", 
                    "Camera permission is required to scan documents. Please enable it in settings.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Unable to access camera: {ex.Message}", "OK");
        }
    }

    private async void OnTemplateClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Templates", "Template feature coming soon!", "OK");
    }

    private async Task TakePhotoAsync()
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
                await ProcessScannedDocument(result);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Unable to take photo: {ex.Message}", "OK");
        }
    }

    private async Task PickPhotoAsync()
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync();
            if (result != null)
            {
                await ProcessScannedDocument(result);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Unable to pick photo: {ex.Message}", "OK");
        }
    }

    private async Task ProcessScannedDocument(FileResult photo)
    {
        try
        {
            await DisplayAlert("Document Scanned", 
                $"Photo captured: {photo.FileName}\n\nPlease select the document type to continue.", "OK");
            
            var page = new Views.Shared.DocumentTypeSelectionPage(async () =>
            {
                await LoadDashboardData();
            });
            await Navigation.PushAsync(page);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Unable to process scanned document: {ex.Message}", "OK");
        }
    }

    // Statistics card handlers
    private async void OnThisMonthClicked(object sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync("//AllItems");
            var filterPage = new Views.Shared.FilterOptionsPage("Recent");
            await Navigation.PushAsync(filterPage);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to navigate: {ex.Message}", "OK");
        }
    }

    private async void OnActiveClicked(object sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync("//AllItems");
            var filterPage = new Views.Shared.FilterOptionsPage("Active");
            await Navigation.PushAsync(filterPage);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to navigate: {ex.Message}", "OK");
        }
    }

    private async void OnExpiredClicked(object sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync("//AllItems");
            var filterPage = new Views.Shared.FilterOptionsPage("Expired");
            await Navigation.PushAsync(filterPage);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to navigate: {ex.Message}", "OK");
        }
    }

    private async void OnStorageClicked(object sender, EventArgs e)
    {
        try
        {
            double totalSizeMB = CalculateStorageSize();
            double percentUsed = (totalSizeMB / FREE_STORAGE_LIMIT_MB) * 100;
            
            string message = $"You are using {FormatStorageSize(totalSizeMB)} of {FormatStorageSize(FREE_STORAGE_LIMIT_MB)} ({percentUsed:F1}%)";
            
            if (totalSizeMB >= FREE_STORAGE_LIMIT_MB)
            {
                message += "\n\n?? You've reached your storage limit! Consider upgrading to premium for unlimited storage.";
                
                bool upgrade = await DisplayAlert("Storage Full", message, "Upgrade", "Cancel");
                if (upgrade)
                {
                    // Navigate to premium/membership page
                    await DisplayAlert("Premium", "Premium membership feature coming soon!", "OK");
                }
            }
            else if (totalSizeMB >= FREE_STORAGE_LIMIT_MB * 0.8)
            {
                message += "\n\n?? You're approaching your storage limit. Consider upgrading to premium.";
                await DisplayAlert("Storage Usage", message, "OK");
            }
            else
            {
                await DisplayAlert("Storage Usage", message, "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Unable to check storage: {ex.Message}", "OK");
        }
    }

    // INotifyPropertyChanged implementation
    public new event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string propertyName = "")
    {
        if (EqualityComparer<T>.Default.Equals(backingStore, value))
            return false;

        backingStore = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected new void OnPropertyChanged([CallerMemberName] string propertyName = "")
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    // Public refresh method for external calls
    public async Task RefreshStatistics()
    {
        try
        {
            await LoadDashboardData();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error refreshing statistics: {ex.Message}");
        }
    }
}

// Donut Chart Drawable
public class DonutChartDrawable : IDrawable
{
    private int _warrantiesCount;
    private int _contractsCount;
    private int _invoicesCount;
    private int _certificatesCount;
    private int _total;

    public void UpdateData(int warranties, int contracts, int invoices, int certificates)
    {
        _warrantiesCount = warranties;
        _contractsCount = contracts;
        _invoicesCount = invoices;
        _certificatesCount = certificates;
        _total = warranties + contracts + invoices + certificates;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (_total == 0)
        {
            // Draw empty state circle
            canvas.StrokeColor = Color.FromArgb("#30ffffff");
            canvas.StrokeSize = 30;
            canvas.DrawCircle(dirtyRect.Center.X, dirtyRect.Center.Y, 70);
            return;
        }

        var centerX = dirtyRect.Center.X;
        var centerY = dirtyRect.Center.Y;
        var radius = 70f;
        var strokeWidth = 30f;

        // Calculate angles for each segment
        float startAngle = -90; // Start from top
        
        // Warranties segment (Accent - Blue)
        if (_warrantiesCount > 0)
        {
            var sweepAngle = (_warrantiesCount / (float)_total) * 360;
            DrawDonutSegment(canvas, centerX, centerY, radius, strokeWidth, startAngle, sweepAngle,
                Color.FromArgb("#667eea"), Color.FromArgb("#764ba2"));
            startAngle += sweepAngle;
        }

        // Contracts segment (Purple)
        if (_contractsCount > 0)
        {
            var sweepAngle = (_contractsCount / (float)_total) * 360;
            DrawDonutSegment(canvas, centerX, centerY, radius, strokeWidth, startAngle, sweepAngle,
                Color.FromArgb("#a855f7"), Color.FromArgb("#ec4899"));
            startAngle += sweepAngle;
        }

        // Invoices segment (Teal)
        if (_invoicesCount > 0)
        {
            var sweepAngle = (_invoicesCount / (float)_total) * 360;
            DrawDonutSegment(canvas, centerX, centerY, radius, strokeWidth, startAngle, sweepAngle,
                Color.FromArgb("#14b8a6"), Color.FromArgb("#06b6d4"));
            startAngle += sweepAngle;
        }

        // Certificates segment (Warning - Yellow/Orange)
        if (_certificatesCount > 0)
        {
            var sweepAngle = (_certificatesCount / (float)_total) * 360;
            DrawDonutSegment(canvas, centerX, centerY, radius, strokeWidth, startAngle, sweepAngle,
                Color.FromArgb("#f59e0b"), Color.FromArgb("#f97316"));
        }
    }

    private void DrawDonutSegment(ICanvas canvas, float centerX, float centerY, float radius, 
        float strokeWidth, float startAngle, float sweepAngle, Color color1, Color color2)
    {
        // For simplicity, we'll use solid color instead of gradient
        canvas.StrokeColor = color1;
        canvas.StrokeSize = strokeWidth;
        canvas.StrokeLineCap = LineCap.Round;
        
        var rect = new RectF(centerX - radius, centerY - radius, radius * 2, radius * 2);
        canvas.DrawArc(rect, startAngle, startAngle + sweepAngle, false, false);
    }
}

// Model classes for UI
public class DocumentItem
{
    public string Icon { get; set; } = "";
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string Date { get; set; } = "";
}

public class ExpiringDocumentItem
{
    public string Icon { get; set; } = "";
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string DaysLeft { get; set; } = "";
}