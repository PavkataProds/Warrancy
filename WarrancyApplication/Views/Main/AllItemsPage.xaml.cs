using System.Collections.ObjectModel;
using System.ComponentModel;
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

public partial class AllItemsPage : ContentPage, INotifyPropertyChanged
{
    private readonly AuthenticationService _authService;
    private Guid? _userId;
    
    public ObservableCollection<DocumentViewModel> AllDocuments { get; set; } = new();
    public ObservableCollection<DocumentViewModel> FilteredDocuments { get; set; } = new();
    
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

    private string _selectedStatusFilter = "All";
    public string SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set
        {
            _selectedStatusFilter = value;
            OnPropertyChanged(nameof(SelectedStatusFilter));
            TrackFilterUsage("Status", value);
            ApplyFilters();
            UpdateStatusFilterButtons();
        }
    }

    private string _selectedDocumentTypeFilter = "All";
    public string SelectedDocumentTypeFilter
    {
        get => _selectedDocumentTypeFilter;
        set
        {
            _selectedDocumentTypeFilter = value;
            OnPropertyChanged(nameof(SelectedDocumentTypeFilter));
            TrackFilterUsage("DocType", value);
            ApplyFilters();
            UpdateDocumentTypeFilterButtons();
        }
    }

    private bool _isRefreshing = false;
    public bool IsRefreshing
    {
        get => _isRefreshing;
        set
        {
            _isRefreshing = value;
            OnPropertyChanged(nameof(IsRefreshing));
        }
    }

    // Advanced filter settings
    private FilterOptionsPage.FilterSettings? _advancedFilters;

    // Header animation state
    private double _lastScrollY = 0;
    private bool _isHeaderExpanded = true;

    // Filter usage tracking
    private Dictionary<string, int> _filterUsageCount = new Dictionary<string, int>();
    private const string FilterUsageKey = "FilterUsageStats";

    public ICommand RefreshCommand { get; }

    public AllItemsPage()
    {
        InitializeComponent();
        _authService = AuthenticationService.Instance;
        RefreshCommand = new Command(async () => await RefreshDataAsync());
        BindingContext = this;
        LoadFilterUsageStats();
        SetupEventHandlers();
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
        
        // Get authenticated user ID
        _userId = await _authService.GetUserIdAsync();
        
        if (!_userId.HasValue)
        {
            await DisplayAlert("Error", "You must be logged in to view documents.", "OK");
            return;
        }
        
        await LoadAllDocumentData();
        ReorderFiltersByUsage();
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
        if (string.IsNullOrEmpty(filterValue) || filterValue == "All") return;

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
        
        // Reorder filters after a few uses to avoid constant reordering
        if (_filterUsageCount[key] % 3 == 0)
        {
            ReorderFiltersByUsage();
        }
    }

    private void ReorderFiltersByUsage()
    {
        // Reorder status filters (excluding "All" which stays first)
        var statusContainer = FindByName("StatusFiltersContainer") as StackLayout;
        if (statusContainer != null)
        {
            var allFilter = FindByName("AllFilter") as Border;
            var moreButton = FindByName("MoreFiltersButton") as Border;
            
            var statusFilters = new List<(Border filter, string key, int usage)>();
            
            var activeFilter = FindByName("ActiveFilter") as Border;
            var expiringFilter = FindByName("ExpiringFilter") as Border;
            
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
        var scrollDelta = scrollY - _lastScrollY;
        _lastScrollY = scrollY;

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
            // Shrink title font size using Animation
            var fontAnimation = new Animation(v => titleLabel.FontSize = v, 28, 22);
            fontAnimation.Commit(this, "TitleShrink", length: 200, easing: Easing.CubicOut);
        }

        if (subtitleLabel != null)
        {
            // Fade out subtitle
            subtitleLabel.FadeTo(0, 150, Easing.CubicOut).ContinueWith(_ =>
            {
                MainThread.BeginInvokeOnMainThread(() => subtitleLabel.IsVisible = false);
            });
        }

        if (quickFiltersSection != null)
        {
            // Reduce spacing in filters
            var spacingAnimation = new Animation(v => quickFiltersSection.Spacing = v, 10, 6);
            spacingAnimation.Commit(this, "FilterSpacingShrink", length: 200, easing: Easing.CubicOut);
        }

        if (docTypeFiltersSection != null)
        {
            // Reduce spacing in doc type filters
            var docTypeSpacingAnimation = new Animation(v => docTypeFiltersSection.Spacing = v, 10, 6);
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
            // Expand title font size using Animation
            var fontAnimation = new Animation(v => titleLabel.FontSize = v, 22, 28);
            fontAnimation.Commit(this, "TitleExpand", length: 200, easing: Easing.CubicOut);
        }

        if (subtitleLabel != null)
        {
            // Fade in subtitle
            MainThread.BeginInvokeOnMainThread(() => subtitleLabel.IsVisible = true);
            subtitleLabel.FadeTo(0.9, 200, Easing.CubicOut);
        }

        if (quickFiltersSection != null)
        {
            // Restore spacing in filters
            var spacingAnimation = new Animation(v => quickFiltersSection.Spacing = v, 6, 10);
            spacingAnimation.Commit(this, "FilterSpacingExpand", length: 200, easing: Easing.CubicOut);
        }

        if (docTypeFiltersSection != null)
        {
            // Restore spacing in doc type filters
            var docTypeSpacingAnimation = new Animation(v => docTypeFiltersSection.Spacing = v, 6, 10);
            docTypeSpacingAnimation.Commit(this, "DocTypeFilterSpacingExpand", length: 200, easing: Easing.CubicOut);
        }
    }

    // Refresh logic
    private async Task RefreshDataAsync()
    {
        try
        {
            IsRefreshing = true;
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Refreshing data...");
            
            await LoadAllDocumentData();
            
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Data refresh completed");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error during refresh: {ex.Message}");
            await DisplayAlert("Refresh Error", "Failed to refresh data. Please try again.", "OK");
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    // Status filter tap event handlers
    private void OnAllFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedStatusFilter = "All";
        SelectedDocumentTypeFilter = "All";
    }

    private void OnActiveFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedStatusFilter = "Active";
        SelectedDocumentTypeFilter = "All";
    }

    private void OnExpiringFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedStatusFilter = "Expiring";
        SelectedDocumentTypeFilter = "All";
    }

    private void OnExpiredFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedStatusFilter = "Expired";
        SelectedDocumentTypeFilter = "All";
    }

    // Document type filter tap event handlers
    private void OnWarrantyFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedDocumentTypeFilter = SelectedDocumentTypeFilter == "Warranty" ? "All" : "Warranty";
        SelectedStatusFilter = "All";
    }

    private void OnContractFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedDocumentTypeFilter = SelectedDocumentTypeFilter == "Contract" ? "All" : "Contract";
        SelectedStatusFilter = "All";
    }

    private void OnInvoiceFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedDocumentTypeFilter = SelectedDocumentTypeFilter == "Invoice" ? "All" : "Invoice";
        SelectedStatusFilter = "All";
    }

    private void OnCertificateFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedDocumentTypeFilter = SelectedDocumentTypeFilter == "Certificate" ? "All" : "Certificate";
        SelectedStatusFilter = "All";
    }

    // Legacy method for backward compatibility
    private void OnElectronicsFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedStatusFilter = "Electronics";
    }

    private async void OnMoreFiltersClicked(object sender, TappedEventArgs e)
    {
        try
        {
            // Get available categories from warranties
            var availableCategories = AllDocuments
                .Where(d => d.DocumentType == "Warranty")
                .Select(d => ExtractCategoryFromSubtitle(d.Subtitle))
                .Where(c => !string.IsNullOrEmpty(c))
                .Distinct()
                .OrderBy(c => c)
                .ToList();

            // Add common categories if not present
            var commonCategories = new[] { "Electronics", "Appliances", "Automotive", "Furniture", "Tools", "Other" };
            foreach (var category in commonCategories)
            {
                if (!availableCategories.Contains(category))
                {
                    availableCategories.Add(category);
                }
            }

            var filterPage = new FilterOptionsPage(
                onFiltersApplied: OnAdvancedFiltersApplied,
                availableCategories: availableCategories,
                currentFilters: _advancedFilters
            );

            await Navigation.PushAsync(filterPage);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error opening filter page: {ex.Message}");
            await DisplayAlert("Error", "Failed to open filter options. Please try again.", "OK");
        }
    }

    private string ExtractCategoryFromSubtitle(string subtitle)
    {
        // Extract category from subtitle format like "Electronics • Serial123"
        var parts = subtitle?.Split('•');
        return parts?.Length > 0 ? parts[0].Trim() : "";
    }

    private void OnAdvancedFiltersApplied(FilterOptionsPage.FilterSettings filterSettings)
    {
        _advancedFilters = filterSettings;
        ApplyFilters();
        UpdateFilterIndicator();
    }

    private void UpdateFilterIndicator()
    {
        var filterIndicator = FindByName("FilterIndicator") as Ellipse;
        if (filterIndicator != null)
        {
            filterIndicator.IsVisible = _advancedFilters?.HasActiveFilters == true;
        }
    }

    private async Task LoadAllDocumentData()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Loading all documents data...");
            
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
                CertificateRepository.LoadUserCertificatesAsync(_userId.Value)
            );

            // Clear and populate documents
            AllDocuments.Clear();
            
            // Add warranties with modern icons
            foreach (var warranty in WarrantyRepository.Warranties)
            {
                // Get image URL from Elements if available
                var imageElement = warranty.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                var imageUrl = imageElement?.ImageUrl;
                
                AllDocuments.Add(new DocumentViewModel
                {
                    Id = warranty.Id,
                    Title = warranty.ProductName,
                    Subtitle = $"{warranty.Category} · {warranty.SerialNumber ?? "No S/N"}",
                    DocumentType = "Warranty",
                    ExpirationDate = warranty.ExpirationDate,
                    Status = GetWarrantyStatus(warranty),
                    StatusColor = GetStatusColor(warranty.ExpirationDate),
                    Icon = GetCategoryIcon(warranty.Category),
                    IconBackgroundColor = GetIconBackgroundColor("Warranty"),
                    ImageUrl = imageUrl,
                    OriginalDocument = warranty
                });
            }

            // Add contracts with modern icon
            foreach (var contract in ContractRepository.Contracts)
            {
                // Get image URL from Elements if available
                var imageElement = contract.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                var imageUrl = imageElement?.ImageUrl;
                
                AllDocuments.Add(new DocumentViewModel
                {
                    Id = contract.Id,
                    Title = contract.Title,
                    Subtitle = $"{contract.ContractType} · {contract.ContractNumber}",
                    DocumentType = "Contract",
                    ExpirationDate = contract.EndDate,
                    Status = GetContractStatus(contract),
                    StatusColor = GetStatusColor(contract.EndDate),
                    Icon = "CT",
                    IconBackgroundColor = GetIconBackgroundColor("Contract"),
                    ImageUrl = imageUrl,
                    OriginalDocument = contract
                });
            }

            // Add invoices with modern icon
            foreach (var invoice in InvoiceRepository.Invoices)
            {
                // Get image URL from Elements if available
                var imageElement = invoice.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                var imageUrl = imageElement?.ImageUrl;
                
                AllDocuments.Add(new DocumentViewModel
                {
                    Id = invoice.Id,
                    Title = invoice.Title,
                    Subtitle = $"Invoice · {invoice.InvoiceNumber ?? "No Number"}",
                    DocumentType = "Invoice",
                    ExpirationDate = invoice.DueDate,
                    Status = GetInvoiceStatus(invoice),
                    StatusColor = GetStatusColor(invoice.DueDate),
                    Icon = "IN",
                    IconBackgroundColor = GetIconBackgroundColor("Invoice"),
                    ImageUrl = imageUrl,
                    OriginalDocument = invoice
                });
            }

            // Add certificates with modern icon
            foreach (var certificate in CertificateRepository.Certificates)
            {
                // Get image URL from Elements if available
                var imageElement = certificate.Elements?.OfType<WarrancyApplication.Models.Element.ImageElement>().FirstOrDefault();
                var imageUrl = imageElement?.ImageUrl;
                
                AllDocuments.Add(new DocumentViewModel
                {
                    Id = certificate.Id,
                    Title = certificate.Title,
                    Subtitle = $"{certificate.CertificateType} · {certificate.IssuingAuthority}",
                    DocumentType = "Certificate",
                    ExpirationDate = certificate.ExpirationDate,
                    Status = GetCertificateStatus(certificate),
                    StatusColor = GetStatusColor(certificate.ExpirationDate),
                    Icon = "CR",
                    IconBackgroundColor = GetIconBackgroundColor("Certificate"),
                    ImageUrl = imageUrl,
                    OriginalDocument = certificate
                });
            }

            var totalCount = AllDocuments.Count;
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Loaded {totalCount} total documents");

            // Apply initial filters
            ApplyFilters();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error loading documents: {ex.Message}");
            
            // Only show alert if not refreshing (to avoid duplicate error messages)
            if (!IsRefreshing)
            {
                await DisplayAlert("Error", "Failed to load documents. Please check your internet connection.", "OK");
            }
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

        // Apply advanced filter status first (takes priority)
        if (_advancedFilters?.HasActiveFilters == true && !string.IsNullOrEmpty(_advancedFilters.SelectedStatus))
        {
            switch (_advancedFilters.SelectedStatus)
            {
                case "Active":
                    filtered = filtered.Where(d => d.Status == "Active");
                    break;
                case "Expiring":
                    filtered = filtered.Where(d => d.Status == "Expiring" || d.Status == "Due Soon");
                    break;
                case "Expired":
                    filtered = filtered.Where(d => d.Status == "Expired" || d.Status == "Overdue");
                    break;
            }
        }
        // Apply quick status filter if no advanced filter
        else if (SelectedStatusFilter != "All")
        {
            switch (SelectedStatusFilter)
            {
                case "Active":
                    filtered = filtered.Where(d => d.Status == "Active");
                    break;
                case "Expiring":
                    filtered = filtered.Where(d => d.Status == "Expiring" || d.Status == "Due Soon");
                    break;
                case "Expired":
                    filtered = filtered.Where(d => d.Status == "Expired" || d.Status == "Overdue");
                    break;
                case "Electronics": // Legacy support
                    filtered = filtered.Where(d => 
                        d.DocumentType == "Warranty" && 
                        d.Subtitle.Contains("Electronics", StringComparison.OrdinalIgnoreCase));
                    break;
            }
        }

        // Apply advanced filter document type first (takes priority)
        if (_advancedFilters?.HasActiveFilters == true && !string.IsNullOrEmpty(_advancedFilters.SelectedDocumentType))
        {
            filtered = filtered.Where(d => d.DocumentType == _advancedFilters.SelectedDocumentType);
        }
        // Apply quick document type filter if no advanced filter
        else if (SelectedDocumentTypeFilter != "All")
        {
            filtered = filtered.Where(d => d.DocumentType == SelectedDocumentTypeFilter);
        }

        // Apply advanced filters if they exist
        if (_advancedFilters?.HasActiveFilters == true)
        {
            // Category filter
            if (!string.IsNullOrEmpty(_advancedFilters.SelectedCategory))
            {
                filtered = filtered.Where(d => 
                    d.Subtitle.Contains(_advancedFilters.SelectedCategory, StringComparison.OrdinalIgnoreCase));
            }

            // Date filter
            if (_advancedFilters.DateFilterEnabled && 
                _advancedFilters.FromDate.HasValue && 
                _advancedFilters.ToDate.HasValue)
            {
                filtered = filtered.Where(d => 
                    d.ExpirationDate >= _advancedFilters.FromDate.Value && 
                    d.ExpirationDate <= _advancedFilters.ToDate.Value);
            }

            // Sort option
            filtered = _advancedFilters.SortOption switch
            {
                1 => filtered.OrderBy(d => d.ExpirationDate), // Earliest first
                2 => filtered.OrderByDescending(d => d.ExpirationDate), // Latest first
                3 => filtered.OrderBy(d => d.Title), // A-Z
                4 => filtered.OrderByDescending(d => d.Title), // Z-A
                _ => filtered.OrderBy(d => d.ExpirationDate) // Default progress
            };
        }
        else
        {
            // Default sorting when no advanced filters
            filtered = filtered.OrderBy(d => d.ExpirationDate);
        }

        FilteredDocuments.Clear();
        foreach (var doc in filtered)
        {
            FilteredDocuments.Add(doc);
        }

        System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Applied filters: {FilteredDocuments.Count} documents shown (Status: {SelectedStatusFilter}, Type: {SelectedDocumentTypeFilter}, Search: '{SearchText}', Advanced: {_advancedFilters?.HasActiveFilters == true})");
    }

    private void UpdateStatusFilterButtons()
    {
        // Update status filter button styles based on selection
        var allFilter = FindByName("AllFilter") as Border;
        var activeFilter = FindByName("ActiveFilter") as Border;
        var expiringFilter = FindByName("ExpiringFilter") as Border;

        // Reset all filters to inactive style
        ResetFilterButton(allFilter);
        ResetFilterButton(activeFilter);
        ResetFilterButton(expiringFilter);

        // Activate the selected filter
        var activeFilterButton = SelectedStatusFilter switch
        {
            "All" when SelectedDocumentTypeFilter == "All" => allFilter,
            "Active" => activeFilter,
            "Expiring" => expiringFilter,
            _ => null
        };

        if (activeFilterButton != null)
        {
            SetActiveFilterButton(activeFilterButton);
        }
    }

    private void UpdateDocumentTypeFilterButtons()
    {
        // Update document type filter button styles
        var warrantyFilter = FindByName("WarrantyFilter") as Border;
        var contractFilter = FindByName("ContractFilter") as Border;
        var invoiceFilter = FindByName("InvoiceFilter") as Border;
        var certificateFilter = FindByName("CertificateFilter") as Border;

        // Reset all to inactive style
        ResetFilterButton(warrantyFilter);
        ResetFilterButton(contractFilter);
        ResetFilterButton(invoiceFilter);
        ResetFilterButton(certificateFilter);

        // Activate the selected filter
        var activeFilterButton = SelectedDocumentTypeFilter switch
        {
            "Warranty" => warrantyFilter,
            "Contract" => contractFilter,
            "Invoice" => invoiceFilter,
            "Certificate" => certificateFilter,
            _ => null
        };

        if (activeFilterButton != null)
        {
            SetActiveFilterButton(activeFilterButton);
        }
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
            // Transparent background with subtle white border
            border.BackgroundColor = Color.FromArgb("#20ffffff");
            border.Stroke = Color.FromArgb("#45ffffff");
            border.StrokeThickness = 1;
            
            // Handle both single Label and StackLayout with Labels
            if (border.Content is Label label)
            {
                label.TextColor = Color.FromArgb("#cbd5e1"); // Light grey text
                label.FontAttributes = FontAttributes.None;
            }
            else if (border.Content is StackLayout stackLayout)
            {
                foreach (var child in stackLayout.Children)
                {
                    if (child is Label childLabel)
                    {
                        childLabel.TextColor = Color.FromArgb("#cbd5e1"); // Light grey text
                        childLabel.FontAttributes = FontAttributes.None;
                    }
                }
            }
        }
    }

    private void SetActiveFilterButton(Border? border)
    {
        if (border != null)
        {
            // Blue-purple gradient background
            var gradient = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0)
            };
            gradient.GradientStops.Add(new GradientStop { Color = Color.FromArgb("#3730a3"), Offset = 0.0f }); // AddButtonStart
            gradient.GradientStops.Add(new GradientStop { Color = Color.FromArgb("#312e81"), Offset = 1.0f }); // AddButtonEnd
            
            border.Background = gradient;
            border.Stroke = Colors.Transparent;
            border.StrokeThickness = 0;
            
            // Add shadow for active state
            border.Shadow = new Shadow
            {
                Brush = Color.FromArgb("#312e81"),
                Offset = new Point(0, 3),
                Radius = 8,
                Opacity = 0.4f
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
            
            // For now, just show an alert with document details
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await DisplayAlert(
                    selectedDoc.DocumentType, 
                    $"{selectedDoc.Title}\n{selectedDoc.Subtitle}\n\nStatus: {selectedDoc.Status}\n{selectedDoc.ExpirationText}",
                    "OK");
                
                // Clear selection
                ((CollectionView)sender).SelectedItem = null;
            });
        }
    }

    private async void OnContextMenuTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            if (e.Parameter is not DocumentViewModel document)
                return;

            var action = await DisplayActionSheet(
                $"{document.Title}",
                "Cancel",
                null,
                "Edit",
                "Delete");

            switch (action)
            {
                case "Edit":
                    await EditDocument(document);
                    break;
                case "Delete":
                    await DeleteDocument(document);
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error in context menu: {ex.Message}");
            await DisplayAlert("Error", "An error occurred. Please try again.", "OK");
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
                                await LoadAllDocumentData(); // Refresh the list
                            }
                            return success;
                        });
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
                                await LoadAllDocumentData();
                            }
                            return success;
                        });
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
                                await LoadAllDocumentData();
                            }
                            return success;
                        });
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
                                await LoadAllDocumentData();
                            }
                            return success;
                        });
                        await Navigation.PushAsync(editCertificatePage);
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
                "Delete Document",
                $"Are you sure you want to delete '{document.Title}'? This action cannot be undone.",
                "Delete",
                "Cancel");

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
            }

            if (success)
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Successfully deleted document");
                await LoadAllDocumentData(); // Refresh the list
                await DisplayAlert("Success", "Document deleted successfully.", "OK");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Failed to delete document");
                await DisplayAlert("Error", "Failed to delete document. Please try again.", "OK");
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
        try
        {
            // Show custom modal instead of action sheet
            var modal = new Views.Shared.AddDocumentModal();
            await Navigation.PushModalAsync(modal);

            // Wait for modal to close and check selection
            await Task.Delay(100); // Small delay to ensure modal is closed

            switch (modal.SelectedType)
            {
                case Views.Shared.AddDocumentModal.DocumentTypeSelection.Warranty:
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
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error in OnAddButtonClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred. Please try again.", "OK");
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
            return "Due Soon";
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

    private Color GetStatusColor(DateTime expirationDate)
    {
        var daysUntilExpiration = (expirationDate - DateTime.Now).Days;
        
        if (daysUntilExpiration < 0)
            return Color.FromArgb("#ef4444"); // Red
        else if (daysUntilExpiration <= 30)
            return Color.FromArgb("#f59e0b"); // Orange/Warning
        else
            return Color.FromArgb("#10b981"); // Green/Success
    }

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

    private Color GetIconBackgroundColor(string documentType)
    {
        return documentType switch
        {
            "Warranty" => Color.FromArgb("#4338ca"), // Deep Indigo - matches WarrantyChartStart
            "Contract" => Color.FromArgb("#5b21b6"), // Dark Purple - matches ContractChartStart
            "Invoice" => Color.FromArgb("#7c3aed"), // Vibrant Purple - matches InvoiceChartStart
            "Certificate" => Color.FromArgb("#8b5cf6"), // Light Purple - matches CertificateChartStart
            _ => Color.FromArgb("#4b5563") // Fallback grey
        };
    }

    public new event PropertyChangedEventHandler? PropertyChanged;
    
    protected new virtual void OnPropertyChanged(String propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public class DocumentViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string DocumentType { get; set; } = "";
    public DateTime ExpirationDate { get; set; }
    public string Status { get; set; } = "";
    public required Color StatusColor { get; set; }
    public string Icon { get; set; } = "";
    public required Color IconBackgroundColor { get; set; }
    public required object OriginalDocument { get; set; }
    
    // Image URL from blob storage (null if no image uploaded)
    public string? ImageUrl { get; set; }
    
    // Determine if we should show image or icon
    public bool HasImage => !string.IsNullOrEmpty(ImageUrl);

    public string ExpirationText => $"Expires: {ExpirationDate:MMM dd, yyyy}";
    public string DaysLeftText
    {
        get
        {
            var days = (ExpirationDate - DateTime.Now).Days;
            if (days < 0)
                return $"{Math.Abs(days)} days overdue";
            else if (days == 0)
                return "Expires today";
            else if (days == 1)
                return "1 day left";
            else
                return $"{days} days left";
        }
    }
}