namespace WarrancyApplication.Views.Settings;

public partial class AboutUsPage : ContentPage
{
    public AboutUsPage()
    {
        InitializeComponent();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}