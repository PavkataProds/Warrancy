using WarrancyApplication.Models;

namespace WarrancyApplication;

public partial class CategoryWarrantiesPage : ContentPage
{
    public CategoryWarrantiesPage(string category)
    {
        InitializeComponent();
        Title = category;

        // For now, you could pass real filtered data from global storage
        var allWarranties = new List<Warranty>
        {
            new Warranty { Title = "Sony Headphones", Category = "Electronics", PurchaseDate = DateTime.Now.AddMonths(-1), ExpiryDate = DateTime.Now.AddYears(1), ImageUrl = "" },
            new Warranty { Title = "Levi's Jacket", Category = "Fashion", PurchaseDate = DateTime.Now.AddMonths(-2), ExpiryDate = DateTime.Now.AddMonths(10), ImageUrl = "" },
        };

        FilteredListView.ItemsSource = allWarranties.Where(w => w.Category == category).ToList();
    }
}