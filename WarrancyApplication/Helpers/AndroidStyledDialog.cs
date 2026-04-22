using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
#if ANDROID
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Layouts;
#endif

namespace WarrancyApplication.Helpers;

/// <summary>
/// Cross-platform extension methods that use styled overlays on Android
/// and fall back to native dialogs on iOS / other platforms.
/// </summary>
public static class StyledDialogExtensions
{
    public static async Task ShowStyledAlertAsync(this Page page, string title, string message, string okText)
    {
#if ANDROID
        await AndroidStyledDialog.ShowAlertAsync(page, title, message, okText);
#else
        await page.DisplayAlert(title, message, okText);
#endif
    }

    public static async Task<bool> ShowStyledConfirmAsync(this Page page, string title, string message,
        string positiveText, string negativeText, bool isDangerous = false)
    {
#if ANDROID
        return await AndroidStyledDialog.ShowConfirmAsync(page, title, message, positiveText, negativeText, isDangerous);
#else
        return await page.DisplayAlert(title, message, positiveText, negativeText);
#endif
    }

    public static async Task<string?> ShowStyledActionSheetAsync(this Page page, string title,
        string cancelText, params string[] options)
    {
#if ANDROID
        return await AndroidStyledDialog.ShowActionSheetAsync(page, title, cancelText, options);
#else
        return await page.DisplayActionSheet(title, cancelText, null, options);
#endif
    }
}

