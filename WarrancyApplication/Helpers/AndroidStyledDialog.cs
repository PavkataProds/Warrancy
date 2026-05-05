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

        var isValidationDialog = IsValidationTitle(title);
        if (isValidationDialog)
        {
            _ = ShowValidationModalAsync(page, title, message, okText, tcs);
            return tcs.Task;
        }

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

    private static async Task ShowValidationModalAsync(Page page, string title, string message, string okText, TaskCompletionSource tcs)
    {
        var nav = page.Navigation ?? Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation;
        if (nav == null)
        {
            var (overlay, dialog) = BuildOverlayShell(page, true);
            dialog.Children.Add(BuildTitle(title, true));
            dialog.Children.Add(BuildDivider(true));
            dialog.Children.Add(BuildMessage(message, true));

            var fallbackBtn = BuildSubscriptionStyleButton(okText);
            fallbackBtn.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () =>
                {
                    await HideAndRemove(overlay, dialog, page);
                    tcs.TrySetResult();
                })
            });
            dialog.Children.Add(fallbackBtn);

            _ = ShowAnimated(overlay, dialog, page);
            return;
        }

        var modal = new ValidationDialogModalPage(title, message, okText, async () =>
        {
            if (nav.ModalStack.LastOrDefault() is ValidationDialogModalPage)
                await nav.PopModalAsync(false);
            tcs.TrySetResult();
        });

        await nav.PushModalAsync(modal, false);
    }

    // ───────────────────────── Confirm (two buttons, returns bool) ───────────────
    public static Task<bool> ShowConfirmAsync(Page page, string title, string message,
        string positiveText, string negativeText, bool isDangerous = false)
    {
        var tcs = new TaskCompletionSource<bool>();

        if (IsDiscardChangesTitle(title))
        {
            _ = ShowDiscardChangesModalAsync(page, title, message, positiveText, negativeText, tcs);
            return tcs.Task;
        }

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

    private static async Task ShowDiscardChangesModalAsync(
        Page page,
        string title,
        string message,
        string positiveText,
        string negativeText,
        TaskCompletionSource<bool> tcs)
    {
        var nav = page.Navigation ?? Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation;
        if (nav == null)
        {
            var (overlay, dialog) = BuildOverlayShell(page, true);
            dialog.Children.Add(BuildTitle(title, true));
            dialog.Children.Add(BuildDivider(true));
            dialog.Children.Add(BuildMessage(message, true));

            var discardBtn = BuildNeutralActionButton(positiveText);
            discardBtn.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () =>
                {
                    await HideAndRemove(overlay, dialog, page);
                    tcs.TrySetResult(true);
                })
            });
            dialog.Children.Add(discardBtn);

            var cancelBtn = BuildSubscriptionStyleButton(negativeText);
            cancelBtn.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () =>
                {
                    await HideAndRemove(overlay, dialog, page);
                    tcs.TrySetResult(false);
                })
            });
            dialog.Children.Add(cancelBtn);

            overlay.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () =>
                {
                    await HideAndRemove(overlay, dialog, page);
                    tcs.TrySetResult(false);
                })
            });

            _ = ShowAnimated(overlay, dialog, page);
            return;
        }

        var modal = new DiscardChangesModalPage(title, message, positiveText, negativeText,
            async (bool accepted) =>
            {
                if (nav.ModalStack.LastOrDefault() is DiscardChangesModalPage)
                    await nav.PopModalAsync(false);
                tcs.TrySetResult(accepted);
            });

        await nav.PushModalAsync(modal, false);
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

    private static (Grid overlay, VerticalStackLayout dialog) BuildOverlayShell(Page page, bool useSubscriptionStyle = false)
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
            StrokeThickness = useSubscriptionStyle ? 1 : 1.5,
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
            Stroke = useSubscriptionStyle
                ? new SolidColorBrush(Color.FromArgb("#3d2070"))
                : new LinearGradientBrush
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
                Brush = useSubscriptionStyle
                    ? new SolidColorBrush(Color.FromArgb("#000000"))
                    : new SolidColorBrush(Color.FromArgb("#7c3aed")),
                Offset = new Point(0, 8),
                Radius = useSubscriptionStyle ? 32 : 24,
                Opacity = useSubscriptionStyle ? 0.6f : 0.4f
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

    private static Label BuildTitle(string text, bool useSubscriptionStyle = false)
    {
        var label = new Label
        {
            Text = text,
            FontSize = 18,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#c4b5fd"),
            HorizontalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            Margin = useSubscriptionStyle
                ? new Thickness(22, 18, 22, 0)
                : new Thickness(24, 22, 24, 16)
        };

        if (useSubscriptionStyle)
        {
            label.Shadow = new Shadow
            {
                Brush = new SolidColorBrush(Color.FromArgb("#7c3aed")),
                Offset = new Point(0, 0),
                Radius = 10,
                Opacity = 0.5f
            };
        }

        return label;
    }

    private static BoxView BuildDivider(bool useSubscriptionStyle = false)
    {
        return new BoxView
        {
            HeightRequest = 1.5,
            Margin = useSubscriptionStyle
                ? new Thickness(18, 12, 18, 6)
                : new Thickness(32, 0, 32, 6),
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0),
                GradientStops = useSubscriptionStyle
                    ? new GradientStopCollection
                    {
                        new GradientStop(Colors.Transparent, 0.0f),
                        new GradientStop(Color.FromArgb("#4c1d95"), 0.15f),
                        new GradientStop(Color.FromArgb("#7c3aed"), 0.5f),
                        new GradientStop(Color.FromArgb("#4c1d95"), 0.85f),
                        new GradientStop(Colors.Transparent, 1.0f)
                    }
                    : new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb("#4c1d95"), 0.0f),
                        new GradientStop(Color.FromArgb("#7c3aed"), 0.5f),
                        new GradientStop(Color.FromArgb("#4c1d95"), 1.0f)
                    }
            }
        };
    }

    private static bool IsValidationTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return false;

        var normalized = title.Trim().ToLowerInvariant();
        return normalized.Contains("validation") || normalized.Contains("валид");
    }

    private static bool IsDiscardChangesTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return false;

        var normalized = title.Trim().ToLowerInvariant();
        return normalized.Contains("discard changes") ||
               normalized.Contains("отхвърли промените") ||
               normalized.Contains("откажи промените");
    }

    private static Label BuildMessage(string text, bool useSubscriptionStyle = false) => new()
    {
        Text = text,
        FontSize = useSubscriptionStyle ? 12 : 14,
        TextColor = useSubscriptionStyle ? Color.FromArgb("#64748b") : Color.FromArgb("#94a3b8"),
        HorizontalOptions = LayoutOptions.Center,
        HorizontalTextAlignment = TextAlignment.Center,
        LineBreakMode = LineBreakMode.WordWrap,
        Margin = useSubscriptionStyle
            ? new Thickness(22, 2, 22, 0)
            : new Thickness(24, 10, 24, 16)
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

    // Matches Profile subscription overlay's bottom action button styling.
    private static Border BuildSubscriptionStyleButton(string text)
    {
        var btn = BuildSecondaryButton(text);
        btn.Margin = new Thickness(16, 12, 16, 18);
        return btn;
    }

    private static Border BuildNeutralActionButton(string text)
    {
        return BuildPillButton(text,
            bgColor: "#10ffffff",
            strokeColor: "#25ffffff",
            textColor: "#e0e7ff");
    }

    private sealed class ValidationDialogModalPage : ContentPage
    {
        public ValidationDialogModalPage(string title, string message, string okText, Func<Task> closeAction)
        {
            BackgroundColor = Color.FromArgb("#DD000000");
            Padding = 0;

            var root = new Grid
            {
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            };

            var dialog = new Border
            {
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                WidthRequest = 300,
                StrokeShape = new RoundRectangle { CornerRadius = 22 },
                StrokeThickness = 1,
                Stroke = new SolidColorBrush(Color.FromArgb("#3d2070")),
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
                Shadow = new Shadow
                {
                    Brush = new SolidColorBrush(Color.FromArgb("#000000")),
                    Offset = new Point(0, 8),
                    Radius = 32,
                    Opacity = 0.6f
                },
                Content = new VerticalStackLayout
                {
                    Spacing = 0,
                    Children =
                    {
                        BuildTitle(title, true),
                        BuildDivider(true),
                        BuildMessage(message, true),
                        BuildSubscriptionStyleButton(okText)
                    }
                }
            };

            if (dialog.Content is VerticalStackLayout stack && stack.Children.LastOrDefault() is Border okBtn)
            {
                okBtn.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(async () => await closeAction())
                });
            }

            root.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await closeAction())
            });

            dialog.GestureRecognizers.Add(new TapGestureRecognizer());
            root.Children.Add(dialog);
            Content = root;
        }
    }

    private sealed class DiscardChangesModalPage : ContentPage
    {
        public DiscardChangesModalPage(
            string title,
            string message,
            string positiveText,
            string negativeText,
            Func<bool, Task> closeAction)
        {
            BackgroundColor = Color.FromArgb("#DD000000");
            Padding = 0;

            var root = new Grid
            {
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            };

            var positiveBtn = BuildNeutralActionButton(positiveText);
            positiveBtn.Margin = new Thickness(16, 12, 16, 0);
            positiveBtn.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await closeAction(true))
            });

            var cancelBtn = BuildSubscriptionStyleButton(negativeText);
            cancelBtn.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await closeAction(false))
            });

            var dialog = new Border
            {
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                WidthRequest = 300,
                StrokeShape = new RoundRectangle { CornerRadius = 22 },
                StrokeThickness = 1,
                Stroke = new SolidColorBrush(Color.FromArgb("#3d2070")),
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
                Shadow = new Shadow
                {
                    Brush = new SolidColorBrush(Color.FromArgb("#000000")),
                    Offset = new Point(0, 8),
                    Radius = 32,
                    Opacity = 0.6f
                },
                Content = new VerticalStackLayout
                {
                    Spacing = 0,
                    Children =
                    {
                        BuildTitle(title, true),
                        BuildDivider(true),
                        BuildMessage(message, true),
                        positiveBtn,
                        cancelBtn
                    }
                }
            };

            root.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await closeAction(false))
            });

            dialog.GestureRecognizers.Add(new TapGestureRecognizer());
            root.Children.Add(dialog);
            Content = root;
        }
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

        // If the page already uses a top-level Grid, we can attach overlays directly.
        if (contentPage.Content is Grid g)
            return g;

        // For ScrollView/RefreshView-based pages, wrap the whole page content in a Grid.
        // This ensures the overlay is centered in the viewport (like Profile subscription overlay),
        // not inside the scrollable content area.
        var wrapper = new Grid();
        var existing = contentPage.Content;
        contentPage.Content = wrapper;
        if (existing != null) wrapper.Children.Add(existing);
        return wrapper;
    }
}
#endif
