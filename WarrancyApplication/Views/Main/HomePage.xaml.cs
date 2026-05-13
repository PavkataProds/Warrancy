using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Globalization;
using Microsoft.Maui.Graphics;
using System.Windows.Input;
using System.Diagnostics;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Add;
using WarrancyApplication.Helpers;

namespace WarrancyApplication.Views.Main;

public partial class HomePage : ContentPage, INotifyPropertyChanged
{
    private readonly AuthenticationService _authService = AuthenticationService.Instance;
    private readonly IServerHealthService _serverHealth = new ServerHealthService();
    private readonly DocumentScanApiClient _scanClient = new();
    private readonly SubscriptionApiClient _subscriptionClient = new();
#if IOS || MACCATALYST
    private UIKit.UIAlertController? _scanningAlert;
#endif
    private Guid _userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000");
    private static readonly HttpClient _imageClient = new HttpClient();

    private bool _isOutageVisible;
    private string _outageTitle = string.Empty;
    private string _outageMessage = string.Empty;
    
    // Storage threshold for membership (in MB) - lowered for demo visibility
    private const double FREE_STORAGE_LIMIT_MB = 100;
    private const int FREE_SCAN_LIMIT = 3;
    private const int FREE_DOCUMENT_LIMIT = 5;

    private string ScanCountKey => $"free_scan_count_{_userId}";
    private int GetUsedScanCount() => Preferences.Get(ScanCountKey, 0);
    private void IncrementScanCount() => Preferences.Set(ScanCountKey, GetUsedScanCount() + 1);

    private string AiConsentKey => $"ai_scan_consent_given_{_userId}";
    private bool HasAiConsent() => Preferences.Get(AiConsentKey, false);
    private void SetAiConsent() => Preferences.Set(AiConsentKey, true);

    // Data collections
    private List<Warranty> _warranties = new();
    private List<Contract> _contracts = new();
    private List<Invoice> _invoices = new();
    private List<Certificate> _certificates = new();
    private List<SimpleFileDocument> _fileDocuments = new();
    private List<WarrancyApplication.Models.Types.TemplatedDocument> _templatedDocuments = new();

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
    private string _filesCount = "0";
    private string _customCount = "0";
    
    // Chart drawable
    private DonutChartDrawable _chartDrawable;
    
    // Tab state
    private bool _isHistoryTabSelected = true;
    private bool _isExpiringTabSelected = false;
    private bool _hasExpiringDocuments = false;
    private Color _historyTabBackground = Color.FromArgb("#35295e"); // Glass purple selected
    private Color _expiringTabBackground = Colors.Transparent;
    private Color _historyTabTextColor = Color.FromArgb("#f0e6ff");
    private Color _expiringTabTextColor = Color.FromArgb("#7c3aed");
    private Color _historyIconBackground = Color.FromArgb("#7c3aed");
    private Color _expiringIconBackground = Colors.Transparent;
    private double _historyTabStrokeThickness = 1;
    private double _expiringTabStrokeThickness = 0;

    // Refresh state
    private bool _isRefreshing;
    
    // Flag to prevent multiple concurrent modal presentations
    private bool _isShowingModal = false;

    // Flag to track whether the initial data load from SplashScreen has been consumed
    private bool _hasLoadedInitialData = false;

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

    public string FilesCount
    {
        get => _filesCount;
        set => SetProperty(ref _filesCount, value);
    }

