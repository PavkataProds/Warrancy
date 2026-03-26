using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class AppearancePage : ContentPage
{
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private string[] _textSizeOptions;

    public AppearancePage()
    {
        InitializeComponent();
        _textSizeOptions = new[] {
            _loc["Appearance_ExtraSmall"], _loc["Appearance_Small"],
            _loc["Appearance_Medium"], _loc["Appearance_Large"],
            _loc["Appearance_ExtraLarge"]
        };
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
        InitializeSettings();
    }

    private void ApplyLocalization()
    {
        AppearanceTitleLabel.Text = _loc["Appearance_Title"];
        AppearanceSubtitleLabel.Text = _loc["Appearance_Subtitle"];
        ThemeLabel.Text = _loc["Appearance_Theme"];
        LanguageLabel.Text = _loc["Appearance_Language"];
        TextSizeTitleLabel.Text = _loc["Appearance_TextSize"];
        _textSizeOptions = new[] {
            _loc["Appearance_ExtraSmall"], _loc["Appearance_Small"],
            _loc["Appearance_Medium"], _loc["Appearance_Large"],
            _loc["Appearance_ExtraLarge"]
        };
        // Refresh text size label
        var index = (int)Math.Round(TextSizeSlider.Value);
        if (index >= 0 && index < _textSizeOptions.Length)
            TextSizeLabel.Text = _textSizeOptions[index];
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private void InitializeSettings()
    {
        // Set default selections
        ThemePicker.SelectedIndex = 0; // System Default
        LanguagePicker.SelectedIndex = 0; // English
        TextSizeSlider.Value = 2; // Medium
        TextSizeLabel.Text = _textSizeOptions[2];

        // Add event handlers
        ThemePicker.SelectedIndexChanged += OnThemeSelected;
        LanguagePicker.SelectedIndexChanged += OnLanguageSelected;
    }

    private void OnTextSizeChanged(object sender, ValueChangedEventArgs e)
    {
        var index = (int)Math.Round(e.NewValue);
        if (index >= 0 && index < _textSizeOptions.Length)
        {
            TextSizeLabel.Text = _textSizeOptions[index];
        }
    }

    private void OnThemeSelected(object? sender, EventArgs e)
    {
        var picker = sender as Picker;
        if (picker?.SelectedIndex >= 0)
        {
            var selectedTheme = picker.Items[picker.SelectedIndex];
            // Apply theme logic here
            ApplyTheme(selectedTheme);
        }
    }

    private void OnLanguageSelected(object? sender, EventArgs e)
    {
        var picker = sender as Picker;
        if (picker?.SelectedIndex >= 0)
        {
            var selectedLanguage = picker.Items[picker.SelectedIndex];
            // Apply language logic here
            // TODO: Implement localization
        }
    }

    private void ApplyTheme(string theme)
    {
        try
        {
            Application.Current!.UserAppTheme = theme switch
            {
                "Light" => AppTheme.Light,
                "Dark" => AppTheme.Dark,
                _ => AppTheme.Unspecified
            };
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error applying theme: {ex.Message}");
        }
    }
}