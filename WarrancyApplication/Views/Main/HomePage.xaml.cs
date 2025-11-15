using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Graphics;
using System.Windows.Input;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Main;

public partial class HomePage : ContentPage, INotifyPropertyChanged
{
    private readonly AuthenticationService _authService = AuthenticationService.Instance;
    private Guid _userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000");
    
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
    private Color _historyTabBackground = Color.FromArgb("#3730a3"); // Indigo background
    private Color _expiringTabBackground = Colors.Transparent;
    private Color _historyTabTextColor = Color.FromArgb("#e0e7ff");
    private Color _expiringTabTextColor = Color.FromArgb("#64748b");
    private Color _historyIconBackground = Color.FromArgb("#4c51bf"); // Icon highlight
    private Color _expiringIconBackground = Colors.Transparent;

    // Refresh state
    private bool _isRefreshing;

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

    public Color HistoryIconBackground
    {
        get => _historyIconBackground;
        set => SetProperty(ref _historyIconBackground, value);
    }

    public Color ExpiringIconBackground
    {
        get => _expiringIconBackground;
        set => SetProperty(ref _expiringIconBackground, value);
    }

    public ObservableCollection<DocumentItem> RecentDocuments { get; set; } = new();
    public ObservableCollection<ExpiringDocumentItem> ExpiringDocuments { get; set; } = new();

    public bool IsRefreshing
    {
        get => _isRefreshing;
        set => SetProperty(ref _isRefreshing, value);
    }

    public ICommand RefreshCommand { get; }

    public HomePage()
    {
        InitializeComponent();
        _chartDrawable = new DonutChartDrawable();
        RefreshCommand = new Command(async () => await ExecuteRefreshCommand());
        BindingContext = this;
        InitializeUser();
        SetGreetingMessage();
    }

    private async void InitializeUser()
    {
        try
        {
            var userId = await _authService.GetUserIdAsync();
            if (userId.HasValue)
            {
                _userId = userId.Value;
                System.Diagnostics.Debug.WriteLine($"[HomePage] Using authenticated user ID: {_userId}");
            }
            
            // Update greeting with user's name
            await UpdateGreetingMessage();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Error initializing user: {ex.Message}");
        }
    }

    private async Task UpdateGreetingMessage()
    {
        try
        {
            var userName = await _authService.GetUserNameAsync();
            if (string.IsNullOrEmpty(userName))
            {
                userName = "User";
            }
            
            // Extract first name if full name is provided
            var firstName = userName.Split(' ')[0];
            
            var hour = DateTime.Now.Hour;
            string greeting = hour switch
            {
                < 12 => "Good Morning",
                < 17 => "Good Afternoon",
                _ => "Good Evening"
            };
            
            GreetingMessage = $"{greeting}, {firstName}!";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Error updating greeting: {ex.Message}");
            SetGreetingMessage(); // Fallback to default
        }
    }

    private void SetGreetingMessage()
    {
        var hour = DateTime.Now.Hour;
        var userName = "User"; // Fallback
        
        string greeting = hour switch
        {
            < 12 => "Good Morning",
            < 17 => "Good Afternoon",
            _ => "Good Evening"
        };
        
        GreetingMessage = $"{greeting}, {userName}!";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        System.Diagnostics.Debug.WriteLine("[HomePage] OnAppearing called - Loading dashboard data");
        
        // Refresh greeting message with latest user name from SecureStorage
        await UpdateGreetingMessage();
        
        await LoadDashboardData();
    }
    
    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        System.Diagnostics.Debug.WriteLine("[HomePage] OnNavigatedTo called - Refreshing dashboard");
        