    public string CustomCount
    {
        get => _customCount;
        set => SetProperty(ref _customCount, value);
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

    public double HistoryTabStrokeThickness
    {
        get => _historyTabStrokeThickness;
        set => SetProperty(ref _historyTabStrokeThickness, value);
    }

    public double ExpiringTabStrokeThickness
    {
        get => _expiringTabStrokeThickness;
        set => SetProperty(ref _expiringTabStrokeThickness, value);
    }

    public RangeObservableCollection<DocumentItem> RecentDocuments { get; set; } = new();
    public RangeObservableCollection<ExpiringDocumentItem> ExpiringDocuments { get; set; } = new();

    public bool HasExpiringDocuments
    {
        get => _hasExpiringDocuments;
        set => SetProperty(ref _hasExpiringDocuments, value);
    }

    public bool IsRefreshing
    {
        get => _isRefreshing;
        set => SetProperty(ref _isRefreshing, value);
    }

    public bool IsOutageVisible
    {
        get => _isOutageVisible;
        set => SetProperty(ref _isOutageVisible, value);
    }

    public string OutageTitle
    {
        get => _outageTitle;
        set => SetProperty(ref _outageTitle, value);
    }

    public string OutageMessage
    {
        get => _outageMessage;
        set => SetProperty(ref _outageMessage, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand RetryCommand { get; }
    public ICommand OpenSettingsCommand { get; }

    public HomePage()
    {
        InitializeComponent();
        _chartDrawable = new DonutChartDrawable();
        RefreshCommand = new Command(async () => await ExecuteRefreshCommand());
        RetryCommand = new Command(async () => await ExecuteRetryCommand());
        OpenSettingsCommand = new Command(async () => await OpenDeviceSettingsAsync());
        BindingContext = this;
        
        // Set the chart drawable immediately
        ChartDrawable = _chartDrawable;

        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private readonly LocalizationService _loc = LocalizationService.Instance;

    private void ApplyLocalization()
    {
        TaglineLabel.Text = _loc["Home_Tagline"];
        AddBtnLabel.Text = _loc["Home_Add"];
        ScanBtnLabel.Text = _loc["Home_Scan"];
        CustomBtnLabel.Text = _loc["Home_Custom"];
        ExpiredLabel.Text = _loc["Home_Expired"];
        ActiveLabel.Text = _loc["Home_Active"];
        StorageLabel.Text = _loc["Home_Storage"];
        DocTypesLabel.Text = _loc["Home_DocTypes"];
        DocumentsCenterLabel.Text = _loc["Home_Documents"];
        LegendWarrantyLabel.Text = _loc["Home_Warranty"];
        LegendInvoiceLabel.Text = _loc["Home_Invoice"];
        LegendCustomLabel.Text = _loc["Home_Custom"];
        LegendCertLabel.Text = _loc["Home_Certificate"];
        LegendContractLabel.Text = _loc["Home_Contract"];
        LegendFileLabel.Text = _loc["Home_File"];
        RecentHistoryLabel.Text = _loc["Home_RecentHistory"];
        ExpiringSoonLabel.Text = _loc["Home_Expiring_Soon"];
        EmptyRecentLabel.Text = _loc["Home_EmptyRecent"];
        EmptyRecentMsgLabel.Text = _loc["Home_EmptyRecentMsg"];
        AllSetLabel.Text = _loc["Home_AllSet"];
        NoExpiringLabel.Text = _loc["Home_NoExpiring"];
        ScanningLabel.Text = _loc["Home_Scanning"];
        ScanningAILabel.Text = _loc["Home_ScanningAI"];
        RetryButton.Text = _loc["Misc_Retry"];
        OpenSettingsButton.Text = _loc["Alert_OpenSettings"];
    }

    private void SetOutageState(ConnectivityStatusHelper.OutageKind kind)
    {
        switch (kind)
        {
            case ConnectivityStatusHelper.OutageKind.NoInternet:
                OutageTitle = _loc["Error_NoInternet"];
                OutageMessage = _loc["Error_NoInternetMsg"];
                IsOutageVisible = true;
                break;
            case ConnectivityStatusHelper.OutageKind.ServerUnreachable:
                OutageTitle = _loc["Error_ServerUnavailable"];
                OutageMessage = _loc["Error_ServerUnavailableMsg"];
                IsOutageVisible = true;
                break;
            default:
                IsOutageVisible = false;
                OutageTitle = string.Empty;
                OutageMessage = string.Empty;
                break;
        }
    }

    private async Task ExecuteRetryCommand()
    {
        await ExecuteRefreshCommand();
    }

    private static Task OpenDeviceSettingsAsync()
    {
        try
        {
            AppInfo.ShowSettingsUI();
        }
        catch
        {
        }

        return Task.CompletedTask;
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
                < 12 => _loc["Home_Greeting_Morning"],
                < 17 => _loc["Home_Greeting_Afternoon"],
                _ => _loc["Home_Greeting_Evening"]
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
            < 12 => _loc["Home_Greeting_Morning"],
            < 17 => _loc["Home_Greeting_Afternoon"],
            _ => _loc["Home_Greeting_Evening"]
        };
        
        GreetingMessage = $"{greeting}, {userName}!";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_isShowingModal) return;
        System.Diagnostics.Debug.WriteLine("[HomePage] OnAppearing called - Loading dashboard data");
        
        // Ensure chart is ready before loading data
        if (DonutChart != null)
        {
            System.Diagnostics.Debug.WriteLine("[HomePage] DonutChart is ready");
        }
        else
        {
            System.Diagnostics.Debug.WriteLine("[HomePage] WARNING: DonutChart is NULL in OnAppearing!");
        }
        
        try
        {
            // Resolve the real user ID before loading any data
            var userId = await _authService.GetUserIdAsync();
            if (userId.HasValue)
            {
                _userId = userId.Value;
                System.Diagnostics.Debug.WriteLine($"[HomePage] Using authenticated user ID: {_userId}");
            }

            await UpdateGreetingMessage();

            // On first appearance after splash, the repositories are already populated.
            // Skip the expensive API round-trips and just render from cache.
            if (!_hasLoadedInitialData && RepositoriesHaveData())
            {
                System.Diagnostics.Debug.WriteLine("[HomePage] Using pre-loaded data from SplashScreen (skipping API calls)");
                _hasLoadedInitialData = true;
                UsePreloadedData();
            }
            else
            {
                await LoadDashboardData();
            }
            
            // Force chart refresh after data is loaded
            if (DonutChart != null)
            {
                DonutChart.Invalidate();
                System.Diagnostics.Debug.WriteLine("[HomePage] Chart invalidated for refresh");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Load error: {ex.Message}");
            // Don't show a popup for transient/non-critical errors;
            // the outage banner will cover real connectivity issues.
        }

    }
    
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
    }



    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        System.Diagnostics.Debug.WriteLine("[HomePage] OnNavigatedTo called - Refreshing dashboard");

        // Avoid running an unobserved background refresh that can race UI state (outage banner).
        // Rely on OnAppearing and user-initiated refresh instead.
    }

    private async Task LoadDashboardData()
    {
        try
        {
            if (!ConnectivityStatusHelper.IsInternetAvailable())
            {
                SetOutageState(ConnectivityStatusHelper.OutageKind.NoInternet);
                return;
            }

            // If internet is up but server is down, repositories may swallow exceptions and we'd never know.
            // Probe server health first to surface a deterministic "server unavailable" state.
            if (!await _serverHealth.IsServerReachableAsync())
            {
                SetOutageState(ConnectivityStatusHelper.OutageKind.ServerUnreachable);
                return;
            }

            // Server reachable: clear any previous outage banner
            await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(ConnectivityStatusHelper.OutageKind.None));

            // Load all data in parallel
            await Task.WhenAll(
                LoadWarranties(),
                LoadContracts(),
                LoadInvoices(),
                LoadCertificates(),
                LoadFileDocuments(),
                LoadTemplatedDocuments()
            );

            if (!ConnectivityStatusHelper.IsInternetAvailable())
            {
                SetOutageState(ConnectivityStatusHelper.OutageKind.NoInternet);
                return;
            }

            // Probe again after the load to catch mid-refresh outages.
            if (!await _serverHealth.IsServerReachableAsync())
            {
                SetOutageState(ConnectivityStatusHelper.OutageKind.ServerUnreachable);
                return;
            }

            // Update UI on main thread
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                try { await UpdateStatisticsAsync(); }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[HomePage] UpdateStatistics error: {ex.Message}"); }

                try { await LoadRecentDocuments(); }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[HomePage] LoadRecentDocuments error: {ex.Message}"); }

                try { await LoadExpiringDocuments(); }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[HomePage] LoadExpiringDocuments error: {ex.Message}"); }

                SetOutageState(ConnectivityStatusHelper.OutageKind.None);
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading dashboard data: {ex.Message}");

            var outageKind = ConnectivityStatusHelper.GetOutageKind(ex);
            await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(outageKind));

            // Only show the alert for real outage problems.
            // Non-network exceptions (e.g. race-condition on shared collections)
            // are logged but not surfaced to the user — the data is usually fine.
            if (outageKind != ConnectivityStatusHelper.OutageKind.None)
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    // outage banner already covers it; no extra alert needed
                });
            }
        }
    }

    /// <summary>
    /// Resolves a blob URL to a SAS URL, downloads the image bytes, and sets the ImageSource
    /// on the main thread. Fire-and-forget safe — exceptions are swallowed and logged.
    /// </summary>
    private static async Task LoadAndSetImageAsync(string imageUrl, Action<ImageSource> setSource)
    {
        try
        {
            var sasUrl = await ImageUrlResolver.ResolveAsync(imageUrl);
            var bytes = await _imageClient.GetByteArrayAsync(sasUrl);
            var captured = bytes;
            var source = ImageSource.FromStream(() => new MemoryStream(captured));
            MainThread.BeginInvokeOnMainThread(() => setSource(source));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Image load failed for {imageUrl}: {ex.Message}");
        }
    }

    /// <summary>
    /// Checks whether any static repository already contains data (populated by SplashScreen).
    /// </summary>
    private static bool RepositoriesHaveData()
    {
        return WarrantyRepository.Warranties.Count > 0
            || ContractRepository.Contracts.Count > 0
            || InvoiceRepository.Invoices.Count > 0
            || CertificateRepository.Certificates.Count > 0
            || SimpleFileDocumentRepository.FileDocuments.Count > 0
            || TemplatedDocumentRepository.TemplatedDocuments.Count > 0;
    }

    /// <summary>
    /// Reads data from the static repositories (already loaded by SplashScreen)
    /// and updates the dashboard UI without making any API calls.
    /// </summary>
    private async void UsePreloadedData()
    {
        _warranties = WarrantyRepository.Warranties.ToList();
        _contracts = ContractRepository.Contracts.ToList();
        _invoices = InvoiceRepository.Invoices.ToList();
        _certificates = CertificateRepository.Certificates.ToList();
        _fileDocuments = SimpleFileDocumentRepository.FileDocuments.ToList();
        _templatedDocuments = TemplatedDocumentRepository.TemplatedDocuments.ToList();

        SetOutageState(ConnectivityStatusHelper.OutageKind.None);

        try { await UpdateStatisticsAsync(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[HomePage] UpdateStatistics error: {ex.Message}"); }

        try { await LoadRecentDocuments(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[HomePage] LoadRecentDocuments error: {ex.Message}"); }

        try { await LoadExpiringDocuments(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[HomePage] LoadExpiringDocuments error: {ex.Message}"); }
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
            // Keep whatever was already in _warranties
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

    private async Task LoadFileDocuments()
    {
        try
        {
            await SimpleFileDocumentRepository.LoadUserFileDocumentsAsync(_userId);
            _fileDocuments = SimpleFileDocumentRepository.FileDocuments.ToList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading file documents: {ex.Message}");
        }
    }

    private async Task LoadTemplatedDocuments()
    {
        try
        {
            await TemplatedDocumentRepository.LoadUserTemplatedDocumentsAsync(_userId);
            _templatedDocuments = TemplatedDocumentRepository.TemplatedDocuments.ToList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading templated documents: {ex.Message}");
        }
    }

    private async Task UpdateStatisticsAsync()
    {
        var now = DateTime.Now;
        var oneMonthAgo = now.AddMonths(-1);

        // Document type counts (all documents)
        var warrantiesCount = _warranties.Count;
        var contractsCount = _contracts.Count;
        var invoicesCount = _invoices.Count;
        var certificatesCount = _certificates.Count;
        var fileDocumentsCount = _fileDocuments.Count;
        var templatedDocumentsCount = _templatedDocuments.Count;

        System.Diagnostics.Debug.WriteLine($"[HomePage] UpdateStatistics - W:{warrantiesCount} C:{contractsCount} I:{invoicesCount} Cert:{certificatesCount} Files:{fileDocumentsCount} Custom:{templatedDocumentsCount}");

        // Total documents
        var totalDocs = warrantiesCount + contractsCount + invoicesCount + certificatesCount + fileDocumentsCount + templatedDocumentsCount;
        TotalDocumentsCount = totalDocs.ToString();

        // Created this month
        var thisMonthDocs = _warranties.Where(w => w.CreatedAt >= oneMonthAgo).Count() +
                           _contracts.Where(c => c.CreatedAt >= oneMonthAgo).Count() +
                           _invoices.Where(i => i.CreatedAt >= oneMonthAgo).Count() +
                           _certificates.Where(c => c.CreatedAt >= oneMonthAgo).Count() +
                           _fileDocuments.Where(f => f.CreatedAt >= oneMonthAgo).Count() +
                           _templatedDocuments.Where(t => t.CreatedAt >= oneMonthAgo).Count();
        ThisMonthCount = thisMonthDocs.ToString();

        // Active documents (warranties and contracts with future expiry dates)
        var activeDocs = _warranties.Where(w => w.ExpirationDate >= now).Count() +
                        _contracts.Where(c => c.EndDate >= now).Count();
        ActiveCount = activeDocs.ToString();

        // Expired documents
        var expiredDocs = _warranties.Where(w => w.ExpirationDate < now).Count() +
                         _contracts.Where(c => c.EndDate < now).Count();
        ExpiredCount = expiredDocs.ToString();

        // Fetch real storage usage from backend
        double totalSizeMB = await CalculateStorageSizeAsync();
        StorageSize = FormatStorageSize(totalSizeMB);

        // Document type counts
        WarrantiesCount = warrantiesCount.ToString();
        ContractsCount = contractsCount.ToString();
        InvoicesCount = invoicesCount.ToString();
        CertificatesCount = certificatesCount.ToString();
        FilesCount = fileDocumentsCount.ToString();
        CustomCount = templatedDocumentsCount.ToString();
        var customCount = templatedDocumentsCount;

        // Update donut chart
        try
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Updating chart drawable");
            
            // Update data in existing drawable
            _chartDrawable.UpdateData(warrantiesCount, contractsCount, invoicesCount, certificatesCount, fileDocumentsCount, customCount);
            
            // Force the GraphicsView to redraw
            if (DonutChart != null)
            {
                DonutChart.Invalidate();
                System.Diagnostics.Debug.WriteLine($"[HomePage] Chart invalidated with data: W:{warrantiesCount} C:{contractsCount} I:{invoicesCount} Cert:{certificatesCount} F:{fileDocumentsCount} Cust:{customCount}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[HomePage] WARNING: DonutChart is NULL!");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Error updating chart: {ex.Message}");
        }
    }

    private Task LoadRecentDocuments()
    {
        var recentItems = new List<DocumentItem>();
        var now = DateTime.Now;

        // Recent warranties
        foreach (var warranty in _warranties.OrderByDescending(w => w.UpdatedAt > w.CreatedAt ? w.UpdatedAt : w.CreatedAt).Take(5))
        {
            var imageElement = warranty.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
            var activityDate = warranty.UpdatedAt > warranty.CreatedAt ? warranty.UpdatedAt : warranty.CreatedAt;
            if ((now - activityDate).TotalDays > 30) continue;
            var daysUntilExpiration = (warranty.ExpirationDate - now).Days;
            string status = daysUntilExpiration < 0 ? "Expired" : (daysUntilExpiration <= 30 ? "Expiring" : "Active");
            var isEdited = warranty.UpdatedAt > warranty.CreatedAt;
            
            recentItems.Add(new DocumentItem
            {
                Icon = "???",
                Title = warranty.ProductName,
                Subtitle = _loc["Doc_Warranty"],
                Date = GetTimeAgo(activityDate),
                SortDate = activityDate,
                IsEdited = isEdited,
                BadgeLabel = isEdited ? _loc["Home_Edited"] : _loc["Home_New"],
                BadgeBgColor = isEdited ? Color.FromArgb("#6b21a8") : Color.FromArgb("#6366f1"),
                BadgeTextColor = isEdited ? Color.FromArgb("#e9d5ff") : Color.FromArgb("#e0e7ff"),
                ImageUrl = imageElement?.ImageUrl,
                DocumentType = "Warranty",
                Status = status,
                ExpirationDate = warranty.ExpirationDate,
                OriginalDocument = warranty
            });
        }

        // Recent contracts
        foreach (var contract in _contracts.OrderByDescending(c => c.UpdatedAt > c.CreatedAt ? c.UpdatedAt : c.CreatedAt).Take(3))
        {
            var imageElement = contract.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
            var activityDate = contract.UpdatedAt > contract.CreatedAt ? contract.UpdatedAt : contract.CreatedAt;
            if ((now - activityDate).TotalDays > 30) continue;
            var daysUntilEnd = (contract.EndDate - now).Days;
            string status = daysUntilEnd < 0 ? "Expired" : (daysUntilEnd <= 30 ? "Expiring" : "Active");
            var isEdited = contract.UpdatedAt > contract.CreatedAt;
            
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = contract.ContractNumber,
                Subtitle = _loc["Doc_Contract"],
                Date = GetTimeAgo(activityDate),
                SortDate = activityDate,
                IsEdited = isEdited,
                BadgeLabel = isEdited ? _loc["Home_Edited"] : _loc["Home_New"],
                BadgeBgColor = isEdited ? Color.FromArgb("#6b21a8") : Color.FromArgb("#6366f1"),
                BadgeTextColor = isEdited ? Color.FromArgb("#e9d5ff") : Color.FromArgb("#e0e7ff"),
                ImageUrl = imageElement?.ImageUrl,
                DocumentType = "Contract",
                Status = status,
                ExpirationDate = contract.EndDate,
                OriginalDocument = contract
            });
        }

        // Recent invoices
        foreach (var invoice in _invoices.OrderByDescending(i => i.UpdatedAt > i.CreatedAt ? i.UpdatedAt : i.CreatedAt).Take(3))
        {
            var imageElement = invoice.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
            var activityDate = invoice.UpdatedAt > invoice.CreatedAt ? invoice.UpdatedAt : invoice.CreatedAt;
            if ((now - activityDate).TotalDays > 30) continue;
            var daysUntilDue = (invoice.DueDate - now).Days;
            string status = daysUntilDue < 0 ? "Overdue" : (daysUntilDue <= 7 ? "Expiring" : "Active");
            var isEdited = invoice.UpdatedAt > invoice.CreatedAt;
            
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = invoice.InvoiceNumber,
                Subtitle = _loc["Doc_Invoice"],
                Date = GetTimeAgo(activityDate),
                SortDate = activityDate,
                IsEdited = isEdited,
                BadgeLabel = isEdited ? _loc["Home_Edited"] : _loc["Home_New"],
                BadgeBgColor = isEdited ? Color.FromArgb("#6b21a8") : Color.FromArgb("#6366f1"),
                BadgeTextColor = isEdited ? Color.FromArgb("#e9d5ff") : Color.FromArgb("#e0e7ff"),
                ImageUrl = imageElement?.ImageUrl,
                DocumentType = "Invoice",
                Status = status,
                ExpirationDate = invoice.DueDate,
                OriginalDocument = invoice
            });
        }

        // Recent certificates
        foreach (var certificate in _certificates.OrderByDescending(c => c.UpdatedAt > c.CreatedAt ? c.UpdatedAt : c.CreatedAt).Take(3))
        {
            var imageElement = certificate.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
            var activityDate = certificate.UpdatedAt > certificate.CreatedAt ? certificate.UpdatedAt : certificate.CreatedAt;
            if ((now - activityDate).TotalDays > 30) continue;
            var daysUntilExpiration = (certificate.ExpirationDate - now).Days;
            string status = daysUntilExpiration < 0 ? "Expired" : (daysUntilExpiration <= 30 ? "Expiring" : "Active");
            var isEdited = certificate.UpdatedAt > certificate.CreatedAt;
            
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = certificate.CertificateNumber,
                Subtitle = _loc["Doc_Certificate"],
                Date = GetTimeAgo(activityDate),
                SortDate = activityDate,
                IsEdited = isEdited,
                BadgeLabel = isEdited ? _loc["Home_Edited"] : _loc["Home_New"],
                BadgeBgColor = isEdited ? Color.FromArgb("#6b21a8") : Color.FromArgb("#6366f1"),
                BadgeTextColor = isEdited ? Color.FromArgb("#e9d5ff") : Color.FromArgb("#e0e7ff"),
                ImageUrl = imageElement?.ImageUrl,
                DocumentType = "Certificate",
                Status = status,
                ExpirationDate = certificate.ExpirationDate,
                OriginalDocument = certificate
            });
        }

        // Recent file documents
        foreach (var fileDoc in _fileDocuments.OrderByDescending(f => f.UpdatedAt > f.CreatedAt ? f.UpdatedAt : f.CreatedAt).Take(3))
        {
            var fileElement = fileDoc.Elements?.OfType<WarrancyApplication.Models.Element.FileElement>().FirstOrDefault();
            var fileInfo = fileElement != null ? fileElement.FileName : "No file";
            var activityDate = fileDoc.UpdatedAt > fileDoc.CreatedAt ? fileDoc.UpdatedAt : fileDoc.CreatedAt;
            if ((now - activityDate).TotalDays > 30) continue;
            var isEdited = fileDoc.UpdatedAt > fileDoc.CreatedAt;
            
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = fileDoc.Title,
                Subtitle = _loc["Doc_File"],
                Date = GetTimeAgo(activityDate),
                SortDate = activityDate,
                IsEdited = isEdited,
                BadgeLabel = isEdited ? _loc["Home_Edited"] : _loc["Home_New"],
                BadgeBgColor = isEdited ? Color.FromArgb("#6b21a8") : Color.FromArgb("#6366f1"),
                BadgeTextColor = isEdited ? Color.FromArgb("#e9d5ff") : Color.FromArgb("#e0e7ff"),
                ImageUrl = null, // Files don't have preview images
                DocumentType = "SimpleFileDocument",
                Status = "Active",
                OriginalDocument = fileDoc
            });
        }

        // Recent templated documents
        foreach (var templatedDoc in _templatedDocuments.OrderByDescending(t => t.UpdatedAt > t.CreatedAt ? t.UpdatedAt : t.CreatedAt).Take(3))
        {
            var activityDate = templatedDoc.UpdatedAt > templatedDoc.CreatedAt ? templatedDoc.UpdatedAt : templatedDoc.CreatedAt;
            if ((now - activityDate).TotalDays > 30) continue;
            var isEdited = templatedDoc.UpdatedAt > templatedDoc.CreatedAt;
            
            recentItems.Add(new DocumentItem
            {
                Icon = "??",
                Title = templatedDoc.Title,
                Subtitle = _loc.Get("Home_CustomType", templatedDoc.TemplateName),
                Date = GetTimeAgo(activityDate),
                SortDate = activityDate,
                IsEdited = isEdited,
                BadgeLabel = isEdited ? _loc["Home_Edited"] : _loc["Home_New"],
                BadgeBgColor = isEdited ? Color.FromArgb("#6b21a8") : Color.FromArgb("#6366f1"),
                BadgeTextColor = isEdited ? Color.FromArgb("#e9d5ff") : Color.FromArgb("#e0e7ff"),
                ImageUrl = GetTemplatedDocImageUrl(templatedDoc),
                DocumentType = "TemplatedDocument",
                Status = "Active",
                OriginalDocument = templatedDoc
            });
        }

        // Sort by actual DateTime, not string
        var sorted = recentItems.OrderByDescending(i => i.SortDate).Take(10).ToList();
        RecentDocuments.ReplaceAll(sorted);

        return Task.CompletedTask;
    }

    private Task LoadExpiringDocuments()
    {
        var now = DateTime.Now;

        var all = new List<(DateTime expiry, ExpiringDocumentItem item)>();

        // Warranties — matches AllItemsPage: (date - now).Days in [0, 30]
        foreach (var w in _warranties)
        {
            var daysLeft = (w.ExpirationDate - now).Days;
            if (daysLeft < 0 || daysLeft > 30) continue;
            all.Add((w.ExpirationDate, new ExpiringDocumentItem
            {
                Title = w.ProductName,
                Subtitle = _loc.Get("Home_ExpiresOn", w.ExpirationDate.ToString("dd.MM.yyyy")),
                DaysLeft = _loc.Get("Home_DaysLeft", daysLeft),
                ImageUrl = w.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault()?.ImageUrl,
                DocumentType = "Warranty",
                Status = daysLeft <= 7 ? "Expiring" : "Active",
                OriginalDocument = w
            }));
        }

        // Contracts — matches AllItemsPage: (date - now).Days in [0, 30]
        foreach (var c in _contracts)
        {
            var daysLeft = (c.EndDate - now).Days;
            if (daysLeft < 0 || daysLeft > 30) continue;
            all.Add((c.EndDate, new ExpiringDocumentItem
            {
                Title = c.ContractNumber,
                Subtitle = _loc.Get("Home_ExpiresOn", c.EndDate.ToString("dd.MM.yyyy")),
                DaysLeft = _loc.Get("Home_DaysLeft", daysLeft),
                ImageUrl = c.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault()?.ImageUrl,
                DocumentType = "Contract",
                Status = daysLeft <= 7 ? "Expiring" : "Active",
                OriginalDocument = c
            }));
        }

        // Certificates — matches AllItemsPage: (date - now).Days in [0, 30]
        foreach (var cert in _certificates)
        {
            var daysLeft = (cert.ExpirationDate - now).Days;
            if (daysLeft < 0 || daysLeft > 30) continue;
            all.Add((cert.ExpirationDate, new ExpiringDocumentItem
            {
                Title = cert.Title,
                Subtitle = _loc.Get("Home_ExpiresOn", cert.ExpirationDate.ToString("dd.MM.yyyy")),
                DaysLeft = _loc.Get("Home_DaysLeft", daysLeft),
                ImageUrl = cert.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault()?.ImageUrl,
                DocumentType = "Certificate",
                Status = daysLeft <= 7 ? "Expiring" : "Active",
                OriginalDocument = cert
            }));
        }

        // Invoices — matches AllItemsPage: (date - now).Days in [0, 7], unpaid only
        foreach (var inv in _invoices)
        {
            if (string.Equals(inv.Status, "Paid", StringComparison.OrdinalIgnoreCase)) continue;
            var daysLeft = (inv.DueDate - now).Days;
            if (daysLeft < 0 || daysLeft > 7) continue;
            all.Add((inv.DueDate, new ExpiringDocumentItem
            {
                Title = inv.Title,
                Subtitle = _loc.Get("Home_ExpiresOn", inv.DueDate.ToString("dd.MM.yyyy")),
                DaysLeft = _loc.Get("Home_DaysLeft", daysLeft),
                ImageUrl = inv.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault()?.ImageUrl,
                DocumentType = "Invoice",
                Status = daysLeft <= 7 ? "Expiring" : "Active",
                OriginalDocument = inv
            }));
        }

        // Templated documents — matches AllItemsPage: (date.Date - now.Date).Days in [0, 30]
        foreach (var doc in _templatedDocuments)
        {
            var expiry = GetTemplatedDocDate(doc);
            if (!expiry.HasValue) continue;
            var daysLeft = (expiry.Value.Date - now.Date).Days;
            if (daysLeft < 0 || daysLeft > 30) continue;
            all.Add((expiry.Value, new ExpiringDocumentItem
            {
                Title = doc.Title,
                Subtitle = _loc.Get("Home_ExpiresOn", expiry.Value.ToString("dd.MM.yyyy")),
                DaysLeft = _loc.Get("Home_DaysLeft", daysLeft),
                ImageUrl = GetTemplatedDocImageUrl(doc),
                DocumentType = "TemplatedDocument",
                Status = daysLeft <= 7 ? "Expiring" : "Active",
                OriginalDocument = doc
            }));
        }

        // Add items immediately
        var sortedExpiring = all.OrderBy(x => x.expiry).Take(10).ToList();
        ExpiringDocuments.ReplaceAll(sortedExpiring.Select(x => x.item).ToList());

        HasExpiringDocuments = ExpiringDocuments.Count > 0;

        return Task.CompletedTask;
    }

    /// <summary>
    /// Finds the first Date-type field value in a TemplatedDocument's FieldValues.
    /// Mirrors the same logic in AllItemsPage.
    /// </summary>
    private static DateTime? GetTemplatedDocDate(TemplatedDocument doc)
    {
        if (doc.FieldValues == null || doc.FieldValues.Count == 0)
            return null;

        DocumentTemplate? template = doc.TemplateId.HasValue
            ? TemplateRepository.Templates.FirstOrDefault(t => t.Id == doc.TemplateId.Value)
            : null;

        foreach (var kvp in doc.FieldValues)
        {
            var strVal = kvp.Value?.ToString();
            if (string.IsNullOrEmpty(strVal)) continue;
            if (strVal.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;

            if (template != null && Guid.TryParse(kvp.Key, out var fid))
            {
                var field = template.Fields.FirstOrDefault(f => f.Id == fid);
                if (field == null || field.Type != FieldType.Date) continue;
                if (DateTime.TryParse(strVal, out var templatedDate))
                    return templatedDate;
            }
            else
            {
                if (DateTime.TryParseExact(strVal, "o", CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out var isoDate))
                    return isoDate;
            }
        }

        return null;
    }

    private static string? GetTemplatedDocImageUrl(TemplatedDocument doc)
    {
        if (doc.FieldValues == null || doc.FieldValues.Count == 0) return null;
        foreach (var kvp in doc.FieldValues)
        {
            var val = kvp.Value?.ToString();
            if (string.IsNullOrEmpty(val)) continue;
            if (!val.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;
            if (val.Contains("/warrancy-images/", StringComparison.OrdinalIgnoreCase) ||
                val.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                val.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                val.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                val.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) ||
                val.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
                return val;
        }
        return null;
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

            var outageKind = ConnectivityStatusHelper.GetOutageKind(ex);
            SetOutageState(outageKind);

            // Only surface connectivity problems; transient errors are logged silently.
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task<double> CalculateStorageSizeAsync()
    {
        try
        {
            var subscription = await _subscriptionClient.GetSubscriptionStatusAsync();
            if (subscription?.Features != null)
            {
                return subscription.Features.StorageUsedMB;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Error fetching storage size: {ex.Message}");
        }
        return 0;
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

    private string GetTimeAgo(DateTime date)
    {
        // The API stores dates as UTC. System.Text.Json may deserialize them as
        // DateTimeKind.Utc (if the JSON has a "Z" suffix) or DateTimeKind.Unspecified
        // (no suffix). DateTime.Now is local time.
        // - DateTime.Now - date (Utc/Unspecified) → wrong: adds the UTC offset as extra time
        // - DateTime.UtcNow - date.ToUniversalTime() → wrong when Kind=Unspecified, because
        //   ToUniversalTime() then treats it as local and shifts it by the UTC offset again.
        // - DateTime.SpecifyKind(date, Utc) → correct: declares the raw value is UTC without
        //   any shifting, regardless of the original Kind, then compares against UtcNow.
        var utcDate = DateTime.SpecifyKind(date, DateTimeKind.Utc);
        var timeSpan = DateTime.UtcNow - utcDate;
        if (timeSpan < TimeSpan.Zero) timeSpan = TimeSpan.Zero;
        
        if (timeSpan.Days > 0)
            return _loc.Get("Time_DayAgo", timeSpan.Days);
        if (timeSpan.Hours > 0)
            return _loc.Get("Time_HourAgo", timeSpan.Hours);
        if (timeSpan.Minutes > 0)
            return _loc.Get("Time_MinuteAgo", timeSpan.Minutes);
        
        return _loc["Time_JustNow"];
    }

    // Tab handlers and other methods...
    private void OnHistoryTabClicked(object sender, EventArgs e)
    {
        IsHistoryTabSelected = true;
        IsExpiringTabSelected = false;
        HistoryTabBackground = Color.FromArgb("#35295e");
        ExpiringTabBackground = Colors.Transparent;
        HistoryTabTextColor = Color.FromArgb("#f0e6ff");
        ExpiringTabTextColor = Color.FromArgb("#7c3aed");
        HistoryIconBackground = Color.FromArgb("#7c3aed");
        ExpiringIconBackground = Colors.Transparent;
        HistoryTabStrokeThickness = 1;
        ExpiringTabStrokeThickness = 0;
    }

    private async void OnRecentDocumentSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not DocumentItem item) return;
        ((CollectionView)sender).SelectedItem = null;
        if (item.OriginalDocument == null) return;
        _isShowingModal = true;
        try
        {
            var modal = new WarrancyApplication.Views.Shared.DocumentDetailModal(
                icon: "",
                title: item.Title,
                subtitle: item.Subtitle,
                documentType: item.DocumentType,
                status: item.Status,
                expirationText: item.ExpirationText,
                daysLeftText: item.DaysLeftText,
                iconBackgroundColor: Colors.Transparent,
                originalDocument: item.OriginalDocument);
            await Navigation.PushModalAsync(modal);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Error opening document detail: {ex.Message}");
        }
        finally
        {
            _isShowingModal = false;
        }
    }

    private async void OnExpiringDocumentSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not ExpiringDocumentItem item) return;
        ((CollectionView)sender).SelectedItem = null;
        if (item.OriginalDocument == null) return;
        _isShowingModal = true;
        try
        {
            var modal = new WarrancyApplication.Views.Shared.DocumentDetailModal(
                icon: "",
                title: item.Title,
                subtitle: item.Subtitle,
                documentType: item.DocumentType,
                status: item.Status,
                expirationText: item.Subtitle,
                daysLeftText: item.DaysLeft,
                iconBackgroundColor: Colors.Transparent,
                originalDocument: item.OriginalDocument);
            await Navigation.PushModalAsync(modal);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Error opening document detail: {ex.Message}");
        }
        finally
        {
            _isShowingModal = false;
        }
    }

    private async void OnExpiringTabClicked(object sender, EventArgs e)
    {
        IsHistoryTabSelected = false;
        IsExpiringTabSelected = true;
        HistoryTabBackground = Colors.Transparent;
        ExpiringTabBackground = Color.FromArgb("#35295e");
        HistoryTabTextColor = Color.FromArgb("#7c3aed");
        ExpiringTabTextColor = Color.FromArgb("#f0e6ff");
        HistoryIconBackground = Colors.Transparent;
        ExpiringIconBackground = Color.FromArgb("#7c3aed");
        HistoryTabStrokeThickness = 0;
        ExpiringTabStrokeThickness = 1;
        await LoadExpiringDocuments();
    }

    // Quick action handlers
    private async void OnAddDocumentClicked(object sender, EventArgs e)
    {
        // Prevent multiple concurrent modal presentations
        if (_isShowingModal)
        {
            System.Diagnostics.Debug.WriteLine("[HomePage] Modal already showing, ignoring click");
            return;
        }

        try
        {
            _isShowingModal = true;
            System.Diagnostics.Debug.WriteLine("[HomePage] Add button clicked - showing modal");

            // --- Document limit gate ---
            var subscription = await _subscriptionClient.GetSubscriptionStatusAsync();
            bool isPremium = subscription != null &&
                             !string.Equals(subscription.SubscriptionTier, "Free", StringComparison.OrdinalIgnoreCase) &&
                             subscription.IsActive;

            if (!isPremium)
            {
                int totalDocs = _warranties.Count + _contracts.Count + _invoices.Count +
                                _certificates.Count + _fileDocuments.Count + _templatedDocuments.Count;
                if (totalDocs >= FREE_DOCUMENT_LIMIT)
                {
#if ANDROID
                    await ShowDocLimitOverlayAsync();
#else
                    await DisplayAlert(
                        "Document Limit Reached",
                        _loc.Get("DocLimit_Msg", FREE_DOCUMENT_LIMIT),
                        _loc["Alert_OK"]);
#endif
                    return;
                }
            }
            // ---------------------------

            // Show custom modal
            var modal = new Views.Shared.AddDocumentModal();
            await Navigation.PushModalAsync(modal);

            System.Diagnostics.Debug.WriteLine("[HomePage] Modal pushed, waiting for dismissal...");
            
            // Wait for the modal to be dismissed and get the selection
            // The modal will be popped when user makes a selection or cancels
            while (Navigation.ModalStack.Contains(modal))
            {
                await Task.Delay(100);
            }

            System.Diagnostics.Debug.WriteLine($"[HomePage] Modal closed. Selected type: {modal.SelectedType}");

            // Navigate based on selection
            switch (modal.SelectedType)
            {
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Warranty:
                    System.Diagnostics.Debug.WriteLine("[HomePage] Navigating to AddWarrantyPage");
                    var addWarrantyPage = new Views.Add.AddWarrantyPage(async (warranty) =>
                    {
                        var success = await WarrantyRepository.AddWarrantyAsync(warranty);
                        if (success)
                        {
                            await LoadDashboardData(); // Refresh the dashboard
                        }
                        return success;
                    });
                    await Navigation.PushAsync(addWarrantyPage);
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Contract:
                    System.Diagnostics.Debug.WriteLine("[HomePage] Navigating to AddContractPage");
                    var addContractPage = new Views.Add.AddContractPage(async (contract) =>
                    {
                        var success = await ContractRepository.AddContractAsync(contract);
                        if (success)
                        {
                            await LoadDashboardData();
                        }
                        return success;
                    });
                    await Navigation.PushAsync(addContractPage);
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Invoice:
                    System.Diagnostics.Debug.WriteLine("[HomePage] Navigating to AddInvoicePage");
                    var addInvoicePage = new Views.Add.AddInvoicePage(async (invoice) =>
                    {
                        var success = await InvoiceRepository.AddInvoiceAsync(invoice);
                        if (success)
                        {
                            await LoadDashboardData();
                        }
                        return success;
                    });
                    await Navigation.PushAsync(addInvoicePage);
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Certificate:
                    System.Diagnostics.Debug.WriteLine("[HomePage] Navigating to AddCertificatePage");
                    var addCertificatePage = new Views.Add.AddCertificatePage(async (certificate) =>
                    {
                        var success = await CertificateRepository.AddCertificateAsync(certificate);
                        if (success)
                        {
                            await LoadDashboardData();
                        }
                        return success;
                    });
                    await Navigation.PushAsync(addCertificatePage);
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.None:
                    // User cancelled, do nothing
                    System.Diagnostics.Debug.WriteLine("[HomePage] User cancelled document selection");
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.File:
                    System.Diagnostics.Debug.WriteLine("[HomePage] Navigating to AddSimpleFilePage");
                    var addFilePage = new Views.Add.AddSimpleFilePage(async (fileDocument) =>
                    {
                        var success = await SimpleFileDocumentRepository.AddSimpleFileDocumentAsync(fileDocument);
                        if (success)
                        {
                            await LoadDashboardData();
                        }
                        return success;
                    });
                    await Navigation.PushAsync(addFilePage);
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Custom:
                    if (subscription?.Features?.CanUseCustomTemplates != true)
                    {
#if ANDROID
                        await ShowPremiumFeatureOverlayAsync();
#else
                        await DisplayAlert(
                            "Premium Feature",
                            _loc["Premium_TemplateMsg"],
                            _loc["Alert_OK"]);
#endif
                        break;
                    }
                    System.Diagnostics.Debug.WriteLine("[HomePage] Navigating to TemplateListPage");
                    await Navigation.PushAsync(new Views.Templates.TemplateListPage());
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Error in OnAddDocumentClicked: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[HomePage] Stack trace: {ex.StackTrace}");
            await DisplayAlert(_loc["Alert_Error"], _loc["Alert_Error"], _loc["Alert_OK"]);
        }
        finally
        {
            _isShowingModal = false;
        }
    }

    private async void OnScanDocumentClicked(object sender, EventArgs e)
    {
        try
        {
            // --- Subscription gate ---
            var subscription = await _subscriptionClient.GetSubscriptionStatusAsync();
            bool isPremium = subscription != null &&
                             !string.Equals(subscription.SubscriptionTier, "Free", StringComparison.OrdinalIgnoreCase) &&
                             subscription.IsActive;

            if (!isPremium)
            {
                // If the user once had a premium subscription that has since expired,
                // they are not entitled to any free scans — even if the local counter
                // was reset (e.g. app reinstall or data clear).
                bool hadPremium = subscription != null &&
                                  !string.Equals(subscription.SubscriptionTier, "Free", StringComparison.OrdinalIgnoreCase) &&
                                  !subscription.IsActive;

                int used = GetUsedScanCount();
                if (hadPremium || used >= FREE_SCAN_LIMIT)
                {
#if ANDROID
                    await ShowScanLimitOverlayAsync();
#else
                    await DisplayAlert(
                        _loc["Scan_LimitReached_Title"],
                        _loc.Get("Scan_LimitReached_Msg", FREE_SCAN_LIMIT),
                        _loc["Alert_OK"]);
#endif
                    return;
                }
            }
            // -------------------------

            // --- AI data-sharing consent (required by App Store guideline 5.1.1(i) / 5.1.2(i)) ---
            if (!HasAiConsent())
            {
                bool consented = await DisplayAlert(
                    "AI Document Scanning",
                    "To scan your document, the image will be sent to:\n\n" +
                    "• Google Cloud Document AI — for text extraction (OCR)\n" +
                    "• Google Gemini — for document type detection and field extraction\n\n" +
                    "Both services are hosted in the EU. Your data is not used to train AI models. " +
                    "See our Privacy Policy at warrancy.com/privacy for details.",
                    "Allow",
                    "Cancel");

                if (!consented)
                    return;

                SetAiConsent();
            }
            // -------------------------

            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.Camera>();
            }

            if (status == PermissionStatus.Granted)
            {
#if ANDROID
                var scanChoice = await ShowScanActionOverlayAsync();
                if (scanChoice == "TakePhoto")
                {
                    await TakePhotoAsync();
                }
                else if (scanChoice == "Gallery")
                {
                    await PickPhotoAsync();
                }
#else
                var action = await DisplayActionSheet(_loc["Scan_Title"], _loc["Scan_Cancel"], null, _loc["Scan_TakePhoto"], _loc["Scan_ChooseGallery"]);

                if (action == _loc["Scan_TakePhoto"])
                {
                    await TakePhotoAsync();
                }
                else if (action == _loc["Scan_ChooseGallery"])
                {
                    await PickPhotoAsync();
                }
#endif
            }
            else
            {
#if ANDROID
                await ShowCameraDeniedOverlayAsync();
#else
                await DisplayAlert(_loc["Perm_CameraDenied_Title"], 
                    _loc["Perm_CameraDenied_Msg"], _loc["Alert_OK"]);
#endif
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert(_loc["Alert_Error"], _loc["Scan_Error"], _loc["Alert_OK"]);
        }
    }

    private async void OnTemplateClicked(object sender, EventArgs e)
    {
        var subscription = await _subscriptionClient.GetSubscriptionStatusAsync();
        if (subscription?.Features?.CanUseCustomTemplates != true)
        {
#if ANDROID
            await ShowPremiumFeatureOverlayAsync();
#else
            await DisplayAlert(
                _loc["Premium_Feature"],
                _loc["Premium_TemplateMsg"],
                _loc["Alert_OK"]);
#endif
            return;
        }

        System.Diagnostics.Debug.WriteLine("[HomePage] Template button clicked - navigating to TemplateListPage");
        await Navigation.PushAsync(new Views.Templates.TemplateListPage());
    }

    private async Task TakePhotoAsync()
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await DisplayAlert(_loc["Alert_NotSupported"], _loc["Alert_CameraNotSupported"], _loc["Alert_OK"]);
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
            await DisplayAlert(_loc["Alert_Error"], _loc["Scan_Error"], _loc["Alert_OK"]);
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
            await DisplayAlert(_loc["Alert_Error"], _loc["Scan_Error"], _loc["Alert_OK"]);
        }
    }

    private async Task ProcessScannedDocument(FileResult photo)
    {
        var localPath = Path.Combine(FileSystem.CacheDirectory, photo.FileName);
        using (var sourceStream = await photo.OpenReadAsync())
        using (var destStream = File.OpenWrite(localPath))
        {
            await sourceStream.CopyToAsync(destStream);
        }
        var filePath = localPath;

        // On iOS the camera returns HEIC bytes. Re-encode to JPEG so Document AI
        // accepts the file — same fix applied to blob uploads.
        string fileName = photo.FileName;
        using (var rawStream = File.OpenRead(filePath))
        {
            var (preparedStream, preparedName) = await Services.BlobStorageService.PrepareImageForUploadAsync(rawStream, fileName);
            using (preparedStream)
            {
                if (preparedName != fileName)
                {
                    // Overwrite the cached file with the re-encoded JPEG bytes
                    preparedStream.Position = 0;
                    var newPath = Path.Combine(FileSystem.CacheDirectory, preparedName);
                    using var outStream = File.OpenWrite(newPath);
                    await preparedStream.CopyToAsync(outStream);
                    filePath = newPath;
                    fileName = preparedName;
                }
            }
        }

        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        var rawType = photo.ContentType ?? string.Empty;
        var mimeType = rawType switch
        {
            "image/jpeg" or "image/jpg" or "image/png" or "image/gif" or "image/webp" => rawType,
            _ => ext switch
            {
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            }
        };

        Debug.WriteLine($"[HomePage] Scan: path={filePath}, mime={mimeType}, exists={File.Exists(filePath)}");

        await ShowScanningIndicatorAsync();
        try
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Image file not found: {filePath}");

            DocumentScanResponse scanResult;
            using (var stream = File.OpenRead(filePath))
                scanResult = await _scanClient.ScanDocumentAsync(stream, photo.FileName, mimeType);

            Debug.WriteLine($"[HomePage] Scan classified as {scanResult.DocumentType} ({scanResult.ClassificationConfidence:P0})");

            Page addPage;
            if (scanResult.DocumentType != "Unknown" && scanResult.ClassificationConfidence >= 0.5)
            {
                addPage = scanResult.DocumentType switch
                {
                    "Warranty"    => CreateWarrantyPageFromScan(scanResult.Fields, filePath),
                    "Certificate" => CreateCertificatePageFromScan(scanResult.Fields, filePath),
                    "Contract"    => CreateContractPageFromScan(scanResult.Fields, filePath),
                    "Invoice"     => CreateInvoicePageFromScan(scanResult.Fields, filePath),
                    _             => CreateSimpleFilePageFromScan(filePath)
                };
            }
            else
            {
                addPage = CreateSimpleFilePageFromScan(filePath);
            }

            IncrementScanCount();
            await HideScanningIndicatorAsync();
            await Navigation.PushAsync(addPage);
        }
        catch (Exception ex)
        {
            await HideScanningIndicatorAsync();
            var message = string.IsNullOrWhiteSpace(ex.Message)
                ? "We couldn't scan this document right now. Please try again."
                : ex.Message;

            await this.ShowStyledAlertAsync("Scan Failed", message, "OK");
        }
    }

    private async Task ShowScanningIndicatorAsync()
    {
#if IOS || MACCATALYST
        // Wait for the media picker to fully dismiss before presenting,
        // otherwise iOS throws "already presenting" and crashes.
        await Task.Delay(400);

        _scanningAlert = UIKit.UIAlertController.Create("Scanning Document", "\n\n\n", UIKit.UIAlertControllerStyle.Alert);

        var spinner = new UIKit.UIActivityIndicatorView(UIKit.UIActivityIndicatorViewStyle.Large);
        spinner.Color = UIKit.UIColor.SystemPurple;
        spinner.TranslatesAutoresizingMaskIntoConstraints = false;
        spinner.StartAnimating();
        _scanningAlert.View.AddSubview(spinner);

        // Centre the spinner in the alert — only positional constraints needed;
        // UIActivityIndicatorView has its own intrinsic size.
        _scanningAlert.View.AddConstraints(new[]
        {
            UIKit.NSLayoutConstraint.Create(spinner, UIKit.NSLayoutAttribute.CenterX, UIKit.NSLayoutRelation.Equal,
                _scanningAlert.View, UIKit.NSLayoutAttribute.CenterX, (nfloat)1, (nfloat)0),
            UIKit.NSLayoutConstraint.Create(spinner, UIKit.NSLayoutAttribute.CenterY, UIKit.NSLayoutRelation.Equal,
                _scanningAlert.View, UIKit.NSLayoutAttribute.CenterY, (nfloat)1, (nfloat)12),
        });

        var tcs = new TaskCompletionSource();
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            Platform.GetCurrentUIViewController()?.PresentViewController(
                _scanningAlert, animated: true, completionHandler: () => tcs.TrySetResult());
        });
        await tcs.Task;
