using WarrancyApplication.Models;

namespace WarrancyApplication;

public partial class AddWarrantyPage : ContentPage
{
    private readonly Action<Warranty> onAdd;

    public AddWarrantyPage(Action<Warranty> onAddCallback)
    {
        InitializeComponent();
        onAdd = onAddCallback;
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleEntry.Text) ||
            CategoryPicker.SelectedIndex == -1 ||
            string.IsNullOrWhiteSpace(WarrantyLengthEntry.Text) ||
            !int.TryParse(WarrantyLengthEntry.Text, out int months) ||
            months <= 0)
        {
            await DisplayAlert("Validation", "Please enter valid data.", "OK");
            return;
        }

        var selectedCategory = CategoryPicker.SelectedItem?.ToString();
        if (string.IsNullOrWhiteSpace(selectedCategory))
        {
            await DisplayAlert("Validation", "Please select a valid category.", "OK");
            return;
        }

        var warranty = new Warranty
        {
            Title = TitleEntry.Text,
            Category = selectedCategory,
            PurchaseDate = PurchaseDatePicker.Date,
            ExpiryDate = PurchaseDatePicker.Date.AddMonths(months),
            ImageUrl = string.IsNullOrWhiteSpace(ImageUrlEntry.Text) ? "placeholder.png" : ImageUrlEntry.Text
        };

        onAdd?.Invoke(warranty);
        await Navigation.PopAsync();
    }

}
