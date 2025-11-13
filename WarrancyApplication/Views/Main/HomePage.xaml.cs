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

// Donut Chart Drawable with 3D Effects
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
        float innerRadius = outerRadius * 0.6f;
        
        canvas.Antialias = true;
        
        if (_total == 0)
        {
            // Draw empty donut with 3D effect
            DrawEmptyDonut3D(canvas, centerX, centerY, outerRadius, innerRadius);
            return;
        }

        // Draw shadow first (bottom layer)
        DrawShadow(canvas, centerX, centerY, outerRadius);

        // Draw segments with 3D effects
        float startAngle = -90f; // Start at top
        
        // Warranties - Indigo Blue
        if (_warrantiesCount > 0)
        {
            float sweepAngle = (_warrantiesCount / (float)_total) * 360f;
            Draw3DSegment(canvas, centerX, centerY, outerRadius, innerRadius, startAngle, sweepAngle, 
                Color.FromArgb("#6366f1"), Color.FromArgb("#818cf8"), Color.FromArgb("#4c51bf"), "Warranties");
            startAngle += sweepAngle;
        }

        // Contracts - Deep Purple
        if (_contractsCount > 0)
        {
            float sweepAngle = (_contractsCount / (float)_total) * 360f;
            Draw3DSegment(canvas, centerX, centerY, outerRadius, innerRadius, startAngle, sweepAngle, 
                Color.FromArgb("#9333ea"), Color.FromArgb("#a855f7"), Color.FromArgb("#7c3aed"), "Contracts");
            startAngle += sweepAngle;
        }

        // Invoices - Indigo-Purple
        if (_invoicesCount > 0)
        {
            float sweepAngle = (_invoicesCount / (float)_total) * 360f;
            Draw3DSegment(canvas, centerX, centerY, outerRadius, innerRadius, startAngle, sweepAngle, 
                Color.FromArgb("#7c70ee"), Color.FromArgb("#9b8ff7"), Color.FromArgb("#6366f1"), "Invoices");
            startAngle += sweepAngle;
        }

        // Certificates - Light Lavender
        if (_certificatesCount > 0)
        {
            float sweepAngle = (_certificatesCount / (float)_total) * 360f;
            Draw3DSegment(canvas, centerX, centerY, outerRadius, innerRadius, startAngle, sweepAngle, 
                Color.FromArgb("#c4b5fd"), Color.FromArgb("#ddd6fe"), Color.FromArgb("#a78bfa"), "Certificates");
        }
        
        // Draw inner shadow for depth
        DrawInnerShadow(canvas, centerX, centerY, innerRadius);
        
        System.Diagnostics.Debug.WriteLine($"[DonutChart] Finished drawing all 3D segments");
    }

    private void DrawEmptyDonut3D(ICanvas canvas, float centerX, float centerY, float outerRadius, float innerRadius)
    {
        // Shadow
        canvas.FillColor = Color.FromArgb("#15000000");
        canvas.FillCircle(centerX + 3, centerY + 3, outerRadius);
        
        // Outer gradient
        canvas.FillColor = Color.FromArgb("#404f77");
        canvas.FillCircle(centerX, centerY, outerRadius);
        
        // Inner hole with shadow
        canvas.FillColor = Color.FromArgb("#1a1f2e");
        canvas.FillCircle(centerX, centerY, innerRadius);
        
        // Inner highlight
        canvas.FillColor = Color.FromArgb("#15ffffff");
        canvas.FillCircle(centerX - 2, centerY - 2, innerRadius * 0.8f);
    }

    private void DrawShadow(ICanvas canvas, float centerX, float centerY, float outerRadius)
    {
        // Soft shadow behind the donut
        canvas.FillColor = Color.FromArgb("#20000000");
        canvas.FillCircle(centerX + 4, centerY + 4, outerRadius);
    }

    private void DrawInnerShadow(ICanvas canvas, float centerX, float centerY, float innerRadius)
    {
        // Inner glow/shadow effect
        // (RadialGradient is not available here; use simple layered circles for the effect)
        
        // Create inner shadow effect
        canvas.FillColor = Color.FromArgb("#30000000");
        canvas.FillCircle(centerX, centerY, innerRadius + 2);
        
        canvas.FillColor = Color.FromArgb("#1a1f2e");
        canvas.FillCircle(centerX, centerY, innerRadius);
    }

    private void Draw3DSegment(ICanvas canvas, float centerX, float centerY, float outerRadius, float innerRadius, 
        float startAngle, float sweepAngle, Color baseColor, Color highlightColor, Color shadowColor, string label)
    {
        try
        {
            if (sweepAngle < 0.5f) return;
            
            int segments = Math.Max(15, (int)(sweepAngle / 2));
            float angleStep = sweepAngle / segments;
            
            // Draw shadow layer (slightly offset)
            DrawSegmentPath(canvas, centerX + 2, centerY + 2, outerRadius, innerRadius, 
                startAngle, sweepAngle, segments, angleStep, Color.FromArgb("#40000000"));
            
            // Draw base layer
            DrawSegmentPath(canvas, centerX, centerY, outerRadius, innerRadius, 
                startAngle, sweepAngle, segments, angleStep, baseColor);
            
            // Draw highlight on top portion (light source from top-left)
            float midAngle = startAngle + (sweepAngle / 2);
            float normalizedAngle = (midAngle + 360) % 360;
            
            // Segments facing top-left (315 degrees) get highlight
            if (normalizedAngle is > 270 or < 90)
            {
                DrawHighlight(canvas, centerX, centerY, outerRadius, innerRadius, 
                    startAngle, sweepAngle, segments, angleStep, highlightColor);
            }
            
            // Draw bevel/edge effect
            DrawBevel(canvas, centerX, centerY, outerRadius, innerRadius, 
                startAngle, sweepAngle, shadowColor, highlightColor);
            
            float percentage = (sweepAngle / 360f) * 100f;
            System.Diagnostics.Debug.WriteLine($"[DonutChart 3D] {label}: {sweepAngle:F1}° = {percentage:F1}%");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DonutChart] Error drawing 3D {label}: {ex.Message}");
        }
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

    private void DrawHighlight(ICanvas canvas, float centerX, float centerY, float outerRadius, float innerRadius,
        float startAngle, float sweepAngle, int segments, float angleStep, Color highlightColor)
    {
        // Draw a semi-transparent highlight on the outer edge
        float highlightRadius = outerRadius - (outerRadius - innerRadius) * 0.2f;
        
        var path = new PathF();
        
        float currentAngle = startAngle;
        float rad = currentAngle * (float)Math.PI / 180f;
        float x = centerX + highlightRadius * (float)Math.Cos(rad);
        float y = centerY + highlightRadius * (float)Math.Sin(rad);
        path.MoveTo(x, y);
        
        x = centerX + outerRadius * (float)Math.Cos(rad);
        y = centerY + outerRadius * (float)Math.Sin(rad);
        path.LineTo(x, y);
        
        for (int i = 1; i <= segments; i++)
        {
            currentAngle = startAngle + (i * angleStep);
            rad = currentAngle * (float)Math.PI / 180f;
            x = centerX + outerRadius * (float)Math.Cos(rad);
            y = centerY + outerRadius * (float)Math.Sin(rad);
            path.LineTo(x, y);
        }
        
        currentAngle = startAngle + sweepAngle;
        rad = currentAngle * (float)Math.PI / 180f;
        x = centerX + highlightRadius * (float)Math.Cos(rad);
        y = centerY + highlightRadius * (float)Math.Sin(rad);
        path.LineTo(x, y);
        
        for (int i = segments - 1; i >= 0; i--)
        {
            currentAngle = startAngle + (i * angleStep);
            rad = currentAngle * (float)Math.PI / 180f;
            x = centerX + highlightRadius * (float)Math.Cos(rad);
            y = centerY + highlightRadius * (float)Math.Sin(rad);
            path.LineTo(x, y);
        }
        
        path.Close();
        
        var transparentHighlight = Color.FromArgb($"#{(int)(255 * 0.3):X2}{highlightColor.ToHex().Substring(3)}");
        canvas.FillColor = transparentHighlight;
        canvas.FillPath(path);
    }

    private void DrawBevel(ICanvas canvas, float centerX, float centerY, float outerRadius, float innerRadius,
        float startAngle, float sweepAngle, Color shadowColor, Color highlightColor)
    {
        // Draw subtle bevel lines at segment edges
        float rad = startAngle * (float)Math.PI / 180f;
        
        // Left edge - shadow
        canvas.StrokeColor = Color.FromArgb("#30000000");
        canvas.StrokeSize = 1.5f;
        
        float x1 = centerX + innerRadius * (float)Math.Cos(rad);
        float y1 = centerY + innerRadius * (float)Math.Sin(rad);
        float x2 = centerX + outerRadius * (float)Math.Cos(rad);
        float y2 = centerY + outerRadius * (float)Math.Sin(rad);
        
        canvas.DrawLine(x1, y1, x2, y2);
        
        // Right edge - highlight
        rad = (startAngle + sweepAngle) * (float)Math.PI / 180f;
        canvas.StrokeColor = Color.FromArgb("#20ffffff");
        
        x1 = centerX + innerRadius * (float)Math.Cos(rad);
        y1 = centerY + innerRadius * (float)Math.Sin(rad);
        x2 = centerX + outerRadius * (float)Math.Cos(rad);
        y2 = centerY + outerRadius * (float)Math.Sin(rad);
        
        canvas.DrawLine(x1, y1, x2, y2);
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