        // Reload data whenever we navigate to this page
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await LoadDashboardData();
        });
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

        // Update donut chart - ensure this happens on the UI thread
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                ChartDrawable.UpdateData(warrantiesCount, contractsCount, invoicesCount, certificatesCount);
                DonutChart?.Invalidate();
                System.Diagnostics.Debug.WriteLine($"[HomePage] Chart updated with W:{warrantiesCount} C:{contractsCount} I:{invoicesCount} Cert:{certificatesCount}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[HomePage] Error updating chart: {ex.Message}");
            }
        });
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
            var imageElement = warranty.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
            recentItems.Add(new DocumentItem
            {
                Icon = "???",
                Title = warranty.ProductName,
                Subtitle = "Warranty",
                Date = GetTimeAgo(warranty.CreatedAt),
                ImageUrl = imageElement?.ImageUrl
            });
        }

        // Recent contracts
        foreach (var contract in _contracts.OrderByDescending(c => c.CreatedAt).Take(3))
        {
            var imageElement = contract.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = contract.ContractNumber,
                Subtitle = "Contract",
                Date = GetTimeAgo(contract.CreatedAt),
                ImageUrl = imageElement?.ImageUrl
            });
        }

        // Recent invoices
        foreach (var invoice in _invoices.OrderByDescending(i => i.CreatedAt).Take(3))
        {
            var imageElement = invoice.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = invoice.InvoiceNumber,
                Subtitle = "Invoice",
                Date = GetTimeAgo(invoice.CreatedAt),
                ImageUrl = imageElement?.ImageUrl
            });
        }

        // Recent certificates
        foreach (var certificate in _certificates.OrderByDescending(c => c.CreatedAt).Take(3))
        {
            var imageElement = certificate.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = certificate.CertificateNumber,
                Subtitle = "Certificate",
                Date = GetTimeAgo(certificate.CreatedAt),
                ImageUrl = imageElement?.ImageUrl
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
                DaysLeft = $"{(w.ExpirationDate - now).Days}d",
                ImageUrl = w.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault()?.ImageUrl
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
                DaysLeft = $"{(c.EndDate - now).Days}d",
                ImageUrl = c.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault()?.ImageUrl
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
        HistoryTabBackground = Color.FromArgb("#3730a3"); // Indigo
        ExpiringTabBackground = Colors.Transparent;
        HistoryTabTextColor = Color.FromArgb("#e0e7ff");
        ExpiringTabTextColor = Color.FromArgb("#64748b");
        HistoryIconBackground = Color.FromArgb("#4c51bf"); // Icon highlight
        ExpiringIconBackground = Colors.Transparent;
    }

    private void OnExpiringTabClicked(object sender, EventArgs e)
    {
        IsHistoryTabSelected = false;
        IsExpiringTabSelected = true;
        HistoryTabBackground = Colors.Transparent;
        ExpiringTabBackground = Color.FromArgb("#6b21a8"); // Purple
        HistoryTabTextColor = Color.FromArgb("#64748b");
        ExpiringTabTextColor = Color.FromArgb("#e9d5ff");
        HistoryIconBackground = Colors.Transparent;
        ExpiringIconBackground = Color.FromArgb("#4c51bf"); // Icon highlight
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

    private async Task ExecuteRefreshCommand()
    {
        try
        {
            IsRefreshing = true;
            
            // Update greeting message based on current time and user
            await UpdateGreetingMessage();
            
            // Reload all dashboard data
            await LoadDashboardData();
            
            // Optional: Show a brief success indicator
            // await DisplayAlert("Refreshed", "Dashboard updated successfully!", "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error refreshing dashboard: {ex.Message}");
            await DisplayAlert("Refresh Failed", "Unable to refresh dashboard. Please check your connection.", "OK");
        }
        finally
        {
            IsRefreshing = false;
        }
    }
}

