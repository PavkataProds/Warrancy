using WarrancyApplication.Models;
using Microsoft.Maui.Controls.Shapes;

namespace WarrancyApplication.Views.Shared;

public partial class FilterOptionsPage : ContentPage
{
    public class FilterSettings
    {
        public string? SelectedCategory { get; set; }
        public string? SelectedDocumentType { get; set; }
        public string? SelectedStatus { get; set; }
        public int SortOption { get; set; } = 0; // Default to Progress sort
        public bool DateFilterEnabled { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? QuickDateFilter { get; set; }

        public bool HasActiveFilters =>
            !string.IsNullOrEmpty(SelectedCategory) ||
            !string.IsNullOrEmpty(SelectedDocumentType) ||
            !string.IsNullOrEmpty(SelectedStatus) ||
            SortOption != 0 ||
            DateFilterEnabled ||
            !string.IsNullOrEmpty(QuickDateFilter);
    }

    private readonly Action<FilterSettings> _onFiltersApplied;
    private readonly List<string> _availableCategories;
    private readonly FilterSettings? _currentFilters;
    private DateTime _defaultFromDate;
    private DateTime _defaultToDate;

    // Track selected filters for UI feedback
    private string? _selectedDocType;
    private string? _selectedStatus;

    public FilterOptionsPage(Action<FilterSettings> onFiltersApplied, List<string> availableCategories, FilterSettings? currentFilters = null)
    {
        InitializeComponent();
        _onFiltersApplied = onFiltersApplied;
        _availableCategories = availableCategories;
        _currentFilters = currentFilters;

        InitializeCategoryPicker();
        SetDefaultDates();
        LoadCurrentFilters();
    }

    // Constructor for simple filter navigation from HomePage
    public FilterOptionsPage(string filterType)
    {
        InitializeComponent();
        _onFiltersApplied = (settings) => { /* Default action - could navigate back */ };
        _availableCategories = new List<string> { "Electronics", "Appliances", "Automotive", "Home & Garden", "Other" };
        
        InitializeCategoryPicker();
        SetDefaultDates();
        
        // Pre-configure based on filter type
        ConfigureForFilterType(filterType);
    }

    private void ConfigureForFilterType(string filterType)
    {
        switch (filterType.ToLower())
        {
            case "active":
                Title = "Active Documents";
                _selectedStatus = "Active";
                UpdateStatusButtonStyles();
                break;
            case "expiring":
                Title = "Expiring Soon";
                _selectedStatus = "Expiring";
                UpdateStatusButtonStyles();
                var thirtyDaysFromNow = DateTime.Now.AddDays(30);
                FromDatePicker.Date = DateTime.Now;
                ToDatePicker.Date = thirtyDaysFromNow;
                break;
            case "recent":
                Title = "Recent Documents";
                FromDatePicker.Date = DateTime.Now.AddDays(-30);
                ToDatePicker.Date = DateTime.Now;
                break;
            default:
                Title = "Advanced Filters";
                break;
        }
    }

    private void InitializeCategoryPicker()
    {
        CategoryPicker.Items.Clear();
        CategoryPicker.Items.Add("All Categories");

        foreach (var category in _availableCategories.OrderBy(c => c))
        {
            CategoryPicker.Items.Add(category);
        }

        CategoryPicker.SelectedIndex = 0;
    }

    private void SetDefaultDates()
    {
        _defaultFromDate = DateTime.Now.AddMonths(-1);
        _defaultToDate = DateTime.Now.AddYears(5);
        
        FromDatePicker.Date = _defaultFromDate;
        ToDatePicker.Date = _defaultToDate;
    }