#else
        ScanningOverlay.Opacity = 0;
        ScanningOverlay.IsVisible = true;
        await ScanningOverlay.FadeTo(1, 180);
#endif
    }

    private async Task HideScanningIndicatorAsync()
    {
#if IOS || MACCATALYST
        if (_scanningAlert == null) return;
        var alert = _scanningAlert;
        _scanningAlert = null;
        var tcs = new TaskCompletionSource();
        await MainThread.InvokeOnMainThreadAsync(() =>
            alert.DismissViewController(animated: true, completionHandler: () => tcs.TrySetResult()));
        await tcs.Task;
#else
        await ScanningOverlay.FadeTo(0, 120);
        ScanningOverlay.IsVisible = false;
#endif
    }

    private AddWarrantyPage CreateWarrantyPageFromScan(Dictionary<string, string> fields, string imageFilePath)
    {
        var page = new AddWarrantyPage(async warranty =>
        {
            try
            {
                var success = await WarrantyRepository.AddWarrantyAsync(warranty);
                if (success)
                {
                    await LoadDashboardData();
                    await Navigation.PopToRootAsync();
                }
                return success;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[HomePage] Error adding warranty: {ex.Message}");
                return false;
            }
        });
        page.PopulateFromScanData(fields, imageFilePath);
        return page;
    }

    private AddCertificatePage CreateCertificatePageFromScan(Dictionary<string, string> fields, string imageFilePath)
    {
        var page = new AddCertificatePage(async certificate =>
        {
            try
            {
                var success = await CertificateRepository.AddCertificateAsync(certificate);
                if (success)
                {
                    await LoadDashboardData();
                    await Navigation.PopToRootAsync();
                }
                return success;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[HomePage] Error adding certificate: {ex.Message}");
                return false;
            }
        });
        page.PopulateFromScanData(fields, imageFilePath);
        return page;
    }

    private AddContractPage CreateContractPageFromScan(Dictionary<string, string> fields, string imageFilePath)
    {
        var page = new AddContractPage(async contract =>
        {
            try
            {
                var success = await ContractRepository.AddContractAsync(contract);
                if (success)
                {
                    await LoadDashboardData();
                    await Navigation.PopToRootAsync();
                }
                return success;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[HomePage] Error adding contract: {ex.Message}");
                return false;
            }
        });
        page.PopulateFromScanData(fields, imageFilePath);
        return page;
    }

    private AddInvoicePage CreateInvoicePageFromScan(Dictionary<string, string> fields, string imageFilePath)
    {
        var page = new AddInvoicePage(async invoice =>
        {
            try
            {
                var success = await InvoiceRepository.AddInvoiceAsync(invoice);
                if (success)
                {
                    await LoadDashboardData();
                    await Navigation.PopToRootAsync();
                }
                return success;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[HomePage] Error adding invoice: {ex.Message}");
                return false;
            }
        });
        page.PopulateFromScanData(fields, imageFilePath);
        return page;
    }

    private AddSimpleFilePage CreateSimpleFilePageFromScan(string imageFilePath)
    {
        var page = new AddSimpleFilePage(async doc =>
        {
            try
            {
                var success = await SimpleFileDocumentRepository.AddSimpleFileDocumentAsync(doc);
                if (success)
                {
                    await LoadDashboardData();
                    await Navigation.PopToRootAsync();
                }
                return success;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[HomePage] Error adding simple file: {ex.Message}");
                return false;
            }
        });
        page.PopulateFromScanData(imageFilePath);
        return page;
    }

    private async void OnDocumentTypeLegendTapped(object sender, TappedEventArgs e)
    {
        var docType = (sender as TapGestureRecognizer)?.CommandParameter as string
            ?? e.Parameter as string;

        if (string.IsNullOrWhiteSpace(docType))
            return;

        await NavigateToAllItemsWithDocTypeFilterAsync(docType);
    }

    private async Task NavigateToAllItemsWithDocTypeFilterAsync(string docType)
    {
        try
        {
#if ANDROID
            var encoded = Uri.EscapeDataString(docType);
            await Shell.Current.GoToAsync($"//AllItems?docType={encoded}");
#else
            // On iOS HomePage sits inside a NavigationPage, which sits inside MainTabbedPage.
            var tabbedPage = FindParentTabbedPage();
            if (tabbedPage != null && tabbedPage.Children.Count > 1)
            {
                tabbedPage.CurrentPage = tabbedPage.Children[1];

                if (tabbedPage.Children[1] is NavigationPage navPage && navPage.CurrentPage is global::WarrancyApplication.AllItemsPage allItemsPage)
                {
                    allItemsPage.SetInitialDocumentTypeFilter(docType);
                }
                else if (tabbedPage.Children[1] is global::WarrancyApplication.AllItemsPage directAllItemsPage)
                {
                    directAllItemsPage.SetInitialDocumentTypeFilter(docType);
                }
            }
#endif
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to open filtered view: {ex.Message}", "OK");
        }
    }

    private async Task NavigateToAllItemsWithStatusFilterAsync(string status)
    {
        try
        {
#if ANDROID
            var encoded = Uri.EscapeDataString(status);
            await Shell.Current.GoToAsync($"//AllItems?status={encoded}");
#else
            var tabbedPage = FindParentTabbedPage();
            if (tabbedPage != null && tabbedPage.Children.Count > 1)
            {
                tabbedPage.CurrentPage = tabbedPage.Children[1];

                if (tabbedPage.Children[1] is NavigationPage navPage && navPage.CurrentPage is global::WarrancyApplication.AllItemsPage allItemsPage)
                {
                    allItemsPage.SetInitialStatusFilter(status);
                }
                else if (tabbedPage.Children[1] is global::WarrancyApplication.AllItemsPage directAllItemsPage)
                {
                    directAllItemsPage.SetInitialStatusFilter(status);
                }
            }
#endif
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to open filtered view: {ex.Message}", "OK");
        }
    }

    private async Task NavigateToStoragePageAsync()
    {
        try
        {
#if ANDROID
            await Shell.Current.GoToAsync("//Profile");
            await Shell.Current.Navigation.PushAsync(new Views.Settings.StorageDataPage());
#else
            var tabbedPage = FindParentTabbedPage();
            if (tabbedPage != null && tabbedPage.Children.Count > 3)
            {
                tabbedPage.CurrentPage = tabbedPage.Children[3];

                if (tabbedPage.Children[3] is NavigationPage navPage)
                {
                    await navPage.Navigation.PushAsync(new Views.Settings.StorageDataPage());
                }
            }
#endif
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to open storage settings: {ex.Message}", "OK");
        }
    }

    private TabbedPage? FindParentTabbedPage()
    {
        Element? current = this;
        while (current != null)
        {
            if (current is TabbedPage tabbedPage)
                return tabbedPage;

            current = current.Parent;
        }

        return Application.Current?.Windows.FirstOrDefault()?.Page as TabbedPage;
    }

    // Statistics card handlers
    private async void OnActiveClicked(object sender, EventArgs e)
    {
        await NavigateToAllItemsWithStatusFilterAsync("Active");
    }

    private async void OnExpiredClicked(object sender, EventArgs e)
    {
        await NavigateToAllItemsWithStatusFilterAsync("Expired");
    }

    private async void OnStorageClicked(object sender, EventArgs e)
    {
        await NavigateToStoragePageAsync();
    }

    #region Scan Limit Overlay (Android)

    private TaskCompletionSource<bool>? _scanLimitTcs;

    private async Task ShowScanLimitOverlayAsync()
    {
        _scanLimitTcs = new TaskCompletionSource<bool>();

        ScanLimitOverlayTitle.Text = _loc["Scan_LimitReached_Title"];
        ScanLimitOverlayMessage.Text = _loc.Get("Scan_LimitReached_Msg", FREE_SCAN_LIMIT);
        ScanLimitOverlayOkLabel.Text = _loc["Alert_OK"];

        ScanLimitOverlay.IsVisible = true;
        ScanLimitOverlay.Opacity = 0;
        ScanLimitDialogBorder.Opacity = 0;
        ScanLimitDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            ScanLimitOverlay.FadeTo(1, 200, Easing.CubicOut),
            ScanLimitDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            ScanLimitDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );

        await _scanLimitTcs.Task;
    }

    private async Task HideScanLimitOverlayAsync()
    {
        await Task.WhenAll(
            ScanLimitDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            ScanLimitDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await ScanLimitOverlay.FadeTo(0, 150, Easing.CubicIn);
        ScanLimitOverlay.IsVisible = false;
    }

    private async void OnScanLimitOverlayOkClicked(object sender, EventArgs e)
    {
        await HideScanLimitOverlayAsync();
        _scanLimitTcs?.TrySetResult(true);
    }

    #endregion

    #region Storage Full Overlay (Android)

    private TaskCompletionSource<bool>? _storageFullTcs;

    private async Task<bool> ShowStorageFullOverlayAsync(string message)
    {
        _storageFullTcs = new TaskCompletionSource<bool>();

        StorageFullOverlayTitle.Text = "Storage Full";
        StorageFullOverlayMessage.Text = message;
        StorageFullOverlayUpgradeLabel.Text = "Upgrade";
        StorageFullOverlayCancelLabel.Text = _loc["Alert_Cancel"];

        StorageFullOverlay.IsVisible = true;
        StorageFullOverlay.Opacity = 0;
        StorageFullDialogBorder.Opacity = 0;
        StorageFullDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            StorageFullOverlay.FadeTo(1, 200, Easing.CubicOut),
            StorageFullDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            StorageFullDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );

        return await _storageFullTcs.Task;
    }

    private async Task HideStorageFullOverlayAsync()
    {
        await Task.WhenAll(
            StorageFullDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            StorageFullDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await StorageFullOverlay.FadeTo(0, 150, Easing.CubicIn);
        StorageFullOverlay.IsVisible = false;
    }

    private async void OnStorageFullOverlayUpgradeClicked(object sender, EventArgs e)
    {
        await HideStorageFullOverlayAsync();
        _storageFullTcs?.TrySetResult(true);
    }

    private async void OnStorageFullOverlayCancelClicked(object sender, EventArgs e)
    {
        await HideStorageFullOverlayAsync();
        _storageFullTcs?.TrySetResult(false);
    }

    #endregion

    #region Document Limit Overlay (Android)

    private TaskCompletionSource<bool>? _docLimitTcs;

    private async Task ShowDocLimitOverlayAsync()
    {
        _docLimitTcs = new TaskCompletionSource<bool>();

        DocLimitOverlayTitle.Text = "Document Limit Reached";
        DocLimitOverlayMessage.Text = _loc.Get("DocLimit_Msg", FREE_DOCUMENT_LIMIT);
        DocLimitOverlayOkLabel.Text = _loc["Alert_OK"];

        DocLimitOverlay.IsVisible = true;
        DocLimitOverlay.Opacity = 0;
        DocLimitDialogBorder.Opacity = 0;
        DocLimitDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            DocLimitOverlay.FadeTo(1, 200, Easing.CubicOut),
            DocLimitDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            DocLimitDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );

        await _docLimitTcs.Task;
    }

    private async Task HideDocLimitOverlayAsync()
    {
        await Task.WhenAll(
            DocLimitDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            DocLimitDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await DocLimitOverlay.FadeTo(0, 150, Easing.CubicIn);
        DocLimitOverlay.IsVisible = false;
    }

    private async void OnDocLimitOverlayOkClicked(object sender, EventArgs e)
    {
        await HideDocLimitOverlayAsync();
        _docLimitTcs?.TrySetResult(true);
    }

    #endregion

    #region Camera Denied Overlay (Android)

    private TaskCompletionSource<bool>? _cameraDeniedTcs;

    private async Task ShowCameraDeniedOverlayAsync()
    {
        _cameraDeniedTcs = new TaskCompletionSource<bool>();

        CameraDeniedOverlayTitle.Text = _loc["Perm_CameraDenied_Title"];
        CameraDeniedOverlayMessage.Text = _loc["Perm_CameraDenied_Msg"];
        CameraDeniedSettingsLabel.Text = _loc["Alert_OpenSettings"];
        CameraDeniedOkLabel.Text = _loc["Alert_OK"];

        CameraDeniedOverlay.IsVisible = true;
        CameraDeniedOverlay.Opacity = 0;
        CameraDeniedDialogBorder.Opacity = 0;
        CameraDeniedDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            CameraDeniedOverlay.FadeTo(1, 200, Easing.CubicOut),
            CameraDeniedDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            CameraDeniedDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );

        await _cameraDeniedTcs.Task;
    }

    private async Task HideCameraDeniedOverlayAsync()
    {
        await Task.WhenAll(
            CameraDeniedDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            CameraDeniedDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await CameraDeniedOverlay.FadeTo(0, 150, Easing.CubicIn);
        CameraDeniedOverlay.IsVisible = false;
    }

    private async void OnCameraDeniedSettingsClicked(object sender, EventArgs e)
    {
        await HideCameraDeniedOverlayAsync();
        _cameraDeniedTcs?.TrySetResult(true);
        try { AppInfo.ShowSettingsUI(); } catch { }
    }

    private async void OnCameraDeniedOkClicked(object sender, EventArgs e)
    {
        await HideCameraDeniedOverlayAsync();
        _cameraDeniedTcs?.TrySetResult(false);
    }

    #endregion

    #region Premium Feature Overlay (Android)

    private TaskCompletionSource<bool>? _premiumFeatureTcs;

    private async Task ShowPremiumFeatureOverlayAsync()
    {
        _premiumFeatureTcs = new TaskCompletionSource<bool>();

        PremiumFeatureOverlayTitle.Text = _loc["Premium_Feature"];
        PremiumFeatureOverlayMessage.Text = _loc["Premium_TemplateMsg"];
        PremiumFeatureOverlayOkLabel.Text = _loc["Alert_OK"];

        PremiumFeatureOverlay.IsVisible = true;
        PremiumFeatureOverlay.Opacity = 0;
        PremiumFeatureDialogBorder.Opacity = 0;
        PremiumFeatureDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            PremiumFeatureOverlay.FadeTo(1, 200, Easing.CubicOut),
            PremiumFeatureDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            PremiumFeatureDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );

        await _premiumFeatureTcs.Task;
    }

    private async Task HidePremiumFeatureOverlayAsync()
    {
        await Task.WhenAll(
            PremiumFeatureDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            PremiumFeatureDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await PremiumFeatureOverlay.FadeTo(0, 150, Easing.CubicIn);
        PremiumFeatureOverlay.IsVisible = false;
    }

    private async void OnPremiumFeatureOverlayOkClicked(object sender, EventArgs e)
    {
        await HidePremiumFeatureOverlayAsync();
        _premiumFeatureTcs?.TrySetResult(true);
    }

    #endregion

    #region Scan Action Overlay (Android)

    private TaskCompletionSource<string>? _scanActionTcs;

    private async Task<string> ShowScanActionOverlayAsync()
    {
        _scanActionTcs = new TaskCompletionSource<string>();

        ScanActionOverlayTitle.Text = _loc["Scan_Title"];
        ScanActionTakePhotoLabel.Text = _loc["Scan_TakePhoto"];
        ScanActionGalleryLabel.Text = _loc["Scan_ChooseGallery"];
        ScanActionCancelLabel.Text = _loc["Scan_Cancel"];

        ScanActionOverlay.IsVisible = true;
        ScanActionOverlay.Opacity = 0;
        ScanActionDialogBorder.Opacity = 0;
        ScanActionDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            ScanActionOverlay.FadeTo(1, 200, Easing.CubicOut),
            ScanActionDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            ScanActionDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );

        return await _scanActionTcs.Task;
    }

    private async Task HideScanActionOverlayAsync()
    {
        await Task.WhenAll(
            ScanActionDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            ScanActionDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await ScanActionOverlay.FadeTo(0, 150, Easing.CubicIn);
        ScanActionOverlay.IsVisible = false;
    }

    private async void OnScanActionTakePhotoClicked(object sender, EventArgs e)
    {
        await HideScanActionOverlayAsync();
        _scanActionTcs?.TrySetResult("TakePhoto");
    }

    private async void OnScanActionGalleryClicked(object sender, EventArgs e)
    {
        await HideScanActionOverlayAsync();
        _scanActionTcs?.TrySetResult("Gallery");
    }

    private async void OnScanActionCancelClicked(object sender, EventArgs e)
    {
        await HideScanActionOverlayAsync();
        _scanActionTcs?.TrySetResult("Cancel");
    }

    #endregion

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
}

