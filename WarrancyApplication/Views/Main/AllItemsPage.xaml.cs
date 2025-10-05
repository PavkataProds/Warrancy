using WarrancyApplication.Models.Types;
using WarrancyApplication.Models;
using WarrancyApplication.Views.Shared;
using System.Linq;

namespace WarrancyApplication;

public partial class AllItemsPage : ContentPage
{
    private readonly Guid _userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000");
    
    // Document collections
    private List<Warranty> _allWarranties = new List<Warranty>();
    private List<Contract> _allContracts = new List<Contract>();
    private List<Invoice> _allInvoices = new List<Invoice>();
    private List<Certificate> _allCertificates = new List<Certificate>();
    
    private FilterOptionsPage.FilterSettings? _currentFilters;
    private string _currentTab = "Warranties";
    private bool _isDropdownOpen = false;

    public AllItemsPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAllDocuments();
    }

    private async Task LoadAllDocuments()
    {
        try
        {
            // Load all document types
            await LoadWarranties();
            await LoadContracts();
            await LoadInvoices();
            await LoadCertificates();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading documents: {ex.Message}");
            await DisplayAlert("Error", "Failed to load documents. Please check your internet connection.", "OK");
        }
    }

    private async Task LoadWarranties()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Starting to load warranties for user: {_userId}");
            await WarrantyRepository.LoadUserWarrantiesAsync(_userId);
            _allWarranties = WarrantyRepository.Warranties.ToList();
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Loaded {_allWarranties.Count} warranties from repository");
            
            if (_allWarranties.Count > 0)
            {
                foreach (var warranty in _allWarranties)
                {
                    System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Warranty: {warranty.Title} - Expiration: {warranty.ExpirationDate}");
                }
            }
            
            if (_currentTab == "Warranties")
            {
                System.Diagnostics.Debug.WriteLine("[AllItemsPage] Setting warranties as data source for current tab");
                ApplyFiltersAndSort();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error loading warranties: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Stack trace: {ex.StackTrace}");
        }
    }

    private async Task LoadContracts()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Starting to load contracts for user: {_userId}");
            await ContractRepository.LoadUserContractsAsync(_userId);
            _allContracts = ContractRepository.Contracts.ToList();
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Loaded {_allContracts.Count} contracts from repository");
            
            if (_allContracts.Count > 0)
            {
                foreach (var contract in _allContracts)
                {
                    System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Contract: {contract.Title} - {contract.ContractNumber}");
                }
            }
            
            if (_currentTab == "Contracts")
            {
                System.Diagnostics.Debug.WriteLine("[AllItemsPage] Setting contracts as data source for current tab");
                ContractsListView.ItemsSource = _allContracts;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error loading contracts: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Stack trace: {ex.StackTrace}");
        }
    }

    private async Task LoadInvoices()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Starting to load invoices for user: {_userId}");
            await InvoiceRepository.LoadUserInvoicesAsync(_userId);
            _allInvoices = InvoiceRepository.Invoices.ToList();
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Loaded {_allInvoices.Count} invoices from repository");
            
            if (_allInvoices.Count > 0)
            {
                foreach (var invoice in _allInvoices)
                {
                    System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Invoice: {invoice.Title} - {invoice.InvoiceNumber}");
                }
            }
            
            if (_currentTab == "Invoices")
            {
                System.Diagnostics.Debug.WriteLine("[AllItemsPage] Setting invoices as data source for current tab");
                InvoicesListView.ItemsSource = _allInvoices;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error loading invoices: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Stack trace: {ex.StackTrace}");
        }
    }

    private async Task LoadCertificates()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Starting to load certificates for user: {_userId}");
            await CertificateRepository.LoadUserCertificatesAsync(_userId);
            _allCertificates = CertificateRepository.Certificates.ToList();
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Loaded {_allCertificates.Count} certificates from repository");
            
            if (_allCertificates.Count > 0)
            {
                foreach (var certificate in _allCertificates)
                {
                    System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Certificate: {certificate.Title} - {certificate.CertificateNumber}");
                }
            }
            
            if (_currentTab == "Certificates")
            {
                System.Diagnostics.Debug.WriteLine("[AllItemsPage] Setting certificates as data source for current tab");
                CertificatesListView.ItemsSource = _allCertificates;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error loading certificates: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Stack trace: {ex.StackTrace}");
        }
    }

    #region Tab Management
    private void OnWarrantiesTabClicked(object sender, EventArgs e)
    {
        SwitchToTab("Warranties");
    }

    private void OnContractsTabClicked(object sender, EventArgs e)
    {
        SwitchToTab("Contracts");
    }

    private void OnInvoicesTabClicked(object sender, EventArgs e)
    {
        SwitchToTab("Invoices");
    }

    private void OnCertificatesTabClicked(object sender, EventArgs e)
    {
        SwitchToTab("Certificates");
    }

    private void SwitchToTab(string tabName)
    {
        System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Switching to tab: {tabName}");
        _currentTab = tabName;

        // Close dropdown if open
        CloseDropdownSync();

        // Reset all tab styles
        ResetTabStyles();

        // Show the selected tab and update its style
        switch (tabName)
        {
            case "Warranties":
                WarrantiesTab.BackgroundColor = Colors.White;
                WarrantiesTab.TextColor = Colors.Black;
                WarrantiesRefreshView.IsVisible = true;
                ApplyFiltersAndSort();
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Warranties tab active - showing {_allWarranties.Count} warranties");
                break;
            case "Contracts":
                ContractsTab.BackgroundColor = Colors.White;
                ContractsTab.TextColor = Colors.Black;
                ContractsRefreshView.IsVisible = true;
                ContractsListView.ItemsSource = _allContracts;
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Contracts tab active - showing {_allContracts.Count} contracts");
                break;
            case "Invoices":
                InvoicesTab.BackgroundColor = Colors.White;
                InvoicesTab.TextColor = Colors.Black;
                InvoicesRefreshView.IsVisible = true;
                InvoicesListView.ItemsSource = _allInvoices;
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Invoices tab active - showing {_allInvoices.Count} invoices");
                break;
            case "Certificates":
                CertificatesTab.BackgroundColor = Colors.White;
                CertificatesTab.TextColor = Colors.Black;
                CertificatesRefreshView.IsVisible = true;
                CertificatesListView.ItemsSource = _allCertificates;
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Certificates tab active - showing {_allCertificates.Count} certificates");
                break;
        }
    }

    private void ResetTabStyles()
    {
        // Hide all views
        WarrantiesRefreshView.IsVisible = false;
        ContractsRefreshView.IsVisible = false;
        InvoicesRefreshView.IsVisible = false;
        CertificatesRefreshView.IsVisible = false;

        // Reset all tab styles
        WarrantiesTab.BackgroundColor = Colors.LightGray;
        WarrantiesTab.TextColor = Colors.Gray;
        ContractsTab.BackgroundColor = Colors.LightGray;
        ContractsTab.TextColor = Colors.Gray;
        InvoicesTab.BackgroundColor = Colors.LightGray;
        InvoicesTab.TextColor = Colors.Gray;
        CertificatesTab.BackgroundColor = Colors.LightGray;
        CertificatesTab.TextColor = Colors.Gray;
    }
    #endregion

    #region Dropdown Menu Management
    private async void OnAddButtonClicked(object sender, EventArgs e)
    {
        if (_isDropdownOpen)
        {
            await CloseDropdown();
        }
        else
        {
            await OpenDropdown();
        }
    }

    private async Task OpenDropdown()
    {
        _isDropdownOpen = true;
        MainAddButton.Text = "Close Menu";
        DropdownMenu.IsVisible = true;
        
        // Animate the dropdown appearing
        DropdownMenu.Opacity = 0;
        DropdownMenu.TranslationY = -20;
        
        await Task.WhenAll(
            DropdownMenu.FadeTo(1, 250, Easing.CubicOut),
            DropdownMenu.TranslateTo(0, 0, 250, Easing.CubicOut)
        );
    }

    private async Task CloseDropdown()
    {
        if (!_isDropdownOpen) return;
        
        _isDropdownOpen = false;
        MainAddButton.Text = "+ Add Document";
        
        // Animate the dropdown disappearing
        await Task.WhenAll(
            DropdownMenu.FadeTo(0, 200, Easing.CubicIn),
            DropdownMenu.TranslateTo(0, -20, 200, Easing.CubicIn)
        );
        
        DropdownMenu.IsVisible = false;
    }

    private void CloseDropdownSync()
    {
        if (_isDropdownOpen)
        {
            _isDropdownOpen = false;
            MainAddButton.Text = "+ Add Document";
            DropdownMenu.IsVisible = false;
        }
    }
    #endregion

    #region Add Document Handlers
    private async void OnAddWarrantyClicked(object sender, EventArgs e)
    {
        await CloseDropdown();
        var page = new Views.Add.AddWarrantyPage(async (warranty) =>
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Adding warranty: {warranty.Title}");
                var success = await WarrantyRepository.AddWarrantyAsync(warranty);
                if (success)
                {
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Warranty added successfully, refreshing documents");
                    await LoadAllDocuments();
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Failed to add warranty");
                }
                return success;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error adding warranty: {ex.Message}");
                await DisplayAlert("Error", "Failed to add warranty. Please try again.", "OK");
                return false;
            }
        });
        await Navigation.PushAsync(page);
    }

    private async void OnAddContractClicked(object sender, EventArgs e)
    {
        await CloseDropdown();
        var page = new Views.Add.AddContractPage(async (contract) =>
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Adding contract: {contract.Title}");
                var success = await ContractRepository.AddContractAsync(contract);
                if (success)
                {
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Contract added successfully, refreshing documents");
                    await LoadAllDocuments();
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Failed to add contract");
                }
                return success;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error adding contract: {ex.Message}");
                await DisplayAlert("Error", "Failed to add contract. Please try again.", "OK");
                return false;
            }
        });
        await Navigation.PushAsync(page);
    }

    private async void OnAddInvoiceClicked(object sender, EventArgs e)
    {
        await CloseDropdown();
        var page = new Views.Add.AddInvoicePage(async (invoice) =>
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Adding invoice: {invoice.Title}");
                var success = await InvoiceRepository.AddInvoiceAsync(invoice);
                if (success)
                {
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Invoice added successfully, refreshing documents");
                    await LoadAllDocuments();
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Failed to add invoice");
                }
                return success;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error adding invoice: {ex.Message}");
                await DisplayAlert("Error", "Failed to add invoice. Please try again.", "OK");
                return false;
            }
        });
        await Navigation.PushAsync(page);
    }

    private async void OnAddCertificateClicked(object sender, EventArgs e)
    {
        await CloseDropdown();
        var page = new Views.Add.AddCertificatePage(async (certificate) =>
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Adding certificate: {certificate.Title}");
                var success = await CertificateRepository.AddCertificateAsync(certificate);
                if (success)
                {
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Certificate added successfully, refreshing documents");
                    await LoadAllDocuments();
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[AllItemsPage] Failed to add certificate");
                }
                return success;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Error adding certificate: {ex.Message}");
                await DisplayAlert("Error", "Failed to add certificate. Please try again.", "OK");
                return false;
            }
        });
        await Navigation.PushAsync(page);
    }
    #endregion

    private void ApplyFiltersAndSort()
    {
        if (_currentTab != "Warranties") return;

        var filteredWarranties = _allWarranties.AsEnumerable();

        // Apply filters if they exist
        if (_currentFilters != null)
        {
            // Category filter
            if (!string.IsNullOrEmpty(_currentFilters.SelectedCategory))
            {
                filteredWarranties = filteredWarranties.Where(w => w.Category.Equals(_currentFilters.SelectedCategory, StringComparison.OrdinalIgnoreCase));
            }

            // Date range filter
            if (_currentFilters.DateFilterEnabled && _currentFilters.FromDate.HasValue && _currentFilters.ToDate.HasValue)
            {
                filteredWarranties = filteredWarranties.Where(w => 
                    w.ExpirationDate >= _currentFilters.FromDate.Value && 
                    w.ExpirationDate <= _currentFilters.ToDate.Value);
            }

            // Apply sorting
            filteredWarranties = _currentFilters.SortOption switch
            {
                0 => filteredWarranties.OrderByDescending(w => w.Progress), // Progress (Default)
                1 => filteredWarranties.OrderBy(w => w.ExpirationDate), // Expiration Date - Earliest First
                2 => filteredWarranties.OrderByDescending(w => w.ExpirationDate), // Expiration Date - Latest First
                3 => filteredWarranties.OrderBy(w => w.Title), // Title A-Z
                4 => filteredWarranties.OrderByDescending(w => w.Title), // Title Z-A
                _ => filteredWarranties.OrderByDescending(w => w.Progress)
            };
        }
        else
        {
            // Default sorting by progress
            filteredWarranties = filteredWarranties.OrderByDescending(w => w.Progress);
        }

        WarrantiesListView.ItemsSource = filteredWarranties.ToList();
    }

    private void UpdateFilterButtonText()
    {
        if (ToolbarItems.Count > 0)
        {
            var filterButton = ToolbarItems[0];
            if (_currentFilters?.HasActiveFilters == true)
            {
                filterButton.Text = "Filter *";
            }
            else
            {
                filterButton.Text = "Filter";
            }
        }
    }

    private async void OnFilterClicked(object sender, EventArgs e)
    {
        // Close dropdown if open
        await CloseDropdown();

        // Only show filters for warranties for now
        if (_currentTab != "Warranties")
        {
            await DisplayAlert("Info", "Filtering is currently only available for warranties.", "OK");
            return;
        }

        // Get available categories from current warranties
        var availableCategories = _allWarranties
            .Select(w => w.Category)
            .Distinct()
            .ToList();

        var filterPage = new FilterOptionsPage(OnFiltersApplied, availableCategories, _currentFilters);
        await Navigation.PushAsync(filterPage);
    }

    private void OnFiltersApplied(FilterOptionsPage.FilterSettings filterSettings)
    {
        _currentFilters = filterSettings;
        ApplyFiltersAndSort();
        UpdateFilterButtonText();
    }

    #region Refresh Handlers
    private async void OnWarrantiesRefreshing(object sender, EventArgs e)
    {
        try
        {
            await LoadWarranties();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error refreshing warranties: {ex.Message}");
            await DisplayAlert("Error", "Failed to refresh warranties.", "OK");
        }
        finally
        {
            WarrantiesRefreshView.IsRefreshing = false;
        }
    }

    private async void OnContractsRefreshing(object sender, EventArgs e)
    {
        try
        {
            await LoadContracts();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error refreshing contracts: {ex.Message}");
            await DisplayAlert("Error", "Failed to refresh contracts.", "OK");
        }
        finally
        {
            ContractsRefreshView.IsRefreshing = false;
        }
    }

    private async void OnInvoicesRefreshing(object sender, EventArgs e)
    {
        try
        {
            await LoadInvoices();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error refreshing invoices: {ex.Message}");
            await DisplayAlert("Error", "Failed to refresh invoices.", "OK");
        }
        finally
        {
            InvoicesRefreshView.IsRefreshing = false;
        }
    }

    private async void OnCertificatesRefreshing(object sender, EventArgs e)
    {
        try
        {
            await LoadCertificates();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error refreshing certificates: {ex.Message}");
            await DisplayAlert("Error", "Failed to refresh certificates.", "OK");
        }
        finally
        {
            CertificatesRefreshView.IsRefreshing = false;
        }
    }
    #endregion

    private void OnSwipedLeft(object sender, SwipedEventArgs e)
    {
        Shell.Current.FlyoutIsPresented = false;
    }

    private void OnSwipedRight(object sender, SwipedEventArgs e)
    {
        Shell.Current.FlyoutIsPresented = true;
    }
}