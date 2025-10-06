using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WarrancyApplication.Views.Main;

public partial class HomePage : ContentPage, INotifyPropertyChanged
{
    private readonly Guid _userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000");
    
    // Data collections
    private List<Warranty> _warranties = new();
    private List<Contract> _contracts = new();
    private List<Invoice> _invoices = new();
    private List<Certificate> _certificates = new();

    // UI properties for data binding
    private string _activeWarrantiesCount = "0";
    private string _expiringCount = "0";
    private string _totalDocumentsCount = "0";
    private string _thisMonthCount = "0";
    private string _welcomeMessage = "Welcome Back!";
    private bool _isEveningTime = false;
    private bool _hasExpiringItems = false;
    private bool _isRefreshing = false;

    public string ActiveWarrantiesCount
    {
        get => _activeWarrantiesCount;
        set => SetProperty(ref _activeWarrantiesCount, value);
    }

    public string ExpiringCount
    {
        get => _expiringCount;
        set => SetProperty(ref _expiringCount, value);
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

    public string WelcomeMessage
    {
        get => _welcomeMessage;
        set => SetProperty(ref _welcomeMessage, value);
    }

    public bool IsEveningTime
    {
        get => _isEveningTime;
        set => SetProperty(ref _isEveningTime, value);
    }

    public bool HasExpiringItems
    {
        get => _hasExpiringItems;
        set => SetProperty(ref _hasExpiringItems, value);
    }

    public bool IsRefreshing
    {
        get => _isRefreshing;
        set => SetProperty(ref _isRefreshing, value);
    }

    // Refresh Command for pull-to-refresh functionality
    public Command RefreshCommand { get; }

    public ObservableCollection<ActivityItem> RecentActivities { get; set; } = new();

    public HomePage()
    {
        InitializeComponent();
        
        // Initialize refresh command
        RefreshCommand = new Command(async () => await ExecuteRefreshCommand());
        
        BindingContext = this;
        SetTimeBasedWelcome();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDashboardData();
    }

    /// <summary>
    /// Executes the refresh command triggered by pull-to-refresh gesture
    /// </summary>
    private async Task ExecuteRefreshCommand()
    {
        try
        {
            IsRefreshing = true;
            await RefreshStatistics();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error during refresh: {ex.Message}");
            await DisplayAlert("Refresh Error", "Failed to refresh data. Please try again.", "OK");
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    /// <summary>
    /// Refreshes all statistics and data on the home page
    /// </summary>
    public async Task RefreshStatistics()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[HomePage] Starting statistics refresh...");
            
            // Show loading state
            ShowLoadingState(true);
            
            // Reload all data from repositories
            await Task.WhenAll(
                LoadWarranties(),
                LoadContracts(),
                LoadInvoices(),
                LoadCertificates()
            );

            // Update all UI elements
            UpdateStatistics();
            SetTimeBasedWelcome();
            LoadRecentActivities();

            System.Diagnostics.Debug.WriteLine("[HomePage] Statistics refresh completed successfully");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomePage] Error refreshing statistics: {ex.Message}");
            throw; // Re-throw to be handled by calling method
        }
        finally
        {
            ShowLoadingState(false);
        }
    }

    /// <summary>
    /// Manual refresh triggered by user action
    /// </summary>
    public async Task ManualRefresh()
    {
        try
        {
            await RefreshStatistics();
            
            // Show brief success feedback
            await Task.Delay(500); // Brief delay to show refresh animation
        }
        catch (Exception ex)
        {
            await DisplayAlert("Refresh Failed", "Could not update statistics. Please check your connection and try again.", "OK");
        }
    }

    private void SetTimeBasedWelcome()
    {
        var hour = DateTime.Now.Hour;
        WelcomeMessage = hour switch
        {
            < 12 => "Good Morning! ??",
            < 17 => "Good Afternoon! ?",
            _ => "Good Evening!"
        };
        
        IsEveningTime = hour >= 17;
    }