// Donut Chart Drawable
public class DonutChartDrawable : IDrawable
{
    private int _warrantiesCount = 0;
    private int _contractsCount = 0;
    private int _invoicesCount = 0;
    private int _certificatesCount = 0;
    private int _filesCount = 0;
    private int _customCount = 0;
    private int _total = 0;

    public void UpdateData(int warranties, int contracts, int invoices, int certificates, int files = 0, int custom = 0)
    {
        _warrantiesCount = warranties;
        _contractsCount = contracts;
        _invoicesCount = invoices;
        _certificatesCount = certificates;
        _filesCount = files;
        _customCount = custom;
        _total = warranties + contracts + invoices + certificates + files + custom;
        
        System.Diagnostics.Debug.WriteLine($"[DonutChart] Data Updated - W:{warranties}, C:{contracts}, I:{invoices}, Cert:{certificates}, F:{files}, Cust:{custom}, Total:{_total}");
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        System.Diagnostics.Debug.WriteLine($"[DonutChart] Draw called - dirtyRect: {dirtyRect.Width}x{dirtyRect.Height}");
        
        if (_total == 0)
        {
            System.Diagnostics.Debug.WriteLine("[DonutChart] No data - drawing empty circle");
            DrawEmptyCircle(canvas, dirtyRect);
            return;
        }

        float size = Math.Min(dirtyRect.Width, dirtyRect.Height);
        float centerX = dirtyRect.Width / 2;
        float centerY = dirtyRect.Height / 2;
        float outerRadius = (size / 2) - 12;
        float innerRadius = outerRadius * 0.62f;

        // Rich, distinct solid colors - no shades, each clearly different
        Color warrantiesColor = Color.FromArgb("#7c3aed");   // Vivid purple
        Color contractsColor = Color.FromArgb("#3b82f6");    // Bright blue
        Color invoicesColor = Color.FromArgb("#a855f7");     // Violet / magenta-purple
        Color certificatesColor = Color.FromArgb("#6366f1"); // Indigo
        Color filesColor = Color.FromArgb("#818cf8");        // Light indigo
        Color customColor = Color.FromArgb("#c084fc");       // Light purple

        // Build segment list
        var segments = new List<(int count, Color color)>
        {
            (_warrantiesCount, warrantiesColor),
            (_contractsCount, contractsColor),
            (_invoicesCount, invoicesColor),
            (_certificatesCount, certificatesColor),
            (_filesCount, filesColor),
            (_customCount, customColor)
        };

        // Draw outer glow ring
        float glowRadius = outerRadius + 4;
        canvas.StrokeColor = Color.FromArgb("#7c3aed");
        canvas.StrokeSize = 1.5f;
        canvas.Alpha = 0.25f;
        canvas.DrawCircle(centerX, centerY, glowRadius);
        canvas.Alpha = 1f;

        // Draw filled segments seamlessly (no gaps)
        float startAngle = -90;

        foreach (var (count, color) in segments)
        {
            if (count <= 0) continue;
            float sweepAngle = 360f * (count / (float)_total);

            // Draw main segment
            DrawSegment(canvas, centerX, centerY, outerRadius, innerRadius, startAngle, sweepAngle, color);

            startAngle += sweepAngle;
        }

        // Draw subtle shine arc on top-left (premium light reflection)
        canvas.Alpha = 0.08f;
        DrawArc(canvas, centerX, centerY, outerRadius - 2f, -130, 80, Colors.White, 3f);
        canvas.Alpha = 1f;

        // Draw inner circle border (crisp inner edge)
        canvas.StrokeColor = Color.FromArgb("#2d1f5e");
        canvas.StrokeSize = 1.5f;
        canvas.Alpha = 0.6f;
        canvas.DrawCircle(centerX, centerY, innerRadius);
        canvas.Alpha = 1f;
    }

