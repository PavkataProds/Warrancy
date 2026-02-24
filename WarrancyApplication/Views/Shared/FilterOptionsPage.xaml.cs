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

    private void OnDocTypeTemplatesClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Template" ? null : "Template";
        UpdateDocTypeButtonStyles();
    }

    private void OnDocTypeAttachmentsClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Attachment" ? null : "Attachment";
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
        var selectedGradient = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#8b5cf6"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#6366f1"), Offset = 1.0f }
            }
        };
        var normalBg = new SolidColorBrush(Color.FromArgb("#1e2a3e"));
        var selectedStroke = new SolidColorBrush(Color.FromArgb("#a78bfa"));
        var normalStroke = new SolidColorBrush(Color.FromArgb("#3d4f6a"));
        var selectedText = Color.FromArgb("#ffffff");
        var normalText = Color.FromArgb("#cbd5e1");

        WarrantiesButton.Background = _selectedDocType == "Warranty" ? selectedGradient : normalBg;
        WarrantiesButton.Stroke = _selectedDocType == "Warranty" ? selectedStroke : normalStroke;
        WarrantiesLabel.TextColor = _selectedDocType == "Warranty" ? selectedText : normalText;

        ContractsButton.Background = _selectedDocType == "Contract" ? selectedGradient : normalBg;
        ContractsButton.Stroke = _selectedDocType == "Contract" ? selectedStroke : normalStroke;
        ContractsLabel.TextColor = _selectedDocType == "Contract" ? selectedText : normalText;

        InvoicesButton.Background = _selectedDocType == "Invoice" ? selectedGradient : normalBg;
        InvoicesButton.Stroke = _selectedDocType == "Invoice" ? selectedStroke : normalStroke;
        InvoicesLabel.TextColor = _selectedDocType == "Invoice" ? selectedText : normalText;

        CertificatesButton.Background = _selectedDocType == "Certificate" ? selectedGradient : normalBg;
        CertificatesButton.Stroke = _selectedDocType == "Certificate" ? selectedStroke : normalStroke;
        CertificatesLabel.TextColor = _selectedDocType == "Certificate" ? selectedText : normalText;

        TemplatesButton.Background = _selectedDocType == "Template" ? selectedGradient : normalBg;
        TemplatesButton.Stroke = _selectedDocType == "Template" ? selectedStroke : normalStroke;
        TemplatesLabel.TextColor = _selectedDocType == "Template" ? selectedText : normalText;

        AttachmentsButton.Background = _selectedDocType == "Attachment" ? selectedGradient : normalBg;
        AttachmentsButton.Stroke = _selectedDocType == "Attachment" ? selectedStroke : normalStroke;
        AttachmentsLabel.TextColor = _selectedDocType == "Attachment" ? selectedText : normalText;
    }

    private void UpdateStatusButtonStyles()
    {
        var selectedGradient = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#8b5cf6"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#6366f1"), Offset = 1.0f }
            }
        };
        var normalBg = new SolidColorBrush(Color.FromArgb("#1e2a3e"));
        var selectedStroke = new SolidColorBrush(Color.FromArgb("#a78bfa"));
        var normalStroke = new SolidColorBrush(Color.FromArgb("#3d4f6a"));
        var selectedText = Color.FromArgb("#ffffff");
        var normalText = Color.FromArgb("#cbd5e1");

        ActiveStatusButton.Background = _selectedStatus == "Active" ? selectedGradient : normalBg;
        ActiveStatusButton.Stroke = _selectedStatus == "Active" ? selectedStroke : normalStroke;
        ActiveStatusLabel.TextColor = _selectedStatus == "Active" ? selectedText : normalText;

        ExpiringStatusButton.Background = _selectedStatus == "Expiring" ? selectedGradient : normalBg;
        ExpiringStatusButton.Stroke = _selectedStatus == "Expiring" ? selectedStroke : normalStroke;
        ExpiringStatusLabel.TextColor = _selectedStatus == "Expiring" ? selectedText : normalText;

        ExpiredStatusButton.Background = _selectedStatus == "Expired" ? selectedGradient : normalBg;
        ExpiredStatusButton.Stroke = _selectedStatus == "Expired" ? selectedStroke : normalStroke;
        ExpiredStatusLabel.TextColor = _selectedStatus == "Expired" ? selectedText : normalText;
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
}