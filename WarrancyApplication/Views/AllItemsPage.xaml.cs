using WarrancyApplication.Models;
using System.Linq;

namespace WarrancyApplication;

public partial class AllItemsPage : ContentPage
{
    private readonly Guid _userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000"); // Use your actual user ID logic here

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
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading warranties: {ex.Message}");
            await DisplayAlert("Error", "Failed to load warranties. Please check your internet connection.", "OK");
        }
    }

    private async Task LoadWarranties()
    {
        await WarrantyRepository.LoadUserWarrantiesAsync(_userId);
        ItemsListView.ItemsSource = WarrantyRepository.Warranties
            .OrderByDescending(w => w.Progress)
            .ToList();
    }

    private async void OnWarrantiesRefreshing(object sender, EventArgs e)
    {
        try
        {
            await LoadWarranties();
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
                return await WarrantyRepository.AddWarrantyAsync(warranty);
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