    private void DrawEmptyCircle(ICanvas canvas, RectF dirtyRect)
    {
        float size = Math.Min(dirtyRect.Width, dirtyRect.Height);
        float centerX = dirtyRect.Width / 2;
        float centerY = dirtyRect.Height / 2;
        float radius = (size / 2) - 12;
        float innerRadius = radius * 0.62f;

        Color emptyColor = Color.FromArgb("#2d1f5e");
        
        PathF path = new PathF();
        for (int i = 0; i <= 360; i += 2)
        {
            float angle = i * (float)Math.PI / 180f;
            float x = centerX + radius * (float)Math.Cos(angle);
            float y = centerY + radius * (float)Math.Sin(angle);
            if (i == 0) path.MoveTo(x, y);
            else path.LineTo(x, y);
        }
        for (int i = 360; i >= 0; i -= 2)
        {
            float angle = i * (float)Math.PI / 180f;
            float x = centerX + innerRadius * (float)Math.Cos(angle);
            float y = centerY + innerRadius * (float)Math.Sin(angle);
            path.LineTo(x, y);
        }
        path.Close();
        canvas.FillColor = emptyColor;
        canvas.FillPath(path);
    }

    private void DrawArc(ICanvas canvas, float cx, float cy, float radius, float startDeg, float sweepDeg, Color color, float thickness)
    {
        canvas.StrokeColor = color;
        canvas.StrokeSize = thickness;
        canvas.StrokeLineCap = LineCap.Round;

        float startRad = startDeg * (float)Math.PI / 180f;
        float endRad = (startDeg + sweepDeg) * (float)Math.PI / 180f;
        int segs = Math.Max(10, (int)(Math.Abs(sweepDeg) / 2));

        PathF path = new PathF();
        for (int i = 0; i <= segs; i++)
        {
            float angle = startRad + (endRad - startRad) * i / segs;
            float x = cx + radius * (float)Math.Cos(angle);
            float y = cy + radius * (float)Math.Sin(angle);
            if (i == 0) path.MoveTo(x, y);
            else path.LineTo(x, y);
        }
        canvas.DrawPath(path);
    }

