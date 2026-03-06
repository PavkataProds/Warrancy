namespace WarrancyApplication.Views.Settings;

public partial class EditProfileSheet : ContentPage
{
    public enum ProfileAction
    {
        None,
        ChangeDisplayName,
        ChangeProfilePhoto,
        DeleteAccount
    }

    public ProfileAction SelectedAction { get; private set; } = ProfileAction.None;

    public EditProfileSheet()
    {
        InitializeComponent();
        Loaded += OnPageLoaded;
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        if (MenuBorder != null)
        {
            MenuBorder.Opacity = 0;
            MenuBorder.Scale = 0.88;
            MenuBorder.TranslationY = 20;

            await Task.WhenAll(
                MenuBorder.FadeTo(1, 260, Easing.CubicIn),
                MenuBorder.ScaleTo(1.0, 300, Easing.SpringOut),
                MenuBorder.TranslateTo(0, 0, 300, Easing.CubicOut)
            );
        }
    }

    private async void OnChangeNameTapped(object sender, TappedEventArgs e)
    {
        await AnimateButtonPress(ChangeNameButton);
        SelectedAction = ProfileAction.ChangeDisplayName;
        await CloseModalWithAnimation();
    }

    private async void OnChangePhotoTapped(object sender, TappedEventArgs e)
    {
        await AnimateButtonPress(ChangePhotoButton);
        SelectedAction = ProfileAction.ChangeProfilePhoto;
        await CloseModalWithAnimation();
    }

    private async void OnDeleteAccountTapped(object sender, TappedEventArgs e)
    {
        await AnimateButtonPress(DeleteAccountButton);
        SelectedAction = ProfileAction.DeleteAccount;
        await CloseModalWithAnimation();
    }

    private async void OnCancelTapped(object sender, TappedEventArgs e)
    {
        await AnimateButtonPress(CancelButton);
        SelectedAction = ProfileAction.None;
        await CloseModalWithAnimation();
    }

    private async void OnBackgroundTapped(object sender, TappedEventArgs e)
    {
        SelectedAction = ProfileAction.None;
        await CloseModalWithAnimation();
    }

    private async Task AnimateButtonPress(Border? button)
    {
        if (button == null) return;
        await button.ScaleTo(0.95, 100, Easing.CubicOut);
        await button.ScaleTo(1.0, 100, Easing.SpringOut);
    }

    private async Task CloseModalWithAnimation()
    {
        if (MenuBorder != null)
        {
            await Task.WhenAll(
                MenuBorder.FadeTo(0, 220, Easing.CubicIn),
                MenuBorder.ScaleTo(0.88, 220, Easing.CubicIn),
                MenuBorder.TranslateTo(0, 16, 220, Easing.CubicIn)
            );
        }

        await Navigation.PopModalAsync(false);
    }
}
