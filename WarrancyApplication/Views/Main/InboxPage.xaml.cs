using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Input;
using WarrancyApplication.Models;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Main;

public partial class InboxPage : ContentPage, INotifyPropertyChanged
{
    private readonly NotificationApiClient _notificationApi = new();
    private readonly AuthenticationService _authService = AuthenticationService.Instance;

    private List<AppNotification> _allNotifications = new();
    private string _activeFilter = "All";

    private bool _isRefreshing;
    public bool IsRefreshing
    {
        get => _isRefreshing;
        set { _isRefreshing = value; OnPropertyChanged(nameof(IsRefreshing)); }
    }

    private int _unreadCount;
    public int UnreadCount
    {
        get => _unreadCount;
        set
        {
            _unreadCount = value;
            OnPropertyChanged(nameof(UnreadCount));
            OnPropertyChanged(nameof(UnreadCountText));
            OnPropertyChanged(nameof(HasUnread));
        }
    }

    private int _expiringCount;
    public int ExpiringCount
    {
        get => _expiringCount;
        set
        {
            _expiringCount = value;
            OnPropertyChanged(nameof(ExpiringCount));
            OnPropertyChanged(nameof(ExpiringCountText));
        }
    }

    private int _totalCount;
    public int TotalCount
    {
        get => _totalCount;
        set
        {
            _totalCount = value;
            OnPropertyChanged(nameof(TotalCount));
            OnPropertyChanged(nameof(TotalCountText));
        }
    }

    public string UnreadCountText => _unreadCount > 99 ? "99+" : _unreadCount.ToString();
    public string ExpiringCountText => _expiringCount > 99 ? "99+" : _expiringCount.ToString();
    public string TotalCountText => _totalCount > 99 ? "99+" : _totalCount.ToString();
    public bool HasUnread => _unreadCount > 0;

    public ICommand RefreshCommand { get; }

    public InboxPage()
    {
        InitializeComponent();
        RefreshCommand = new Command(async () => await RefreshDataAsync());
        BindingContext = this;
    }

    #region Data Loading

