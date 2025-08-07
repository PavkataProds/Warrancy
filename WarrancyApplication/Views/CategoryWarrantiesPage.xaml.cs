using WarrancyApplication.Models;

namespace WarrancyApplication;

public partial class CategoryWarrantiesPage : ContentPage
{
    public string Category { get; set; }

    public CategoryWarrantiesPage(string category, List<Warranty> items)
    {
        InitializeComponent();
        Category = category;
        BindingContext = this;
        CategoryItemsView.ItemsSource = items;
    }
}
