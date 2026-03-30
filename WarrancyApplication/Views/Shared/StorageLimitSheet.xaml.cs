using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Shared;

public partial class StorageLimitSheet : ContentPage
{
    public StorageLimitSheet()
    {
        InitializeComponent();

        var loc = LocalizationService.Instance;
        StorageTitleLabel.Text = loc["StorageLimit_Title"];
        StorageBodyLabel.Text = loc["StorageLimit_Body"];
        UpgradeLabel.Text = loc["StorageLimit_Upgrade"];
        NotNowLabel.Text = loc["StorageLimit_NotNow"];
    }

    private async void OnDismissClicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync(false);
    }

    private void OnCardTapped(object sender, EventArgs e)
    {
        // Absorb tap so the background dismiss does not fire
    }

    private async void OnUpgradeClicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync(false);
        await Shell.Current.Navigation.PushAsync(new WarrancyApplication.Views.Settings.PremiumComparisonPage());
    }
}
