namespace WarrancyApplication;

public partial class CategoriesPage : ContentPage
{
    public CategoriesPage()
    {
        InitializeComponent();
    }

    private async void OnCategoryClicked(object sender, EventArgs e)
    {
        if (sender is Button button)
        {
            string category = button.Text;
            await Navigation.PushAsync(new CategoryWarrantiesPage(category));
        }
    }
}