using WarrancyApplication.Models;
using WarrancyApplication.Views;
using System.Linq;

namespace WarrancyApplication;

public partial class AllItemsPage : ContentPage
{
    private readonly Guid _userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000"); // Use your actual user ID logic here
    private List<Warranty> _allWarranties = new List<Warranty>();
    private FilterOptionsPage.FilterSettings? _currentFilters;

    public AllItemsPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        try
        {
            await LoadWarranties();
        }
        catch (UnauthorizedAccessException)
        {
            await DisplayAlert("Authentication Required", "Please log in to access your warranties.", "OK");
        }
        catch (TimeoutException)
        {
            await DisplayAlert("Timeout", "The request timed out. Please check your internet connection and try again.", "OK");
        }
        catch (HttpRequestException ex)
        {
            await DisplayAlert("Connection Error", $"Cannot connect to server: {ex.Message}", "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading warranties: {ex.Message}");
            await DisplayAlert("Error", "Failed to load warranties. Please check your internet connection.", "OK");
        }
    }

    private async Task LoadWarranties()
    {
        await WarrantyRepository.LoadUserWarrantiesAsync(_userId);
        _allWarranties = WarrantyRepository.Warranties.ToList();
        ApplyFiltersAndSort();
        UpdateFilterButtonText();
    }

    private void ApplyFiltersAndSort()
    {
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

        ItemsListView.ItemsSource = filteredWarranties.ToList();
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

    private async void OnWarrantiesRefreshing(object sender, EventArgs e)
    {
        try
        {
            await LoadWarranties();
        }
        catch (UnauthorizedAccessException)
        {
            await DisplayAlert("Authentication Required", "Please log in to refresh your warranties.", "OK");
        }
        catch (TimeoutException)
        {
            await DisplayAlert("Timeout", "The request timed out. Please check your internet connection and try again.", "OK");
        }
        catch (HttpRequestException ex)
        {
            await DisplayAlert("Connection Error", $"Cannot connect to server: {ex.Message}", "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error refreshing warranties: {ex.Message}");
            await DisplayAlert("Error", "Failed to refresh warranties. Please check your internet connection.", "OK");
        }
        finally
        {
            WarrantiesRefreshView.IsRefreshing = false;
        }
    }

    private async void OnAddItemClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AddWarrantyPage(async warranty =>
        {
            try
            {
                var success = await WarrantyRepository.AddWarrantyAsync(warranty);
                if (success)
                {
                    // Refresh the list after successful addition
                    await LoadWarranties();
                }
                return success;
            }
            catch (UnauthorizedAccessException)
            {
                await DisplayAlert("Authentication Required", "Please log in to add warranties.", "OK");
                return false;
            }
            catch (TimeoutException)
            {
                await DisplayAlert("Timeout", "The request timed out. Please check your internet connection and try again.", "OK");
                return false;
            }
            catch (HttpRequestException ex)
            {
                await DisplayAlert("Connection Error", $"Cannot connect to server: {ex.Message}", "OK");
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error adding warranty: {ex.Message}");
                await DisplayAlert("Error", "Failed to connect to the server. Please check your internet connection and try again.", "OK");
                return false;
            }
        }));
    }

    private void OnSwipedLeft(object sender, SwipedEventArgs e)
    {
        Shell.Current.FlyoutIsPresented = false;
    }

    private void OnSwipedRight(object sender, SwipedEventArgs e)
    {
        Shell.Current.FlyoutIsPresented = true;
    }
}
