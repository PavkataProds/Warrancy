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

    public string UnreadCountText => _unreadCount > 99 ? "99+" : _unreadCount.ToString();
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
        // Reset all tabs
        FilterAllTab.BackgroundColor = (Color)Application.Current!.Resources["DarkCard"];
        FilterAllTab.Stroke = new SolidColorBrush((Color)Application.Current.Resources["Gray700"]);
        FilterUnreadTab.BackgroundColor = (Color)Application.Current.Resources["DarkCard"];
        FilterUnreadTab.Stroke = new SolidColorBrush((Color)Application.Current.Resources["Gray700"]);
        FilterExpiringTab.BackgroundColor = (Color)Application.Current.Resources["DarkCard"];
        FilterExpiringTab.Stroke = new SolidColorBrush((Color)Application.Current.Resources["Gray700"]);

        var activeColor = (Color)Application.Current.Resources["AccentDark"];
        var whiteColor = (Color)Application.Current.Resources["White"];
        var grayColor = (Color)Application.Current.Resources["Gray400"];

        // Set labels to gray
        ((Label)FilterAllTab.Content).TextColor = grayColor;
        ((Label)FilterUnreadTab.Content).TextColor = grayColor;
        ((Label)FilterExpiringTab.Content).TextColor = grayColor;

        // Highlight active tab
        var activeTab = _activeFilter switch
        {
            "Unread" => FilterUnreadTab,
            "Expiring" => FilterExpiringTab,
            _ => FilterAllTab
        };
        activeTab.BackgroundColor = activeColor;
        activeTab.Stroke = Brush.Transparent;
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

        foreach (var notification in notifications)
        {
            NotificationsList.Children.Add(CreateNotificationCard(notification));
        }
    }

    private Border CreateNotificationCard(AppNotification notification)
    {
        var accentColor = notification.AccentColor;
        var strokeColor = notification.IsRead
            ? (Color)Application.Current!.Resources["Gray700"]
            : accentColor;

        var card = new Border
        {
            BackgroundColor = (Color)Application.Current!.Resources["DarkCard"],
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
            Stroke = new SolidColorBrush(strokeColor),
            StrokeThickness = 1,
            Padding = 16,
            Shadow = new Shadow
            {
                Brush = new SolidColorBrush(Colors.Black),
                Offset = new Point(0, 2),
                Radius = 8,
                Opacity = 0.15f
            },
            Opacity = notification.IsRead ? 0.7 : 1.0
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

        // Icon
        var iconBorder = new Border
        {
            WidthRequest = 50,
            HeightRequest = 50,
            BackgroundColor = accentColor,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            VerticalOptions = LayoutOptions.Start,
            Content = new Label
            {
                Text = notification.Icon,
                FontSize = 26,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
        Grid.SetColumn(iconBorder, 0);
        grid.Children.Add(iconBorder);

        // Content
        var content = new VerticalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
        content.Children.Add(new Label
        {
            Text = notification.Title,
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = (Color)Application.Current.Resources["Gray100"]
        });
        content.Children.Add(new Label
        {
            Text = notification.Message,
            FontSize = 13,
            TextColor = (Color)Application.Current.Resources["Gray300"],
            LineBreakMode = LineBreakMode.WordWrap,
            MaxLines = 2
        });
        content.Children.Add(new Label
        {
            Text = notification.TimeAgo,
            FontSize = 11,
            TextColor = (Color)Application.Current.Resources["Gray500"]
        });
        Grid.SetColumn(content, 1);
        grid.Children.Add(content);

        // Unread dot
        if (!notification.IsRead)
        {
            var dot = new Border
            {
                WidthRequest = 10,
                HeightRequest = 10,
                BackgroundColor = accentColor,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
                VerticalOptions = LayoutOptions.Start,
                Margin = new Thickness(0, 4, 0, 0)
            };
            Grid.SetColumn(dot, 2);
            grid.Children.Add(dot);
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
