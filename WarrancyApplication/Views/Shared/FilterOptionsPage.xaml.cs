using WarrancyApplication.Models;

namespace WarrancyApplication.Views.Shared;

public partial class FilterOptionsPage : ContentPage
{
    public class FilterSettings
    {
        public string? SelectedCategory { get; set; }
        public int SortOption { get; set; } = 0; // Default to Progress sort
        public bool DateFilterEnabled { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        public bool HasActiveFilters =>
            !string.IsNullOrEmpty(SelectedCategory) ||
            SortOption != 0 ||
            DateFilterEnabled;
    }

    private readonly Action<FilterSettings> _onFiltersApplied;
    private readonly List<string> _availableCategories;
    private readonly FilterSettings? _currentFilters;
    private DateTime _defaultFromDate;
    private DateTime _defaultToDate;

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
                Title = "Active Warranties";
                // Could set specific filters for active items
                break;
            case "expiring":
                Title = "Expiring Soon";
                // Could set specific date range for expiring items
                var thirtyDaysFromNow = DateTime.Now.AddDays(30);
                FromDatePicker.Date = DateTime.Now;
                ToDatePicker.Date = thirtyDaysFromNow;
                break;
            case "recent":
                Title = "Recent Documents";
                // Set date range for recent items (last month)
                FromDatePicker.Date = DateTime.Now.AddDays(-30);
                ToDatePicker.Date = DateTime.Now;
                break;
            default:
                Title = "Filter Options";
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
        var clearSettings = new FilterSettings
        {
            SelectedCategory = null,
            SortOption = 0,
            DateFilterEnabled = false,
            FromDate = null,
            ToDate = null
        };

        _onFiltersApplied?.Invoke(clearSettings);
        await Navigation.PopAsync();
    }
}