    private void DrawSegment(ICanvas canvas, float centerX, float centerY, float outerRadius, float innerRadius, float startAngle, float sweepAngle, Color color)
    {
        float startRad = startAngle * (float)Math.PI / 180f;
        float endRad = (startAngle + sweepAngle) * (float)Math.PI / 180f;

        PathF path = new PathF();
        float outerStartX = centerX + outerRadius * (float)Math.Cos(startRad);
        float outerStartY = centerY + outerRadius * (float)Math.Sin(startRad);

        path.MoveTo(outerStartX, outerStartY);

        int segments = Math.Max(10, (int)(sweepAngle / 2));
        for (int i = 1; i <= segments; i++)
        {
            float angle = startRad + (endRad - startRad) * i / segments;
            float x = centerX + outerRadius * (float)Math.Cos(angle);
            float y = centerY + outerRadius * (float)Math.Sin(angle);
            path.LineTo(x, y);
        }

        float innerEndX = centerX + innerRadius * (float)Math.Cos(endRad);
        float innerEndY = centerY + innerRadius * (float)Math.Sin(endRad);
        path.LineTo(innerEndX, innerEndY);

        for (int i = segments - 1; i >= 0; i--)
        {
            float angle = startRad + (endRad - startRad) * i / segments;
            float x = centerX + innerRadius * (float)Math.Cos(angle);
            float y = centerY + innerRadius * (float)Math.Sin(angle);
            path.LineTo(x, y);
        }

        path.Close();
        canvas.FillColor = color;
        canvas.FillPath(path);
    }
}