// Donut Chart Drawable with Enhanced 3D Convex Effects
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
        
        System.Diagnostics.Debug.WriteLine($"[DonutChart] Data updated - Total: {_total}, W:{warranties}, C:{contracts}, I:{invoices}, Cert:{certificates}");
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        System.Diagnostics.Debug.WriteLine($"[DonutChart] Draw called - Size: {dirtyRect.Width}x{dirtyRect.Height}, Total: {_total}");
        
        if (dirtyRect.Width < 10 || dirtyRect.Height < 10)
        {
            System.Diagnostics.Debug.WriteLine("[DonutChart] Rect too small!");
            return;
        }
        
        float centerX = dirtyRect.Center.X;
        float centerY = dirtyRect.Center.Y;
        float outerRadius = Math.Min(dirtyRect.Width, dirtyRect.Height) / 2.3f;
        float innerRadius = outerRadius * 0.58f; // Slightly thicker for more convex effect
        
        canvas.Antialias = true;
        
        if (_total == 0)
        {
            DrawEmptyDonutConvex(canvas, centerX, centerY, outerRadius, innerRadius);
            return;
        }

        // Draw multiple shadow layers for depth
        DrawMultiLayerShadow(canvas, centerX, centerY, outerRadius);

        // Draw segments with enhanced 3D convex effects
        float startAngle = -90f; // Start at top
        
        // Warranties - Indigo Blue
        if (_warrantiesCount > 0)
        {
            float sweepAngle = (_warrantiesCount / (float)_total) * 360f;
            DrawConvexSegment(canvas, centerX, centerY, outerRadius, innerRadius, startAngle, sweepAngle, 
                Color.FromArgb("#4338ca"), Color.FromArgb("#5b21b6"), Color.FromArgb("#312e81"), 
                Color.FromArgb("#6366f1"), "Warranties");
            startAngle += sweepAngle;
        }

        // Contracts - Dark Purple
        if (_contractsCount > 0)
        {
            float sweepAngle = (_contractsCount / (float)_total) * 360f;
            DrawConvexSegment(canvas, centerX, centerY, outerRadius, innerRadius, startAngle, sweepAngle, 
                Color.FromArgb("#5b21b6"), Color.FromArgb("#6d28d9"), Color.FromArgb("#4c1d95"), 
                Color.FromArgb("#7c3aed"), "Contracts");
            startAngle += sweepAngle;
        }

        // Invoices - Vibrant Purple
        if (_invoicesCount > 0)
        {
            float sweepAngle = (_invoicesCount / (float)_total) * 360f;
            DrawConvexSegment(canvas, centerX, centerY, outerRadius, innerRadius, startAngle, sweepAngle, 
                Color.FromArgb("#7c3aed"), Color.FromArgb("#8b5cf6"), Color.FromArgb("#6d28d9"), 
                Color.FromArgb("#9333ea"), "Invoices");
            startAngle += sweepAngle;
        }

        // Certificates - Light Purple
        if (_certificatesCount > 0)
        {
            float sweepAngle = (_certificatesCount / (float)_total) * 360f;
            DrawConvexSegment(canvas, centerX, centerY, outerRadius, innerRadius, startAngle, sweepAngle, 
                Color.FromArgb("#8b5cf6"), Color.FromArgb("#9333ea"), Color.FromArgb("#7c3aed"), 
                Color.FromArgb("#a855f7"), "Certificates");
        }
        
        // Draw glossy inner hole with convex appearance
        DrawConvexInnerHole(canvas, centerX, centerY, innerRadius);
        
        // Add glossy overlay on top for premium look
        DrawGlossyOverlay(canvas, centerX, centerY, outerRadius, innerRadius);
        
        System.Diagnostics.Debug.WriteLine($"[DonutChart] Finished drawing all convex segments");
    }

    private void DrawEmptyDonutConvex(ICanvas canvas, float centerX, float centerY, float outerRadius, float innerRadius)
    {
        // Multi-layer shadow
        canvas.FillColor = Color.FromArgb("#25000000");
        canvas.FillCircle(centerX + 4, centerY + 4, outerRadius);
        canvas.FillColor = Color.FromArgb("#15000000");
        canvas.FillCircle(centerX + 2, centerY + 2, outerRadius);
        
        // Outer rim with gradient effect (simulated)
        canvas.FillColor = Color.FromArgb("#404f77");
        canvas.FillCircle(centerX, centerY, outerRadius);
        
        // Mid-layer for depth
        canvas.FillColor = Color.FromArgb("#353f66");
        canvas.FillCircle(centerX, centerY, outerRadius * 0.95f);
        
        // Inner hole with convex effect
        canvas.FillColor = Color.FromArgb("#1a1f2e");
        canvas.FillCircle(centerX, centerY, innerRadius);
        
        // Inner highlight (top-left light source)
        canvas.FillColor = Color.FromArgb("#25ffffff");
        canvas.FillCircle(centerX - 3, centerY - 3, innerRadius * 0.9f);
    }

    private void DrawMultiLayerShadow(ICanvas canvas, float centerX, float centerY, float outerRadius)
    {
        // Create depth with multiple shadow layers
        for (int i = 3; i >= 0; i--)
        {
            float opacity = 0.15f - (i * 0.03f);
            float offset = 5f - (i * 1.2f);
            canvas.FillColor = Color.FromArgb($"#{(int)(255 * opacity):X2}000000");
            canvas.FillCircle(centerX + offset, centerY + offset, outerRadius + (i * 0.5f));
        }
    }

    private void DrawConvexSegment(ICanvas canvas, float centerX, float centerY, float outerRadius, float innerRadius, 
        float startAngle, float sweepAngle, Color darkColor, Color baseColor, Color shadowColor, Color highlightColor, string label)
    {
        try
        {
            if (sweepAngle < 0.5f) return;
            
            int segments = Math.Max(20, (int)(sweepAngle / 2)); // More segments for smoother curves
            float angleStep = sweepAngle / segments;
            
            // Calculate lighting angle (simulate top-left light source at 315 degrees)
            float midAngle = startAngle + (sweepAngle / 2);
            float normalizedAngle = (midAngle + 360) % 360;
            float lightIntensity = CalculateLightIntensity(normalizedAngle);
            
            // Shadow layer (deeper offset for more convex look)
            DrawSegmentPath(canvas, centerX + 3, centerY + 3, outerRadius, innerRadius, 
                startAngle, sweepAngle, segments, angleStep, Color.FromArgb("#50000000"));
            
            // Dark base layer (for depth on bottom side)
            DrawSegmentPath(canvas, centerX + 1, centerY + 1, outerRadius * 0.99f, innerRadius * 1.01f, 
                startAngle, sweepAngle, segments, angleStep, shadowColor);
            
            // Main segment with gradient effect
            var segmentColor = InterpolateColor(darkColor, baseColor, lightIntensity);
            DrawSegmentPath(canvas, centerX, centerY, outerRadius, innerRadius, 
                startAngle, sweepAngle, segments, angleStep, segmentColor);
            
            // Convex highlight band on top edge (simulates curved surface)
            float highlightWidth = (outerRadius - innerRadius) * 0.35f;
            DrawConvexHighlight(canvas, centerX, centerY, outerRadius, outerRadius - highlightWidth, innerRadius + highlightWidth, innerRadius,
                startAngle, sweepAngle, segments, angleStep, highlightColor, lightIntensity);
            
            // Edge bevels for depth
            DrawEnhancedBevel(canvas, centerX, centerY, outerRadius, innerRadius, 
                startAngle, sweepAngle, shadowColor, highlightColor, lightIntensity);
            
            // Rim highlight (outer edge gloss)
            DrawRimGloss(canvas, centerX, centerY, outerRadius, 
                startAngle, sweepAngle, segments, angleStep, lightIntensity);
            
            float percentage = (sweepAngle / 360f) * 100f;
            System.Diagnostics.Debug.WriteLine($"[DonutChart Convex] {label}: {sweepAngle:F1}° = {percentage:F1}%, Light: {lightIntensity:F2}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DonutChart] Error drawing convex {label}: {ex.Message}");
        }
    }

    private float CalculateLightIntensity(float angle)
    {
        // Light source from top-left (315 degrees)
        // Maximum intensity at 315°, minimum at 135° (opposite)
        float lightAngle = 315f;
        float angleDiff = Math.Abs(angle - lightAngle);
        if (angleDiff > 180) angleDiff = 360 - angleDiff;
        
        // Normalize to 0-1, with 0 being opposite to light, 1 being directly facing light
        float intensity = 1f - (angleDiff / 180f);
        return Math.Max(0.3f, Math.Min(1f, intensity)); // Clamp between 0.3 and 1
    }

    private Color InterpolateColor(Color c1, Color c2, float factor)
    {
        // Interpolate between two colors based on factor (0-1)
        factor = Math.Max(0f, Math.Min(1f, factor));
        
        byte r = (byte)(c1.Red * 255 * (1 - factor) + c2.Red * 255 * factor);
        byte g = (byte)(c1.Green * 255 * (1 - factor) + c2.Green * 255 * factor);
        byte b = (byte)(c1.Blue * 255 * (1 - factor) + c2.Blue * 255 * factor);
        
        return Color.FromRgb(r, g, b);
    }

    private void DrawSegmentPath(ICanvas canvas, float centerX, float centerY, float outerRadius, float innerRadius,
        float startAngle, float sweepAngle, int segments, float angleStep, Color color)
    {
        var path = new PathF();
        
        // Start at inner radius
        float currentAngle = startAngle;
        float rad = currentAngle * (float)Math.PI / 180f;
        float x = centerX + innerRadius * (float)Math.Cos(rad);
        float y = centerY + innerRadius * (float)Math.Sin(rad);
        path.MoveTo(x, y);
        
        // Line to outer radius
        x = centerX + outerRadius * (float)Math.Cos(rad);
        y = centerY + outerRadius * (float)Math.Sin(rad);
        path.LineTo(x, y);
        
        // Outer arc
        for (int i = 1; i <= segments; i++)
        {
            currentAngle = startAngle + (i * angleStep);
            rad = currentAngle * (float)Math.PI / 180f;
            x = centerX + outerRadius * (float)Math.Cos(rad);
            y = centerY + outerRadius * (float)Math.Sin(rad);
            path.LineTo(x, y);
        }
        
        // Line to inner radius
        currentAngle = startAngle + sweepAngle;
        rad = currentAngle * (float)Math.PI / 180f;
        x = centerX + innerRadius * (float)Math.Cos(rad);
        y = centerY + innerRadius * (float)Math.Sin(rad);
        path.LineTo(x, y);
        
        // Inner arc (backwards)
        for (int i = segments - 1; i >= 0; i--)
        {
            currentAngle = startAngle + (i * angleStep);
            rad = currentAngle * (float)Math.PI / 180f;
            x = centerX + innerRadius * (float)Math.Cos(rad);
            y = centerY + innerRadius * (float)Math.Sin(rad);
            path.LineTo(x, y);
        }
        
        path.Close();
        
        canvas.FillColor = color;
        canvas.FillPath(path);
    }

    private void DrawConvexHighlight(ICanvas canvas, float centerX, float centerY, 
        float outerRadiusStart, float outerRadiusEnd, float innerRadiusStart, float innerRadiusEnd,
        float startAngle, float sweepAngle, int segments, float angleStep, Color highlightColor, float lightIntensity)
    {
        if (lightIntensity < 0.5f) return; // Only show highlight on lit portions
        
        var path = new PathF();
        
        float currentAngle = startAngle;
        float rad = currentAngle * (float)Math.PI / 180f;
        float x = centerX + innerRadiusStart * (float)Math.Cos(rad);
        float y = centerY + innerRadiusStart * (float)Math.Sin(rad);
        path.MoveTo(x, y);
        
        x = centerX + outerRadiusStart * (float)Math.Cos(rad);
        y = centerY + outerRadiusStart * (float)Math.Sin(rad);
        path.LineTo(x, y);
        
        for (int i = 1; i <= segments; i++)
        {
            currentAngle = startAngle + (i * angleStep);
            rad = currentAngle * (float)Math.PI / 180f;
            x = centerX + outerRadiusEnd * (float)Math.Cos(rad);
            y = centerY + outerRadiusEnd * (float)Math.Sin(rad);
            path.LineTo(x, y);
        }
        
        currentAngle = startAngle + sweepAngle;
        rad = currentAngle * (float)Math.PI / 180f;
        x = centerX + innerRadiusEnd * (float)Math.Cos(rad);
        y = centerY + innerRadiusEnd * (float)Math.Cos(rad);
        path.LineTo(x, y);
        
        for (int i = segments - 1; i >= 0; i--)
        {
            currentAngle = startAngle + (i * angleStep);
            rad = currentAngle * (float)Math.PI / 180f;
            x = centerX + innerRadiusStart * (float)Math.Cos(rad);
            y = centerY + innerRadiusStart * (float)Math.Sin(rad);
            path.LineTo(x, y);
        }
        
        path.Close();
        
        float alpha = 0.4f * lightIntensity;
        var transparentHighlight = Color.FromArgb($"#{(int)(255 * alpha):X2}{highlightColor.ToHex().Substring(3)}");
        canvas.FillColor = transparentHighlight;
        canvas.FillPath(path);
    }

    private void DrawEnhancedBevel(ICanvas canvas, float centerX, float centerY, float outerRadius, float innerRadius,
        float startAngle, float sweepAngle, Color shadowColor, Color highlightColor, float lightIntensity)
    {
        // Left edge
        float rad = startAngle * (float)Math.PI / 180f;
        float x1 = centerX + innerRadius * (float)Math.Cos(rad);
        float y1 = centerY + innerRadius * (float)Math.Sin(rad);
        float x2 = centerX + outerRadius * (float)Math.Cos(rad);
        float y2 = centerY + outerRadius * (float)Math.Sin(rad);
        
        canvas.StrokeSize = 2f;
        canvas.StrokeColor = Color.FromArgb($"#{(int)(255 * 0.4f):X2}000000");
        canvas.DrawLine(x1, y1, x2, y2);
        
        // Right edge
        rad = (startAngle + sweepAngle) * (float)Math.PI / 180f;
        x1 = centerX + innerRadius * (float)Math.Cos(rad);
        y1 = centerY + innerRadius * (float)Math.Cos(rad);
        x2 = centerX + outerRadius * (float)Math.Cos(rad);
        y2 = centerY + outerRadius * (float)Math.Sin(rad);
        
        canvas.StrokeColor = Color.FromArgb($"#{(int)(255 * 0.3f * lightIntensity):X2}ffffff");
        canvas.DrawLine(x1, y1, x2, y2);
    }

    private void DrawRimGloss(ICanvas canvas, float centerX, float centerY, float outerRadius,
        float startAngle, float sweepAngle, int segments, float angleStep, float lightIntensity)
    {
        if (lightIntensity < 0.6f) return;
        
        float glossRadius = outerRadius * 0.98f;
        var path = new PathF();
        
        float currentAngle = startAngle;
        float rad = currentAngle * (float)Math.PI / 180f;
        path.MoveTo(centerX + glossRadius * (float)Math.Cos(rad), 
                    centerY + glossRadius * (float)Math.Sin(rad));
        
        for (int i = 1; i <= segments; i++)
        {
            currentAngle = startAngle + (i * angleStep);
            rad = currentAngle * (float)Math.PI / 180f;
            path.LineTo(centerX + outerRadius * (float)Math.Cos(rad), 
                       centerY + outerRadius * (float)Math.Sin(rad));
        }
        
        canvas.StrokeSize = 3f;
        canvas.StrokeColor = Color.FromArgb($"#{(int)(255 * 0.25f * lightIntensity):X2}ffffff");
        canvas.DrawPath(path);
    }

    private void DrawConvexInnerHole(ICanvas canvas, float centerX, float centerY, float innerRadius)
    {
        // Create convex/raised appearance for inner hole
        
        // Outer shadow ring
        canvas.FillColor = Color.FromArgb("#40000000");
        canvas.FillCircle(centerX, centerY, innerRadius + 3);
        
        // Mid ring for depth
        canvas.FillColor = Color.FromArgb("#1a1f2e");
        canvas.FillCircle(centerX, centerY, innerRadius);
        
        // Inner raised highlight (top-left)
        canvas.FillColor = Color.FromArgb("#30ffffff");
        canvas.FillCircle(centerX - 4, centerY - 4, innerRadius * 0.85f);
        
        // Subtle rim highlight
        canvas.StrokeColor = Color.FromArgb("#20ffffff");
        canvas.StrokeSize = 2f;
        canvas.DrawCircle(centerX - 1, centerY - 1, innerRadius * 0.97f);
    }

    private void DrawGlossyOverlay(ICanvas canvas, float centerX, float centerY, float outerRadius, float innerRadius)
    {
        // Add glossy shine effect on top-left portion
        float glossRadius = outerRadius * 0.75f;
        
        canvas.FillColor = Color.FromArgb("#18ffffff");
        canvas.FillCircle(centerX - outerRadius * 0.2f, centerY - outerRadius * 0.2f, glossRadius);
        
        // Clip to donut shape would be ideal, but we'll approximate with a gradient effect
        canvas.FillColor = Color.FromArgb("#0a1f2e");
        canvas.FillCircle(centerX - outerRadius * 0.2f, centerY - outerRadius * 0.2f, innerRadius * 1.1f);
    }
}

// Model classes for UI
public class DocumentItem
{
    public string Icon { get; set; } = "";
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string Date { get; set; } = "";
    public string? ImageUrl { get; set; }
    public bool HasImage => !string.IsNullOrEmpty(ImageUrl);
}

public class ExpiringDocumentItem
{
    public string Icon { get; set; } = "";
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string DaysLeft { get; set; } = "";
    public string? ImageUrl { get; set; }
    public bool HasImage => !string.IsNullOrEmpty(ImageUrl);
}