    private async Task LoadNotificationsAsync()
    {
        try
        {
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                Debug.WriteLine("[InboxPage] No user ID available");
                ShowEmptyState();
                return;
            }

            LoadingSection.IsVisible = true;
            EmptyState.IsVisible = false;
            NotificationsList.IsVisible = false;

            _allNotifications = await _notificationApi.GetUserNotificationsAsync(userId.Value);
            UnreadCount = await _notificationApi.GetUnreadCountAsync(userId.Value);

            // Update stats
            ExpiringCount = _allNotifications.Count(n =>
                n.Type is NotificationType.WarrantyExpiring or
                    NotificationType.CertificateExpiring or
                    NotificationType.ContractEnding or
                    NotificationType.InvoiceDue or
                    NotificationType.SubscriptionExpiring);
            TotalCount = _allNotifications.Count;

            LoadingSection.IsVisible = false;
            ApplyFilter();

            Debug.WriteLine($"[InboxPage] Loaded {_allNotifications.Count} notifications, {UnreadCount} unread");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[InboxPage] Error loading notifications: {ex.Message}");
            LoadingSection.IsVisible = false;
            ShowEmptyState();
        }
    }

    private async Task RefreshDataAsync()
    {
        try
        {
            Debug.WriteLine("[InboxPage] Refreshing data...");
            await LoadNotificationsAsync();
            Debug.WriteLine("[InboxPage] Refresh completed");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[InboxPage] Error refreshing data: {ex.Message}");
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    #endregion

    #region Filtering

    private void ApplyFilter()
    {
        var filtered = _activeFilter switch
        {
            "Unread" => _allNotifications.Where(n => !n.IsRead).ToList(),
            "Expiring" => _allNotifications.Where(n =>
                n.Type is NotificationType.WarrantyExpiring or
                    NotificationType.CertificateExpiring or
                    NotificationType.ContractEnding or
                    NotificationType.InvoiceDue or
                    NotificationType.SubscriptionExpiring).ToList(),
            _ => _allNotifications
        };

        RenderNotifications(filtered);
    }

    private void UpdateFilterTabStyles()
    {
        var darkCard = (Color)Application.Current!.Resources["DarkCard"];
        var gray700 = (Color)Application.Current.Resources["Gray700"];
        var grayColor = (Color)Application.Current.Resources["Gray400"];
        var whiteColor = (Color)Application.Current.Resources["White"];

        // Reset all tabs to inactive state
        FilterAllTab.Background = new SolidColorBrush(darkCard);
        FilterAllTab.Stroke = new SolidColorBrush(gray700);
        FilterAllTab.Shadow = null;
        ((Label)FilterAllTab.Content).TextColor = grayColor;

        FilterUnreadTab.Background = new SolidColorBrush(darkCard);
        FilterUnreadTab.Stroke = new SolidColorBrush(gray700);
        FilterUnreadTab.Shadow = null;
        ((Label)FilterUnreadTab.Content).TextColor = grayColor;

        FilterExpiringTab.Background = new SolidColorBrush(darkCard);
        FilterExpiringTab.Stroke = new SolidColorBrush(gray700);
        FilterExpiringTab.Shadow = null;
        ((Label)FilterExpiringTab.Content).TextColor = grayColor;

        // Highlight active tab with gradient
        var activeTab = _activeFilter switch
        {
            "Unread" => FilterUnreadTab,
            "Expiring" => FilterExpiringTab,
            _ => FilterAllTab
        };

        activeTab.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#4f46e5"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#4338ca"), Offset = 1.0f }
            }
        };
        activeTab.Stroke = new SolidColorBrush(Color.FromArgb("#6366f1"));
        activeTab.Shadow = new Shadow
        {
            Brush = new SolidColorBrush(Color.FromArgb("#4f46e5")),
            Offset = new Point(0, 3),
            Radius = 10,
            Opacity = 0.3f
        };
        ((Label)activeTab.Content).TextColor = whiteColor;
    }

    private void OnFilterAllClicked(object sender, EventArgs e)
    {
        _activeFilter = "All";
        UpdateFilterTabStyles();
        ApplyFilter();
    }

    private void OnFilterUnreadClicked(object sender, EventArgs e)
    {
        _activeFilter = "Unread";
        UpdateFilterTabStyles();
        ApplyFilter();
    }

    private void OnFilterExpiringClicked(object sender, EventArgs e)
    {
        _activeFilter = "Expiring";
        UpdateFilterTabStyles();
        ApplyFilter();
    }

    #endregion

    #region Rendering

    private void RenderNotifications(List<AppNotification> notifications)
    {
        NotificationsList.Children.Clear();

        if (notifications.Count == 0)
        {
            ShowEmptyState();
            return;
        }

        EmptyState.IsVisible = false;
        NotificationsList.IsVisible = true;
        ActionButtons.IsVisible = notifications.Any(n => !n.IsRead);

        // Group notifications by date
        var today = DateTime.UtcNow.Date;
        var yesterday = today.AddDays(-1);

        var todayItems = notifications.Where(n => n.CreatedAt.Date == today).ToList();
        var yesterdayItems = notifications.Where(n => n.CreatedAt.Date == yesterday).ToList();
        var earlierItems = notifications.Where(n => n.CreatedAt.Date < yesterday).ToList();

        if (todayItems.Any())
        {
            NotificationsList.Children.Add(CreateSectionHeader("Today"));
            foreach (var n in todayItems)
                NotificationsList.Children.Add(CreateNotificationCard(n));
        }

        if (yesterdayItems.Any())
        {
            NotificationsList.Children.Add(CreateSectionHeader("Yesterday"));
            foreach (var n in yesterdayItems)
                NotificationsList.Children.Add(CreateNotificationCard(n));
        }

        if (earlierItems.Any())
        {
            NotificationsList.Children.Add(CreateSectionHeader("Earlier"));
            foreach (var n in earlierItems)
                NotificationsList.Children.Add(CreateNotificationCard(n));
        }

        // Fallback: if no grouping matched (e.g. all items have same date as today)
        if (!todayItems.Any() && !yesterdayItems.Any() && !earlierItems.Any())
        {
            foreach (var n in notifications)
                NotificationsList.Children.Add(CreateNotificationCard(n));
        }
    }

    private View CreateSectionHeader(string title)
    {
        return new Label
        {
            Text = title.ToUpperInvariant(),
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            TextColor = (Color)Application.Current!.Resources["Gray500"],
            Margin = new Thickness(4, 8, 0, 2),
            CharacterSpacing = 1.5
        };
    }

    private Border CreateNotificationCard(AppNotification notification)
    {
        var accentColor = notification.AccentColor;

        // Premium card with gradient background
        var card = new Border
        {
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
            StrokeThickness = 1,
            Stroke = notification.IsRead
                ? new SolidColorBrush(Color.FromArgb("#1e1b4b"))
                : new SolidColorBrush(accentColor.WithAlpha(0.35f)),
            Padding = new Thickness(16, 14),
            Opacity = notification.IsRead ? 0.72 : 1.0,
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop { Color = Color.FromArgb("#150e2b"), Offset = 0.0f },
                    new GradientStop { Color = Color.FromArgb("#1a1040"), Offset = 0.6f },
                    new GradientStop { Color = Color.FromArgb("#150e2b"), Offset = 1.0f }
                }
            },
            Shadow = notification.IsRead
                ? new Shadow
                {
                    Brush = new SolidColorBrush(Colors.Black),
                    Offset = new Point(0, 2),
                    Radius = 8,
                    Opacity = 0.2f
                }
                : new Shadow
                {
                    Brush = new SolidColorBrush(accentColor),
                    Offset = new Point(0, 4),
                    Radius = 16,
                    Opacity = 0.2f
                }
        };

        var tapGesture = new TapGestureRecognizer();
        tapGesture.Tapped += async (s, e) => await OnNotificationTapped(notification);
        card.GestureRecognizers.Add(tapGesture);

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 14
        };

        // Icon: user's uploaded image → round-clipped photo.
        //        No image + document type → matching ControlTemplate (same as AllItemsPage).
        //        SystemAnnouncement → bell.png.
        View iconContent;
        if (!string.IsNullOrEmpty(notification.DocumentImageUrl))
        {
            var img = new Image
            {
                Source = ImageSource.FromUri(new Uri(notification.DocumentImageUrl!)),
                WidthRequest = 50,
                HeightRequest = 50,
                Aspect = Aspect.AspectFill
            };
            img.Clip = new Microsoft.Maui.Controls.Shapes.RoundRectangleGeometry
            {
                Rect = new Rect(0, 0, 50, 50),
                CornerRadius = new CornerRadius(14)
            };
            iconContent = img;
        }
        else if (notification.DocumentIconTemplateKey is string templateKey
            && Application.Current!.Resources.TryGetValue(templateKey, out var templateObj)
            && templateObj is ControlTemplate controlTemplate)
        {
            iconContent = new ContentView
            {
                ControlTemplate = controlTemplate,
                WidthRequest = 44,
                HeightRequest = 44,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
        }
        else
        {
            // SystemAnnouncement
            iconContent = new Image
            {
                Source = ImageSource.FromFile("bell.png"),
                WidthRequest = 26,
                HeightRequest = 26,
                Aspect = Aspect.AspectFit,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
        }

        var iconBorder = new Border
        {
            WidthRequest = 50,
            HeightRequest = 50,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
            Stroke = new SolidColorBrush(accentColor.WithAlpha(0.3f)),
            StrokeThickness = 1,
            VerticalOptions = LayoutOptions.Start,
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop { Color = accentColor.WithAlpha(0.2f), Offset = 0.0f },
                    new GradientStop { Color = accentColor.WithAlpha(0.05f), Offset = 1.0f }
                }
            },
            Content = iconContent
        };
        Grid.SetColumn(iconBorder, 0);
        grid.Children.Add(iconBorder);

        // Content column
        var content = new VerticalStackLayout { Spacing = 5, VerticalOptions = LayoutOptions.Center };

        var titleLabel = new Label
        {
            Text = notification.Title,
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = notification.IsRead
                ? (Color)Application.Current!.Resources["Gray300"]
                : (Color)Application.Current!.Resources["Gray100"]
        };
        if (!notification.IsRead)
        {
            titleLabel.Shadow = new Shadow
            {
                Brush = new SolidColorBrush(Colors.White),
                Offset = new Point(0, 0),
                Radius = 4,
                Opacity = 0.08f
            };
        }
        content.Children.Add(titleLabel);

        content.Children.Add(new Label
        {
            Text = notification.Message?.Replace(". Consider renewal options.", "").Replace(" Consider renewal options.", "") ?? "",
            FontSize = 13,
            TextColor = (Color)Application.Current!.Resources["Gray400"],
            LineBreakMode = LineBreakMode.WordWrap,
            MaxLines = 2,
            LineHeight = 1.3
        });

        // Time + Priority badge row
        var timeRow = new HorizontalStackLayout { Spacing = 8 };
        timeRow.Children.Add(new Label
        {
            Text = notification.TimeAgo,
            FontSize = 11,
            TextColor = (Color)Application.Current.Resources["Gray500"],
            VerticalOptions = LayoutOptions.Center
        });

        // Priority badge for high/urgent
        if (notification.Priority is NotificationPriority.High or NotificationPriority.Urgent)
        {
            var priorityColor = notification.Priority == NotificationPriority.Urgent
                ? Color.FromArgb("#ef4444")
                : Color.FromArgb("#f97316");

            var priorityBadge = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 },
                BackgroundColor = priorityColor.WithAlpha(0.15f),
                Stroke = new SolidColorBrush(priorityColor.WithAlpha(0.3f)),
                StrokeThickness = 0.5,
                Padding = new Thickness(8, 2),
                VerticalOptions = LayoutOptions.Center,
                Content = new Label
                {
                    Text = notification.Priority == NotificationPriority.Urgent ? "URGENT" : "HIGH",
                    FontSize = 9,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = priorityColor,
                    VerticalOptions = LayoutOptions.Center
                }
            };
            timeRow.Children.Add(priorityBadge);
        }

        content.Children.Add(timeRow);
        Grid.SetColumn(content, 1);
        grid.Children.Add(content);

        // Unread indicator (glowing dot)
        if (!notification.IsRead)
        {
            var dotContainer = new Grid
            {
                WidthRequest = 14,
                HeightRequest = 14,
                VerticalOptions = LayoutOptions.Start,
                Margin = new Thickness(0, 6, 0, 0)
            };

            // Outer glow
            dotContainer.Children.Add(new Border
            {
                WidthRequest = 14,
                HeightRequest = 14,
                BackgroundColor = accentColor.WithAlpha(0.3f),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
                Stroke = Brush.Transparent,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            });

            // Core dot
            dotContainer.Children.Add(new Border
            {
                WidthRequest = 8,
                HeightRequest = 8,
                BackgroundColor = accentColor,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
                Stroke = Brush.Transparent,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            });

            Grid.SetColumn(dotContainer, 2);
            grid.Children.Add(dotContainer);
        }

        card.Content = grid;
        return card;
    }

    private void ShowEmptyState()
    {
        NotificationsList.IsVisible = false;
        ActionButtons.IsVisible = false;
        EmptyState.IsVisible = true;
    }

    #endregion

    #region Notification Actions

    private async Task OnNotificationTapped(AppNotification notification)
    {
        try
        {
            Debug.WriteLine($"[InboxPage] Notification tapped: {notification.Id} - {notification.Title}");

            var action = await DisplayActionSheet(
                notification.Title,
                "Cancel",
                null,
                notification.IsRead ? "Mark as Unread" : "Mark as Read",
                "Delete"
            );

            switch (action)
            {
                case "Mark as Read":
                    var readSuccess = await _notificationApi.MarkAsReadAsync(notification.Id);
                    if (readSuccess)
                    {
                        notification.IsRead = true;
                        notification.ReadAt = DateTime.UtcNow;
                        UnreadCount = Math.Max(0, UnreadCount - 1);
                        ApplyFilter();
                    }
                    break;

                case "Mark as Unread":
                    // Backend doesn't have an "unread" endpoint yet, just refresh
                    await LoadNotificationsAsync();
                    break;

                case "Delete":
                    bool confirm = await DisplayAlert("Delete", "Delete this notification?", "Yes", "No");
                    if (confirm)
                    {
                        var deleteSuccess = await _notificationApi.DeleteNotificationAsync(notification.Id);
                        if (deleteSuccess)
                        {
                            _allNotifications.Remove(notification);
                            if (!notification.IsRead) UnreadCount = Math.Max(0, UnreadCount - 1);
                            TotalCount = _allNotifications.Count;
                            ExpiringCount = _allNotifications.Count(n =>
                                n.Type is NotificationType.WarrantyExpiring or
                                    NotificationType.CertificateExpiring or
                                    NotificationType.ContractEnding or
                                    NotificationType.InvoiceDue or
                                    NotificationType.SubscriptionExpiring);
                            ApplyFilter();
                        }
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[InboxPage] Error in OnNotificationTapped: {ex.Message}");
            await DisplayAlert("Error", "An error occurred. Please try again.", "OK");
        }
    }

    private async void OnMarkAllReadClicked(object sender, EventArgs e)
    {
        try
        {
            if (UnreadCount == 0)
            {
                await DisplayAlert("All Caught Up", "You have no unread notifications.", "OK");
                return;
            }

            bool confirm = await DisplayAlert(
                "Mark All as Read",
                $"Mark all {UnreadCount} notifications as read?",
                "Yes",
                "No"
            );

            if (confirm)
            {
                var userId = await _authService.GetUserIdAsync();
                if (userId.HasValue)
                {
                    var success = await _notificationApi.MarkAllAsReadAsync(userId.Value);
                    if (success)
                    {
                        foreach (var n in _allNotifications) { n.IsRead = true; n.ReadAt = DateTime.UtcNow; }
                        UnreadCount = 0;
                        ApplyFilter();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[InboxPage] Error in OnMarkAllReadClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred. Please try again.", "OK");
        }
    }

    #endregion

    #region Page Lifecycle

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UpdateFilterTabStyles();
        await LoadNotificationsAsync();
    }

    #endregion

    #region INotifyPropertyChanged

    public new event PropertyChangedEventHandler? PropertyChanged;

    protected new virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    #endregion
}
