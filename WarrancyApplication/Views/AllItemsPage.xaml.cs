
using WarrancyApplication.Models;

namespace WarrancyApplication;

public partial class AllItemsPage : ContentPage
{
    public AllItemsPage()
    {
        InitializeComponent();
        ItemsListView.ItemsSource = WarrantyRepository.Warranties;
        LoadData(); // Load on startup
    }

    private async void LoadData()
    {
        var saved = await StorageHelper.LoadAsync();
        WarrantyRepository.Warranties.Clear();

        foreach (var item in saved)
            WarrantyRepository.Warranties.Add(item);
    }

    private async void OnAddItemClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AddWarrantyPage(async warranty =>
        {
            WarrantyRepository.Warranties.Add(warranty);
            await StorageHelper.SaveAsync(WarrantyRepository.Warranties.ToList());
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
