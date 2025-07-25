using System.Collections.ObjectModel;
using WarrancyApplication.Models;

namespace WarrancyApplication;

public partial class AllItemsPage : ContentPage
{
    private ObservableCollection<Warranty> warranties = new();

    public AllItemsPage()
    {
        InitializeComponent();
        ItemsListView.ItemsSource = warranties;

        // Sample data
        warranties.Add(new Warranty
        {
            Title = "iPhone 14",
            Category = "Electronics",
            PurchaseDate = DateTime.Now.AddMonths(-2),
            ExpiryDate = DateTime.Now.AddYears(1),
            ImageUrl = "electronics.png"
        });
    }

    private void OnAddItemClicked(object sender, EventArgs e)
    {
        warranties.Add(new Warranty
        {
            Title = $"Item {warranties.Count + 1}",
            Category = "Other",
            PurchaseDate = DateTime.Now,
            ExpiryDate = DateTime.Now.AddMonths(6),
            ImageUrl = "electronics.png"
        });
    }
}