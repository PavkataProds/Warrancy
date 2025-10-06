using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models;
using WarrancyApplication.Views.Add;

namespace WarrancyApplication;

public partial class AllItemsPage : ContentPage, INotifyPropertyChanged
{
    private readonly Guid _userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000");
    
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

    private string _selectedFilter = "All";
    public string SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            _selectedFilter = value;
            OnPropertyChanged(nameof(SelectedFilter));
            ApplyFilters();
            UpdateFilterButtons();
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

    public ICommand RefreshCommand { get; }

    public AllItemsPage()
    {
        InitializeComponent();
        RefreshCommand = new Command(async () => await RefreshDataAsync());
        BindingContext = this;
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
        await LoadAllDocumentData();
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

    // Filter tap event handlers
    private void OnAllFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedFilter = "All";
    }

    private void OnActiveFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedFilter = "Active";
    }

    private void OnExpiringFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedFilter = "Expiring";
    }

    private void OnElectronicsFilterTapped(object sender, TappedEventArgs e)
    {
        SelectedFilter = "Electronics";
    }

    private async Task LoadAllDocumentData()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[AllItemsPage] Loading all documents data...");
            
            // Load all document types in parallel
            await Task.WhenAll(
                WarrantyRepository.LoadUserWarrantiesAsync(_userId),
                ContractRepository.LoadUserContractsAsync(_userId),
                InvoiceRepository.LoadUserInvoicesAsync(_userId),
                CertificateRepository.LoadUserCertificatesAsync(_userId)
            );

            // Clear and populate documents
            AllDocuments.Clear();
            
            // Add warranties
            foreach (var warranty in WarrantyRepository.Warranties)
            {
                AllDocuments.Add(new DocumentViewModel
                {
                    Id = warranty.Id,
                    Title = warranty.ProductName,
                    Subtitle = $"{warranty.Category} • {warranty.SerialNumber ?? "No S/N"}",
                    DocumentType = "Warranty",
                    ExpirationDate = warranty.ExpirationDate,
                    Status = GetWarrantyStatus(warranty),
                    StatusColor = GetStatusColor(warranty.ExpirationDate),
                    Icon = GetCategoryIcon(warranty.Category),
                    IconBackgroundColor = GetIconBackgroundColor("Warranty"),
                    OriginalDocument = warranty
                });
            }

            // Add contracts
            foreach (var contract in ContractRepository.Contracts)
            {
                AllDocuments.Add(new DocumentViewModel
                {
                    Id = contract.Id,
                    Title = contract.Title,
                    Subtitle = $"{contract.ContractType} • {contract.ContractNumber}",
                    DocumentType = "Contract",
                    ExpirationDate = contract.EndDate,
                    Status = GetContractStatus(contract),
                    StatusColor = GetStatusColor(contract.EndDate),
                    Icon = "??",
                    IconBackgroundColor = GetIconBackgroundColor("Contract"),
                    OriginalDocument = contract
                });
            }

            // Add invoices
            foreach (var invoice in InvoiceRepository.Invoices)
            {
                AllDocuments.Add(new DocumentViewModel
                {
                    Id = invoice.Id,
                    Title = invoice.Title,
                    Subtitle = $"Invoice • {invoice.InvoiceNumber ?? "No Number"}",
                    DocumentType = "Invoice",
                    ExpirationDate = invoice.DueDate,
                    Status = GetInvoiceStatus(invoice),
                    StatusColor = GetStatusColor(invoice.DueDate),
                    Icon = "??",
                    IconBackgroundColor = GetIconBackgroundColor("Invoice"),
                    OriginalDocument = invoice
                });
            }

            // Add certificates
            foreach (var certificate in CertificateRepository.Certificates)
            {
                AllDocuments.Add(new DocumentViewModel
                {
                    Id = certificate.Id,
                    Title = certificate.Title,
                    Subtitle = $"{certificate.CertificateType} • {certificate.IssuingAuthority}",
                    DocumentType = "Certificate",
                    ExpirationDate = certificate.ExpirationDate,
                    Status = GetCertificateStatus(certificate),
                    StatusColor = GetStatusColor(certificate.ExpirationDate),
                    Icon = "??",
                    IconBackgroundColor = GetIconBackgroundColor("Certificate"),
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

        // Apply category filter
        switch (SelectedFilter)
        {
            case "Active":
                filtered = filtered.Where(d => d.Status == "Active");
                break;
            case "Expiring":
                filtered = filtered.Where(d => d.Status == "Expiring" || d.Status == "Overdue" || d.Status == "Due Soon");
                break;
            case "Electronics":
                filtered = filtered.Where(d => 
                    d.DocumentType == "Warranty" && 
                    d.Subtitle.Contains("Electronics", StringComparison.OrdinalIgnoreCase));
                break;
        }

        FilteredDocuments.Clear();
        foreach (var doc in filtered.OrderBy(d => d.ExpirationDate))
        {
            FilteredDocuments.Add(doc);
        }

        System.Diagnostics.Debug.WriteLine($"[AllItemsPage] Applied filters: {FilteredDocuments.Count} documents shown (Filter: {SelectedFilter}, Search: '{SearchText}')");
    }

    private void UpdateFilterButtons()
    {
        // Update filter button styles based on selection
        var allFilter = FindByName("AllFilter") as Border;
        var activeFilter = FindByName("ActiveFilter") as Border;
        var expiringFilter = FindByName("ExpiringFilter") as Border;
        var electronicsFilter = FindByName("ElectronicsFilter") as Border;

        // Reset all filters to inactive style
        ResetFilterButton(allFilter);
        ResetFilterButton(activeFilter);
        ResetFilterButton(expiringFilter);
        ResetFilterButton(electronicsFilter);

        // Activate the selected filter
        var activeFilterButton = SelectedFilter switch
        {
            "All" => allFilter,
            "Active" => activeFilter,
            "Expiring" => expiringFilter,
            "Electronics" => electronicsFilter,
            _ => allFilter
        };

        SetActiveFilterButton(activeFilterButton);
    }

    private void ResetFilterButton(Border? border)
    {
        if (border != null)
        {
            border.BackgroundColor = Color.FromArgb("#374151"); // DarkSurfaceVariant
            border.Stroke = Color.FromArgb("#4b5563"); // Gray600
            
            var label = border.Content as Label;
            if (label != null)
            {
                label.TextColor = Color.FromArgb("#d1d5db"); // Gray300
            }
        }
    }

    private void SetActiveFilterButton(Border? border)
    {
        if (border != null)
        {
            border.BackgroundColor = Color.FromArgb("#3b82f6"); // AccentLight
            border.Stroke = Colors.Transparent;
            
            var label = border.Content as Label;
            if (label != null)
            {
                label.TextColor = Color.FromArgb("#f9fafb"); // Gray100
            }
        }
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

    private async void OnAddButtonClicked(object sender, EventArgs e)
    {
        try
        {
            var action = await DisplayActionSheet(
                "Add New Document", 
                "Cancel", 
                null, 
                "Warranty", 
                "Contract", 
                "Invoice", 
                "Certificate");

            switch (action)
            {
                case "Warranty":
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
                    
                case "Contract":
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
                    
                case "Invoice":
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
                    
                case "Certificate":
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
        return category?.ToLower() switch
        {
            "electronics" => "??",
            "appliances" => "??",
            "automotive" => "??",
            "furniture" => "??",
            "tools" => "??",
            "clothing" => "??",
            "jewelry" => "??",
            "sports" => "?",
            "books" => "??",
            "toys" => "??",
            _ => "??"
        };
    }

    private Color GetIconBackgroundColor(string documentType)
    {
        return documentType switch
        {
            "Warranty" => Color.FromArgb("#6366f1"), // Primary
            "Contract" => Color.FromArgb("#06b6d4"), // Secondary  
            "Invoice" => Color.FromArgb("#f59e0b"), // Warning
            "Certificate" => Color.FromArgb("#10b981"), // Success
            _ => Color.FromArgb("#6b7280") // Gray
        };
    }

    public new event PropertyChangedEventHandler? PropertyChanged;
    
    protected new virtual void OnPropertyChanged(string propertyName)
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