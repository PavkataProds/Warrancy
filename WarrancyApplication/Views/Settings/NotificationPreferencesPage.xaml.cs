using System.Diagnostics;
using WarrancyApplication.Models;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class NotificationPreferencesPage : ContentPage
{
    private readonly NotificationApiClient _notificationApi = new();
    private readonly AuthenticationService _authService = AuthenticationService.Instance;
    private List<NotificationPreference> _preferences = new();
    private bool _isLoading = true;
    private bool _hasChanges;
    private bool _loaded;

    // Reminder day tag states for warranty (the most detailed one)
    private readonly HashSet<int> _warrantyReminderDays = new() { 30, 14, 1 };

    private readonly LocalizationService _loc = LocalizationService.Instance;

    public NotificationPreferencesPage()
    {
        InitializeComponent();
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        PageTitleLabel.Text = _loc["NotifPref_Title"];
        LoadingLabel.Text = _loc["NotifPref_Loading"];
        ExpirationAlertsLabel.Text = _loc["NotifPref_ExpirationAlerts"];
        WarrantyExpiringLabel.Text = _loc["NotifPref_WarrantyExpiring"];
        WarrantyExpiringSub.Text = _loc["NotifPref_WarrantyExpiringSub"];
        RemindAtLabel.Text = _loc["NotifPref_RemindAt"];
        CertExpiringLabel.Text = _loc["NotifPref_CertificateExpiring"];
        CertExpiringSub.Text = _loc["NotifPref_CertExpiringSub"];
        ContractEndingLabel.Text = _loc["NotifPref_ContractEnding"];
        ContractEndingSub.Text = _loc["NotifPref_ContractEndingSub"];
        InvoiceDueLabel.Text = _loc["NotifPref_InvoiceDueDate"];
        InvoiceDueSub.Text = _loc["NotifPref_InvoiceDueSub"];
        OtherNotificationsLabel.Text = _loc["NotifPref_OtherNotifications"];
        DocUploadedLabel.Text = _loc["NotifPref_DocUploaded"];
        DocUploadedSub.Text = _loc["NotifPref_DocUploadedSub"];
        SubExpiringLabel.Text = _loc["NotifPref_SubscriptionExpiring"];
        SubExpiringSub.Text = _loc["NotifPref_SubExpiringSub"];
        SystemAnnLabel.Text = _loc["NotifPref_SystemAnnouncements"];
        SystemAnnSub.Text = _loc["NotifPref_SystemAnnouncementsSub"];
        SaveLabel.Text = _loc["NotifPref_SavePreferences"];
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Only load from network on first appearance; subsequent tab switches use cached data
        if (!_loaded)
            await LoadPreferencesAsync();
    }

    private async Task LoadPreferencesAsync()
    {
        try
        {
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue) return;

            LoadingSection.IsVisible = true;
            PreferencesContent.IsVisible = false;

            _preferences = await _notificationApi.GetPreferencesAsync(userId.Value);

            // Apply loaded preferences to switches
            foreach (var pref in _preferences)
            {
                switch (pref.NotificationType)
                {
                    case NotificationType.WarrantyExpiring:
                        WarrantyExpiringSwitch.IsToggled = pref.IsEnabled;
                        ParseWarrantyReminderDays(pref.ReminderDays);
                        break;
                    case NotificationType.CertificateExpiring:
                        CertificateExpiringSwitch.IsToggled = pref.IsEnabled;
                        break;
                    case NotificationType.ContractEnding:
                        ContractEndingSwitch.IsToggled = pref.IsEnabled;
                        break;
                    case NotificationType.InvoiceDue:
                        InvoiceDueSwitch.IsToggled = pref.IsEnabled;
                        break;
                    case NotificationType.DocumentUploaded:
                        DocumentUploadedSwitch.IsToggled = pref.IsEnabled;
                        break;
                    case NotificationType.SubscriptionExpiring:
                        SubscriptionExpiringSwitch.IsToggled = pref.IsEnabled;
                        break;
                    case NotificationType.SystemAnnouncement:
                        SystemAnnouncementSwitch.IsToggled = pref.IsEnabled;
                        break;
                }
            }

            UpdateWarrantyDayTags();

            LoadingSection.IsVisible = false;
            PreferencesContent.IsVisible = true;
            _isLoading = false;
            _hasChanges = false;
            _loaded = true;
            SaveButton.IsVisible = false;

            Debug.WriteLine($"[NotificationPreferences] Loaded {_preferences.Count} preferences");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[NotificationPreferences] Error loading: {ex.Message}");
            LoadingSection.IsVisible = false;
            PreferencesContent.IsVisible = true;
            _isLoading = false;
        }
    }

    private void ParseWarrantyReminderDays(string reminderDays)
    {
        _warrantyReminderDays.Clear();
        if (string.IsNullOrWhiteSpace(reminderDays)) return;

        foreach (var part in reminderDays.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(part.Trim(), out var day))
                _warrantyReminderDays.Add(day);
        }
    }

    private void UpdateWarrantyDayTags()
    {
        var accentColor = (Color)Application.Current!.Resources["AccentDark"];
        var cardColor = (Color)Application.Current.Resources["DarkCard"];
        var grayStroke = (Color)Application.Current.Resources["Gray700"];
        var whiteColor = (Color)Application.Current.Resources["White"];
        var grayColor = (Color)Application.Current.Resources["Gray400"];

        UpdateDayTag(WarrantyDaysTag30, _warrantyReminderDays.Contains(30), accentColor, cardColor, grayStroke, whiteColor, grayColor);
        UpdateDayTag(WarrantyDaysTag14, _warrantyReminderDays.Contains(14), accentColor, cardColor, grayStroke, whiteColor, grayColor);
        UpdateDayTag(WarrantyDaysTag7, _warrantyReminderDays.Contains(7), accentColor, cardColor, grayStroke, whiteColor, grayColor);
        UpdateDayTag(WarrantyDaysTag1, _warrantyReminderDays.Contains(1), accentColor, cardColor, grayStroke, whiteColor, grayColor);
    }

    private static void UpdateDayTag(Border tag, bool isActive, Color accentColor, Color cardColor, Color grayStroke, Color whiteColor, Color grayColor)
    {
        tag.BackgroundColor = isActive ? accentColor : cardColor;
        tag.Stroke = isActive ? Brush.Transparent : new SolidColorBrush(grayStroke);
        if (tag.Content is Label label)
            label.TextColor = isActive ? whiteColor : grayColor;
    }

    private void OnPreferenceToggled(object? sender, ToggledEventArgs e)
    {
        if (_isLoading) return;
        _hasChanges = true;
        SaveButton.IsVisible = true;
    }

    private void OnReminderDayTapped(object? sender, EventArgs e)
    {
        if (sender is not Border border) return;

        var tapGesture = border.GestureRecognizers.OfType<TapGestureRecognizer>().FirstOrDefault();
        var param = tapGesture?.CommandParameter?.ToString();
        if (string.IsNullOrEmpty(param)) return;

        var parts = param.Split('_');
        if (parts.Length != 2 || !int.TryParse(parts[1], out var day)) return;

        // Toggle the day
        if (_warrantyReminderDays.Contains(day))
            _warrantyReminderDays.Remove(day);
        else
            _warrantyReminderDays.Add(day);

        UpdateWarrantyDayTags();
        _hasChanges = true;
        SaveButton.IsVisible = true;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        try
        {
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue) return;

            // Build preferences from current UI state
            var prefsToSave = new List<NotificationPreference>();

            AddPref(prefsToSave, userId.Value, NotificationType.WarrantyExpiring,
                WarrantyExpiringSwitch.IsToggled, string.Join(",", _warrantyReminderDays.OrderByDescending(d => d)));
            AddPref(prefsToSave, userId.Value, NotificationType.CertificateExpiring,
                CertificateExpiringSwitch.IsToggled, "30,14,1");
            AddPref(prefsToSave, userId.Value, NotificationType.ContractEnding,
                ContractEndingSwitch.IsToggled, "30,14,1");
            AddPref(prefsToSave, userId.Value, NotificationType.InvoiceDue,
                InvoiceDueSwitch.IsToggled, "7,1");
            AddPref(prefsToSave, userId.Value, NotificationType.DocumentUploaded,
                DocumentUploadedSwitch.IsToggled, "");
            AddPref(prefsToSave, userId.Value, NotificationType.SubscriptionExpiring,
                SubscriptionExpiringSwitch.IsToggled, "14,7,1");
            AddPref(prefsToSave, userId.Value, NotificationType.SystemAnnouncement,
                SystemAnnouncementSwitch.IsToggled, "");

            var success = await _notificationApi.SavePreferencesAsync(userId.Value, prefsToSave);

            if (success)
            {
                _hasChanges = false;
                SaveButton.IsVisible = false;
                await DisplayAlert(_loc["NotifPref_Saved"], _loc["NotifPref_SavedMsg"], _loc["Alert_OK"]);
            }
            else
            {
                await DisplayAlert(_loc["Alert_Error"], _loc["NotifPref_SaveError"], _loc["Alert_OK"]);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[NotificationPreferences] Error saving: {ex.Message}");
            await DisplayAlert(_loc["Alert_Error"], _loc["NotifPref_SaveException"], _loc["Alert_OK"]);
        }
    }

    private static void AddPref(List<NotificationPreference> list, Guid userId,
        NotificationType type, bool enabled, string reminderDays)
    {
        list.Add(new NotificationPreference
        {
            UserId = userId,
            NotificationType = type,
            IsEnabled = enabled,
            ReminderDays = reminderDays,
            PushEnabled = enabled
        });
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (_hasChanges)
        {
            var discard = await DisplayAlert(_loc["NotifPref_UnsavedTitle"],
                _loc["NotifPref_UnsavedMsg"], _loc["Alert_Discard"], _loc["Alert_Cancel"]);
            if (!discard) return;
        }
        await Navigation.PopAsync();
    }
}