// Document item classes
public class DocumentItem : INotifyPropertyChanged
{
    private string _imageUrl;
    private ImageSource? _resolvedImageSource;

    public string Icon { get; set; }
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public string Date { get; set; }
    public DateTime SortDate { get; set; }
    public bool IsEdited { get; set; }
    public string BadgeLabel { get; set; }
    public Color BadgeBgColor { get; set; }
    public Color BadgeTextColor { get; set; }
    public string DocumentType { get; set; }
    public string Status { get; set; } = "Active"; // Default status
    public DateTime ExpirationDate { get; set; } = DateTime.MaxValue;
    public object? OriginalDocument { get; set; }

    public string ExpirationText
    {
        get
        {
            var loc = LocalizationService.Instance;
            if (ExpirationDate == DateTime.MaxValue)
                return loc["Days_NoExpiration"];
            return loc.Get("Expiry_Format", ExpirationDate.ToString("dd.MM.yyyy"));
        }
    }

    public string DaysLeftText
    {
        get
        {
            if (ExpirationDate == DateTime.MaxValue)
                return "";
            var loc = LocalizationService.Instance;
            var days = (ExpirationDate - DateTime.Now).Days;
            if (days < 0)
                return loc.Get("Days_Overdue", Math.Abs(days));
            else if (days == 0)
                return loc["Days_ExpiresToday"];
            else if (days == 1)
                return loc["Days_OneDay"];
            else
                return loc.Get("Days_Left", days);
        }
    }

