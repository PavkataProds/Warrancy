using WarrancyApplication.Models;

namespace WarrancyApplication;

public partial class AllItemsPage : ContentPage
{
    public AllItemsPage()
    {
        InitializeComponent();
        ItemsListView.ItemsSource = WarrantyRepository.Warranties;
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
