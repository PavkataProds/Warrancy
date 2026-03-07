namespace WarrancyApplication.Views.Settings;

public partial class AvatarPickerPage : ContentPage
{
    public string? SelectedAvatar { get; private set; }

    private readonly Dictionary<string, Border> _avatarBorders;

    private static readonly Color SelectedStroke = Color.FromArgb("#7c3aed");
    private static readonly Color DefaultStroke  = Color.FromArgb("#3d2a6b");
    private static readonly Color SelectedBg     = Color.FromArgb("#2a1060");
    private static readonly Color DefaultBg      = Color.FromArgb("#1a1040");

    public AvatarPickerPage(string currentAvatar)
    {
        InitializeComponent();

        _avatarBorders = new Dictionary<string, Border>
        {
            { "astronaut.png", AvatarAstronaut },
            { "bear.png",      AvatarBear      },
            { "cat.png",       AvatarCat       },
            { "chicken.png",   AvatarChicken   },
            { "dog.png",       AvatarDog       },
            { "gorilla.png",   AvatarGorilla   },
            { "meerkat.png",   AvatarMeerkat   },
            { "panda.png",     AvatarPanda     },
            { "penguin.png",   AvatarPenguin   },
            { "rabbit.png",    AvatarRabbit    },
        };

        HighlightAvatar(currentAvatar);
        Loaded += async (_, _) => await AnimateIn();
    }

    private void HighlightAvatar(string avatarFile)
    {
        foreach (var kv in _avatarBorders)
        {
            bool sel = string.Equals(kv.Key, avatarFile, StringComparison.OrdinalIgnoreCase);
            kv.Value.Stroke        = new SolidColorBrush(sel ? SelectedStroke : DefaultStroke);
            kv.Value.BackgroundColor = sel ? SelectedBg : DefaultBg;
            kv.Value.StrokeThickness = sel ? 3 : 2.5;
        }
    }

    private async void OnAvatarTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not string avatarFile) return;

        if (sender is Border pressed)
        {
            await pressed.ScaleTo(0.85, 80, Easing.CubicOut);
            await pressed.ScaleTo(1.05, 110, Easing.SpringOut);
            await pressed.ScaleTo(1.0, 70, Easing.CubicIn);
        }

        SelectedAvatar = avatarFile;
        HighlightAvatar(avatarFile);

        await Task.Delay(160);
        await AnimateOut();
        await Navigation.PopModalAsync(false);
    }

    private async void OnBackgroundTapped(object sender, TappedEventArgs e)
    {
        SelectedAvatar = null;
        await AnimateOut();
        await Navigation.PopModalAsync(false);
    }

    private async Task AnimateIn()
    {
        CardBorder.Opacity     = 0;
        CardBorder.Scale       = 0.84;
        CardBorder.TranslationY = 20;

        await Task.WhenAll(
            CardBorder.FadeTo(1, 260, Easing.CubicOut),
            CardBorder.ScaleTo(1.0, 300, Easing.SpringOut),
            CardBorder.TranslateTo(0, 0, 280, Easing.CubicOut)
        );
    }

    private async Task AnimateOut()
    {
        await Task.WhenAll(
            CardBorder.FadeTo(0, 190, Easing.CubicIn),
            CardBorder.ScaleTo(0.88, 190, Easing.CubicIn),
            CardBorder.TranslateTo(0, 10, 190, Easing.CubicIn)
        );
    }
}