#if ANDROID
/// <summary>
/// Reusable styled overlay dialogs for Android. Replaces native DisplayAlert /
/// DisplayActionSheet with dark-themed animated overlays matching the app's design.
/// </summary>
public static class AndroidStyledDialog
{
    // ───────────────────────── Alert (single OK button) ─────────────────────────
    public static Task ShowAlertAsync(Page page, string title, string message, string okText)
    {
        var tcs = new TaskCompletionSource();

        var (overlay, dialog) = BuildOverlayShell(page);

        // Title
        dialog.Children.Add(BuildTitle(title));
        // Divider
        dialog.Children.Add(BuildDivider());
        // Message
        dialog.Children.Add(BuildMessage(message));
        // OK button (primary)
        var okBtn = BuildPrimaryButton(okText);
        okBtn.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () =>
            {
                await HideAndRemove(overlay, dialog, page);
                tcs.TrySetResult();
            })
        });
        dialog.Children.Add(okBtn);

        _ = ShowAnimated(overlay, dialog, page);
        return tcs.Task;
    }

    // ───────────────────────── Confirm (two buttons, returns bool) ───────────────
    public static Task<bool> ShowConfirmAsync(Page page, string title, string message,
        string positiveText, string negativeText, bool isDangerous = false)
    {
        var tcs = new TaskCompletionSource<bool>();

        var (overlay, dialog) = BuildOverlayShell(page);

        dialog.Children.Add(BuildTitle(title));
        dialog.Children.Add(BuildDivider());
        dialog.Children.Add(BuildMessage(message));

        // Positive button
        var posBtn = isDangerous ? BuildDangerButton(positiveText) : BuildPrimaryButton(positiveText);
        posBtn.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () =>
            {
                await HideAndRemove(overlay, dialog, page);
                tcs.TrySetResult(true);
            })
        });
        dialog.Children.Add(posBtn);

        // Negative / cancel button
        var negBtn = BuildSecondaryButton(negativeText);
        negBtn.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () =>
            {
                await HideAndRemove(overlay, dialog, page);
                tcs.TrySetResult(false);
            })
        });
        dialog.Children.Add(negBtn);

        _ = ShowAnimated(overlay, dialog, page);
        return tcs.Task;
    }

    // ───────────────────────── Action Sheet (multiple options) ───────────────────
    public static Task<string?> ShowActionSheetAsync(Page page, string title,
        string cancelText, params string[] options)
    {
        var tcs = new TaskCompletionSource<string?>();

        var (overlay, dialog) = BuildOverlayShell(page);

        dialog.Children.Add(BuildTitle(title));
        dialog.Children.Add(BuildDivider());

        bool isFirst = true;
        foreach (var option in options)
        {
            var btn = BuildOptionButton(option, isFirst);
            isFirst = false;
            btn.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () =>
                {
                    await HideAndRemove(overlay, dialog, page);
                    tcs.TrySetResult(option);
                })
            });
            dialog.Children.Add(btn);
        }

        // Cancel
        var cancelBtn = BuildCancelButton(cancelText);
        cancelBtn.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () =>
            {
                await HideAndRemove(overlay, dialog, page);
                tcs.TrySetResult(null);
            })
        });
        dialog.Children.Add(cancelBtn);

        // Also dismiss on background tap
        overlay.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () =>
            {
                await HideAndRemove(overlay, dialog, page);
                tcs.TrySetResult(null);
            })
        });

        _ = ShowAnimated(overlay, dialog, page);
        return tcs.Task;
    }

    // ═══════════════════════════ Building Blocks ═══════════════════════════

    private static (Grid overlay, VerticalStackLayout dialog) BuildOverlayShell(Page page)
    {
        var overlay = new Grid
        {
            BackgroundColor = Color.FromArgb("#DD000000"),
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            ZIndex = 9999,
            InputTransparent = false,
            IsVisible = true,
            Opacity = 0
        };

        var dialogBorder = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            StrokeThickness = 1.5,
            WidthRequest = 300,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Opacity = 0,
            Scale = 0.88,
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb("#1a1040"), 0.0f),
                    new GradientStop(Color.FromArgb("#110b2d"), 0.5f),
                    new GradientStop(Color.FromArgb("#0c0820"), 1.0f)
                }
            },
            Stroke = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb("#4f46e5"), 0.0f),
                    new GradientStop(Color.FromArgb("#7c3aed"), 0.5f),
                    new GradientStop(Color.FromArgb("#4f46e5"), 1.0f)
                }
            },
            Shadow = new Shadow
            {
                Brush = new SolidColorBrush(Color.FromArgb("#7c3aed")),
                Offset = new Point(0, 8),
                Radius = 24,
                Opacity = 0.4f
            }
        };

        var dialog = new VerticalStackLayout { Spacing = 0, Padding = 0 };
        dialogBorder.Content = dialog;

        // Prevent tap from passing through dialog to background
        dialogBorder.GestureRecognizers.Add(new TapGestureRecognizer());

        overlay.Children.Add(dialogBorder);

        // Tag the overlay so we can find it again (store border reference too)
        overlay.AutomationId = "StyledOverlay";
        overlay.BindingContext = dialogBorder; // stash ref

        return (overlay, dialog);
    }

    private static Label BuildTitle(string text) => new()
    {
        Text = text,
        FontSize = 18,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#c4b5fd"),
        HorizontalOptions = LayoutOptions.Center,
        HorizontalTextAlignment = TextAlignment.Center,
        Margin = new Thickness(24, 22, 24, 16)
    };

    private static BoxView BuildDivider() => new()
    {
        HeightRequest = 1.5,
        Margin = new Thickness(32, 0, 32, 6),
        Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0),
            GradientStops =
            {
                new GradientStop(Color.FromArgb("#4c1d95"), 0.0f),
                new GradientStop(Color.FromArgb("#7c3aed"), 0.5f),
                new GradientStop(Color.FromArgb("#4c1d95"), 1.0f)
            }
        }
    };

    private static Label BuildMessage(string text) => new()
    {
        Text = text,
        FontSize = 14,
        TextColor = Color.FromArgb("#94a3b8"),
        HorizontalOptions = LayoutOptions.Center,
        HorizontalTextAlignment = TextAlignment.Center,
        LineBreakMode = LineBreakMode.WordWrap,
        Margin = new Thickness(24, 10, 24, 16)
    };

    // Primary action button (pill)
    private static Border BuildPrimaryButton(string text) => BuildPillButton(text,
        bgColor: "#10ffffff", strokeColor: "#25ffffff", textColor: "#e0e7ff");

    // Secondary / cancel button (outlined pill)
    private static Border BuildSecondaryButton(string text)
    {
        var border = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 100 },
            StrokeThickness = 1.5,
            Margin = new Thickness(16, 6, 16, 18),
            HeightRequest = 44,
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb("#1e1b4b"), 0.0f),
                    new GradientStop(Color.FromArgb("#1e1a3a"), 1.0f)
                }
            },
            Stroke = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb("#4f46e5"), 0.0f),
                    new GradientStop(Color.FromArgb("#7c3aed"), 0.5f),
                    new GradientStop(Color.FromArgb("#4f46e5"), 1.0f)
                }
            },
            Shadow = new Shadow
            {
                Brush = new SolidColorBrush(Color.FromArgb("#7c3aed")),
                Offset = new Point(0, 4),
                Radius = 14,
                Opacity = 0.2f
            },
            Content = new Label
            {
                Text = text,
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#a5b4fc"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
        return border;
    }

    // Danger button (red-tinted pill for destructive actions)
    private static Border BuildDangerButton(string text) => BuildPillButton(text,
        bgColor: "#20ef4444", strokeColor: "#40ef4444", textColor: "#fca5a5");

    // Option button for action sheets
    private static Border BuildOptionButton(string text, bool isFirst)
    {
        return new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 100 },
            StrokeThickness = 1,
            Stroke = new SolidColorBrush(Color.FromArgb("#25ffffff")),
            BackgroundColor = Color.FromArgb("#10ffffff"),
            Margin = new Thickness(16, isFirst ? 10 : 6, 16, 0),
            HeightRequest = 44,
            Content = new Label
            {
                Text = text,
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#e0e7ff"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
    }

    // Cancel button for action sheets
    private static Border BuildCancelButton(string text)
    {
        var btn = BuildSecondaryButton(text);
        btn.Margin = new Thickness(16, 14, 16, 18);
        return btn;
    }

    private static Border BuildPillButton(string text, string bgColor, string strokeColor, string textColor)
    {
        return new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 100 },
            StrokeThickness = 1,
            Stroke = new SolidColorBrush(Color.FromArgb(strokeColor)),
            BackgroundColor = Color.FromArgb(bgColor),
            Margin = new Thickness(16, 8, 16, 0),
            HeightRequest = 44,
            Content = new Label
            {
                Text = text,
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(textColor),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
    }

    // ═══════════════════════════ Animation ═══════════════════════════

    private static async Task ShowAnimated(Grid overlay, VerticalStackLayout _, Page page)
    {
        var root = GetRootGrid(page);
        if (root == null) return;

        root.Children.Add(overlay);

        var dialogBorder = (Border)overlay.BindingContext;

        await Task.WhenAll(
            overlay.FadeTo(1, 200, Easing.CubicOut),
            dialogBorder.FadeTo(1, 260, Easing.CubicIn),
            dialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );
    }

    private static async Task HideAndRemove(Grid overlay, VerticalStackLayout _, Page page)
    {
        var dialogBorder = (Border)overlay.BindingContext;

        await Task.WhenAll(
            dialogBorder.FadeTo(0, 220, Easing.CubicIn),
            dialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await overlay.FadeTo(0, 150, Easing.CubicIn);
        overlay.IsVisible = false;

        var root = GetRootGrid(page);
        root?.Children.Remove(overlay);
    }

    private static Grid? GetRootGrid(Page page)
    {
        // ContentPage exposes the Content property
        if (page is not ContentPage contentPage)
            return null;

        // Walk up through ScrollView / RefreshView wrappers to find the outermost Grid
        if (contentPage.Content is Grid g) return g;
        if (contentPage.Content is RefreshView rv && rv.Content is ScrollView sv && sv.Content is Grid g2) return g2;
        if (contentPage.Content is RefreshView rv2 && rv2.Content is Grid g3) return g3;
        if (contentPage.Content is ScrollView sv2 && sv2.Content is Grid g4) return g4;

        // Fallback: wrap existing content in a Grid
        var wrapper = new Grid();
        var existing = contentPage.Content;
        contentPage.Content = wrapper;
        if (existing != null) wrapper.Children.Add(existing);
        return wrapper;
    }
}
#endif