    private void LoadCurrentFilters()
    {
        if (_currentFilters == null) return;

        // Set category selection
        if (!string.IsNullOrEmpty(_currentFilters.SelectedCategory))
        {
            var categoryIndex = CategoryPicker.Items.IndexOf(_currentFilters.SelectedCategory);
            if (categoryIndex >= 0)
            {
                CategoryPicker.SelectedIndex = categoryIndex;
            }
        }

        // Set document type and status
        _selectedDocType = _currentFilters.SelectedDocumentType;
        _selectedStatus = _currentFilters.SelectedStatus;
        UpdateDocTypeButtonStyles();
        UpdateStatusButtonStyles();

        // Set sort option
        SortPicker.SelectedIndex = _currentFilters.SortOption;

        // Set date filter settings
        if (_currentFilters.FromDate.HasValue)
        {
            FromDatePicker.Date = _currentFilters.FromDate.Value;
        }
        
        if (_currentFilters.ToDate.HasValue)
        {
            ToDatePicker.Date = _currentFilters.ToDate.Value;
        }
    }

    // Document Type Filter Handlers
    private void OnDocTypeWarrantiesClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Warranty" ? null : "Warranty";
        UpdateDocTypeButtonStyles();
    }

    private void OnDocTypeContractsClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Contract" ? null : "Contract";
        UpdateDocTypeButtonStyles();
    }

    private void OnDocTypeInvoicesClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Invoice" ? null : "Invoice";
        UpdateDocTypeButtonStyles();
    }

    private void OnDocTypeCertificatesClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Certificate" ? null : "Certificate";
        UpdateDocTypeButtonStyles();
    }

    // Status Filter Handlers
    private void OnStatusActiveClicked(object sender, EventArgs e)
    {
        _selectedStatus = _selectedStatus == "Active" ? null : "Active";
        UpdateStatusButtonStyles();
    }

    private void OnStatusExpiringClicked(object sender, EventArgs e)
    {
        _selectedStatus = _selectedStatus == "Expiring" ? null : "Expiring";
        UpdateStatusButtonStyles();
    }

    private void OnStatusExpiredClicked(object sender, EventArgs e)
    {
        _selectedStatus = _selectedStatus == "Expired" ? null : "Expired";
        UpdateStatusButtonStyles();
    }

    private void UpdateDocTypeButtonStyles()
    {
        var accentColor = Color.FromArgb("#3b82f6");
        var normalBg = Colors.Transparent;
        var accentText = Color.FromArgb("#f9fafb");
        var normalText = Color.FromArgb("#d1d5db");

        WarrantiesButton.BackgroundColor = _selectedDocType == "Warranty" ? accentColor : normalBg;
        WarrantiesButton.TextColor = _selectedDocType == "Warranty" ? accentText : normalText;

        ContractsButton.BackgroundColor = _selectedDocType == "Contract" ? accentColor : normalBg;
        ContractsButton.TextColor = _selectedDocType == "Contract" ? accentText : normalText;

        InvoicesButton.BackgroundColor = _selectedDocType == "Invoice" ? accentColor : normalBg;
        InvoicesButton.TextColor = _selectedDocType == "Invoice" ? accentText : normalText;

        CertificatesButton.BackgroundColor = _selectedDocType == "Certificate" ? accentColor : normalBg;
        CertificatesButton.TextColor = _selectedDocType == "Certificate" ? accentText : normalText;
    }

    private void UpdateStatusButtonStyles()
    {
        var accentColor = Color.FromArgb("#3b82f6");
        var normalBg = Colors.Transparent;
        var accentText = Color.FromArgb("#f9fafb");
        var normalText = Color.FromArgb("#d1d5db");

        ActiveStatusButton.BackgroundColor = _selectedStatus == "Active" ? accentColor : normalBg;
        ActiveStatusButton.TextColor = _selectedStatus == "Active" ? accentText : normalText;

        ExpiringStatusButton.BackgroundColor = _selectedStatus == "Expiring" ? accentColor : normalBg;
        ExpiringStatusButton.TextColor = _selectedStatus == "Expiring" ? accentText : normalText;

        ExpiredStatusButton.BackgroundColor = _selectedStatus == "Expired" ? accentColor : normalBg;
        ExpiredStatusButton.TextColor = _selectedStatus == "Expired" ? accentText : normalText;
    }

    private bool IsDateFilterActive()
    {
        // Check if the dates are different from the default dates
        return FromDatePicker.Date != _defaultFromDate || ToDatePicker.Date != _defaultToDate;
    }

    private async void OnApplyFiltersClicked(object sender, EventArgs e)
    {
        var dateFilterActive = IsDateFilterActive();
        
        var filterSettings = new FilterSettings
        {
            SelectedCategory = CategoryPicker.SelectedIndex > 0 ? CategoryPicker.Items[CategoryPicker.SelectedIndex] : null,
            SelectedDocumentType = _selectedDocType,
            SelectedStatus = _selectedStatus,
            SortOption = SortPicker.SelectedIndex,
            DateFilterEnabled = dateFilterActive,
            FromDate = dateFilterActive ? FromDatePicker.Date : null,
            ToDate = dateFilterActive ? ToDatePicker.Date : null
        };

        // Validate date range if date filtering is active
        if (dateFilterActive && filterSettings.FromDate > filterSettings.ToDate)
        {
            await DisplayAlert("Invalid Date Range", 
                "The 'From' date cannot be later than the 'To' date. Please adjust your selection.", 
                "OK");
            return;
        }

        _onFiltersApplied?.Invoke(filterSettings);
        await Navigation.PopAsync();
    }

    private async void OnClearFiltersClicked(object sender, EventArgs e)
    {
        // Reset UI
        CategoryPicker.SelectedIndex = 0;
        SortPicker.SelectedIndex = 0;
        SetDefaultDates();
        _selectedDocType = null;
        _selectedStatus = null;
        UpdateDocTypeButtonStyles();
        UpdateStatusButtonStyles();
        
        var clearSettings = new FilterSettings
        {
            SelectedCategory = null,
            SelectedDocumentType = null,
            SelectedStatus = null,
            SortOption = 0,
            DateFilterEnabled = false,
            FromDate = null,
            ToDate = null
        };
        
        _onFiltersApplied?.Invoke(clearSettings);
        await Navigation.PopAsync();
    }
    
    private void OnResetDatesClicked(object sender, EventArgs e)
    {
        SetDefaultDates();
    }
    
    private void OnExpiringSoonClicked(object sender, EventArgs e)
    {
        // Set date range for items expiring in the next 30 days
        FromDatePicker.Date = DateTime.Now;
        ToDatePicker.Date = DateTime.Now.AddDays(30);
        SortPicker.SelectedIndex = 1; // Expiration Date - Earliest First
        _selectedStatus = "Expiring";
        UpdateStatusButtonStyles();
    }
    
    private void OnRecentlyAddedClicked(object sender, EventArgs e)
    {
        // Set date range for recently added items (last 7 days)
        FromDatePicker.Date = DateTime.Now.AddDays(-7);
        ToDatePicker.Date = DateTime.Now;
        SortPicker.SelectedIndex = 0; // Default progress sort
    }
    
    private void OnActiveOnlyClicked(object sender, EventArgs e)
    {
        // Show only active warranties (not expired)
        FromDatePicker.Date = DateTime.Now;
        ToDatePicker.Date = DateTime.Now.AddYears(10);
        SortPicker.SelectedIndex = 1; // Expiration Date - Earliest First
        _selectedStatus = "Active";
        UpdateStatusButtonStyles();
    }
    
    private void OnShowAllClicked(object sender, EventArgs e)
    {
        // Reset to show all items
        CategoryPicker.SelectedIndex = 0;
        SortPicker.SelectedIndex = 0;
        SetDefaultDates();
        _selectedDocType = null;
        _selectedStatus = null;
        UpdateDocTypeButtonStyles();
        UpdateStatusButtonStyles();
    }
}