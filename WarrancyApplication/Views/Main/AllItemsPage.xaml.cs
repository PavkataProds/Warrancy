using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models;
using WarrancyApplication.Views.Add;
using WarrancyApplication.Views.Edit;
using WarrancyApplication.Views.Shared;
using WarrancyApplication.Services;

namespace WarrancyApplication;

[QueryProperty(nameof(InitialDocTypeFilter), "docType")]
[QueryProperty(nameof(InitialStatusFilter), "status")]
public partial class AllItemsPage : ContentPage, INotifyPropertyChanged
{
    private readonly AuthenticationService _authService;
    private readonly IServerHealthService _serverHealth;
    private readonly SubscriptionApiClient _subscriptionClient = new();
    private const int FREE_DOCUMENT_LIMIT = 5;
    private Guid? _userId;

    private CancellationTokenSource? _healthPollingCts;
    private CancellationTokenSource? _fabAnimationCts;

    private readonly SemaphoreSlim _loadGate = new(1, 1);

    private bool _isRefreshing;
    private bool _isOutageVisible;
    private string _outageTitle = string.Empty;
    private string _outageMessage = string.Empty;

    public ICommand RetryCommand { get; }
    public ICommand OpenSettingsCommand { get; }
    public ICommand RefreshCommand { get; }
    
    public RangeObservableCollection<DocumentViewModel> AllDocuments { get; set; } = new();
    public RangeObservableCollection<DocumentViewModel> FilteredDocuments { get; set; } = new();

    // Counter-based suppression: each increment causes the next OnAppearing to skip
    // LoadAllDocumentData. Using a counter (instead of a bool) correctly handles the
    // async timing gap between context-menu dismissal and the edit-page push — both
    // can be in-flight simultaneously, and each needs its own suppression slot.
    private int _suppressAppearingLoadCount;

    // Flag to track whether the first load can use data already fetched by SplashScreen.
    private bool _hasConsumedPreloadedData = false;

    public bool IsRefreshing
    {
        get => _isRefreshing;
        set
        {
            _isRefreshing = value;
            OnPropertyChanged(nameof(IsRefreshing));
        }
    }

    public bool IsOutageVisible
    {
        get => _isOutageVisible;
        set
        {
            _isOutageVisible = value;
            OnPropertyChanged(nameof(IsOutageVisible));
        }
    }

    public string OutageTitle
    {
        get => _outageTitle;
        set
        {
            _outageTitle = value;
            OnPropertyChanged(nameof(OutageTitle));
        }
    }

    public string OutageMessage
    {
        get => _outageMessage;
        set
        {
            _outageMessage = value;
            OnPropertyChanged(nameof(OutageMessage));
        }
    }
    
    private string _searchText = "";
    public string SearchText
    {
        get => _searchText;
        set
        {
            _searchText = value;
            OnPropertyChanged(nameof(SearchText));
            ApplyFilters();
        }
    }

    // Multi-select filter collections
    private HashSet<string> _selectedStatusFilters = new HashSet<string>();
    private HashSet<string> _selectedDocumentTypeFilters = new HashSet<string>();
    
    // Flag to prevent multiple concurrent modal presentations
    private bool _isShowingModal = false;
    
    // Flag to prevent multiple concurrent context menu presentations
    private bool _isShowingContextMenu = false;

    // Flag to prevent concurrent refresh-data calls
    private bool _isRefreshingData = false;
    private bool _autoOpenToPicker  = false;
    private string? _initialDocTypeFilter;
    private string? _initialStatusFilter;
    private bool _hasAppliedInitialFilter;

    // Advanced filter settings
    // Resolved date range set when the More sheet is applied
    private DateTime? _sheetDateFrom;
    private DateTime? _sheetDateTo;

    // ─── More-filters bottom sheet state ─────────────────────────────────────
    private bool _isMoreSheetOpen = false;
    private int  _moreSheetSortOption = 0; // 0=default,1=newest,2=oldest,3=AZ,4=ZA,5=expirySoon,6=expiryLatest
    private string? _moreSheetDateFilter = null; // null,"Week","Month","Year","Custom"

    // chip ON colours
    private static readonly Color ChipOnBg     = Color.FromArgb("#3d2580");
    private static readonly Color ChipOnStroke  = Color.FromArgb("#7c6cf5");
    private static readonly Color ChipOnText    = Color.FromArgb("#e8e0ff");
    // chip OFF colours
    private static readonly Color ChipOffBg     = Color.FromArgb("#38a78bfa");
    private static readonly Color ChipOffStroke = Color.FromArgb("#55a78bfa");
    private static readonly Color ChipOffText   = Color.FromArgb("#c4b5fd");


    // Header animation state
    private double _lastScrollY = 0;
    private bool _isHeaderExpanded = true;
    private bool _isFilterSectionExpanded = true;

    // Scroll position tracking for swipe logic
    private double _currentScrollY = 0;
    private const double TOP_THRESHOLD = 20; // pixels - scroll to top threshold for auto-expand
    private const double COLLAPSE_THRESHOLD = 150; // pixels - scroll down threshold for auto-collapse
    
    // Debouncing to prevent flickering
    private bool _isAnimatingFilterSection = false;
    private double _lastTriggerScrollY = 0; // Track last position where we triggered an animation
    private const double HYSTERESIS = 30; // pixels - prevent rapid toggling near thresholds

    // Filter usage tracking
    private Dictionary<string, int> _filterUsageCount = new Dictionary<string, int>();
    private const string FilterUsageKey = "FilterUsageStats";

    public AllItemsPage()
    {
        InitializeComponent();
        _authService = AuthenticationService.Instance;
        _serverHealth = new ServerHealthService();

        RetryCommand = new Command(async () => await RefreshDataAsync());
        RefreshCommand = new Command(async () => await RefreshDataAsync());
        OpenSettingsCommand = new Command(() =>
        {
            try
            {
                AppInfo.ShowSettingsUI();
            }
            catch
            {
            }
        });

        BindingContext = this;
        LoadFilterUsageStats();
        SetupEventHandlers();

        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    public string? InitialDocTypeFilter
    {
        get => _initialDocTypeFilter;
        set
        {
            _initialDocTypeFilter = value;
            _initialStatusFilter = null;
            _hasAppliedInitialFilter = false;
            TryApplyInitialFilters();
        }
    }

    public string? InitialStatusFilter
    {
        get => _initialStatusFilter;
        set
        {
            _initialStatusFilter = value;
            _initialDocTypeFilter = null;
            _hasAppliedInitialFilter = false;
            TryApplyInitialFilters();
        }
    }

    public void SetInitialDocumentTypeFilter(string docType)
    {
        InitialDocTypeFilter = docType;
    }

    public void SetInitialStatusFilter(string status)
    {
        InitialStatusFilter = status;
    }

    private readonly LocalizationService _loc = LocalizationService.Instance;

    private void ApplyLocalization()
    {
        TitleLabel.Text = _loc["AllItems_MyArchive"];
        SubtitleLabel.Text = _loc["AllItems_AllYourDocs"];
        StatusHeaderLabel.Text = _loc["AllItems_Status"];
        AllFilterLabel.Text = _loc["AllItems_All"];
        ActiveFilterLabel.Text = _loc["AllItems_Active"];
        ExpiringFilterLabel.Text = _loc["AllItems_Expiring"];
        OverdueFilterLabel.Text = _loc["AllItems_Overdue"];
        MoreFilterLabel.Text = _loc["AllItems_More"];
        DocTypeHeaderLabel.Text = _loc["AllItems_DocType"];
        WarrantyFilterLabel.Text = _loc["AllItems_Warranties"];
        ContractFilterLabel.Text = _loc["AllItems_Contracts"];
        InvoiceFilterLabel.Text = _loc["AllItems_Invoices"];
        CertificateFilterLabel.Text = _loc["AllItems_Certificates"];
        TemplateFilterLabel.Text = _loc["AllItems_Templates"];
        OtherFilterLabel.Text = _loc["AllItems_Other"];
        EmptyStateLabel.Text = _loc["AllItems_NoDocsFound"];
        EmptyStateSubLabel.Text = _loc["AllItems_AdjustFilters"];
        SearchEntry.Placeholder = _loc["AllItems_Search"];
        // More sheet labels
        if (FindByName("FilterSortTitleLabel") is Label fst) fst.Text = _loc["AllItems_FilterSort"];
        if (FindByName("FilterSortSubLabel") is Label fss) fss.Text = _loc["AllItems_FilterSortSub"];
        if (FindByName("FilterClearAllLabel") is Label fcal) fcal.Text = _loc["AllItems_ClearAll"];
        if (FindByName("SheetSortByLabel") is Label ssbl) ssbl.Text = _loc["AllItems_SortBy"];
        if (FindByName("SheetStatusSectionLabel") is Label sssl) sssl.Text = _loc["AllItems_Status"];
        if (FindByName("SheetDocTypeSectionLabel") is Label sdtl) sdtl.Text = _loc["AllItems_DocType"];
        if (FindByName("SheetDateRangeLabel") is Label sdrl) sdrl.Text = _loc["AllItems_ExpiryRange"];
        if (FindByName("SheetFromLabel") is Label sfrl) sfrl.Text = _loc["AllItems_From"];
        if (FindByName("SheetToLabel") is Label stol) stol.Text = _loc["AllItems_To"];
        if (FindByName("SheetApplyFiltersLabel") is Label safl) safl.Text = _loc["AllItems_ApplyFilters"];
        // Chip labels via Border.Content
        if (SortNewestChip?.Content is Label snl) snl.Text = _loc["AllItems_SortNewest"];
        if (SortOldestChip?.Content is Label sol) sol.Text = _loc["AllItems_SortOldest"];
        if (SortAZChip?.Content is Label sazl) sazl.Text = _loc["AllItems_SortAZ"];
        if (SortZAChip?.Content is Label szal) szal.Text = _loc["AllItems_SortZA"];
        if (SortExpirySoonChip?.Content is Label sesl) sesl.Text = _loc["AllItems_SortExpirySoonest"];
        if (SortExpiryLatestChip?.Content is Label sell) sell.Text = _loc["AllItems_SortExpiryLatest"];
        if (SheetStatusAllChip?.Content is Label ssacl) ssacl.Text = _loc["AllItems_All"];
        if (SheetStatusActiveChip?.Content is Label ssacl2) ssacl2.Text = _loc["AllItems_Active"];
        if (SheetStatusExpiringChip?.Content is Label ssecl) ssecl.Text = _loc["AllItems_Expiring"];
        if (SheetStatusOverdueChip?.Content is Label ssocl) ssocl.Text = _loc["AllItems_Overdue"];
        if (SheetStatusExpiredChip?.Content is Label ssexcl) ssexcl.Text = _loc["AllItems_Expired"];
        if (SheetTypeWarrantyChip?.Content is Label stwcl) stwcl.Text = _loc["AllItems_Warranties"];
        if (SheetTypeContractChip?.Content is Label stccl) stccl.Text = _loc["AllItems_Contracts"];
        if (SheetTypeInvoiceChip?.Content is Label sticl) sticl.Text = _loc["AllItems_Invoices"];
        if (SheetTypeCertificateChip?.Content is Label stcertcl) stcertcl.Text = _loc["AllItems_Certificates"];
        if (SheetTypeTemplateChip?.Content is Label sttcl) sttcl.Text = _loc["AllItems_Templates"];
        if (SheetTypeOtherChip?.Content is Label stocl) stocl.Text = _loc["AllItems_Other"];
        if (DateWeekChip?.Content is Label dwcl) dwcl.Text = _loc["AllItems_ThisWeek"];
        if (DateMonthChip?.Content is Label dmcl) dmcl.Text = _loc["AllItems_ThisMonth"];
        if (DateYearChip?.Content is Label dycl) dycl.Text = _loc["AllItems_ThisYear"];
        if (DateCustomChip?.Content is Label dccl) dccl.Text = _loc["AllItems_CustomRange"];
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

    private void SetupEventHandlers()
    {
        // Connect add button (now a Border with TapGestureRecognizer)
        var addButton = FindByName("AddButton") as Border;
        if (addButton != null)
        {
            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += OnAddButtonClicked;
            addButton.GestureRecognizers.Add(tapGesture);
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Apply deep-link or external filter requests as soon as the page is visible.
        TryApplyInitialFilters();

        _healthPollingCts?.Cancel();
        _healthPollingCts = null;
        
        // IMPORTANT: Initialize filter buttons immediately with default state
        // This prevents visual glitches and ensures UI is responsive
        UpdateFilterButtons();
        
        // Start the indicator pulse animation to catch user's attention
        StartIndicatorPulseAnimation();
        
        // Start the Add button animations
        StartAddButtonAnimation();
        
        // Get authenticated user ID (this is fast, from SecureStorage cache)
        _userId = await _authService.GetUserIdAsync();
        
        if (!_userId.HasValue)
        {
            await DisplayAlert("Error", "You must be logged in to view documents.", "OK");
            return;
        }
        
        if (!ConnectivityStatusHelper.IsInternetAvailable())
        {
            SetOutageState(ConnectivityStatusHelper.OutageKind.NoInternet);
            return;
        }

        if (!await _serverHealth.IsServerReachableAsync())
        {
            SetOutageState(ConnectivityStatusHelper.OutageKind.ServerUnreachable);
            StartServerHealthPolling();
            return;
        }

        // Kick off initial load (does its own server health checks) without blocking UI.
        // IMPORTANT: Do NOT use Task.Run here. ObservableCollection mutations inside
        // LoadAllDocumentData must be marshalled to the main thread; calling without
        // Task.Run preserves the SynchronizationContext so awaited continuations
        // return to the UI thread.
        if (_suppressAppearingLoadCount > 0)
        {
            _suppressAppearingLoadCount--;
            return;
        }

        // On first appearance after splash, the static repositories are already populated.
        // Skip the expensive API round-trips and just build the view-model list from cache.
        if (!_hasConsumedPreloadedData && RepositoriesHaveData())
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Using pre-loaded data from SplashScreen (skipping API calls)");
            _hasConsumedPreloadedData = true;
            _ = BuildViewModelsFromRepositories();
            return;
        }

        _ = LoadAllDocumentData();
    }
    
    private void StartIndicatorPulseAnimation()
    {
        var indicatorGlowRing = FindByName("IndicatorGlowRing") as Border;
        
        if (indicatorGlowRing != null)
        {
            // Create a very subtle pulsing animation with transparency
            var pulseAnimation = new Animation(v => 
            {
                indicatorGlowRing.Scale = v;
                indicatorGlowRing.Opacity = 0.15 + (v - 1.0) * 0.15; // More subtle opacity range (0.15-0.18)
            }, 1.0, 1.08); // Smaller scale change
            
            pulseAnimation.Commit(
                this, 
                "IndicatorPulse", 
                length: 2000, // Slower animation
                easing: Easing.SinInOut,
                repeat: () => true // Repeat forever
            );
        }
    }

    private void StartAddButtonAnimation()
    {
        _fabAnimationCts?.Cancel();
        _fabAnimationCts = new CancellationTokenSource();
        _ = RunFabAnimationAsync(_fabAnimationCts.Token);
    }

    private async Task RunFabAnimationAsync(CancellationToken token)
    {
        var ring      = FindByName("AddButtonPulseRing") as Border;
        var glowRing  = FindByName("AddButtonGlowRing")  as Border;
        var addButton = FindByName("AddButton")           as Border;

        // Deterministic initial state
        if (ring      != null) { ring.Scale = 1.0;      ring.Opacity = 0; }
        if (glowRing  != null) { glowRing.Scale = 1.0;  glowRing.Opacity = 0.35; }
        if (addButton != null) { addButton.Scale = 1.0; }

        const uint breatheMs = 1100;  // inhale / exhale duration
        const uint ringMs    = 2200;  // ring expands across full inhale+exhale
        const int  pauseMs   = 600;   // rest between cycles

        try
        {
            while (!token.IsCancellationRequested)
            {
                // ── Reset ring while invisible, then kick everything off together ──
                if (ring != null) { ring.Scale = 1.0; ring.Opacity = 0.70; }

                // Phase 1 – Inhale: button + glow grow, ring starts expanding
                var inhale = new List<Task>();
                if (addButton != null) inhale.Add(addButton.ScaleTo(1.06, breatheMs, Easing.SinInOut));
                if (glowRing  != null) inhale.Add(glowRing.FadeTo(0.60,  breatheMs, Easing.SinInOut));
                // Ring runs for the full inhale+exhale cycle — launched but not awaited here
                Task? ringTask = null;
                if (ring != null)
                    ringTask = Task.WhenAll(
                        ring.ScaleTo(1.38, ringMs, Easing.CubicOut),
                        ring.FadeTo(0,    ringMs, Easing.CubicOut)
                    );

                await Task.WhenAll(inhale);
                if (token.IsCancellationRequested) break;

                // Phase 2 – Exhale: button + glow return to rest
                var exhale = new List<Task>();
                if (addButton != null) exhale.Add(addButton.ScaleTo(1.0, breatheMs, Easing.SinInOut));
                if (glowRing  != null) exhale.Add(glowRing.FadeTo(0.35, breatheMs, Easing.SinInOut));
                await Task.WhenAll(exhale);
                if (token.IsCancellationRequested) break;

                // Wait for ring to finish (it runs concurrently with both phases)
                if (ringTask != null) await ringTask;
                if (token.IsCancellationRequested) break;

                await Task.Delay(pauseMs, token);
            }
        }
        catch (TaskCanceledException) { }
    }

    // (kept for potential reuse — no longer called)
    private static async Task RippleLoopAsync(Border? ring, int initialDelayMs, CancellationToken token)
    {
        if (ring == null) return;
        try
        {
            if (initialDelayMs > 0)
                await Task.Delay(initialDelayMs, token);

            while (!token.IsCancellationRequested)
            {
                ring.Scale   = 1.0;
                ring.Opacity = 0.70;
                await Task.WhenAll(
                    ring.ScaleTo(1.38, 2600, Easing.CubicOut),
                    ring.FadeTo(0,    2600, Easing.CubicOut)
                );
                if (token.IsCancellationRequested) break;
                await Task.Delay(400, token);
            }
        }
        catch (TaskCanceledException) { }
    }

    // (kept for potential reuse — no longer called)
    private static async Task BreatheLoopAsync(Border? button, Border? glow, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                var up = new List<Task>();
                if (button != null) up.Add(button.ScaleTo(1.06, 1100, Easing.SinInOut));
                if (glow   != null) up.Add(glow.FadeTo(0.60,   1100, Easing.SinInOut));
                await Task.WhenAll(up);
                if (token.IsCancellationRequested) break;

                var down = new List<Task>();
                if (button != null) down.Add(button.ScaleTo(1.0, 1100, Easing.SinInOut));
                if (glow   != null) down.Add(glow.FadeTo(0.30,  1100, Easing.SinInOut));
                await Task.WhenAll(down);
            }
        }
        catch (TaskCanceledException) { }
    }

