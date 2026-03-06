using Microsoft.Maui.Controls;

namespace WarrancyApplication.Views.Settings;

public partial class PremiumComparisonPage : ContentPage
{
    public PremiumComparisonPage()
    {
        InitializeComponent();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnUpgradeToPremiumClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert(
            "Upgrade to Premium",
            "You are about to subscribe to Warrancy Premium for $4.99/month.\n\nThis is a recurring monthly charge. You can cancel anytime.",
            "Subscribe",
            "Cancel");

        if (confirm)
        {
            // TODO: Integrate with actual payment/subscription service
            await DisplayAlert("Thank You!", 
                "Your premium subscription has been activated.\nEnjoy all the premium features!", 
                "OK");
            await Navigation.PopAsync();
        }
    }

    private async void OnRestorePurchaseClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Restore Purchase", 
            "Checking for previous purchases...\n\nNo previous purchases found.", 
            "OK");
    }
}
