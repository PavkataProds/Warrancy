using WarrancyApplication.Models;

namespace WarrancyApplication.Views.Shared;

public partial class FilterOptionsPage : ContentPage
{
    public class FilterSettings
    {
        public string? SelectedCategory { get; set; }
        public string? SelectedDocumentType { get; set; }
        public string? SelectedStatus { get; set; }
        public int SortOption { get; set; } = 0;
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

    private readonly Action<FilterSettings>? _onFiltersApplied;
    private readonly List<string> _availableCategories;
    private readonly FilterSettings? _currentFilters;
    private DateTime _defaultFromDate;
    private DateTime _defaultToDate;

    private string? _selectedDocType;
    private string? _selectedStatus;
    private string? _selectedQuickDate;

    // Selected chip style - matches the app indigo accent
    private static readonly Brush SelectedBg = new SolidColorBrush(Color.FromArgb("#4338ca"));
    private static readonly Brush SelectedStroke = new SolidColorBrush(Color.FromArgb("#6366f1"));
    private static readonly Color SelectedText = Color.FromArgb("#ffffff");

    // Normal chip style - matches AllItemsPage filter chips
    private static readonly Brush NormalBg = new SolidColorBrush(Color.FromArgb("#10ffffff"));
    private static readonly Brush NormalStroke = new SolidColorBrush(Color.FromArgb("#25ffffff"));
    private static readonly Color NormalText = Color.FromArgb("#94a3b8");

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

    public FilterOptionsPage(string filterType)
    {
        InitializeComponent();
        _onFiltersApplied = (settings) => { };
        _availableCategories = new List<string> { "Electronics", "Appliances", "Automotive", "Home & Garden", "Other" };
        InitializeCategoryPicker();
        SetDefaultDates();
        ConfigureForFilterType(filterType);
    }

    private void ConfigureForFilterType(string filterType)
    {
        switch (filterType.ToLower())
        {
            case "active":
                _selectedStatus = "Active";
                UpdateStatusButtonStyles();
                break;
            case "expiring":
                _selectedStatus = "Expiring";
                UpdateStatusButtonStyles();
                FromDatePicker.Date = DateTime.Now;
                ToDatePicker.Date = DateTime.Now.AddDays(30);
                break;
            case "recent":
                FromDatePicker.Date = DateTime.Now.AddDays(-30);
                ToDatePicker.Date = DateTime.Now;
                break;
        }
        UpdateActiveCount();
    }

    private void InitializeCategoryPicker()
    {
        CategoryPicker.Items.Clear();
        CategoryPicker.Items.Add("All Categories");
        foreach (var category in _availableCategories.OrderBy(c => c))
            CategoryPicker.Items.Add(category);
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

        if (!string.IsNullOrEmpty(_currentFilters.SelectedCategory))
        {
            var idx = CategoryPicker.Items.IndexOf(_currentFilters.SelectedCategory);
            if (idx >= 0) CategoryPicker.SelectedIndex = idx;
        }

        _selectedDocType = _currentFilters.SelectedDocumentType;
        _selectedStatus = _currentFilters.SelectedStatus;
        UpdateDocTypeButtonStyles();
        UpdateStatusButtonStyles();
        SortPicker.SelectedIndex = _currentFilters.SortOption;

        if (_currentFilters.FromDate.HasValue)
            FromDatePicker.Date = _currentFilters.FromDate.Value;
        if (_currentFilters.ToDate.HasValue)
            ToDatePicker.Date = _currentFilters.ToDate.Value;

        if (!string.IsNullOrEmpty(_currentFilters.QuickDateFilter))
        {
            _selectedQuickDate = _currentFilters.QuickDateFilter;
            UpdateQuickDateStyles();
            if (_selectedQuickDate == "Custom")
                CustomDateGrid.IsVisible = true;
        }
        else if (_currentFilters.DateFilterEnabled)
        {
            _selectedQuickDate = "Custom";
            CustomDateGrid.IsVisible = true;
            UpdateQuickDateStyles();
        }

        UpdateActiveCount();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    // Document type handlers
    private void OnDocTypeWarrantiesClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Warranty" ? null : "Warranty";
        UpdateDocTypeButtonStyles();
        UpdateActiveCount();
    }

    private void OnDocTypeContractsClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Contract" ? null : "Contract";
        UpdateDocTypeButtonStyles();
        UpdateActiveCount();
    }

    private void OnDocTypeInvoicesClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Invoice" ? null : "Invoice";
        UpdateDocTypeButtonStyles();
        UpdateActiveCount();
    }

    private void OnDocTypeCertificatesClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Certificate" ? null : "Certificate";
        UpdateDocTypeButtonStyles();
        UpdateActiveCount();
    }

    private void OnDocTypeTemplatesClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Template" ? null : "Template";
        UpdateDocTypeButtonStyles();
        UpdateActiveCount();
    }

    private void OnDocTypeAttachmentsClicked(object sender, EventArgs e)
    {
        _selectedDocType = _selectedDocType == "Attachment" ? null : "Attachment";
        UpdateDocTypeButtonStyles();
        UpdateActiveCount();
    }

    private void OnResetDocType(object sender, EventArgs e)
    {
        _selectedDocType = null;
        UpdateDocTypeButtonStyles();
        UpdateActiveCount();
    }

    // Status handlers
    private void OnStatusActiveClicked(object sender, EventArgs e)
    {
        _selectedStatus = _selectedStatus == "Active" ? null : "Active";
        UpdateStatusButtonStyles();
        UpdateActiveCount();
    }

    private void OnStatusExpiringClicked(object sender, EventArgs e)
    {
        _selectedStatus = _selectedStatus == "Expiring" ? null : "Expiring";
        UpdateStatusButtonStyles();
        UpdateActiveCount();
    }

    private void OnStatusExpiredClicked(object sender, EventArgs e)
    {
        _selectedStatus = _selectedStatus == "Expired" ? null : "Expired";
        UpdateStatusButtonStyles();
        UpdateActiveCount();
    }

    // Quick date handlers
    private void OnQuickDateWeekClicked(object sender, EventArgs e)
    {
        _selectedQuickDate = _selectedQuickDate == "Week" ? null : "Week";
        if (_selectedQuickDate == "Week")
        {
            var now = DateTime.Now;
            var startOfWeek = now.AddDays(-(int)now.DayOfWeek + (int)DayOfWeek.Monday);
            FromDatePicker.Date = startOfWeek;
            ToDatePicker.Date = startOfWeek.AddDays(6);
        }
        CustomDateGrid.IsVisible = false;
        UpdateQuickDateStyles();
        UpdateActiveCount();
    }

    private void OnQuickDateMonthClicked(object sender, EventArgs e)
    {
        _selectedQuickDate = _selectedQuickDate == "Month" ? null : "Month";
        if (_selectedQuickDate == "Month")
        {
            var now = DateTime.Now;
            FromDatePicker.Date = new DateTime(now.Year, now.Month, 1);
            ToDatePicker.Date = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));
        }
        CustomDateGrid.IsVisible = false;
        UpdateQuickDateStyles();
        UpdateActiveCount();
    }

    private void OnQuickDateYearClicked(object sender, EventArgs e)
    {
        _selectedQuickDate = _selectedQuickDate == "Year" ? null : "Year";
        if (_selectedQuickDate == "Year")
        {
            FromDatePicker.Date = new DateTime(DateTime.Now.Year, 1, 1);
            ToDatePicker.Date = new DateTime(DateTime.Now.Year, 12, 31);
        }
        CustomDateGrid.IsVisible = false;
        UpdateQuickDateStyles();
        UpdateActiveCount();
    }

    private void OnQuickDateCustomClicked(object sender, EventArgs e)
    {
        _selectedQuickDate = _selectedQuickDate == "Custom" ? null : "Custom";
        CustomDateGrid.IsVisible = _selectedQuickDate == "Custom";
        UpdateQuickDateStyles();
        UpdateActiveCount();
    }

    // Style helpers
    private void UpdateDocTypeButtonStyles()
    {
        SetChipStyle(WarrantiesButton, WarrantiesLabel, _selectedDocType == "Warranty");
        SetChipStyle(ContractsButton, ContractsLabel, _selectedDocType == "Contract");
        SetChipStyle(InvoicesButton, InvoicesLabel, _selectedDocType == "Invoice");
        SetChipStyle(CertificatesButton, CertificatesLabel, _selectedDocType == "Certificate");
        SetChipStyle(TemplatesButton, TemplatesLabel, _selectedDocType == "Template");
        SetChipStyle(AttachmentsButton, AttachmentsLabel, _selectedDocType == "Attachment");
    }

    private void UpdateStatusButtonStyles()
    {
        SetChipStyle(ActiveStatusButton, ActiveStatusLabel, _selectedStatus == "Active");
        SetChipStyle(ExpiringStatusButton, ExpiringStatusLabel, _selectedStatus == "Expiring");
        SetChipStyle(ExpiredStatusButton, ExpiredStatusLabel, _selectedStatus == "Expired");
    }

    private void UpdateQuickDateStyles()
    {
        SetChipStyle(QuickWeekButton, QuickWeekLabel, _selectedQuickDate == "Week");
        SetChipStyle(QuickMonthButton, QuickMonthLabel, _selectedQuickDate == "Month");
        SetChipStyle(QuickYearButton, QuickYearLabel, _selectedQuickDate == "Year");
        SetChipStyle(QuickCustomButton, QuickCustomLabel, _selectedQuickDate == "Custom");
    }

    private static void SetChipStyle(Border border, Label label, bool selected)
    {
        border.Background = selected ? SelectedBg : NormalBg;
        border.Stroke = selected ? SelectedStroke : NormalStroke;
        label.TextColor = selected ? SelectedText : NormalText;
        label.FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
    }

    private void UpdateActiveCount()
    {
        int count = 0;
        if (!string.IsNullOrEmpty(_selectedDocType)) count++;
        if (!string.IsNullOrEmpty(_selectedStatus)) count++;
        if (CategoryPicker.SelectedIndex > 0) count++;
        if (SortPicker.SelectedIndex > 0) count++;
        if (!string.IsNullOrEmpty(_selectedQuickDate)) count++;

        if (count > 0)
        {
            ActiveBadgeLabel.Text = $"{count}";
            ActiveBadge.IsVisible = true;
        }
        else
        {
            ActiveBadge.IsVisible = false;
        }
    }

    private bool IsDateFilterActive()
    {
        return !string.IsNullOrEmpty(_selectedQuickDate) ||
               FromDatePicker.Date != _defaultFromDate ||
               ToDatePicker.Date != _defaultToDate;
    }

    private void OnResetDatesClicked(object sender, EventArgs e)
    {
        _selectedQuickDate = null;
        CustomDateGrid.IsVisible = false;
        SetDefaultDates();
        UpdateQuickDateStyles();
        UpdateActiveCount();
    }

    private async void OnApplyFiltersClicked(object sender, EventArgs e)
    {
        var dateActive = IsDateFilterActive();
        var settings = new FilterSettings
        {
            SelectedCategory = CategoryPicker.SelectedIndex > 0 ? CategoryPicker.Items[CategoryPicker.SelectedIndex] : null,
            SelectedDocumentType = _selectedDocType,
            SelectedStatus = _selectedStatus,
            SortOption = SortPicker.SelectedIndex,
            DateFilterEnabled = dateActive,
            FromDate = dateActive ? FromDatePicker.Date : null,
            ToDate = dateActive ? ToDatePicker.Date : null,
            QuickDateFilter = _selectedQuickDate
        };

        if (dateActive && settings.FromDate > settings.ToDate)
        {
            await DisplayAlert("Invalid Date Range",
                "The start date cannot be later than the end date.",
                "OK");
            return;
        }

        _onFiltersApplied?.Invoke(settings);
        await Navigation.PopAsync();
    }

    private async void OnClearFiltersClicked(object sender, EventArgs e)
    {
        CategoryPicker.SelectedIndex = 0;
        SortPicker.SelectedIndex = 0;
        SetDefaultDates();
        _selectedDocType = null;
        _selectedStatus = null;
        _selectedQuickDate = null;
        CustomDateGrid.IsVisible = false;
        UpdateDocTypeButtonStyles();
        UpdateStatusButtonStyles();
        UpdateQuickDateStyles();
        UpdateActiveCount();

        var clearSettings = new FilterSettings
        {
            SelectedCategory = null,
            SelectedDocumentType = null,
            SelectedStatus = null,
            SortOption = 0,
            DateFilterEnabled = false,
            FromDate = null,
            ToDate = null,
            QuickDateFilter = null
        };

        _onFiltersApplied?.Invoke(clearSettings);
        await Navigation.PopAsync();
    }
}