    private void LoadFilterUsageStats()
    {
        try
        {
            if (Preferences.ContainsKey(FilterUsageKey))
            {
                var json = Preferences.Get(FilterUsageKey, "{}");
                _filterUsageCount = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, int>>(json) 
                    ?? new Dictionary<string, int>();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error loading filter usage stats: {ex.Message}");
            _filterUsageCount = new Dictionary<string, int>();
        }
    }

    private void SaveFilterUsageStats()
    {
        try
        {
            var json = System.Text.Json.JsonSerializer.Serialize(_filterUsageCount);
            Preferences.Set(FilterUsageKey, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error saving filter usage stats: {ex.Message}");
        }
    }

    private void TrackFilterUsage(string filterType, string filterValue)
    {
        if (string.IsNullOrEmpty(filterValue)) return;

        var key = $"{filterType}_{filterValue}";
        if (_filterUsageCount.ContainsKey(key))
        {
            _filterUsageCount[key]++;
        }
        else
        {
            _filterUsageCount[key] = 1;
        }

        SaveFilterUsageStats();
    }

    private void ReorderFiltersByUsage()
    {
        // Reorder status filters (excluding "All" which stays first)
        var statusContainer = FindByName("StatusFiltersContainer") as StackLayout;
        if (statusContainer != null)
        {
            var allFilter     = FindByName("AllFilter")      as Border;
            var activeFilter  = FindByName("ActiveFilter")   as Border;
            var expiringFilter = FindByName("ExpiringFilter") as Border;
            var overdueFilter = FindByName("OverdueFilter")   as Border;
            var moreButton    = FindByName("MoreFiltersButton") as Border;
            
            var statusFilters = new List<(Border filter, string key, int usage)>();
            
            if (activeFilter != null)
            {
                var usage = _filterUsageCount.TryGetValue("Status_Active", out var count) ? count : 0;
                statusFilters.Add((activeFilter, "Status_Active", usage));
            }
            
            if (expiringFilter != null)
            {
                var usage = _filterUsageCount.TryGetValue("Status_Expiring", out var count) ? count : 0;
                statusFilters.Add((expiringFilter, "Status_Expiring", usage));
            }

            if (overdueFilter != null)
            {
                var usage = _filterUsageCount.TryGetValue("Status_Expired", out var count) ? count : 0;
                statusFilters.Add((overdueFilter, "Status_Expired", usage));
            }
            
            // Sort by usage (descending)
            statusFilters = statusFilters.OrderByDescending(f => f.usage).ToList();
            
            // Clear and rebuild
            statusContainer.Children.Clear();
            
            // Add "All" first
            if (allFilter != null) statusContainer.Children.Add(allFilter);
            
            // Add sorted filters
            foreach (var (filter, _, _) in statusFilters)
            {
                statusContainer.Children.Add(filter);
            }
            
            // Add "More" button last
            if (moreButton != null) statusContainer.Children.Add(moreButton);
        }
        
        // Reorder document type filters
        var docTypeContainer = FindByName("DocTypeFiltersContainer") as StackLayout;
        if (docTypeContainer != null)
        {
            var docTypeFilters = new List<(Border filter, string key, int usage)>();
            
            var warrantyFilter = FindByName("WarrantyFilter") as Border;
            var contractFilter = FindByName("ContractFilter") as Border;
            var invoiceFilter = FindByName("InvoiceFilter") as Border;
            var certificateFilter = FindByName("CertificateFilter") as Border;
            var templateFilter = FindByName("TemplateFilter") as Border;
            var attachmentFilter = FindByName("AttachmentFilter") as Border;
            
            if (warrantyFilter != null)
            {
                var usage = _filterUsageCount.TryGetValue("DocType_Warranty", out var count) ? count : 0;
                docTypeFilters.Add((warrantyFilter, "DocType_Warranty", usage));
            }
            
            if (contractFilter != null)
            {
                var usage = _filterUsageCount.TryGetValue("DocType_Contract", out var count) ? count : 0;
                docTypeFilters.Add((contractFilter, "DocType_Contract", usage));
            }
            
            if (invoiceFilter != null)
            {
                var usage = _filterUsageCount.TryGetValue("DocType_Invoice", out var count) ? count : 0;
                docTypeFilters.Add((invoiceFilter, "DocType_Invoice", usage));
            }
            
            if (certificateFilter != null)
            {
                var usage = _filterUsageCount.TryGetValue("DocType_Certificate", out var count) ? count : 0;
                docTypeFilters.Add((certificateFilter, "DocType_Certificate", usage));
            }
            
            if (templateFilter != null)
            {
                var usage = _filterUsageCount.TryGetValue("DocType_Template", out var count) ? count : 0;
                docTypeFilters.Add((templateFilter, "DocType_Template", usage));
            }
            
            if (attachmentFilter != null)
            {
                var usage = _filterUsageCount.TryGetValue("DocType_Attachment", out var count) ? count : 0;
                docTypeFilters.Add((attachmentFilter, "DocType_Attachment", usage));
            }
            
            // Sort by usage (descending)
            docTypeFilters = docTypeFilters.OrderByDescending(f => f.usage).ToList();
            
            // Clear and rebuild
            docTypeContainer.Children.Clear();
            
            // Add sorted filters
            foreach (var (filter, _, _) in docTypeFilters)
            {
                docTypeContainer.Children.Add(filter);
            }
        }
    }

    // Header shrinking animation on scroll
    private void OnCollectionViewScrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        var scrollY = e.VerticalOffset;
        
        // IMPORTANT: Update current scroll position for swipe logic
        _currentScrollY = scrollY;
        
        var scrollDelta = scrollY - _lastScrollY;
        _lastScrollY = scrollY;

        System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Scroll - Y: {scrollY:F2}, Delta: {scrollDelta:F2}, FilterExpanded: {_isFilterSectionExpanded}, Animating: {_isAnimatingFilterSection}, LastTrigger: {_lastTriggerScrollY:F2}");

        // Determine if we should shrink or expand the header
        if (scrollY > 100 && scrollDelta > 0 && _isHeaderExpanded)
        {
            // Scrolling down - shrink header
            AnimateHeaderShrink();
        }
        else if (scrollY < 50 && !_isHeaderExpanded)
        {
            // Scrolling up or near top - expand header
            AnimateHeaderExpand();
        }

        // Skip if already animating to prevent flicker
        if (_isAnimatingFilterSection)
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Skipping - animation in progress");
            return;
        }

        // Auto-collapse when scrolling down past threshold
        if (scrollY > COLLAPSE_THRESHOLD && _isFilterSectionExpanded)
        {
            // Only apply hysteresis if we're NOT far from the collapse threshold
            // This prevents flickering but allows re-triggering after scrolling away
            bool shouldTrigger = scrollY > (COLLAPSE_THRESHOLD + HYSTERESIS) || 
                                 _lastTriggerScrollY < COLLAPSE_THRESHOLD;
            
            if (shouldTrigger)
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Triggering auto-minimize at Y={scrollY:F2}");
                _lastTriggerScrollY = scrollY;
                _ = AutoMinimizeFilterSection();
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Hysteresis blocking minimize (last: {_lastTriggerScrollY:F2})");
            }
        }
        // Auto-expand when scrolling up to the very top
        else if (scrollY <= TOP_THRESHOLD && !_isFilterSectionExpanded)
        {
            // Only apply hysteresis if we're NOT far from the expand threshold
            // This prevents flickering but allows re-triggering after scrolling away
            bool shouldTrigger = scrollY < (TOP_THRESHOLD - HYSTERESIS) || 
                                 _lastTriggerScrollY > (TOP_THRESHOLD + HYSTERESIS);
            
            if (shouldTrigger)
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Triggering auto-expand at Y={scrollY:F2}");
                _lastTriggerScrollY = scrollY;
                _ = AutoExpandFilterSection();
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Hysteresis blocking expand (last: {_lastTriggerScrollY:F2}, need to be < {TOP_THRESHOLD - HYSTERESIS} or last > {TOP_THRESHOLD + HYSTERESIS})");
            }
        }
    }

    private async Task AutoMinimizeFilterSection()
    {
        if (!_isFilterSectionExpanded || _isAnimatingFilterSection)
            return;

        _isAnimatingFilterSection = true;
        _isFilterSectionExpanded = false;

        var collapsibleSection = FindByName("CollapsibleFilterSection") as StackLayout;
        var subtitleLabel = FindByName("SubtitleLabel") as Label;

        try
        {
            if (collapsibleSection != null && collapsibleSection.IsVisible)
            {
                // Slide up slightly while fading out for a polished feel
                collapsibleSection.TranslationY = 0;
                await Task.WhenAll(
                    collapsibleSection.FadeTo(0, 280, Easing.CubicIn),
                    collapsibleSection.TranslateTo(0, -10, 280, Easing.CubicIn)
                );
                collapsibleSection.IsVisible = false;
                collapsibleSection.TranslationY = 0;
            }

            if (subtitleLabel != null)
            {
                subtitleLabel.IsVisible = true;
                subtitleLabel.Opacity = 0.8;
                subtitleLabel.Text = _loc["AllItems_AllYourDocs"];
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error in AutoMinimizeFilterSection: {ex.Message}");
        }
        finally
        {
            _isAnimatingFilterSection = false;
        }
    }

    private async Task AutoExpandFilterSection()
    {
        if (_isFilterSectionExpanded || _isAnimatingFilterSection)
            return;

        _isAnimatingFilterSection = true;
        _isFilterSectionExpanded = true;

        var collapsibleSection = FindByName("CollapsibleFilterSection") as StackLayout;
        var subtitleLabel = FindByName("SubtitleLabel") as Label;

        try
        {
            if (subtitleLabel != null)
            {
                subtitleLabel.IsVisible = true;
                subtitleLabel.Opacity = 0.8;
                subtitleLabel.Text = "All your documents";
            }

            if (collapsibleSection != null && !collapsibleSection.IsVisible)
            {
                // Start slightly above, then slide down while fading in
                collapsibleSection.TranslationY = -10;
                collapsibleSection.Opacity = 0;
                collapsibleSection.IsVisible = true;
                await Task.WhenAll(
                    collapsibleSection.FadeTo(1, 340, Easing.CubicOut),
                    collapsibleSection.TranslateTo(0, 0, 340, Easing.CubicOut)
                );
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error in AutoExpandFilterSection: {ex.Message}");
        }
        finally
        {
            _isAnimatingFilterSection = false;
        }
    }

    /// <summary>
    /// Resets scroll tracking state and forces the header and filter section
    /// back to their expanded state. Called after modal filter application on
    /// Android where the RecyclerView may report stale scroll offsets after an
    /// ObservableCollection rebuild, preventing the auto-expand logic from
    /// triggering when the user scrolls back to the top.
    /// </summary>
    private void ResetHeaderAndScrollState()
    {
        _lastScrollY = 0;
        _currentScrollY = 0;
        _lastTriggerScrollY = 0;
        _isAnimatingFilterSection = false;

        if (!_isHeaderExpanded)
            AnimateHeaderExpand();

        if (!_isFilterSectionExpanded)
        {
            _isFilterSectionExpanded = true;

            var collapsibleSection = FindByName("CollapsibleFilterSection") as StackLayout;
            if (collapsibleSection != null)
            {
                collapsibleSection.IsVisible = true;
                collapsibleSection.Opacity = 1;
                collapsibleSection.TranslationY = 0;
            }

            var subtitleLabel = FindByName("SubtitleLabel") as Label;
            if (subtitleLabel != null)
            {
                subtitleLabel.IsVisible = true;
                subtitleLabel.Opacity = 0.8;
                subtitleLabel.Text = _loc["AllItems_AllYourDocs"];
            }
        }

        if (FilteredDocuments.Count > 0)
            DocumentsCollectionView.ScrollTo(0, position: ScrollToPosition.Start, animate: false);
    }

    private void AnimateHeaderShrink()
    {
        _isHeaderExpanded = false;
        
        var headerContent = FindByName("HeaderContent") as StackLayout;
        var titleSection = FindByName("TitleSection") as StackLayout;
        var quickFiltersSection = FindByName("QuickFiltersSection") as StackLayout;
        var docTypeFiltersSection = FindByName("DocTypeFiltersSection") as StackLayout;
        var titleLabel = FindByName("TitleLabel") as Label;
        var subtitleLabel = FindByName("SubtitleLabel") as Label;

        if (headerContent != null)
        {
            // Animate header content padding
            var shrinkAnimation = new Animation(v => headerContent.Padding = new Thickness(20, v, 20, v), 24, 12);
            shrinkAnimation.Commit(this, "HeaderShrink", length: 200, easing: Easing.CubicOut);
        }

        if (titleLabel != null)
        {
            // Shrink title font size using Animation (from 22 to 18)
            var fontAnimation = new Animation(v => titleLabel.FontSize = v, 22, 18);
            fontAnimation.Commit(this, "TitleShrink", length: 200, easing: Easing.CubicOut);
        }

        // IMPORTANT: Only hide subtitle if filters are expanded
        // If filters are collapsed, keep subtitle visible to show the "Filters hidden" message
        if (subtitleLabel != null && _isFilterSectionExpanded)
        {
            // Fade out subtitle only when filters are visible
            subtitleLabel.FadeTo(0, 150, Easing.CubicOut).ContinueWith(_ =>
            {
                MainThread.BeginInvokeOnMainThread(() => 
                {
                    if (subtitleLabel != null && _isFilterSectionExpanded)
                    {
                        subtitleLabel.IsVisible = false;
                    }
                });
            });
        }

        if (quickFiltersSection != null)
        {
            // Reduce spacing in filters
            var spacingAnimation = new Animation(v => quickFiltersSection.Spacing = v, 8, 6);
            spacingAnimation.Commit(this, "FilterSpacingShrink", length: 200, easing: Easing.CubicOut);
        }

        if (docTypeFiltersSection != null)
        {
            // Reduce spacing in doc type filters
            var docTypeSpacingAnimation = new Animation(v => docTypeFiltersSection.Spacing = v, 8, 6);
            docTypeSpacingAnimation.Commit(this, "DocTypeFilterSpacingShrink", length: 200, easing: Easing.CubicOut);
        }
    }

    private void AnimateHeaderExpand()
    {
        _isHeaderExpanded = true;
        
        var headerContent = FindByName("HeaderContent") as StackLayout;
        var titleSection = FindByName("TitleSection") as StackLayout;
        var quickFiltersSection = FindByName("QuickFiltersSection") as StackLayout;
        var docTypeFiltersSection = FindByName("DocTypeFiltersSection") as StackLayout;
        var titleLabel = FindByName("TitleLabel") as Label;
        var subtitleLabel = FindByName("SubtitleLabel") as Label;

        if (headerContent != null)
        {
            // Animate header content padding
            var expandAnimation = new Animation(v => headerContent.Padding = new Thickness(20, v, 20, v), 12, 24);
            expandAnimation.Commit(this, "HeaderExpand", length: 200, easing: Easing.CubicOut);
        }

        if (titleLabel != null)
        {
            // Expand title font size using Animation (from 18 to 22)
            var fontAnimation = new Animation(v => titleLabel.FontSize = v, 18, 22);
            fontAnimation.Commit(this, "TitleExpand", length: 200, easing: Easing.CubicOut);
        }

        if (subtitleLabel != null)
        {
            // Fade in subtitle - always make it visible (no MainThread.Invoke needed)
            subtitleLabel.IsVisible = true;
            subtitleLabel.FadeTo(0.8, 200, Easing.CubicOut);
        }

        if (quickFiltersSection != null)
        {
            // Restore spacing in filters
            var spacingAnimation = new Animation(v => quickFiltersSection.Spacing = v, 6, 8);
            spacingAnimation.Commit(this, "FilterSpacingExpand", length: 200, easing: Easing.CubicOut);
        }

        if (docTypeFiltersSection != null)
        {
            // Restore spacing in doc type filters
            var docTypeSpacingAnimation = new Animation(v => docTypeFiltersSection.Spacing = v, 6, 8);
            docTypeSpacingAnimation.Commit(this, "DocTypeFilterSpacingExpand", length: 200, easing: Easing.CubicOut);
        }
    }

    // Status filter tap event handlers
    private void OnAllFilterTapped(object sender, TappedEventArgs e)
    {
        // Clear all filters including More sheet filters
        _selectedStatusFilters.Clear();
        _selectedDocumentTypeFilters.Clear();
        _moreSheetSortOption = 0;
        _moreSheetDateFilter = null;
        _sheetDateFrom       = null;
        _sheetDateTo         = null;
        ApplyFilters();
        UpdateFilterButtons();
        UpdateMoreFilterBadge();
    }

    private void OnActiveFilterTapped(object sender, TappedEventArgs e)
    {
        // Toggle Active filter
        if (_selectedStatusFilters.Contains("Active"))
        {
            _selectedStatusFilters.Remove("Active");
        }
        else
        {
            _selectedStatusFilters.Add("Active");
            TrackFilterUsage("Status", "Active");
        }
        ApplyFilters();
        UpdateStatusFilterButtons();
    }

    private void OnExpiringFilterTapped(object sender, TappedEventArgs e)
    {
        // Toggle Expiring filter
        if (_selectedStatusFilters.Contains("Expiring"))
        {
            _selectedStatusFilters.Remove("Expiring");
        }
        else
        {
            _selectedStatusFilters.Add("Expiring");
            TrackFilterUsage("Status", "Expiring");
        }
        ApplyFilters();
        UpdateStatusFilterButtons();
    }

    private void OnExpiredFilterTapped(object sender, TappedEventArgs e)
    {
        // Toggle Expired filter
        if (_selectedStatusFilters.Contains("Expired"))
        {
            _selectedStatusFilters.Remove("Expired");
        }
        else
        {
            _selectedStatusFilters.Add("Expired");
            TrackFilterUsage("Status", "Expired");
        }
        ApplyFilters();
        UpdateStatusFilterButtons();
    }
    
    private async void OnTitleTapped(object sender, TappedEventArgs e)
    {
        // Toggle filter section when title is tapped
        await ToggleFilterSection();
    }
    
    private async void OnSwipeUp(object sender, SwipedEventArgs e)
    {
        // Swipe up = ALWAYS collapse filters (no scroll position check needed)
        if (_isFilterSectionExpanded)
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Swipe up detected - collapsing filters");
            await ToggleFilterSection();
        }
        else
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Swipe up detected - filters already collapsed");
        }
    }
    
    private async void OnSwipeDown(object sender, SwipedEventArgs e)
    {
        // Swipe down = ONLY expand if at the top of the page
        if (!_isFilterSectionExpanded)
        {
            // More generous threshold for manual gestures (100px instead of 20px)
            if (_currentScrollY <= 100)
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Swipe down at top (scrollY={_currentScrollY:F2}) - expanding filters");
                await ToggleFilterSection();
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Swipe down mid-page (scrollY={_currentScrollY:F2}) - filters stay collapsed");
                // Do nothing - filters stay collapsed when not at top
            }
        }
        else
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Swipe down detected - filters already expanded");
        }
    }
    
    private async Task ToggleFilterSection()
    {
        if (_isAnimatingFilterSection)
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Already animating, skipping toggle");
            return;
        }
        
        _isFilterSectionExpanded = !_isFilterSectionExpanded;
        
        // IMPORTANT: Reset hysteresis tracking when manually toggling
        // This ensures auto-expand/collapse works properly after manual toggle
        _lastTriggerScrollY = _currentScrollY;
        
        var collapsibleSection = FindByName("CollapsibleFilterSection") as StackLayout;
        var collapseIndicator = FindByName("CollapseIndicator") as Microsoft.Maui.Controls.Shapes.Path;
        var indicatorGlowRing = FindByName("IndicatorGlowRing") as Border;
        var subtitleLabel = FindByName("SubtitleLabel") as Label;
        
        _isAnimatingFilterSection = true;
        
        try
        {
            if (collapsibleSection != null)
            {
                if (_isFilterSectionExpanded)
                {
                    // Expand - show filters
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] ToggleFilterSection - EXPANDING");
                    
                    collapsibleSection.IsVisible = true;
                    
                    // Animate both the chevron and glow ring
                    var tasks = new List<Task>
                    {
                        collapsibleSection.FadeTo(1, 200, Easing.CubicOut)
                    };
                    
                    if (collapseIndicator != null)
                        tasks.Add(collapseIndicator.RotateTo(0, 250, Easing.SpringOut));
                        
                    if (indicatorGlowRing != null)
                        tasks.Add(indicatorGlowRing.ScaleTo(1.0, 250, Easing.SpringOut));
                    
                    await Task.WhenAll(tasks);
                    
                    // Update subtitle text AFTER animation - directly, no MainThread.Invoke needed
                    if (subtitleLabel != null)
                    {
                        subtitleLabel.IsVisible = true;
                        subtitleLabel.Opacity = 0.8;
                        subtitleLabel.Text = _loc["AllItems_SubtitleFilters"];
                    }
                }
                else
                {
                    // Collapse - hide filters
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] ToggleFilterSection - COLLAPSING");
                    
                    // Animate both the chevron and glow ring
                    var tasks = new List<Task>
                    {
                        collapsibleSection.FadeTo(0, 150, Easing.CubicIn)
                    };
                    
                    if (collapseIndicator != null)
                        tasks.Add(collapseIndicator.RotateTo(180, 250, Easing.SpringOut));
                        
                    if (indicatorGlowRing != null)
                        tasks.Add(indicatorGlowRing.ScaleTo(1.1, 250, Easing.SpringOut));
                    
                    await Task.WhenAll(tasks);
                    collapsibleSection.IsVisible = false;
                    
                    // Update subtitle text AFTER animation - directly, no MainThread.Invoke needed
                    if (subtitleLabel != null)
                    {
                        subtitleLabel.IsVisible = true;
                        subtitleLabel.Opacity = 0.8;
                        subtitleLabel.Text = _loc["AllItems_SubtitleHidden"];
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error in ToggleFilterSection: {ex.Message}");
        }
        finally
        {
            _isAnimatingFilterSection = false;
        }
    }
    
    private void OnOverdueFilterTapped(object sender, TappedEventArgs e)
    {
        // "Overdue" maps to the "Expired" status value (documents past their expiry date)
        if (_selectedStatusFilters.Contains("Expired"))
            _selectedStatusFilters.Remove("Expired");
        else
        {
            _selectedStatusFilters.Add("Expired");
            TrackFilterUsage("Status", "Expired");
        }
        ApplyFilters();
        UpdateStatusFilterButtons();
    }

    private void OnMoreFiltersTapped(object sender, TappedEventArgs e)
    {
        if (DeviceInfo.Platform == DevicePlatform.Android)
        {
            MainThread.BeginInvokeOnMainThread(async () => await ShowMoreFiltersModal());
        }
        else
        {
            MainThread.BeginInvokeOnMainThread(async () => await ShowMoreSheet());
        }
    }

    /// <summary>
    /// Android-only: opens filters/sort as a modal page (AddDocumentModal pattern)
    /// because the in-page overlay has rendering issues on Android.
    /// </summary>
    private async Task ShowMoreFiltersModal()
    {
        _suppressAppearingLoadCount++;

        var modal = new Views.Shared.MoreFiltersModal(
            _moreSheetSortOption,
            _selectedStatusFilters,
            _selectedDocumentTypeFilters,
            _moreSheetDateFilter,
            _sheetDateFrom,
            _sheetDateTo);

        await Navigation.PushModalAsync(modal);

        // Wait for the modal to be dismissed (same polling pattern as AddDocumentModal)
        while (Navigation.ModalStack.Contains(modal))
        {
            await Task.Delay(100);
        }

        if (modal.WasApplied)
        {
            _moreSheetSortOption          = modal.SortOption;
            _selectedStatusFilters        = modal.StatusFilters;
            _selectedDocumentTypeFilters  = modal.DocTypeFilters;
            _moreSheetDateFilter          = modal.DateFilter;
            _sheetDateFrom                = modal.DateFrom;
            _sheetDateTo                  = modal.DateTo;

            ApplyFilters();
            UpdateFilterButtons();
            UpdateMoreFilterBadge();

            ResetHeaderAndScrollState();
        }
    }

    // Document type filter tap event handlers
    private void OnWarrantyFilterTapped(object sender, TappedEventArgs e)
    {
        // Toggle Warranty filter
        if (_selectedDocumentTypeFilters.Contains("Warranty"))
        {
            _selectedDocumentTypeFilters.Remove("Warranty");
        }
        else
        {
            _selectedDocumentTypeFilters.Add("Warranty");
            TrackFilterUsage("DocType", "Warranty");
        }
        ApplyFilters();
        UpdateDocumentTypeFilterButtons();
    }

    private void OnContractFilterTapped(object sender, TappedEventArgs e)
    {
        // Toggle Contract filter
        if (_selectedDocumentTypeFilters.Contains("Contract"))
        {
            _selectedDocumentTypeFilters.Remove("Contract");
        }
        else
        {
            _selectedDocumentTypeFilters.Add("Contract");
            TrackFilterUsage("DocType", "Contract");
        }
        ApplyFilters();
        UpdateDocumentTypeFilterButtons();
    }

    private void OnInvoiceFilterTapped(object sender, TappedEventArgs e)
    {
        // Toggle Invoice filter
        if (_selectedDocumentTypeFilters.Contains("Invoice"))
        {
            _selectedDocumentTypeFilters.Remove("Invoice");
        }
        else
        {
            _selectedDocumentTypeFilters.Add("Invoice");
            TrackFilterUsage("DocType", "Invoice");
        }
        ApplyFilters();
        UpdateDocumentTypeFilterButtons();
    }

    private void OnCertificateFilterTapped(object sender, TappedEventArgs e)
    {
        // Toggle Certificate filter
        if (_selectedDocumentTypeFilters.Contains("Certificate"))
        {
            _selectedDocumentTypeFilters.Remove("Certificate");
        }
        else
        {
            _selectedDocumentTypeFilters.Add("Certificate");
            TrackFilterUsage("DocType", "Certificate");
        }
        ApplyFilters();
        UpdateDocumentTypeFilterButtons();
    }

    private void OnTemplateFilterTapped(object sender, TappedEventArgs e)
    {
        // Toggle Template filter
        if (_selectedDocumentTypeFilters.Contains("Template"))
        {
            _selectedDocumentTypeFilters.Remove("Template");
        }
        else
        {
            _selectedDocumentTypeFilters.Add("Template");
            TrackFilterUsage("DocType", "Template");
        }
        ApplyFilters();
        UpdateDocumentTypeFilterButtons();
    }

    private void OnAttachmentFilterTapped(object sender, TappedEventArgs e)
    {
        // Toggle Attachment filter
        if (_selectedDocumentTypeFilters.Contains("Attachment"))
        {
            _selectedDocumentTypeFilters.Remove("Attachment");
        }
        else
        {
            _selectedDocumentTypeFilters.Add("Attachment");
            TrackFilterUsage("DocType", "Attachment");
        }
        ApplyFilters();
        UpdateDocumentTypeFilterButtons();
    }

    private void OnElectronicsFilterTapped(object sender, TappedEventArgs e)
    {
        // Electronics is a category, not a status filter
        // This should navigate to advanced filters with Electronics category pre-selected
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
    /// Builds the AllDocuments / FilteredDocuments view-model list from the static
    /// repositories without issuing any API calls. Used when SplashScreen has already
    /// fetched the data.
    /// </summary>
    private async Task BuildViewModelsFromRepositories()
    {
        await _loadGate.WaitAsync();
        try
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Building view models from pre-loaded repository data...");

            await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(ConnectivityStatusHelper.OutageKind.None));

            // Build the document list from repository snapshots (same logic as LoadAllDocumentData)
            var newDocuments = new List<DocumentViewModel>();

            foreach (var warranty in WarrantyRepository.Warranties.ToList())
            {
                var imageElement = warranty.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                newDocuments.Add(new DocumentViewModel
                {
                    Id = warranty.Id,
                    Title = warranty.ProductName,
                    Subtitle = $"{LocalizeCategory(warranty.Category)} • {warranty.SerialNumber ?? _loc["Doc_NoSN"]}",
                    DocumentType = "Warranty",
                    CreatedAt = warranty.CreatedAt,
                    ExpirationDate = warranty.ExpirationDate,
                    Status = GetWarrantyStatus(warranty),
                    Icon = GetCategoryIcon(warranty.Category),
                    IconBackgroundColor = GetIconBackgroundColor("Warranty"),
                    ImageUrl = imageElement?.ImageUrl,
                    OriginalDocument = warranty
                });
            }

            foreach (var contract in ContractRepository.Contracts.ToList())
            {
                var imageElement = contract.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                newDocuments.Add(new DocumentViewModel
                {
                    Id = contract.Id,
                    Title = contract.Title,
                    Subtitle = $"{contract.ContractType} • {contract.ContractNumber}",
                    DocumentType = "Contract",
                    CreatedAt = contract.CreatedAt,
                    ExpirationDate = contract.EndDate,
                    Status = GetContractStatus(contract),
                    Icon = "CT",
                    IconBackgroundColor = GetIconBackgroundColor("Contract"),
                    ImageUrl = imageElement?.ImageUrl,
                    OriginalDocument = contract
                });
            }

            foreach (var invoice in InvoiceRepository.Invoices.ToList())
            {
                var imageElement = invoice.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                newDocuments.Add(new DocumentViewModel
                {
                    Id = invoice.Id,
                    Title = invoice.Title,
                    Subtitle = $"{_loc["Doc_Invoice"]} • {invoice.InvoiceNumber ?? _loc["Doc_NoNumber"]}",
                    DocumentType = "Invoice",
                    CreatedAt = invoice.CreatedAt,
                    ExpirationDate = invoice.DueDate,
                    Status = GetInvoiceStatus(invoice),
                    Icon = "IN",
                    IconBackgroundColor = GetIconBackgroundColor("Invoice"),
                    ImageUrl = imageElement?.ImageUrl,
                    OriginalDocument = invoice
                });
            }

            foreach (var certificate in CertificateRepository.Certificates.ToList())
            {
                var imageElement = certificate.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                newDocuments.Add(new DocumentViewModel
                {
                    Id = certificate.Id,
                    Title = certificate.Title,
                    Subtitle = $"{certificate.CertificateType} • {certificate.IssuingAuthority}",
                    DocumentType = "Certificate",
                    CreatedAt = certificate.CreatedAt,
                    ExpirationDate = certificate.ExpirationDate,
                    Status = GetCertificateStatus(certificate),
                    Icon = "CR",
                    IconBackgroundColor = GetIconBackgroundColor("Certificate"),
                    ImageUrl = imageElement?.ImageUrl,
                    OriginalDocument = certificate
                });
            }

            foreach (var fileDoc in SimpleFileDocumentRepository.FileDocuments.ToList())
            {
                var fileElement = fileDoc.Elements?.OfType<WarrancyApplication.Models.Element.FileElement>().FirstOrDefault();
                var fileInfo = fileElement != null ? fileElement.FileName : "No file";
                newDocuments.Add(new DocumentViewModel
                {
                    Id = fileDoc.Id,
                    Title = fileDoc.Title,
                    Subtitle = $"{_loc["Doc_File"]} • {fileInfo}",
                    DocumentType = "SimpleFileDocument",
                    CreatedAt = fileDoc.CreatedAt,
                    ExpirationDate = fileDoc.FileDate ?? DateTime.Now,
                    Status = "Active",
                    Icon = "F",
                    IconBackgroundColor = GetIconBackgroundColor("SimpleFileDocument"),
                    ImageUrl = null,
                    OriginalDocument = fileDoc
                });
            }

            foreach (var templatedDoc in TemplatedDocumentRepository.TemplatedDocuments.ToList())
            {
                var imageUrl = templatedDoc.FieldValues?
                    .Values
                    .OfType<string>()
                    .FirstOrDefault(v => v.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                                     || v.StartsWith("http://", StringComparison.OrdinalIgnoreCase));

                var docDate = GetTemplatedDocDate(templatedDoc);
                var templatedStatus = "";
                var templatedExpiration = DateTime.MaxValue;
                if (docDate.HasValue)
                {
                    templatedExpiration = docDate.Value;
                    var daysLeft = (docDate.Value.Date - DateTime.Now.Date).Days;
                    templatedStatus = daysLeft < 0 ? "Expired" : daysLeft <= 30 ? "Expiring" : "Active";
                }

                newDocuments.Add(new DocumentViewModel
                {
                    Id = templatedDoc.Id,
                    Title = templatedDoc.Title,
                    Subtitle = $"{_loc["Doc_Custom"]} • {templatedDoc.TemplateName}",
                    DocumentType = "TemplatedDocument",
                    CreatedAt = templatedDoc.CreatedAt,
                    ExpirationDate = templatedExpiration,
                    Status = templatedStatus,
                    Icon = "T",
                    IconBackgroundColor = GetIconBackgroundColor("TemplatedDocument"),
                    ImageUrl = imageUrl,
                    OriginalDocument = templatedDoc
                });
            }

            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Built {newDocuments.Count} total documents from preloaded data");

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                AllDocuments.ReplaceAll(newDocuments);

                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Populated {AllDocuments.Count} documents on main thread (preloaded)");

                ApplyFilters();
                UpdateFilterButtons();
                TryApplyInitialFilters();
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error building view models from preloaded data: {ex.Message}");
        }
        finally
        {
            _loadGate.Release();
        }
    }

    private async Task LoadAllDocumentData()
    {
        await _loadGate.WaitAsync();
        try
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Loading all documents data...");

            if (!ConnectivityStatusHelper.IsInternetAvailable())
            {
                await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(ConnectivityStatusHelper.OutageKind.NoInternet));
                return;
            }

            if (!await _serverHealth.IsServerReachableAsync())
            {
                await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(ConnectivityStatusHelper.OutageKind.ServerUnreachable));
                await MainThread.InvokeOnMainThreadAsync(StartServerHealthPolling);
                return;
            }

            // Only clear outage once we know server is reachable.
            await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(ConnectivityStatusHelper.OutageKind.None));
            
            // Ensure we have a user ID
            if (!_userId.HasValue)
            {
                _userId = await _authService.GetUserIdAsync();
                
                if (!_userId.HasValue)
                {
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] No authenticated user found");
                    return;
                }
            }
            
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Loading documents for user: {_userId.Value}");
            
            // Load all document types in parallel
            await Task.WhenAll(
                WarrantyRepository.LoadUserWarrantiesAsync(_userId.Value),
                ContractRepository.LoadUserContractsAsync(_userId.Value),
                InvoiceRepository.LoadUserInvoicesAsync(_userId.Value),
                CertificateRepository.LoadUserCertificatesAsync(_userId.Value),
                SimpleFileDocumentRepository.LoadUserFileDocumentsAsync(_userId.Value),
                TemplatedDocumentRepository.LoadUserTemplatedDocumentsAsync(_userId.Value)
            );

            if (!ConnectivityStatusHelper.IsInternetAvailable())
            {
                await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(ConnectivityStatusHelper.OutageKind.NoInternet));
                return;
            }

            if (!await _serverHealth.IsServerReachableAsync())
            {
                await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(ConnectivityStatusHelper.OutageKind.ServerUnreachable));
                await MainThread.InvokeOnMainThreadAsync(StartServerHealthPolling);
                return;
            }

            // Only clear outage once we know server is reachable.
            await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(ConnectivityStatusHelper.OutageKind.None));

            // ---- Build document list on the current thread (no UI involvement) ----
            // Snapshot each repository collection with .ToList() to avoid cross-thread
            // enumeration issues if the static ObservableCollections are modified concurrently.
            var newDocuments = new List<DocumentViewModel>();

            // Add warranties with modern icons
            foreach (var warranty in WarrantyRepository.Warranties.ToList())
            {
                var imageElement = warranty.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                var imageUrl = imageElement?.ImageUrl;
                
                newDocuments.Add(new DocumentViewModel
                {
                    Id = warranty.Id,
                    Title = warranty.ProductName,
                    Subtitle = $"{LocalizeCategory(warranty.Category)} • {warranty.SerialNumber ?? _loc["Doc_NoSN"]}",
                    DocumentType = "Warranty",
                    CreatedAt = warranty.CreatedAt,
                    ExpirationDate = warranty.ExpirationDate,
                    Status = GetWarrantyStatus(warranty),
                    Icon = GetCategoryIcon(warranty.Category),
                    IconBackgroundColor = GetIconBackgroundColor("Warranty"),
                    ImageUrl = imageUrl,
                    OriginalDocument = warranty
                });
            }

            // Add contracts with modern icon
            foreach (var contract in ContractRepository.Contracts.ToList())
            {
                var imageElement = contract.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                var imageUrl = imageElement?.ImageUrl;
                
                newDocuments.Add(new DocumentViewModel
                {
                    Id = contract.Id,
                    Title = contract.Title,
                    Subtitle = $"{contract.ContractType} • {contract.ContractNumber}",
                    DocumentType = "Contract",
                    CreatedAt = contract.CreatedAt,
                    ExpirationDate = contract.EndDate,
                    Status = GetContractStatus(contract),
                    Icon = "CT",
                    IconBackgroundColor = GetIconBackgroundColor("Contract"),
                    ImageUrl = imageUrl,
                    OriginalDocument = contract
                });
            }

            // Add invoices with modern icon
            foreach (var invoice in InvoiceRepository.Invoices.ToList())
            {
                var imageElement = invoice.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                var imageUrl = imageElement?.ImageUrl;
                
                newDocuments.Add(new DocumentViewModel
                {
                    Id = invoice.Id,
                    Title = invoice.Title,
                    Subtitle = $"{_loc["Doc_Invoice"]} • {invoice.InvoiceNumber ?? _loc["Doc_NoNumber"]}",
                    DocumentType = "Invoice",
                    CreatedAt = invoice.CreatedAt,
                    ExpirationDate = invoice.DueDate,
                    Status = GetInvoiceStatus(invoice),
                    Icon = "IN",
                    IconBackgroundColor = GetIconBackgroundColor("Invoice"),
                    ImageUrl = imageUrl,
                    OriginalDocument = invoice
                });
            }

            // Add certificates with modern icon
            foreach (var certificate in CertificateRepository.Certificates.ToList())
            {
                var imageElement = certificate.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                var imageUrl = imageElement?.ImageUrl;
                
                newDocuments.Add(new DocumentViewModel
                {
                    Id = certificate.Id,
                    Title = certificate.Title,
                    Subtitle = $"{certificate.CertificateType} • {certificate.IssuingAuthority}",
                    DocumentType = "Certificate",
                    CreatedAt = certificate.CreatedAt,
                    ExpirationDate = certificate.ExpirationDate,
                    Status = GetCertificateStatus(certificate),
                    Icon = "CR",
                    IconBackgroundColor = GetIconBackgroundColor("Certificate"),
                    ImageUrl = imageUrl,
                    OriginalDocument = certificate
                });
            }

            // Add simple file documents with folder icon
            foreach (var fileDoc in SimpleFileDocumentRepository.FileDocuments.ToList())
            {
                var fileElement = fileDoc.Elements?.OfType<WarrancyApplication.Models.Element.FileElement>().FirstOrDefault();
                var fileInfo = fileElement != null ? fileElement.FileName : "No file";
                
                newDocuments.Add(new DocumentViewModel
                {
                    Id = fileDoc.Id,
                    Title = fileDoc.Title,
                    Subtitle = $"{_loc["Doc_File"]} • {fileInfo}",
                    DocumentType = "SimpleFileDocument",
                    CreatedAt = fileDoc.CreatedAt,
                    ExpirationDate = fileDoc.FileDate ?? DateTime.Now,
                    Status = "Active",
                    Icon = "F",
                    IconBackgroundColor = GetIconBackgroundColor("SimpleFileDocument"),
                    ImageUrl = null,
                    OriginalDocument = fileDoc
                });
            }

            // Add templated documents with template icon
            foreach (var templatedDoc in TemplatedDocumentRepository.TemplatedDocuments.ToList())
            {
                // For templated documents, images are stored as blob URLs in FieldValues (keyed by field Guid).
                // Regular field values (text, date, etc.) are never URLs, so the first https:// string is an image.
                var imageUrl = templatedDoc.FieldValues?
                    .Values
                    .OfType<string>()
                    .FirstOrDefault(v => v.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                                     || v.StartsWith("http://", StringComparison.OrdinalIgnoreCase));

                // Detect a date field so we can show a real status badge.
                // DatePicker values are stored as ISO 8601 round-trip strings ("o" format).
                // We prefer template-based lookup, falling back to format detection.
                var docDate = GetTemplatedDocDate(templatedDoc);
                var templatedStatus = "";
                var templatedExpiration = DateTime.MaxValue;
                if (docDate.HasValue)
                {
                    templatedExpiration = docDate.Value;
                    var daysLeft = (docDate.Value.Date - DateTime.Now.Date).Days;
                    templatedStatus = daysLeft < 0 ? "Expired" : daysLeft <= 30 ? "Expiring" : "Active";
                }

                newDocuments.Add(new DocumentViewModel
                {
                    Id = templatedDoc.Id,
                    Title = templatedDoc.Title,
                    Subtitle = $"{_loc["Doc_Custom"]} • {templatedDoc.TemplateName}",
                    DocumentType = "TemplatedDocument",
                    CreatedAt = templatedDoc.CreatedAt,
                    ExpirationDate = templatedExpiration,
                    Status = templatedStatus,
                    Icon = "T",
                    IconBackgroundColor = GetIconBackgroundColor("TemplatedDocument"),
                    ImageUrl = imageUrl,
                    OriginalDocument = templatedDoc
                });
            }

            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Built {newDocuments.Count} total documents");

            // ---- CRITICAL: Update UI-bound ObservableCollections on the main thread ----
            // ObservableCollection is not thread-safe. On iOS, mutating a collection
            // that is bound to a CollectionView off the main thread causes a native
            // UIKit crash (UICollectionView internal consistency assertion).
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                // Mutate the existing collection so the MAUI binding keeps
                // observing it. Replacing with a new instance would break
                // the binding because the shadowed OnPropertyChanged never
                // reaches BindableObject.PropertyChanged.
                AllDocuments.ReplaceAll(newDocuments);

                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Populated {AllDocuments.Count} documents on main thread");

                // Apply initial filters (also mutates FilteredDocuments)
                ApplyFilters();

                UpdateFilterButtons();
                TryApplyInitialFilters();
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error loading documents: {ex.Message}");

            var outageKind = ConnectivityStatusHelper.GetOutageKind(ex);
            await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(outageKind));

            if (outageKind == ConnectivityStatusHelper.OutageKind.ServerUnreachable)
            {
                await MainThread.InvokeOnMainThreadAsync(StartServerHealthPolling);
            }

            if (outageKind == ConnectivityStatusHelper.OutageKind.None)
            {
                await DisplayAlert("Error", "Failed to load documents. Please try again.", "OK");
            }
        }
        finally
        {
            _loadGate.Release();
        }
    }

    private void ApplyFilters()
    {
        var filtered = AllDocuments.AsEnumerable();

        // Apply text search
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            filtered = filtered.Where(d => 
                d.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                d.Subtitle.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                d.DocumentType.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
        }

        // Apply status filters (if any selected)
        if (_selectedStatusFilters.Count > 0)
        {
            filtered = filtered.Where(d =>
            {
                foreach (var statusFilter in _selectedStatusFilters)
                {
                    switch (statusFilter)
                    {
                        case "Active":
                            // Documents with no date field (e.g. TemplatedDocuments without a date)
                            // store Status = "" — treat them as Active so they're not hidden.
                            if (d.Status == "Active" || string.IsNullOrEmpty(d.Status)) return true;
                            break;
                        case "Expiring":
                            if (d.Status == "Expiring" || d.Status == "Due Soon") return true;
                            break;
                        case "Expired":
                            if (d.Status == "Expired" || d.Status == "Overdue") return true;
                            break;
                    }
                }
                return false; // No matching status filter
            });
        }

        // Apply document type filters (if any selected)
        if (_selectedDocumentTypeFilters.Count > 0)
        {
            filtered = filtered.Where(d =>
            {
                // Map chip labels to actual DocumentType values
                if (_selectedDocumentTypeFilters.Contains(d.DocumentType))
                    return true;
                if (_selectedDocumentTypeFilters.Contains("Template") && d.DocumentType == "TemplatedDocument")
                    return true;
                if (_selectedDocumentTypeFilters.Contains("Attachment") && d.DocumentType == "SimpleFileDocument")
                    return true;
                return false;
            });
        }

        // Apply date range from More sheet (resolved on Apply tap)
        // Match docs created in range OR with expiry falling in range (ignoring MaxValue sentinel)
        if (_sheetDateFrom.HasValue && _sheetDateTo.HasValue)
        {
            var rangeEnd = _sheetDateTo.Value.Date.AddDays(1).AddTicks(-1);
            filtered = filtered.Where(d =>
                (d.CreatedAt.Date >= _sheetDateFrom.Value.Date && d.CreatedAt.Date <= _sheetDateTo.Value.Date) ||
                (d.ExpirationDate != DateTime.MaxValue && d.ExpirationDate >= _sheetDateFrom.Value && d.ExpirationDate <= rangeEnd));
        }

        // Apply sort from More sheet
        filtered = _moreSheetSortOption switch
        {
            1 => filtered.OrderByDescending(d => d.CreatedAt),      // Newest created first
            2 => filtered.OrderBy(d => d.CreatedAt),                // Oldest created first
            3 => filtered.OrderBy(d => d.Title),                    // A → Z
            4 => filtered.OrderByDescending(d => d.Title),          // Z → A
            5 => filtered.OrderBy(d => d.ExpirationDate),           // Expiry soonest
            6 => filtered.OrderByDescending(d => d.ExpirationDate), // Expiry latest
            _ => filtered.OrderBy(d => d.ExpirationDate)            // Default
        };

        // Mutate the existing collection so the MAUI binding system
        // (which watches THIS ObservableCollection instance) sees the changes.
        // Replacing the collection object does not work because the page's
        // OnPropertyChanged is shadowed with 'new' and never reaches
        // BindableObject.PropertyChanged that the binding system listens to.
        var resultList = filtered.ToList();
        FilteredDocuments.ReplaceAll(resultList);

        System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Applied filters: {FilteredDocuments.Count} documents shown (Status: [{string.Join(", ", _selectedStatusFilters)}], Type: [{string.Join(", ", _selectedDocumentTypeFilters)}], Search: '{SearchText}', Sort: {_moreSheetSortOption}, Date: {_moreSheetDateFilter ?? "none"})");
    }

    private void TryApplyInitialFilters()
    {
        if (_hasAppliedInitialFilter)
            return;

        if (AllDocuments.Count == 0)
            return;

        var mappedDocType = NormalizeInitialDocTypeFilter(_initialDocTypeFilter);
        var mappedStatus = NormalizeInitialStatusFilter(_initialStatusFilter);

        if (mappedDocType == null && mappedStatus == null)
            return;

        // Opening from Home should focus the requested filters and clear stale filter state.
        SearchText = string.Empty;
        _selectedStatusFilters.Clear();
        _selectedDocumentTypeFilters.Clear();

        if (mappedStatus != null)
            _selectedStatusFilters.Add(mappedStatus);

        if (mappedDocType != null)
            _selectedDocumentTypeFilters.Add(mappedDocType);

        _moreSheetSortOption = 0;
        _moreSheetDateFilter = null;
        _sheetDateFrom = null;
        _sheetDateTo = null;

        ApplyFilters();
        UpdateFilterButtons();
        UpdateMoreFilterBadge();

        // Consume the one-shot Home shortcut so future taps start from a clean state.
        _initialDocTypeFilter = null;
        _initialStatusFilter = null;
        _hasAppliedInitialFilter = true;
    }

    private static string? NormalizeInitialDocTypeFilter(string rawDocType)
    {
        if (string.IsNullOrWhiteSpace(rawDocType))
            return null;

        return rawDocType.Trim().ToLowerInvariant() switch
        {
            "warranty" => "Warranty",
            "contract" => "Contract",
            "invoice" => "Invoice",
            "certificate" => "Certificate",
            "template" or "templateddocument" or "custom" => "Template",
            "file" or "attachment" or "simplefiledocument" => "Attachment",
            _ => null
        };
    }

    private static string? NormalizeInitialStatusFilter(string? rawStatus)
    {
        if (string.IsNullOrWhiteSpace(rawStatus))
            return null;

        return rawStatus.Trim().ToLowerInvariant() switch
        {
            "active" => "Active",
            "expiring" => "Expiring",
            "expired" or "overdue" => "Expired",
            _ => null
        };
    }

    private void UpdateStatusFilterButtons()
    {
        System.Diagnostics.Debug.WriteLine($"[AllItemsPage] UpdateStatusFilterButtons called - Status filters: [{string.Join(", ", _selectedStatusFilters)}], Doc type filters: [{string.Join(", ", _selectedDocumentTypeFilters)}]");
        
        // Update status filter button styles based on selection
        var allFilter      = FindByName("AllFilter")      as Border;
        var activeFilter   = FindByName("ActiveFilter")   as Border;
        var expiringFilter = FindByName("ExpiringFilter") as Border;
        var overdueFilter  = FindByName("OverdueFilter")  as Border;

        // Reset all to inactive style
        ResetFilterButton(allFilter);
        ResetFilterButton(activeFilter);
        ResetFilterButton(expiringFilter);
        ResetFilterButton(overdueFilter);

        // "All" glows only when nothing at all is selected (including More sheet filters)
        bool hasAnyFilters = _selectedStatusFilters.Count > 0
                          || _selectedDocumentTypeFilters.Count > 0
                          || _moreSheetSortOption != 0
                          || _moreSheetDateFilter != null;
        if (!hasAnyFilters)
        {
            SetActiveFilterButton(allFilter);
        }
        else
        {
            if (_selectedStatusFilters.Contains("Active"))   SetActiveFilterButton(activeFilter);
            if (_selectedStatusFilters.Contains("Expiring")) SetActiveFilterButton(expiringFilter);
            if (_selectedStatusFilters.Contains("Expired"))  SetActiveFilterButton(overdueFilter);
        }
    }

    private void UpdateDocumentTypeFilterButtons()
    {
        System.Diagnostics.Debug.WriteLine($"[AllItemsPage] UpdateDocumentTypeFilterButtons called - Doc type filters: [{string.Join(", ", _selectedDocumentTypeFilters)}]");
        
        // Update document type filter button styles
        var warrantyFilter = FindByName("WarrantyFilter") as Border;
        var contractFilter = FindByName("ContractFilter") as Border;
        var invoiceFilter = FindByName("InvoiceFilter") as Border;
        var certificateFilter = FindByName("CertificateFilter") as Border;
        var templateFilter = FindByName("TemplateFilter") as Border;
        var attachmentFilter = FindByName("AttachmentFilter") as Border;

        // Reset all to inactive style (grey)
        ResetFilterButton(warrantyFilter);
        ResetFilterButton(contractFilter);
        ResetFilterButton(invoiceFilter);
        ResetFilterButton(certificateFilter);
        ResetFilterButton(templateFilter);
        ResetFilterButton(attachmentFilter);

        // Activate the selected filters
        if (_selectedDocumentTypeFilters.Contains("Warranty"))
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Activating Warranty button");
            SetActiveFilterButton(warrantyFilter);
        }
        
        if (_selectedDocumentTypeFilters.Contains("Contract"))
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Activating Contract button");
            SetActiveFilterButton(contractFilter);
        }
        
        if (_selectedDocumentTypeFilters.Contains("Invoice"))
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Activating Invoice button");
            SetActiveFilterButton(invoiceFilter);
        }
        
        if (_selectedDocumentTypeFilters.Contains("Certificate"))
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Activating Certificate button");
            SetActiveFilterButton(certificateFilter);
        }
        
        if (_selectedDocumentTypeFilters.Contains("Template"))
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Activating Template button");
            SetActiveFilterButton(templateFilter);
        }
        
        if (_selectedDocumentTypeFilters.Contains("Attachment"))
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Activating Attachment button");
            SetActiveFilterButton(attachmentFilter);
        }
        
        // Also update the "All" button state when doc type changes
        UpdateStatusFilterButtons();
    }

    private void UpdateFilterButtons()
    {
        UpdateStatusFilterButtons();
        UpdateDocumentTypeFilterButtons();
    }

    private void ResetFilterButton(Border? border)
    {
        if (border != null)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] ResetFilterButton called on button: {border.StyleId ?? "unnamed"}");
            
            // CRITICAL: Only use the Background (Brush) property — never
            // BackgroundColor.  Mixing both on the same Border causes the
            // iOS MauiCALayer to hold a stale gradient-paint reference
            // whose internals become null, crashing in DrawGradientPaint.
            border.Background = new SolidColorBrush(Color.FromArgb("#38a78bfa"));
            border.Stroke = new SolidColorBrush(Color.FromArgb("#55a78bfa"));
            border.StrokeThickness = 1;
            border.Shadow = null; // Remove shadow for inactive state
            
            // Handle both single Label and StackLayout with Labels
            if (border.Content is Label label)
            {
                label.TextColor = Color.FromArgb("#c4b5fd"); // Soft lavender text
                label.FontAttributes = FontAttributes.None;
            }
            else if (border.Content is StackLayout stackLayout)
            {
                foreach (var child in stackLayout.Children)
                {
                    if (child is Label childLabel)
                    {
                        childLabel.TextColor = Color.FromArgb("#c4b5fd"); // Soft lavender text
                        childLabel.FontAttributes = FontAttributes.None;
                    }
                }
            }
            
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] ResetFilterButton completed - BG: {border.Background}, Stroke: {border.Stroke}");
        }
    }

    private void SetActiveFilterButton(Border? border)
    {
        if (border != null)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] SetActiveFilterButton called on button: {border.StyleId ?? "unnamed"}");
            
            // Blue-purple gradient background (active state - dark blue)
            var gradient = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0)
            };
            gradient.GradientStops.Add(new GradientStop { Color = Color.FromArgb("#4838b8"), Offset = 0.0f }); // Brighter active purple
            gradient.GradientStops.Add(new GradientStop { Color = Color.FromArgb("#3d2fa0"), Offset = 1.0f }); // Rich deep purple
            
            // CRITICAL: Only use the Background (Brush) property.
            // Never set BackgroundColor — mixing them causes the iOS
            // MauiCALayer crash in DrawGradientPaint.
            border.Background = gradient;
            border.Stroke = new SolidColorBrush(Colors.Transparent);
            border.StrokeThickness = 0;
            
            // Add shadow for active state
            border.Shadow = new Shadow
            {
                Brush = Color.FromArgb("#6366f1"),
                Offset = new Point(0, 3),
                Radius = 10,
                Opacity = 0.35f
            };
            
            // Handle both single Label and StackLayout with Labels
            if (border.Content is Label label)
            {
                label.TextColor = Color.FromArgb("#ffffff"); // White text
                label.FontAttributes = FontAttributes.Bold;
            }
            else if (border.Content is StackLayout stackLayout)
            {
                foreach (var child in stackLayout.Children)
                {
                    if (child is Label childLabel)
                    {
                        childLabel.TextColor = Color.FromArgb("#ffffff"); // White text
                        childLabel.FontAttributes = FontAttributes.Bold;
                    }
                }
            }
            
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] SetActiveFilterButton completed - has gradient, Stroke: {border.Stroke}");
        }
    }

    private bool IsEmoji(string text)
    {
        // Simple check for emoji characters - not used anymore but kept for compatibility
        return !string.IsNullOrEmpty(text) && text.Any(c => c > 127);
    }

    private void OnDocumentSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is DocumentViewModel selectedDoc)
        {
            // Handle document selection - navigate to detail page
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Selected document: {selectedDoc.Title} ({selectedDoc.DocumentType})");
            
            // Show beautiful detail modal with full document summary
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                try
                {
                    var detailModal = new DocumentDetailModal(
                        icon: selectedDoc.Icon,
                        title: selectedDoc.Title,
                        subtitle: selectedDoc.Subtitle,
                        documentType: selectedDoc.DocumentType,
                        status: selectedDoc.Status,
                        expirationText: selectedDoc.ExpirationText,
                        daysLeftText: selectedDoc.DaysLeftText,
                        iconBackgroundColor: selectedDoc.IconBackgroundColor,
                        originalDocument: selectedDoc.OriginalDocument
                    );
                    
                    _suppressAppearingLoadCount++;
                    await Navigation.PushModalAsync(detailModal);
                    
                    // Clear selection
                    ((CollectionView)sender).SelectedItem = null;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Document selection error: {ex.Message}");
                }
            });
        }
    }

    private async void OnContextMenuTapped(object? sender, TappedEventArgs e)
    {
        // Prevent multiple concurrent context menu presentations
        if (_isShowingContextMenu)
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Context menu already showing, ignoring click");
            return;
        }

        try
        {
            if (e.Parameter is not DocumentViewModel document)
                return;

            _isShowingContextMenu = true;
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Context menu clicked for: {document.Title}");

#if ANDROID
            // Use custom bottom sheet modal on Android
            var contextMenu = new DocumentContextMenuModal(document.Title, document.DocumentType);
            await Navigation.PushModalAsync(contextMenu, false);

            // Wait for the modal to fully close and get the selected action
            var selectedAction = await contextMenu.ActionTask;

            switch (selectedAction)
            {
                case DocumentContextMenuModal.MenuAction.Edit:
                    await EditDocument(document);
                    break;
                case DocumentContextMenuModal.MenuAction.Delete:
                    await DeleteDocument(document);
                    break;
                default:
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] User cancelled context menu");
                    break;
            }
