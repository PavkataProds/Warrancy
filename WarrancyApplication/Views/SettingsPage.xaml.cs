namespace WarrancyApplication;

public partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (Application.Current == null)
            return;

        ThemePicker.SelectedIndex = Application.Current.UserAppTheme switch
        {
            AppTheme.Light => 1,
            AppTheme.Dark => 2,
            _ => 0 // Unspecified = System Default
        };
    }

    private void OnThemeSelected(object sender, EventArgs e)
    {
        if (ThemePicker.SelectedIndex == -1 || Application.Current == null)
            return;

        switch (ThemePicker.SelectedIndex)
        {
            case 0: // System Default
                Application.Current.UserAppTheme = AppTheme.Unspecified;
                break;
            case 1: // Light
                Application.Current.UserAppTheme = AppTheme.Light;
                break;
            case 2: // Dark
                Application.Current.UserAppTheme = AppTheme.Dark;
                break;
        }
    }
}