    private void UpdateStatistics()
    {
        var now = DateTime.Now;
        var thirtyDaysFromNow = now.AddDays(30);
        var oneMonthAgo = now.AddDays(-30);

        // Active warranties
        var activeWarranties = _warranties.Where(w => w.ExpirationDate > now).Count();
        ActiveWarrantiesCount = activeWarranties.ToString();

        // Expiring soon (within 30 days)
        var expiringWarranties = _warranties.Where(w => 
            w.ExpirationDate > now && w.ExpirationDate <= thirtyDaysFromNow).Count();
        ExpiringCount = expiringWarranties.ToString();
        HasExpiringItems = expiringWarranties > 0;

        // Total documents
        var totalDocs = _warranties.Count + _contracts.Count + _invoices.Count + _certificates.Count;
        TotalDocumentsCount = totalDocs.ToString();

        // Added this month
        var thisMonthDocs = _warranties.Where(w => w.CreatedAt >= oneMonthAgo).Count() +
                           _contracts.Where(c => c.CreatedAt >= oneMonthAgo).Count() +
                           _invoices.Where(i => i.CreatedAt >= oneMonthAgo).Count() +
                           _certificates.Where(c => c.CreatedAt >= oneMonthAgo).Count();
        ThisMonthCount = thisMonthDocs.ToString();
    }

    private async Task LoadDashboardData()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[HomePage] Loading dashboard data...");
            await RefreshStatistics();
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

    private void LoadRecentActivities()
    {
        RecentActivities.Clear();
        var activities = new List<ActivityItem>();

        // Recent warranties
        var recentWarranties = _warranties
            .OrderByDescending(w => w.CreatedAt)
            .Take(2)
            .Select(w => new ActivityItem
            {
                Icon = "active.png",
                Title = $"{w.ProductName} Warranty Added",
                Subtitle = GetTimeAgo(w.CreatedAt),
                IconColor = "Success"
            });

        // Expiring warranties
        var expiringWarranties = _warranties
            .Where(w => w.ExpirationDate > DateTime.Now && w.ExpirationDate <= DateTime.Now.AddDays(30))
            .OrderBy(w => w.ExpirationDate)
            .Take(2)
            .Select(w => new ActivityItem
            {
                Icon = "expired.png",
                Title = $"{w.ProductName} Expiring Soon",
                Subtitle = $"in {(w.ExpirationDate - DateTime.Now).Days} days",
                IconColor = "Warning"
            });

        // Recent contracts
        var recentContracts = _contracts
            .OrderByDescending(c => c.CreatedAt)
            .Take(1)
            .Select(c => new ActivityItem
            {
                Icon = "box.png",
                Title = $"Contract {c.ContractNumber} Added",
                Subtitle = GetTimeAgo(c.CreatedAt),
                IconColor = "Info"
            });

        activities.AddRange(recentWarranties);
        activities.AddRange(expiringWarranties);
        activities.AddRange(recentContracts);

        // Add to observable collection
        foreach (var activity in activities.Take(5))
        {
            RecentActivities.Add(activity);
        }
    }

    private string GetTimeAgo(DateTime date)
    {
        var timeSpan = DateTime.Now - date;
        
        if (timeSpan.Days > 0)
            return timeSpan.Days == 1 ? "yesterday" : $"{timeSpan.Days} days ago";
        if (timeSpan.Hours > 0)
            return timeSpan.Hours == 1 ? "1 hour ago" : $"{timeSpan.Hours} hours ago";
        if (timeSpan.Minutes > 0)
            return timeSpan.Minutes == 1 ? "1 minute ago" : $"{timeSpan.Minutes} minutes ago";
        
        return "just now";
    }

