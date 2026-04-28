using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using WarrancyApplication.Converters;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Main;

public partial class InboxPage : ContentPage, INotifyPropertyChanged
{
    // Fires whenever the unread count changes — consumed by AppShell for the tab badge.
    public static event Action<int>? UnreadCountChanged;

    private readonly NotificationApiClient _notificationApi = new();
    private readonly AuthenticationService _authService = AuthenticationService.Instance;

    private List<AppNotification> _allNotifications = new();
    private string _activeFilter = "All";

    private int _skip = 0;
    private const int _pageSize = 20;
    private bool _hasMore = false;
    private bool _loaded = false;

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
            UnreadCountChanged?.Invoke(_unreadCount);
#if IOS
            // Clear the app icon badge as soon as there are no unread notifications
            if (_unreadCount == 0)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    UIKit.UIApplication.SharedApplication.ApplicationIconBadgeNumber = 0;
                });
            }
#endif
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

    private readonly LocalizationService _loc = LocalizationService.Instance;

    public InboxPage()
    {
        InitializeComponent();
        RefreshCommand = new Command(async () => await RefreshDataAsync());
        BindingContext = this;
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        InboxTitleLabel.Text = _loc["Inbox_Title"];
        InboxSubtitleLabel.Text = _loc["Inbox_Subtitle"];
        FilterAllLabel.Text = _loc["Inbox_All"];
        FilterUnreadLabel.Text = _loc["Inbox_Unread"];
        FilterExpiringLabel.Text = _loc["Inbox_Expiring"];
        LoadingLabel.Text = _loc["Inbox_Loading"];
        LoadingSubLabel.Text = _loc["Inbox_LoadingSub"];
        EmptyTitle.Text = _loc["Inbox_Empty_Title"];
        EmptyMessage.Text = _loc["Inbox_Empty_Msg"];
        LoadMoreLabel.Text = _loc["Inbox_LoadMore"];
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
            LoadMoreButton.IsVisible = false;

            _skip = 0;
            _allNotifications = await _notificationApi.GetUserNotificationsAsync(userId.Value, skip: 0, take: _pageSize);
            _hasMore = _allNotifications.Count == _pageSize;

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
            _loaded = true;

            Debug.WriteLine($"[InboxPage] Loaded {_allNotifications.Count} notifications, {UnreadCount} unread, hasMore={_hasMore}");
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
        LoadMoreButton.IsVisible = _hasMore;

        // Time-based groups
        var today = DateTime.UtcNow.Date;
        var yesterday = today.AddDays(-1);
        var sevenDaysAgo = today.AddDays(-6);   // 2–6 days ago → "Last 7 Days"
        var thirtyDaysAgo = today.AddDays(-29); // 7–29 days ago → "Last 30 Days"
        var ninetyDaysAgo = today.AddDays(-89); // 30–89 days ago → "Last 3 Months"

        var groups = new (string Label, IEnumerable<AppNotification> Items)[]
        {
            (_loc["Inbox_Today"],       notifications.Where(n => n.CreatedAt.Date == today)),
            (_loc["Inbox_Yesterday"],   notifications.Where(n => n.CreatedAt.Date == yesterday)),
            (_loc["Inbox_Last7Days"],   notifications.Where(n => n.CreatedAt.Date >= sevenDaysAgo  && n.CreatedAt.Date < yesterday)),
            (_loc["Inbox_Last30Days"],  notifications.Where(n => n.CreatedAt.Date >= thirtyDaysAgo && n.CreatedAt.Date < sevenDaysAgo)),
            (_loc["Inbox_Last3Months"], notifications.Where(n => n.CreatedAt.Date >= ninetyDaysAgo && n.CreatedAt.Date < thirtyDaysAgo)),
            (_loc["Inbox_Older"],       notifications.Where(n => n.CreatedAt.Date < ninetyDaysAgo)),
        };

        foreach (var (label, items) in groups)
        {
            var list = items.ToList();
            if (!list.Any()) continue;
            NotificationsList.Children.Add(CreateSectionHeader(label));
            foreach (var n in list)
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
            var converter = new SasImageUrlConverter();
            var imgSource = converter.Convert(notification.DocumentImageUrl, typeof(ImageSource), null, CultureInfo.CurrentCulture) as ImageSource;

            var img = new Image
            {
                Source = imgSource,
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
            Text = notification.LocalizedTitle,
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
            Text = notification.LocalizedMessage,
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
                    Text = notification.Priority == NotificationPriority.Urgent ? _loc["Notif_Urgent"] : _loc["Notif_High"],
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
        LoadMoreButton.IsVisible = false;
        EmptyState.IsVisible = true;
    }

    #endregion

    #region Notification Actions

    private AppNotification? _overlayNotification;

    private async Task OnNotificationTapped(AppNotification notification)
    {
        try
        {
            Debug.WriteLine($"[InboxPage] Notification tapped: {notification.Id} - {notification.Title}");

            // If the notification is linked to a document, open the detail modal directly.
            if (notification.RelatedDocumentId.HasValue)
            {
                var modal = await BuildDocumentDetailModalAsync(notification);
                if (modal != null)
                {
                    await Navigation.PushModalAsync(modal);

                    // Wait for modal to be dismissed, then mark notification as read
                    while (Navigation.ModalStack.Contains(modal))
                        await Task.Delay(100);

                    if (!notification.IsRead)
                    {
                        var readSuccess = await _notificationApi.MarkAsReadAsync(notification.Id);
                        if (readSuccess)
                        {
                            notification.IsRead = true;
                            notification.ReadAt = DateTime.UtcNow;
                            UnreadCount = Math.Max(0, UnreadCount - 1);
                            ApplyFilter();
                        }
                    }
                    return;
                }
            }

            // Fallback for notifications with no linked document: just mark as read on tap.
            if (!notification.IsRead)
            {
                var readSuccess = await _notificationApi.MarkAsReadAsync(notification.Id);
                if (readSuccess)
                {
                    notification.IsRead = true;
                    notification.ReadAt = DateTime.UtcNow;
                    UnreadCount = Math.Max(0, UnreadCount - 1);
                    ApplyFilter();
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[InboxPage] Error in OnNotificationTapped: {ex.Message}");
        }
    }

    /// <summary>
    /// Fetches the document referenced by the notification and builds a
    /// <see cref="DocumentDetailModal"/> ready to be pushed modally.
    /// Returns <c>null</c> if the document cannot be fetched.
    /// </summary>
    private async Task<DocumentDetailModal?> BuildDocumentDetailModalAsync(AppNotification notification)
    {
        if (!notification.RelatedDocumentId.HasValue) return null;
        var docId = notification.RelatedDocumentId.Value;

        object? doc = notification.Type switch
        {
            NotificationType.WarrantyExpiring or NotificationType.WarrantyExpired
                => await new WarrantyApiClient().GetWarrantyAsync(docId),
            NotificationType.CertificateExpiring or NotificationType.CertificateExpired
                => await new CertificateApiClient().GetCertificateAsync(docId),
            NotificationType.ContractEnding or NotificationType.ContractExpired
                => await new ContractApiClient().GetContractAsync(docId),
            NotificationType.InvoiceDue
                => await new InvoiceApiClient().GetInvoiceAsync(docId),
            _ => null
        };

        if (doc == null) return null;

        return doc switch
        {
            Warranty w => new DocumentDetailModal(
                icon: GetNotifCategoryIcon(w.Category),
                title: w.ProductName,
                subtitle: $"{w.Category} • {w.SerialNumber ?? _loc["Doc_NoSN"]}",
                documentType: "Warranty",
                status: GetNotifDocStatus(w.ExpirationDate),
                expirationText: w.ExpirationDate == DateTime.MaxValue
                    ? _loc["Days_NoExpiration"]
                    : _loc.Get("Expiry_Format", w.ExpirationDate.ToString("dd.MM.yyyy")),
                daysLeftText: GetNotifDaysLeftText(w.ExpirationDate),
                iconBackgroundColor: Color.FromArgb("#4338ca"),
                originalDocument: w),

            Contract c => new DocumentDetailModal(
                icon: "CT",
                title: c.Title,
                subtitle: $"{c.ContractType} • {c.ContractNumber}",
                documentType: "Contract",
                status: GetNotifDocStatus(c.EndDate),
                expirationText: c.EndDate == DateTime.MaxValue
                    ? _loc["Days_NoExpiration"]
                    : _loc.Get("Expiry_Format", c.EndDate.ToString("dd.MM.yyyy")),
                daysLeftText: GetNotifDaysLeftText(c.EndDate),
                iconBackgroundColor: Color.FromArgb("#5b21b6"),
                originalDocument: c),

            Invoice inv => new DocumentDetailModal(
                icon: "IN",
                title: inv.Title,
                subtitle: $"{_loc["Doc_Invoice"]} • {inv.InvoiceNumber ?? _loc["Doc_NoNumber"]}",
                documentType: "Invoice",
                status: GetNotifDocStatus(inv.DueDate, isInvoice: true),
                expirationText: inv.DueDate == DateTime.MaxValue
                    ? _loc["Days_NoExpiration"]
                    : _loc.Get("Expiry_Format", inv.DueDate.ToString("dd.MM.yyyy")),
                daysLeftText: GetNotifDaysLeftText(inv.DueDate),
                iconBackgroundColor: Color.FromArgb("#7c3aed"),
                originalDocument: inv),

            Certificate cert => new DocumentDetailModal(
                icon: "CR",
                title: cert.Title,
                subtitle: $"{cert.CertificateType} • {cert.IssuingAuthority}",
                documentType: "Certificate",
                status: GetNotifDocStatus(cert.ExpirationDate),
                expirationText: cert.ExpirationDate == DateTime.MaxValue
                    ? _loc["Days_NoExpiration"]
                    : _loc.Get("Expiry_Format", cert.ExpirationDate.ToString("dd.MM.yyyy")),
                daysLeftText: GetNotifDaysLeftText(cert.ExpirationDate),
                iconBackgroundColor: Color.FromArgb("#8b5cf6"),
                originalDocument: cert),

            _ => null
        };
    }

    private static string GetNotifCategoryIcon(string? category) => category?.ToLower() switch
    {
        "electronics" => "E", "appliances" => "A", "automotive" => "C",
        "furniture" => "F", "tools" => "T", "clothing" => "CL",
        "computer" => "PC", "phone" => "P", _ => "W"
    };

    private static string GetNotifDocStatus(DateTime expiry, bool isInvoice = false)
    {
        var days = (expiry - DateTime.Now).Days;
        if (days < 0) return isInvoice ? "Overdue" : "Expired";
        if (days <= (isInvoice ? 7 : 30)) return "Expiring";
        return "Active";
    }

    private string GetNotifDaysLeftText(DateTime expiry)
    {
        if (expiry == DateTime.MaxValue) return "";
        var days = (expiry - DateTime.Now).Days;
        if (days < 0) return _loc.Get("Days_Overdue", Math.Abs(days));
        if (days == 0) return _loc["Days_Today"];
        if (days == 1) return _loc["Days_Tomorrow"];
        return _loc.Get("Days_Left", days);
    }

    #region Notification Action Overlay (Android)

    private async Task ShowNotificationOverlayAsync(AppNotification notification)
    {
        NotificationOverlayTitle.Text = notification.Title;
        NotificationOverlayMarkReadLabel.Text = notification.IsRead
            ? _loc["Inbox_MarkAsUnread"]
            : _loc["Inbox_MarkAsRead"];
        NotificationOverlayDeleteLabel.Text = _loc["Inbox_Delete"];
        NotificationOverlayCancelLabel.Text = _loc["Alert_Cancel"];

        NotificationActionOverlay.IsVisible = true;
        NotificationActionOverlay.Opacity = 0;
        NotificationActionDialogBorder.Opacity = 0;
        NotificationActionDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            NotificationActionOverlay.FadeTo(1, 200, Easing.CubicOut),
            NotificationActionDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            NotificationActionDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );
    }

    private async Task HideNotificationOverlayAsync()
    {
        await Task.WhenAll(
            NotificationActionDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            NotificationActionDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await NotificationActionOverlay.FadeTo(0, 150, Easing.CubicIn);
        NotificationActionOverlay.IsVisible = false;
    }

    private async void OnNotificationOverlayMarkReadClicked(object sender, EventArgs e)
    {
        var notification = _overlayNotification;
        await HideNotificationOverlayAsync();
        if (notification == null) return;

        if (!notification.IsRead)
        {
            var readSuccess = await _notificationApi.MarkAsReadAsync(notification.Id);
            if (readSuccess)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
                UnreadCount = Math.Max(0, UnreadCount - 1);
                ApplyFilter();
            }
        }
        else
        {
            await LoadNotificationsAsync();
        }
    }

    private async void OnNotificationOverlayDeleteClicked(object sender, EventArgs e)
    {
        var notification = _overlayNotification;
        await HideNotificationOverlayAsync();
        if (notification == null) return;

        bool confirm = await DisplayAlert(
            _loc["Alert_Delete"], _loc["Inbox_DeleteConfirm"],
            _loc["Alert_Yes"], _loc["Alert_No"]);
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
    }

    private async void OnNotificationOverlayCancelClicked(object sender, EventArgs e)
    {
        _overlayNotification = null;
        await HideNotificationOverlayAsync();
    }

    #endregion

    private async void OnLoadMoreClicked(object sender, EventArgs e)
    {
        try
        {
            LoadMoreButton.IsEnabled = false;

            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue) return;

            _skip += _pageSize;
            var more = await _notificationApi.GetUserNotificationsAsync(userId.Value, skip: _skip, take: _pageSize);
            _hasMore = more.Count == _pageSize;

            _allNotifications.AddRange(more);
            TotalCount = _allNotifications.Count;
            ExpiringCount = _allNotifications.Count(n =>
                n.Type is NotificationType.WarrantyExpiring or
                    NotificationType.CertificateExpiring or
                    NotificationType.ContractEnding or
                    NotificationType.InvoiceDue or
                    NotificationType.SubscriptionExpiring);

            ApplyFilter();
            Debug.WriteLine($"[InboxPage] Loaded {more.Count} more notifications, hasMore={_hasMore}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[InboxPage] Error in OnLoadMoreClicked: {ex.Message}");
        }
        finally
        {
            LoadMoreButton.IsEnabled = true;
        }
    }

    private async void OnMarkAllReadClicked(object sender, EventArgs e)
    {
        try
        {
            if (UnreadCount == 0)
            {
#if ANDROID
                await ShowAllCaughtUpOverlayAsync();
#else
                await DisplayAlert(_loc["Inbox_AllCaughtUp"], _loc["Inbox_NoUnread"], _loc["Alert_OK"]);
#endif
                return;
            }

#if ANDROID
            var confirm = await ShowMarkAllReadOverlayAsync();
#else
            bool confirm = await DisplayAlert(
                _loc["Inbox_MarkAsRead"],
                _loc.Get("Inbox_MarkAllRead"),
                _loc["Alert_Yes"],
                _loc["Alert_No"]
            );
#endif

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
            await DisplayAlert(_loc["Alert_Error"], _loc["Alert_Error"], _loc["Alert_OK"]);
        }
    }

    #region Mark All Read Overlay (Android)

    private TaskCompletionSource<bool>? _markAllReadTcs;

    private async Task<bool> ShowMarkAllReadOverlayAsync()
    {
        _markAllReadTcs = new TaskCompletionSource<bool>();

        MarkAllReadOverlayTitle.Text = _loc["Inbox_MarkAsRead"];
        MarkAllReadOverlayMessage.Text = _loc.Get("Inbox_MarkAllRead");
        MarkAllReadOverlayConfirmLabel.Text = _loc["Alert_Yes"];
        MarkAllReadOverlayCancelLabel.Text = _loc["Alert_No"];

        MarkAllReadOverlay.IsVisible = true;
        MarkAllReadOverlay.Opacity = 0;
        MarkAllReadDialogBorder.Opacity = 0;
        MarkAllReadDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            MarkAllReadOverlay.FadeTo(1, 200, Easing.CubicOut),
            MarkAllReadDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            MarkAllReadDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );

        return await _markAllReadTcs.Task;
    }

    private async Task HideMarkAllReadOverlayAsync()
    {
        await Task.WhenAll(
            MarkAllReadDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            MarkAllReadDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await MarkAllReadOverlay.FadeTo(0, 150, Easing.CubicIn);
        MarkAllReadOverlay.IsVisible = false;
    }

    private async void OnMarkAllReadOverlayConfirmClicked(object sender, EventArgs e)
    {
        await HideMarkAllReadOverlayAsync();
        _markAllReadTcs?.TrySetResult(true);
    }

    private async void OnMarkAllReadOverlayCancelClicked(object sender, EventArgs e)
    {
        await HideMarkAllReadOverlayAsync();
        _markAllReadTcs?.TrySetResult(false);
    }

    #endregion

    #region All Caught Up Overlay (Android)

    private TaskCompletionSource<bool>? _allCaughtUpTcs;

    private async Task ShowAllCaughtUpOverlayAsync()
    {
        _allCaughtUpTcs = new TaskCompletionSource<bool>();

        AllCaughtUpOverlayTitle.Text = _loc["Inbox_AllCaughtUp"];
        AllCaughtUpOverlayMessage.Text = _loc["Inbox_NoUnread"];
        AllCaughtUpOverlayOkLabel.Text = _loc["Alert_OK"];

        AllCaughtUpOverlay.IsVisible = true;
        AllCaughtUpOverlay.Opacity = 0;
        AllCaughtUpDialogBorder.Opacity = 0;
        AllCaughtUpDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            AllCaughtUpOverlay.FadeTo(1, 200, Easing.CubicOut),
            AllCaughtUpDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            AllCaughtUpDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );

        await _allCaughtUpTcs.Task;
    }

    private async Task HideAllCaughtUpOverlayAsync()
    {
        await Task.WhenAll(
            AllCaughtUpDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            AllCaughtUpDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await AllCaughtUpOverlay.FadeTo(0, 150, Easing.CubicIn);
        AllCaughtUpOverlay.IsVisible = false;
    }

    private async void OnAllCaughtUpOverlayOkClicked(object sender, EventArgs e)
    {
        await HideAllCaughtUpOverlayAsync();
        _allCaughtUpTcs?.TrySetResult(true);
    }

    #endregion

    #endregion

    #region Page Lifecycle

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UpdateFilterTabStyles();
        if (!_loaded)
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