#else
            // Show native iOS action sheet (Edit first, Delete second)
            var action = await DisplayActionSheet(document.Title, _loc["Menu_Cancel"], null, _loc["Menu_EditDocument"], _loc["Menu_DeleteDocument"]);

            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Action sheet dismissed. Selected: {action}");

            // Handle the selected action
            switch (action)
            {
                case string s when s == _loc["Menu_EditDocument"]:
                    await EditDocument(document);
                    break;
                case string s when s == _loc["Menu_DeleteDocument"]:
                    await DeleteDocument(document);
                    break;
                default:
                    // User cancelled
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] User cancelled context menu");
                    break;
            }
#endif
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error in context menu: {ex.Message}");
            await DisplayAlert("Error", "An error occurred. Please try again.", "OK");
        }
        finally
        {
            _isShowingContextMenu = false;
        }
    }

    private async Task EditDocument(DocumentViewModel document)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Editing document: {document.Title} ({document.DocumentType})");

            switch (document.DocumentType)
            {
                case "Warranty":
                    var warranty = document.OriginalDocument as Warranty;
                    if (warranty != null)
                    {
                        // Use dedicated EditWarrantyPage instead of AddWarrantyPage
                        var editWarrantyPage = new EditWarrantyPage(warranty, async (updatedWarranty) =>
                        {
                            var success = await WarrantyRepository.UpdateWarrantyAsync(updatedWarranty);
                            if (success)
                            {
                                var newVm = BuildDocumentViewModel(updatedWarranty);
                                if (newVm != null)
                                    await MainThread.InvokeOnMainThreadAsync(() => ReplaceDocumentInLists(document.Id, newVm));
                            }
                            return success;
                        });
                        _suppressAppearingLoadCount++;
                        await Navigation.PushAsync(editWarrantyPage);
                    }
                    break;

                case "Contract":
                    var contract = document.OriginalDocument as Contract;
                    if (contract != null)
                    {
                        // Use dedicated EditContractPage instead of AddContractPage
                        var editContractPage = new EditContractPage(contract, async (updatedContract) =>
                        {
                            var success = await ContractRepository.UpdateContractAsync(updatedContract);
                            if (success)
                            {
                                var newVm = BuildDocumentViewModel(updatedContract);
                                if (newVm != null)
                                    await MainThread.InvokeOnMainThreadAsync(() => ReplaceDocumentInLists(document.Id, newVm));
                            }
                            return success;
                        });
                        _suppressAppearingLoadCount++;
                        await Navigation.PushAsync(editContractPage);
                    }
                    break;

                case "Invoice":
                    var invoice = document.OriginalDocument as Invoice;
                    if (invoice != null)
                    {
                        // Use dedicated EditInvoicePage instead of AddInvoicePage
                        var editInvoicePage = new EditInvoicePage(invoice, async (updatedInvoice) =>
                        {
                            var success = await InvoiceRepository.UpdateInvoiceAsync(updatedInvoice);
                            if (success)
                            {
                                var newVm = BuildDocumentViewModel(updatedInvoice);
                                if (newVm != null)
                                    await MainThread.InvokeOnMainThreadAsync(() => ReplaceDocumentInLists(document.Id, newVm));
                            }
                            return success;
                        });
                        _suppressAppearingLoadCount++;
                        await Navigation.PushAsync(editInvoicePage);
                    }
                    break;

                case "Certificate":
                    var certificate = document.OriginalDocument as Certificate;
                    if (certificate != null)
                    {
                        // Use dedicated EditCertificatePage instead of AddCertificatePage
                        var editCertificatePage = new EditCertificatePage(certificate, async (updatedCertificate) =>
                        {
                            var success = await CertificateRepository.UpdateCertificateAsync(updatedCertificate);
                            if (success)
                            {
                                var newVm = BuildDocumentViewModel(updatedCertificate);
                                if (newVm != null)
                                    await MainThread.InvokeOnMainThreadAsync(() => ReplaceDocumentInLists(document.Id, newVm));
                            }
                            return success;
                        });
                        _suppressAppearingLoadCount++;
                        await Navigation.PushAsync(editCertificatePage);
                    }
                    break;

                case "TemplatedDocument":
                    var templatedDoc = document.OriginalDocument as WarrancyApplication.Models.Types.TemplatedDocument;
                    if (templatedDoc != null)
                    {
                        var editTemplatedPage = new EditTemplatedDocumentPage(templatedDoc, async (updatedDoc) =>
                        {
                            var success = await TemplatedDocumentRepository.UpdateTemplatedDocumentAsync(updatedDoc);
                            if (success)
                            {
                                var newVm = BuildDocumentViewModel(updatedDoc);
                                if (newVm != null)
                                    await MainThread.InvokeOnMainThreadAsync(() => ReplaceDocumentInLists(document.Id, newVm));
                            }
                            return success;
                        });
                        _suppressAppearingLoadCount++;
                        await Navigation.PushAsync(editTemplatedPage);
                    }
                    break;

                case "SimpleFileDocument":
                    var fileDoc = document.OriginalDocument as WarrancyApplication.Models.Types.SimpleFileDocument;
                    if (fileDoc != null)
                    {
                        var editFilePage = new EditSimpleFilePage(fileDoc, async (updatedFile) =>
                        {
                            var success = await SimpleFileDocumentRepository.UpdateSimpleFileDocumentAsync(updatedFile);
                            if (success)
                            {
                                var newVm = BuildDocumentViewModel(updatedFile);
                                if (newVm != null)
                                    await MainThread.InvokeOnMainThreadAsync(() => ReplaceDocumentInLists(document.Id, newVm));
                            }
                            return success;
                        });
                        _suppressAppearingLoadCount++;
                        await Navigation.PushAsync(editFilePage);
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error editing document: {ex.Message}");
            await DisplayAlert("Error", "Failed to open edit page. Please try again.", "OK");
        }
    }

    private async Task DeleteDocument(DocumentViewModel document)
    {
        try
        {
            var confirm = await DisplayAlert(
                _loc["Menu_DeleteDocument"],
                _loc.Get("Delete_Confirm", document.Title),
                _loc["Alert_Delete"],
                _loc["Alert_Cancel"]);

            if (!confirm)
                return;

            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Deleting document: {document.Title} ({document.DocumentType})");

            bool success = false;

            switch (document.DocumentType)
            {
                case "Warranty":
                    success = await WarrantyRepository.DeleteWarrantyAsync(document.Id);
                    break;
                case "Contract":
                    success = await ContractRepository.DeleteContractAsync(document.Id);
                    break;
                case "Invoice":
                    success = await InvoiceRepository.DeleteInvoiceAsync(document.Id);
                    break;
                case "Certificate":
                    success = await CertificateRepository.DeleteCertificateAsync(document.Id);
                    break;
                case "TemplatedDocument":
                    success = await TemplatedDocumentRepository.DeleteTemplatedDocumentAsync(document.Id);
                    break;
                case "SimpleFileDocument":
                    success = await SimpleFileDocumentRepository.DeleteSimpleFileDocumentAsync(document.Id);
                    break;
            }

            if (success)
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Successfully deleted document");
                await MainThread.InvokeOnMainThreadAsync(() => RemoveDocumentFromLists(document));
                await DisplayAlert(_loc["Alert_Success"], _loc["Delete_Success"], _loc["Alert_OK"]);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Failed to delete document");
                await DisplayAlert(_loc["Alert_Error"], _loc["Delete_Error"], _loc["Alert_OK"]);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error deleting document: {ex.Message}");
            await DisplayAlert("Error", $"An error occurred: {ex.Message}", "OK");
        }
    }

    private async void OnAddButtonClicked(object? sender, TappedEventArgs e)
    {
        // Prevent multiple concurrent modal presentations
        if (_isShowingModal)
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Modal already showing, ignoring click");
            return;
        }
        
        try
        {
            _isShowingModal = true;
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Add button clicked - showing modal");

            // --- Document limit gate ---
            var subscription = await _subscriptionClient.GetSubscriptionStatusAsync();
            bool isPremium = subscription != null &&
                             !string.Equals(subscription.SubscriptionTier, "Free", StringComparison.OrdinalIgnoreCase) &&
                             subscription.IsActive;

            if (!isPremium)
            {
                int totalDocs = WarrantyRepository.Warranties.Count + ContractRepository.Contracts.Count +
                                InvoiceRepository.Invoices.Count + CertificateRepository.Certificates.Count +
                                SimpleFileDocumentRepository.FileDocuments.Count +
                                TemplatedDocumentRepository.TemplatedDocuments.Count;
                if (totalDocs >= FREE_DOCUMENT_LIMIT)
                {
#if ANDROID
                    await ShowDocLimitOverlayAsync();
#else
                    await DisplayAlert(
                        "Document Limit Reached",
                        $"You have reached the limit of {FREE_DOCUMENT_LIMIT} free documents.\n\nUpgrade to Premium for unlimited document storage and all other premium features.",
                        "OK");
#endif
                    return;
                }
            }
            // ---------------------------

            // Show custom modal
            var modal = new Views.Shared.AddDocumentModal();
            await Navigation.PushModalAsync(modal);

            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Modal pushed, waiting for dismissal...");
            
            // Wait for the modal to be dismissed (it will be removed from ModalStack)
            while (Navigation.ModalStack.Contains(modal))
            {
                await Task.Delay(100);
            }

            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Modal dismissed. Selected type: {modal.SelectedType}");

            // Navigate based on selection
            switch (modal.SelectedType)
            {
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Warranty:
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Navigating to AddWarrantyPage");
                    var addWarrantyPage = new AddWarrantyPage(async (warranty) =>
                    {
                        var success = await WarrantyRepository.AddWarrantyAsync(warranty);
                        if (success)
                        {
                            await LoadAllDocumentData(); // Refresh the list
                        }
                        return success;
                    });
                    await Navigation.PushAsync(addWarrantyPage);
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Contract:
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Navigating to AddContractPage");
                    var addContractPage = new AddContractPage(async (contract) =>
                    {
                        var success = await ContractRepository.AddContractAsync(contract);
                        if (success)
                        {
                            await LoadAllDocumentData(); // Refresh the list
                        }
                        return success;
                    });
                    await Navigation.PushAsync(addContractPage);
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Invoice:
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Navigating to AddInvoicePage");
                    var addInvoicePage = new AddInvoicePage(async (invoice) =>
                    {
                        var success = await InvoiceRepository.AddInvoiceAsync(invoice);
                        if (success)
                        {
                            await LoadAllDocumentData(); // Refresh the list
                        }
                        return success;
                    });
                    await Navigation.PushAsync(addInvoicePage);
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Certificate:
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Navigating to AddCertificatePage");
                    var addCertificatePage = new AddCertificatePage(async (certificate) =>
                    {
                        var success = await CertificateRepository.AddCertificateAsync(certificate);
                        if (success)
                        {
                            await LoadAllDocumentData(); // Refresh the list
                        }
                        return success;
                    });
                    await Navigation.PushAsync(addCertificatePage);
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.None:
                    // User cancelled, do nothing
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] User cancelled selection");
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.File:
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Navigating to AddSimpleFilePage");
                    var addFilePage = new Views.Add.AddSimpleFilePage(async (fileDocument) =>
                    {
                        var success = await SimpleFileDocumentRepository.AddSimpleFileDocumentAsync(fileDocument);
                        if (success)
                        {
                            await LoadAllDocumentData(); // Refresh the list
                        }
                        return success;
                    });
                    await Navigation.PushAsync(addFilePage);
                    break;
                    
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Custom:
                    if (subscription?.Features?.CanUseCustomTemplates != true)
                    {
                        await DisplayAlert(
                            "Premium Feature",
                            "Custom document templates are a Premium feature.\n\nUpgrade to Premium for custom templates and all other premium features.",
                            "OK");
                        break;
                    }
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Navigating to TemplateListPage");
                    await Navigation.PushAsync(new Views.Templates.TemplateListPage());
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error in OnAddButtonClicked: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Stack trace: {ex.StackTrace}");
            await DisplayAlert("Error", "An error occurred. Please try again.", "OK");
        }
        finally
        {
            _isShowingModal = false;
        }
    }

    // Status calculation methods
    private string GetWarrantyStatus(Warranty warranty)
    {
        var daysUntilExpiration = (warranty.ExpirationDate - DateTime.Now).Days;
        
        if (daysUntilExpiration < 0)
            return "Expired";
        else if (daysUntilExpiration <= 30)
            return "Expiring";
        else
            return "Active";
    }

    private string GetContractStatus(Contract contract)
    {
        var daysUntilEnd = (contract.EndDate - DateTime.Now).Days;
        
        if (daysUntilEnd < 0)
            return "Expired";
        else if (daysUntilEnd <= 30)
            return "Expiring";
        else
            return "Active";
    }

    private string GetInvoiceStatus(Invoice invoice)
    {
        var daysUntilDue = (invoice.DueDate - DateTime.Now).Days;
        
        if (daysUntilDue < 0)
            return "Overdue";
        else if (daysUntilDue <= 7)
            return "Expiring";
        else
            return "Active";
    }

    private string GetCertificateStatus(Certificate certificate)
    {
        var daysUntilExpiration = (certificate.ExpirationDate - DateTime.Now).Days;
        
        if (daysUntilExpiration < 0)
            return "Expired";
        else if (daysUntilExpiration <= 30)
            return "Expiring";
        else
            return "Active";
    }

    private string LocalizeCategory(string? category) =>
        string.IsNullOrEmpty(category) ? "" : _loc[$"Cat_{category}"];

    private string GetCategoryIcon(string category)
    {
        // Return single letter or abbreviation for cleaner look
        return category?.ToLower() switch
        {
            "electronics" => "E",
            "appliances" => "A",
            "automotive" => "C",
            "furniture" => "F",
            "tools" => "T",
            "clothing" => "CL",
            "jewelry" => "J",
            "sports" => "S",
            "books" => "B",
            "toys" => "TY",
            "home & garden" => "H",
            "kitchen" => "K",
            "computer" => "PC",
            "phone" => "P",
            _ => "W"
        };
    }

    // ---------------------------------------------------------------
    // In-place list helpers — used to update/remove after edits/deletes
    // without triggering a full reload (which scrolls back to top).
    // ---------------------------------------------------------------

    /// <summary>
    /// Builds a fresh DocumentViewModel from a raw model object, mirroring
    /// the exact logic in LoadAllDocumentData so callers get identical data.
    /// Returns null for unsupported types.
    /// </summary>
    private DocumentViewModel? BuildDocumentViewModel(object doc)
    {
        switch (doc)
        {
            case Warranty warranty:
            {
                var imgEl = warranty.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                return new DocumentViewModel
                {
                    Id = warranty.Id,
                    Title = warranty.ProductName,
                    Subtitle = $"{LocalizeCategory(warranty.Category)} • {warranty.SerialNumber ?? _loc["Doc_NoSN"]}",
                    DocumentType = "Warranty",
                    CreatedAt = warranty.CreatedAt,
                    ExpirationDate = warranty.ExpirationDate,
                    Status = GetWarrantyStatus(warranty),
                    Icon = GetCategoryIcon(warranty.Category),
                    IconBackgroundColor = GetIconBackgroundColor("Warranty"),
                    ImageUrl = imgEl?.ImageUrl,
                    OriginalDocument = warranty
                };
            }

            case Contract contract:
            {
                var imgEl = contract.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                return new DocumentViewModel
                {
                    Id = contract.Id,
                    Title = contract.Title,
                    Subtitle = $"{contract.ContractType} • {contract.ContractNumber}",
                    DocumentType = "Contract",
                    CreatedAt = contract.CreatedAt,
                    ExpirationDate = contract.EndDate,
                    Status = GetContractStatus(contract),
                    Icon = "CT",
                    IconBackgroundColor = GetIconBackgroundColor("Contract"),
                    ImageUrl = imgEl?.ImageUrl,
                    OriginalDocument = contract
                };
            }

            case Invoice invoice:
            {
                var imgEl = invoice.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                return new DocumentViewModel
                {
                    Id = invoice.Id,
                    Title = invoice.Title,
                    Subtitle = $"{_loc["Doc_Invoice"]} • {invoice.InvoiceNumber ?? _loc["Doc_NoNumber"]}",
                    DocumentType = "Invoice",
                    CreatedAt = invoice.CreatedAt,
                    ExpirationDate = invoice.DueDate,
                    Status = GetInvoiceStatus(invoice),
                    Icon = "IN",
                    IconBackgroundColor = GetIconBackgroundColor("Invoice"),
                    ImageUrl = imgEl?.ImageUrl,
                    OriginalDocument = invoice
                };
            }

            case Certificate certificate:
            {
                var imgEl = certificate.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                return new DocumentViewModel
                {
                    Id = certificate.Id,
                    Title = certificate.Title,
                    Subtitle = $"{certificate.CertificateType} • {certificate.IssuingAuthority}",
                    DocumentType = "Certificate",
                    CreatedAt = certificate.CreatedAt,
                    ExpirationDate = certificate.ExpirationDate,
                    Status = GetCertificateStatus(certificate),
                    Icon = "CR",
                    IconBackgroundColor = GetIconBackgroundColor("Certificate"),
                    ImageUrl = imgEl?.ImageUrl,
                    OriginalDocument = certificate
                };
            }

            case WarrancyApplication.Models.Types.TemplatedDocument td:
            {
                var imageUrl = td.FieldValues?
                    .Values
                    .OfType<string>()
                    .FirstOrDefault(v => v.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                                     || v.StartsWith("http://", StringComparison.OrdinalIgnoreCase));
                var docDate = GetTemplatedDocDate(td);
                var status = "";
                var expiration = DateTime.MaxValue;
                if (docDate.HasValue)
                {
                    expiration = docDate.Value;
                    var daysLeft = (docDate.Value.Date - DateTime.Now.Date).Days;
                    status = daysLeft < 0 ? "Expired" : daysLeft <= 30 ? "Expiring" : "Active";
                }
                return new DocumentViewModel
                {
                    Id = td.Id,
                    Title = td.Title,
                    Subtitle = $"{_loc["Doc_Custom"]} • {td.TemplateName}",
                    DocumentType = "TemplatedDocument",
                    CreatedAt = td.CreatedAt,
                    ExpirationDate = expiration,
                    Status = status,
                    Icon = "T",
                    IconBackgroundColor = GetIconBackgroundColor("TemplatedDocument"),
                    ImageUrl = imageUrl,
                    OriginalDocument = td
                };
            }

            default:
                return null;
        }
    }

    /// <summary>
    /// Replaces both AllDocuments and FilteredDocuments entries whose Id
    /// matches <paramref name="id"/> with the new view-model, preserving
    /// scroll position (no Clear needed).  Must be called on the main thread.
    /// </summary>
    private void ReplaceDocumentInLists(Guid id, DocumentViewModel newVm)
    {
        for (int i = 0; i < AllDocuments.Count; i++)
        {
            if (AllDocuments[i].Id == id)
            {
                AllDocuments[i] = newVm;
                break;
            }
        }

        for (int i = 0; i < FilteredDocuments.Count; i++)
        {
            if (FilteredDocuments[i].Id == id)
            {
                FilteredDocuments[i] = newVm;
                break;
            }
        }
    }

    /// <summary>
    /// Removes <paramref name="doc"/> from both lists without a Clear,
    /// so scroll position is maintained.  Must be called on the main thread.
    /// </summary>
    private void RemoveDocumentFromLists(DocumentViewModel doc)
    {
        AllDocuments.Remove(doc);
        FilteredDocuments.Remove(doc);
    }

    // ---------------------------------------------------------------

    private Color GetIconBackgroundColor(string documentType)
    {
        return documentType switch
        {
            "Warranty" => Color.FromArgb("#4338ca"), // Deep Indigo - matches WarrantyChartStart
            "Contract" => Color.FromArgb("#5b21b6"), // Dark Purple - matches ContractChartStart
            "Invoice" => Color.FromArgb("#7c3aed"), // Vibrant Purple - matches InvoiceChartStart
            "Certificate" => Color.FromArgb("#8b5cf6"), // Light Purple - matches CertificateChartStart
            "SimpleFileDocument" => Color.FromArgb("#6366f1"), // Indigo blue for files
            "TemplatedDocument" => Color.FromArgb("#c9a84c"), // Metallic gold for custom templates
            _ => Color.FromArgb("#4b5563") // Fallback grey
        };
    }

    /// <summary>
    /// Finds the first Date-type field value in a TemplatedDocument's FieldValues.
    /// Prefers template-based lookup (exact FieldType.Date match); falls back to
    /// ISO 8601 round-trip detection for values stored by DatePicker.Date.ToString("o").
    /// Returns null when no date field has been filled in.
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
            // Skip blob URLs (images/files)
            if (strVal.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;

            // If the template is cached, only consider FieldType.Date fields
            if (template != null && Guid.TryParse(kvp.Key, out var fid))
            {
                var field = template.Fields.FirstOrDefault(f => f.Id == fid);
                if (field == null || field.Type != FieldType.Date) continue;
                if (DateTime.TryParse(strVal, out var templatedDate))
                    return templatedDate;
            }
            else
            {
                // No template — only trust ISO 8601 round-trip strings produced by DatePicker
                if (DateTime.TryParseExact(strVal, "o", CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out var isoDate))
                    return isoDate;
            }
        }

        return null;
    }

    public new event PropertyChangedEventHandler? PropertyChanged;
    
    protected new virtual void OnPropertyChanged(String propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private async Task RefreshDataAsync()
    {
        // Prevent overlapping refresh calls (e.g. rapid pull-to-refresh)
        if (_isRefreshingData)
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] RefreshDataAsync - Already refreshing, skipping");
            return;
        }

        _isRefreshingData = true;
        try
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] RefreshDataAsync - Starting refresh");

            if (!ConnectivityStatusHelper.IsInternetAvailable())
            {
                await MainThread.InvokeOnMainThreadAsync(() => SetOutageState(ConnectivityStatusHelper.OutageKind.NoInternet));
                return;
            }

            if (!await _serverHealth.IsServerReachableAsync())
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    SetOutageState(ConnectivityStatusHelper.OutageKind.ServerUnreachable);
                    StartServerHealthPolling();
                });
                return;
            }

            await MainThread.InvokeOnMainThreadAsync(() => IsRefreshing = true);
            
            // Get authenticated user ID
            if (!_userId.HasValue)
            {
                _userId = await _authService.GetUserIdAsync();
            }
            
            if (!_userId.HasValue)
            {
                System.Diagnostics.Debug.WriteLine("[AllItemsPage] RefreshDataAsync - No authenticated user");
                await DisplayAlert("Error", "You must be logged in to refresh documents.", "OK");
                return;
            }
            
            // Reload all document data (LoadAllDocumentData manages its own lock)
            await LoadAllDocumentData();
            
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] RefreshDataAsync - Refresh complete");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] RefreshDataAsync - Error: {ex.Message}");

            var outageKind = ConnectivityStatusHelper.GetOutageKind(ex);
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                SetOutageState(outageKind);

                if (outageKind == ConnectivityStatusHelper.OutageKind.ServerUnreachable)
                {
                    StartServerHealthPolling();
                }
            });

            if (outageKind == ConnectivityStatusHelper.OutageKind.None)
            {
                await DisplayAlert("Error", "Failed to refresh documents. Please try again.", "OK");
            }
        }
        finally
        {
            _isRefreshingData = false;
            await MainThread.InvokeOnMainThreadAsync(() => IsRefreshing = false);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _healthPollingCts?.Cancel();
        _healthPollingCts = null;
        _fabAnimationCts?.Cancel();
        _fabAnimationCts = null;
    }

    private void StartServerHealthPolling()
    {
        if (!IsOutageVisible)
            return;

        // Only poll while the "Server unavailable" banner is visible.
        if (_healthPollingCts != null)
            return;

        var cts = new CancellationTokenSource();
        _healthPollingCts = cts;
        var token = cts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(3), token);

                    // If internet is down, don't treat it as server recovery.
                    if (!ConnectivityStatusHelper.IsInternetAvailable())
                        continue;

                    if (await _serverHealth.IsServerReachableAsync(token))
                    {
                        // Server is back. Clear banner and trigger a full refresh.
                        // RefreshDataAsync must run on the main-thread context so that
                        // repository ObservableCollection mutations (.Clear/.Add) happen
                        // on the main thread. Awaiting InvokeOnMainThreadAsync here blocks
                        // the Task.Run loop until the full refresh finishes, which is fine
                        // because we break immediately after.
                        await MainThread.InvokeOnMainThreadAsync(async () =>
                        {
                            SetOutageState(ConnectivityStatusHelper.OutageKind.None);
                            await RefreshDataAsync();
                        });
                        
                        break;
                    }
                }
            }
            catch
            {
                // ignore
            }
            finally
            {
                // Only clear if we're still the active polling CTS
                if (ReferenceEquals(_healthPollingCts, cts))
                {
                    cts.Cancel();
                    _healthPollingCts = null;
                }
            }
        }, token);
    }


    // ─────────────────────────────────────────────────────────────────────────
    // More Filters sheet – show / hide
    // ─────────────────────────────────────────────────────────────────────────

    private void OnMoreSheetBackdropTapped(object sender, TappedEventArgs e)
        => MainThread.BeginInvokeOnMainThread(async () => await HideMoreSheet());

    private void OnMoreSheetCloseTapped(object sender, TappedEventArgs e)
        => MainThread.BeginInvokeOnMainThread(async () => await HideMoreSheet());

    private async Task ShowMoreSheet()
    {
        if (_isMoreSheetOpen) return;
        _isMoreSheetOpen = true;

        SyncSheetToCurrentState();

        var overlay = FindByName("MoreFiltersOverlay") as Grid;
        var sheet   = FindByName("MoreFiltersSheet")   as Border;
        if (overlay == null || sheet == null) return;

        // Make interactive before animating (no IsVisible toggle = no blur)
        overlay.InputTransparent = false;

        await Task.WhenAll(
            overlay.FadeTo(1, 200, Easing.CubicOut),
            sheet.TranslateTo(0, 0, 320, Easing.CubicOut)
        );
    }

    private async Task HideMoreSheet()
    {
        if (!_isMoreSheetOpen) return;

        var overlay = FindByName("MoreFiltersOverlay") as Grid;
        var sheet   = FindByName("MoreFiltersSheet")   as Border;
        if (overlay == null || sheet == null) return;

        await Task.WhenAll(
            overlay.FadeTo(0, 220, Easing.CubicIn),
            sheet.TranslateTo(0, 900, 260, Easing.CubicIn)
        );

        overlay.InputTransparent = true;
        _isMoreSheetOpen = false;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Swipe-down to dismiss (matches AddDocumentModal pattern)
    // ─────────────────────────────────────────────────────────────────────────
    private double _sheetPanStartY;

    private void OnMoreSheetPanUpdated(object sender, PanUpdatedEventArgs e)
    {
        var sheet = FindByName("MoreFiltersSheet") as Border;
        if (sheet == null || !_isMoreSheetOpen) return;

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _sheetPanStartY = sheet.TranslationY;
                break;

            case GestureStatus.Running:
                var newY = _sheetPanStartY + e.TotalY;
                if (newY > 0)
                {
                    sheet.TranslationY = newY;
                    var overlay = FindByName("MoreFiltersOverlay") as Grid;
                    if (overlay != null)
                        overlay.Opacity = Math.Max(0.1, 1.0 - newY / 600.0);
                }
                break;

            case GestureStatus.Completed:
                if (sheet.TranslationY > 120)
                {
                    _ = HideMoreSheet();
                }
                else
                {
                    // Snap back
                    var overlay = FindByName("MoreFiltersOverlay") as Grid;
                    _ = Task.WhenAll(
                        sheet.TranslateTo(0, 0, 280, Easing.SpringOut),
                        overlay != null ? overlay.FadeTo(1, 200, Easing.CubicOut) : Task.CompletedTask
                    );
                }
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Sync chip visuals → current filter state
    // ─────────────────────────────────────────────────────────────────────────

    private void SyncSheetToCurrentState()
    {
        SetSheetChip("SortNewestChip",       "SortNewestChip",       _moreSheetSortOption == 1);
        SetSheetChip("SortOldestChip",       "SortOldestChip",       _moreSheetSortOption == 2);
        SetSheetChip("SortAZChip",           "SortAZChip",           _moreSheetSortOption == 3);
        SetSheetChip("SortZAChip",           "SortZAChip",           _moreSheetSortOption == 4);
        SetSheetChip("SortExpirySoonChip",   "SortExpirySoonChip",   _moreSheetSortOption == 5);
        SetSheetChip("SortExpiryLatestChip", "SortExpiryLatestChip", _moreSheetSortOption == 6);

        bool noStatus = _selectedStatusFilters.Count == 0;
        SetSheetChip("SheetStatusAllChip",      "SheetStatusAllChip",      noStatus);
        SetSheetChip("SheetStatusActiveChip",   "SheetStatusActiveChip",   _selectedStatusFilters.Contains("Active"));
        SetSheetChip("SheetStatusExpiringChip", "SheetStatusExpiringChip", _selectedStatusFilters.Contains("Expiring"));
        SetSheetChip("SheetStatusOverdueChip",  "SheetStatusOverdueChip",  _selectedStatusFilters.Contains("Overdue"));
        SetSheetChip("SheetStatusExpiredChip",  "SheetStatusExpiredChip",  _selectedStatusFilters.Contains("Expired"));

        SetSheetChip("SheetTypeWarrantyChip",     "SheetTypeWarrantyChip",     _selectedDocumentTypeFilters.Contains("Warranty"));
        SetSheetChip("SheetTypeContractChip",     "SheetTypeContractChip",     _selectedDocumentTypeFilters.Contains("Contract"));
        SetSheetChip("SheetTypeInvoiceChip",      "SheetTypeInvoiceChip",      _selectedDocumentTypeFilters.Contains("Invoice"));
        SetSheetChip("SheetTypeCertificateChip",  "SheetTypeCertificateChip",  _selectedDocumentTypeFilters.Contains("Certificate"));
        SetSheetChip("SheetTypeTemplateChip",     "SheetTypeTemplateChip",     _selectedDocumentTypeFilters.Contains("Template"));
        SetSheetChip("SheetTypeOtherChip",        "SheetTypeOtherChip",        _selectedDocumentTypeFilters.Contains("Attachment"));

        SetSheetChip("DateWeekChip",   "DateWeekChip",   _moreSheetDateFilter == "Week");
        SetSheetChip("DateMonthChip",  "DateMonthChip",  _moreSheetDateFilter == "Month");
        SetSheetChip("DateYearChip",   "DateYearChip",   _moreSheetDateFilter == "Year");
        SetSheetChip("DateCustomChip", "DateCustomChip", _moreSheetDateFilter == "Custom");

        var customGrid = FindByName("CustomDateGrid") as Grid;
        if (customGrid != null) customGrid.IsVisible = (_moreSheetDateFilter == "Custom");
    }

    private void SetSheetChip(string borderName, string labelHint, bool active)
    {
        var border = FindByName(borderName) as Border;
        if (border == null) return;
        border.BackgroundColor = active ? ChipOnBg    : ChipOffBg;
        border.Stroke          = active ? new SolidColorBrush(ChipOnStroke) : new SolidColorBrush(ChipOffStroke);
        if (border.Content is Label lbl)
            lbl.TextColor = active ? ChipOnText : ChipOffText;
    }

    private void UpdateMoreFilterBadge()
    {
        int n = (_moreSheetSortOption != 0 ? 1 : 0)
              + (_moreSheetDateFilter != null ? 1 : 0)
              + (_selectedStatusFilters.Contains("Expired") ? 1 : 0); // Expired only in More sheet

        // Never show the yellow badge — style the button itself as active/inactive instead
        if (FindByName("MoreFilterBadge") is Border badge)
            badge.IsVisible = false;

        var btn      = FindByName("MoreFiltersButton") as Border;
        var btnLabel = FindByName("MoreFilterLabel")   as Label;
        if (btn == null || btnLabel == null) return;

        if (n > 0)
        {
            // Match SetActiveFilterButton: gradient background, no stroke, shadow, white bold text
            var gradient = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint   = new Point(1, 0)
            };
            gradient.GradientStops.Add(new GradientStop { Color = Color.FromArgb("#4838b8"), Offset = 0.0f });
            gradient.GradientStops.Add(new GradientStop { Color = Color.FromArgb("#3d2fa0"), Offset = 1.0f });
            btn.Background      = gradient;
            btn.Stroke          = new SolidColorBrush(Colors.Transparent);
            btn.StrokeThickness = 0;
            btn.Shadow = new Shadow
            {
                Brush   = Color.FromArgb("#6366f1"),
                Offset  = new Point(0, 3),
                Radius  = 10,
                Opacity = 0.35f
            };
            btnLabel.TextColor      = Colors.White;
            btnLabel.FontAttributes = FontAttributes.Bold;
        }
        else
        {
            // Restore original "More" button inactive style
            btn.Background      = new SolidColorBrush(Color.FromArgb("#18ffffff"));
            btn.Stroke          = new SolidColorBrush(Color.FromArgb("#6366f1"));
            btn.StrokeThickness = 2;
            btn.Shadow          = null;
            btnLabel.TextColor      = Color.FromArgb("#6366f1");
            btnLabel.FontAttributes = FontAttributes.Bold;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Sort chip handlers
    // ─────────────────────────────────────────────────────────────────────────

    private void OnSortNewestTapped(object s, TappedEventArgs e)
    {
        _moreSheetSortOption = _moreSheetSortOption == 1 ? 0 : 1;
        SyncSheetToCurrentState();
    }

    private void OnSortOldestTapped(object s, TappedEventArgs e)
    {
        _moreSheetSortOption = _moreSheetSortOption == 2 ? 0 : 2;
        SyncSheetToCurrentState();
    }

    private void OnSortAZTapped(object s, TappedEventArgs e)
    {
        _moreSheetSortOption = _moreSheetSortOption == 3 ? 0 : 3;
        SyncSheetToCurrentState();
    }

    private void OnSortZATapped(object s, TappedEventArgs e)
    {
        _moreSheetSortOption = _moreSheetSortOption == 4 ? 0 : 4;
        SyncSheetToCurrentState();
    }

    private void OnSortExpirySoonTapped(object s, TappedEventArgs e)
    {
        _moreSheetSortOption = _moreSheetSortOption == 5 ? 0 : 5;
        SyncSheetToCurrentState();
    }

    private void OnSortExpiryLatestTapped(object s, TappedEventArgs e)
    {
        _moreSheetSortOption = _moreSheetSortOption == 6 ? 0 : 6;
        SyncSheetToCurrentState();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Status chip handlers (in-sheet)
    // ─────────────────────────────────────────────────────────────────────────

    private void OnSheetStatusAllTapped(object s, TappedEventArgs e)
    {
        _selectedStatusFilters.Clear();
        SyncSheetToCurrentState();
    }

    private void OnSheetStatusActiveTapped(object s, TappedEventArgs e)
    {
        ToggleSheetStatus("Active");
    }

    private void OnSheetStatusExpiringTapped(object s, TappedEventArgs e)
    {
        ToggleSheetStatus("Expiring");
    }

    private void OnSheetStatusOverdueTapped(object s, TappedEventArgs e)
    {
        ToggleSheetStatus("Overdue");
    }

    private void OnSheetStatusExpiredTapped(object s, TappedEventArgs e)
    {
        ToggleSheetStatus("Expired");
    }

    private void ToggleSheetStatus(string status)
    {
        if (_selectedStatusFilters.Contains(status))
            _selectedStatusFilters.Remove(status);
        else
            _selectedStatusFilters.Add(status);
        SyncSheetToCurrentState();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Doc-type chip handlers (in-sheet)
    // ─────────────────────────────────────────────────────────────────────────

    private void OnSheetTypeWarrantyTapped(object s, TappedEventArgs e)     => ToggleSheetDocType("Warranty");
    private void OnSheetTypeContractTapped(object s, TappedEventArgs e)     => ToggleSheetDocType("Contract");
    private void OnSheetTypeInvoiceTapped(object s, TappedEventArgs e)      => ToggleSheetDocType("Invoice");
    private void OnSheetTypeCertificateTapped(object s, TappedEventArgs e)  => ToggleSheetDocType("Certificate");
    private void OnSheetTypeTemplateTapped(object s, TappedEventArgs e)     => ToggleSheetDocType("Template");
    private void OnSheetTypeOtherTapped(object s, TappedEventArgs e)        => ToggleSheetDocType("Attachment");

    private void ToggleSheetDocType(string dt)
    {
        if (_selectedDocumentTypeFilters.Contains(dt))
            _selectedDocumentTypeFilters.Remove(dt);
        else
            _selectedDocumentTypeFilters.Add(dt);
        SyncSheetToCurrentState();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Date range chip handlers
    // ─────────────────────────────────────────────────────────────────────────

    private void OnDateWeekTapped(object s, TappedEventArgs e)
    {
        _moreSheetDateFilter = _moreSheetDateFilter == "Week" ? null : "Week";
        if (_moreSheetDateFilter == "Week")
        {
            var now = DateTime.Now;
            var start = now.AddDays(-(int)now.DayOfWeek + (int)DayOfWeek.Monday);
            var fromPicker = FindByName("SheetFromDatePicker") as DatePicker;
            var toPicker   = FindByName("SheetToDatePicker")   as DatePicker;
            if (fromPicker != null) fromPicker.Date = start;
            if (toPicker   != null) toPicker.Date   = start.AddDays(6);
        }
        SyncSheetToCurrentState();
    }

    private void OnDateMonthTapped(object s, TappedEventArgs e)
    {
        _moreSheetDateFilter = _moreSheetDateFilter == "Month" ? null : "Month";
        if (_moreSheetDateFilter == "Month")
        {
            var now = DateTime.Now;
            var fromPicker = FindByName("SheetFromDatePicker") as DatePicker;
            var toPicker   = FindByName("SheetToDatePicker")   as DatePicker;
            if (fromPicker != null) fromPicker.Date = new DateTime(now.Year, now.Month, 1);
            if (toPicker   != null) toPicker.Date   = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));
        }
        SyncSheetToCurrentState();
    }

    private void OnDateYearTapped(object s, TappedEventArgs e)
    {
        _moreSheetDateFilter = _moreSheetDateFilter == "Year" ? null : "Year";
        if (_moreSheetDateFilter == "Year")
        {
            var fromPicker = FindByName("SheetFromDatePicker") as DatePicker;
            var toPicker   = FindByName("SheetToDatePicker")   as DatePicker;
            if (fromPicker != null) fromPicker.Date = new DateTime(DateTime.Now.Year, 1, 1);
            if (toPicker   != null) toPicker.Date   = new DateTime(DateTime.Now.Year, 12, 31);
        }
        SyncSheetToCurrentState();
    }

    private async void OnDateCustomTapped(object s, TappedEventArgs e)
    {
        if (_moreSheetDateFilter == "Custom")
        {
            // Already active — collapse and deselect
            _moreSheetDateFilter = null;
            _autoOpenToPicker = false;
            SetDateBorderHighlight("SheetFromBorder", false);
            SetDateBorderHighlight("SheetToBorder", false);
            SyncSheetToCurrentState();
            return;
        }

        _moreSheetDateFilter = "Custom";
        SyncSheetToCurrentState();
        _autoOpenToPicker = true;
        SetDateBorderHighlight("SheetFromBorder", true);
        SetDateBorderHighlight("SheetToBorder", false);
        await Task.Delay(150);
        if (FindByName("SheetFromDatePicker") is DatePicker fromPicker)
        {
            fromPicker.Unfocus();
            await Task.Delay(50);
            fromPicker.Focus();
        }
    }

    private void OnSheetFromDateSelected(object s, DateChangedEventArgs e)
    {
        SetDateBorderHighlight("SheetFromBorder", false);
        if (!_autoOpenToPicker) return;
        _autoOpenToPicker = false;
        SetDateBorderHighlight("SheetToBorder", true);
        if (FindByName("SheetToDatePicker") is DatePicker toPicker)
            toPicker.Focus();
    }

    private void OnSheetToDateSelected(object s, DateChangedEventArgs e)
    {
        SetDateBorderHighlight("SheetToBorder", false);
    }

    private void SetDateBorderHighlight(string name, bool highlight)
    {
        if (FindByName(name) is not Border b) return;
        b.Stroke          = new SolidColorBrush(highlight ? Color.FromArgb("#a5b4fc") : Color.FromArgb("#4f46e5"));
        b.BackgroundColor = highlight ? Color.FromArgb("#2d2b6b") : Color.FromArgb("#1e1b4b");
        b.StrokeThickness = highlight ? 2 : 1;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Apply / Clear
    // ─────────────────────────────────────────────────────────────────────────

    private void OnMoreSheetClearTapped(object s, TappedEventArgs e)
    {
        _selectedStatusFilters.Clear();
        _selectedDocumentTypeFilters.Clear();
        _moreSheetSortOption = 0;
        _moreSheetDateFilter = null;
        _sheetDateFrom       = null;
        _sheetDateTo         = null;
        SyncSheetToCurrentState();
        ApplyFilters();
        UpdateFilterButtons();
        UpdateMoreFilterBadge();
    }

    private async void OnMoreSheetApplyTapped(object s, TappedEventArgs e)
    {
        // Resolve date range from pickers when a date preset or custom range is active
        if (_moreSheetDateFilter != null)
        {
            var fromPicker = FindByName("SheetFromDatePicker") as DatePicker;
            var toPicker   = FindByName("SheetToDatePicker")   as DatePicker;
            _sheetDateFrom = fromPicker?.Date;
            _sheetDateTo   = toPicker?.Date;
        }
        else
        {
            _sheetDateFrom = null;
            _sheetDateTo   = null;
        }

        ApplyFilters();
        UpdateFilterButtons();
        UpdateMoreFilterBadge();
        await HideMoreSheet();
    }

    #region Document Limit Overlay (Android)

    private TaskCompletionSource<bool>? _docLimitTcs;

    private async Task ShowDocLimitOverlayAsync()
    {
        _docLimitTcs = new TaskCompletionSource<bool>();

        DocLimitOverlayTitle.Text = "Document Limit Reached";
        DocLimitOverlayMessage.Text = $"You have reached the limit of {FREE_DOCUMENT_LIMIT} free documents.\n\nUpgrade to Premium for unlimited document storage and all other premium features.";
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

}

public class DocumentViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string DocumentType { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpirationDate { get; set; }
    public string Status { get; set; } = "";
    public string Icon { get; set; } = ""; // For category/type icon display
    public required Color IconBackgroundColor { get; set; }
    public required object OriginalDocument { get; set; }
    
    // Image URL from blob storage (null if no image uploaded)
    public string? ImageUrl { get; set; }
    
    // Determine if we should show image or icon
    public bool HasImage => !string.IsNullOrEmpty(ImageUrl);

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

    // StatusDisplay returns localized string; Status keeps English for color / filter logic
    public string StatusDisplay
    {
        get
        {
            var loc = LocalizationService.Instance;
            return Status.ToLower() switch
            {
                "active" => loc["Status_Active"],
                "expiring" => loc["Status_Expiring"],
                "expired" => loc["Status_Expired"],
                "overdue" => loc["Status_Overdue"],
                _ => Status
            };
        }
    }
    
    // StatusColor for binding (matches status gradient colors)
    public Color StatusColor
    {
        get
        {
            return Status.ToLower() switch
            {
                "active" => Color.FromArgb("#10b981"),      // Green
                "expiring" or "due soon" => Color.FromArgb("#f59e0b"), // Orange
                "expired" or "overdue" => Color.FromArgb("#ef4444"),   // Red
                _ => Color.FromArgb("#64748b") // Grey
            };
        }
    }

    /// <summary>
    /// Simple solid colour for the status badge background.
    /// Replaces the data-bound LinearGradientBrush that crashed the
    /// iOS native MauiCALayer when CollectionView items were recycled.
    /// </summary>
    public Color StatusBackgroundColor
    {
        get
        {
            return Status.ToLower() switch
            {
                "active" => Color.FromArgb("#0d1f16"),          // Very dark green tint
                "expiring" or "due soon" => Color.FromArgb("#1f1402"), // Very dark amber tint
                "expired" or "overdue" => Color.FromArgb("#1f0a0a"),   // Very dark red tint
                _ => Color.FromArgb("#141b26") // Dark grey
            };
        }
    }

    /// <summary>
    /// True when the status badge should be shown.
    /// Hidden for TemplatedDocuments that have no date field filled in.
    /// </summary>
    public bool ShowStatusBadge => !string.IsNullOrEmpty(Status);
}