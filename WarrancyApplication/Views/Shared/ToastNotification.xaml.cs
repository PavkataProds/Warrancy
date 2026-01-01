using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;

namespace WarrancyApplication.Views.Shared;

public partial class ToastNotification : ContentView
{
    public enum ToastType
    {
        Success,
        Error,
        Warning,
        Info
    }

    private bool _isShowing;

    public ToastNotification()
    {
        InitializeComponent();
    }

    public async Task ShowAsync(string title, string message, ToastType type = ToastType.Info, int durationMs = 3000)
    {
        if (_isShowing) return;
        _isShowing = true;

        // Set content
        TitleLabel.Text = title;
        MessageLabel.Text = message;

        // Set colors and icon based on type
        switch (type)
        {
            case ToastType.Success:
                ToastBorder.Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop { Color = Color.FromArgb("#059669"), Offset = 0.0f },
                        new GradientStop { Color = Color.FromArgb("#047857"), Offset = 1.0f }
                    }
                };
                ToastBorder.Stroke = Color.FromArgb("#10b981");
                IconBorder.BackgroundColor = Color.FromArgb("#34d399");
                IconLabel.Text = "?";
                IconLabel.TextColor = Color.FromArgb("#064e3b");
                MessageLabel.TextColor = Color.FromArgb("#d1fae5");
                break;

            case ToastType.Error:
                ToastBorder.Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop { Color = Color.FromArgb("#dc2626"), Offset = 0.0f },
                        new GradientStop { Color = Color.FromArgb("#b91c1c"), Offset = 1.0f }
                    }
                };
                ToastBorder.Stroke = Color.FromArgb("#ef4444");
                IconBorder.BackgroundColor = Color.FromArgb("#f87171");
                IconLabel.Text = "?";
                IconLabel.TextColor = Color.FromArgb("#7f1d1d");
                MessageLabel.TextColor = Color.FromArgb("#fecaca");
                break;

            case ToastType.Warning:
                ToastBorder.Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop { Color = Color.FromArgb("#d97706"), Offset = 0.0f },
                        new GradientStop { Color = Color.FromArgb("#b45309"), Offset = 1.0f }
                    }
                };
                ToastBorder.Stroke = Color.FromArgb("#f59e0b");
                IconBorder.BackgroundColor = Color.FromArgb("#fbbf24");
                IconLabel.Text = "?";
                IconLabel.TextColor = Color.FromArgb("#78350f");
                MessageLabel.TextColor = Color.FromArgb("#fef3c7");
                break;

            case ToastType.Info:
                ToastBorder.Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop { Color = Color.FromArgb("#2563eb"), Offset = 0.0f },
                        new GradientStop { Color = Color.FromArgb("#1d4ed8"), Offset = 1.0f }
                    }
                };
                ToastBorder.Stroke = Color.FromArgb("#3b82f6");
                IconBorder.BackgroundColor = Color.FromArgb("#60a5fa");
                IconLabel.Text = "?";
                IconLabel.TextColor = Color.FromArgb("#1e3a8a");
                MessageLabel.TextColor = Color.FromArgb("#dbeafe");
                break;
        }

        // Show with animation
        IsVisible = true;
        await Task.WhenAll(
            ToastBorder.TranslateTo(0, 0, 400, Easing.SpringOut),
            ToastBorder.FadeTo(1, 300, Easing.CubicIn)
        );

        // Wait for duration
        await Task.Delay(durationMs);

        // Hide with animation
        await HideAsync();
    }

    private async Task HideAsync()
    {
        if (!_isShowing) return;

        await Task.WhenAll(
            ToastBorder.TranslateTo(0, 200, 300, Easing.CubicIn),
            ToastBorder.FadeTo(0, 250, Easing.CubicIn)
        );

        IsVisible = false;
        ToastBorder.TranslationY = 200;
        ToastBorder.Opacity = 0;
        _isShowing = false;
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        await HideAsync();
    }
}
