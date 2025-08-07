namespace WarrancyApplication;

public partial class CategoriesPage : ContentPage
{
    public CategoriesPage()
    {
        InitializeComponent();
    }

    private async void OnCategoryClicked(object sender, EventArgs e)
    {
        if (sender is not Button button || string.IsNullOrEmpty(button.Text))
            return;

        var selectedCategory = button.Text;

        var filteredItems = WarrantyRepository.Warranties
            .Where(w => w.Category == selectedCategory)
            .ToList();

        await Navigation.PushAsync(new CategoryWarrantiesPage(selectedCategory, filteredItems));
    }
}