    public string ImageUrl
    {
        get => _imageUrl;
        set
        {
            _imageUrl = value;
            OnPropertyChanged(nameof(ImageUrl));
            OnPropertyChanged(nameof(HasImage));
        }
    }

    public ImageSource? ResolvedImageSource
    {
        get => _resolvedImageSource;
        set
        {
            _resolvedImageSource = value;
            OnPropertyChanged(nameof(ResolvedImageSource));
            OnPropertyChanged(nameof(HasImage));
        }
    }

    public bool HasImage => !string.IsNullOrEmpty(ImageUrl);

    public event PropertyChangedEventHandler PropertyChanged;

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public class ExpiringDocumentItem : INotifyPropertyChanged
{
    private string _imageUrl;
    private ImageSource? _resolvedImageSource;

    public string Icon { get; set; }
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public string DaysLeft { get; set; }
    public string DocumentType { get; set; }
    public string Status { get; set; } = "Expiring"; // Default expiring status
    public object? OriginalDocument { get; set; }

    public string ImageUrl
    {
        get => _imageUrl;
        set
        {
            _imageUrl = value;
            OnPropertyChanged(nameof(ImageUrl));
            OnPropertyChanged(nameof(HasImage));
        }
    }

    public ImageSource? ResolvedImageSource
    {
        get => _resolvedImageSource;
        set
        {
            _resolvedImageSource = value;
            OnPropertyChanged(nameof(ResolvedImageSource));
            OnPropertyChanged(nameof(HasImage));
        }
    }

    public bool HasImage => !string.IsNullOrEmpty(ImageUrl);

    public event PropertyChangedEventHandler PropertyChanged;

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}