    // Quick Action Handlers
    private async void OnAddWarrantyClicked(object sender, EventArgs e)
    {
        try
        {
            // Navigate to document type selection for adding any document type
            var page = new Views.Shared.DocumentTypeSelectionPage(async () =>
            {
                // Callback when document is added - refresh dashboard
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
            // Check camera permissions first
            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.Camera>();
            }

            if (status == PermissionStatus.Granted)
            {
                // For now, show info about scan functionality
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
            // Show document type selection with the scanned image
            await DisplayAlert("Document Scanned", 
                $"Photo captured: {photo.FileName}\n\nPlease select the document type to continue.", "OK");
            
            // Navigate to document type selection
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

    // Navigation handlers for stats cards
    private async void OnActiveWarrantiesClicked(object sender, EventArgs e)
    {
        try
        {
            // Navigate to All Items page with active filter
            await Shell.Current.GoToAsync("//AllItems");
            
            // Show filter options for active warranties
            var filterPage = new Views.Shared.FilterOptionsPage("Active");
            await Navigation.PushAsync(filterPage);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to navigate: {ex.Message}", "OK");
        }
    }

    private async void OnExpiringClicked(object sender, EventArgs e)
    {
        try
        {
            // Navigate to All Items page with expiring filter
            await Shell.Current.GoToAsync("//AllItems");
            
            // Show filter options for expiring warranties
            var filterPage = new Views.Shared.FilterOptionsPage("Expiring");
            await Navigation.PushAsync(filterPage);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to navigate: {ex.Message}", "OK");
        }
    }

    private async void OnTotalDocumentsClicked(object sender, EventArgs e)
    {
        try
        {
            // Navigate to All Items page
            await Shell.Current.GoToAsync("//AllItems");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to navigate: {ex.Message}", "OK");
        }
    }

    private async void OnThisMonthClicked(object sender, EventArgs e)
    {
        try
        {
            // Navigate to All Items page with recent filter
            await Shell.Current.GoToAsync("//AllItems");
            
            // Show filter options for recent documents
            var filterPage = new Views.Shared.FilterOptionsPage("Recent");
            await Navigation.PushAsync(filterPage);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to navigate: {ex.Message}", "OK");
        }
    }

    // Recent Activity Handler
    private async void OnRecentActivityClicked(object sender, EventArgs e)
    {
        try
        {
            // Navigate to All Items page to show more details
            await Shell.Current.GoToAsync("//AllItems");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Unable to navigate: {ex.Message}", "OK");
        }
    }

    // Manual refresh handler (called by external triggers like buttons)
    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await ManualRefresh();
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

    private void ShowLoadingState(bool isLoading)
    {
        MainRefreshView.IsRefreshing = isLoading;
        IsRefreshing = isLoading;
    }

    /// <summary>
    /// Public method to refresh statistics - can be called from other pages when data changes
    /// </summary>
    public async Task RefreshStatisticsFromExternal()
    {
        try
        {
            await RefreshStatistics();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in external statistics refresh: {ex.Message}");
            // Don't show error dialogs for external calls to avoid interrupting user flow
        }
    }

    /// <summary>
    /// Forces a complete refresh of all statistics and UI elements
    /// </summary>
    public async Task ForceRefresh()
    {
        try
        {
            // Force clear all cached data
            _warranties.Clear();
            _contracts.Clear();
            _invoices.Clear();
            _certificates.Clear();
            RecentActivities.Clear();

            // Reset statistics
            ActiveWarrantiesCount = "0";
            ExpiringCount = "0";
            TotalDocumentsCount = "0";
            ThisMonthCount = "0";
            HasExpiringItems = false;

            // Reload everything
            await RefreshStatistics();
            
            System.Diagnostics.Debug.WriteLine("[HomePage] Force refresh completed");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in force refresh: {ex.Message}");
            await DisplayAlert("Refresh Error", "Failed to refresh all data. Please restart the app if the problem persists.", "OK");
        }
    }
}

public class ActivityItem
{
    public string Icon { get; set; } = "";
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string IconColor { get; set; } = "Gray500";
}