# Warrancy — Notification System Roadmap

> **Last updated:** Phase 4 complete — Push Notifications (Azure Notification Hubs) shipped.

---

## ? Completed Phases

### Phase 1 — Backend: Notification Engine (Done)

| Component | Path | Notes |
|-----------|------|-------|
| `Notification` entity | `Notification/Notification.cs` | Core model with `UserId`, `Type`, `Priority`, `Title`, `Message`, `RelatedDocumentId`, `IsRead`, `CreatedAt`, `ReadAt`, `ExpiresAt` |
| `NotificationType` enum | `Notification/NotificationType.cs` | 10 types: warranty/cert/contract expiring + expired, invoice due, document uploaded, subscription expiring, system announcement |
| `NotificationPriority` enum | `Notification/NotificationPriority.cs` | Low, Normal, High, Urgent |
| `NotificationPreference` entity | `Notification/NotificationPreference.cs` | Per-user, per-type toggle with custom `ReminderDays` (CSV) and `PushEnabled` |
| `INotificationRepository` | `Repositories/INotificationRepository.cs` | CRUD + deduplication check + preference management |
| `NotificationRepository` | `Repositories/NotificationRepository.cs` | EF Core with composite index on `(UserId, IsRead)` and `CreatedAt` |
| `INotificationService` | `Services/INotificationService.cs` | Service interface |
| `NotificationService` | `Services/NotificationService.cs` | Business logic; generates default preferences on first request |
| `NotificationSchedulerService` | `Services/NotificationSchedulerService.cs` | `BackgroundService` — runs every 12 h, scans all users' documents, creates expiration alerts respecting preferences + dedup |
| `NotificationsController` | `Controllers/NotificationsController.cs` | 8 REST endpoints (see below) |
| `WarrancyDbContext` changes | `Data/WarrancyDbContext.cs` | `DbSet<Notification>`, `DbSet<NotificationPreference>`, FK, cascade, indexes |
| DI registration | `Program.cs` | `INotificationRepository`, `INotificationService`, `NotificationSchedulerService` |
| EF Migration | `Migrations/…_AddNotificationSupport.cs` | Ready to apply with `dotnet ef database update` |

**API Endpoints:**

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `/api/notifications/user/{userId}?skip=0&take=50` | Paginated notifications |
| `GET` | `/api/notifications/user/{userId}/unread-count` | `{ count: N }` |
| `PUT` | `/api/notifications/{id}/read` | Mark single as read |
| `PUT` | `/api/notifications/user/{userId}/read-all` | Mark all as read |
| `DELETE` | `/api/notifications/{id}` | Delete single |
| `DELETE` | `/api/notifications/user/{userId}/clear` | Clear all |
| `GET` | `/api/notifications/preferences/{userId}` | Get preferences (or defaults) |
| `PUT` | `/api/notifications/preferences/{userId}` | Save preferences |

---

### Phase 2 — Frontend: Data-Driven InboxPage (Done)

| Component | Path | Notes |
|-----------|------|-------|
| `AppNotification` model | `Models/AppNotification.cs` | Client model with computed `Icon`, `AccentColor`, `TimeAgo`, `UnreadOpacity` |
| `NotificationType` enum | `Models/NotificationType.cs` | Mirrors backend, `JsonStringEnumConverter` |
| `NotificationPriority` enum | `Models/NotificationPriority.cs` | Mirrors backend |
| `NotificationPreference` model | `Models/NotificationPreference.cs` | Client-side preference |
| `NotificationApiClient` | `Services/NotificationApiClient.cs` | 8 endpoints, extends `BaseApiClient` with auth + error handling |
| `InboxPage.xaml` | `Views/Main/InboxPage.xaml` | Replaced hardcoded chat items ? filter tabs (All/Unread/Expiring), loading indicator, empty state, dynamic `StackLayout`, unread badge |
| `InboxPage.xaml.cs` | `Views/Main/InboxPage.xaml.cs` | Loads from API on appear, filter/render cycle, programmatic card creation, tap-to-action (mark read / delete), mark all read, pull-to-refresh |

---

### Phase 3 — Notification Preferences Page (Done)

| Component | Path | Notes |
|-----------|------|-------|
| `NotificationPreferencesPage.xaml` | `Views/Settings/NotificationPreferencesPage.xaml` | Full settings UI: 7 notification types with toggle switches, warranty reminder day tags (30d/14d/7d/1d), save button, unsaved-changes guard |
| `NotificationPreferencesPage.xaml.cs` | `Views/Settings/NotificationPreferencesPage.xaml.cs` | Loads prefs from API, toggle/tag state management, save to API, back with discard prompt |
| `ProfileMenuPage.xaml.cs` (updated) | `Views/Settings/ProfileMenuPage.xaml.cs` | `OnNotificationsClicked` now navigates to `NotificationPreferencesPage` instead of showing placeholder alert |
| `AppShell.xaml.cs` (updated) | `Views/Shared/AppShell.xaml.cs` | Registered `NotificationPreferences` route |

---

## ?? Remaining Phases

### Phase 4 — Push Notifications (Azure Notification Hubs)

> **Goal:** Deliver native push alerts (Android FCM, iOS APNs) when the scheduler generates a notification.

#### 4.1 Azure Setup

1. **Create Azure Notification Hub** in the Azure Portal under the existing resource group.
2. **Configure FCM (Firebase Cloud Messaging v1):**
   - Create a Firebase project ? Project Settings ? Cloud Messaging ? copy `Server key` + `Sender ID`.
   - In Azure Notification Hub ? Settings ? Google (GCM/FCM) ? paste `Server key`.
3. **Configure APNs (Apple Push Notification service):**
   - Apple Developer ? Certificates ? create Push Notification certificate (or use Token-based auth with `.p8` key).
   - In Azure Notification Hub ? Settings ? Apple (APNS) ? upload `.p12` certificate **or** configure Token auth.
4. **Configure WNS (Windows)** *(optional)*:
   - Register the app in Partner Center ? get `Package SID` and `Client Secret`.
   - In Azure Notification Hub ? Settings ? Windows (WNS) ? paste credentials.

#### 4.2 Backend Changes

| File | Change |
|------|--------|
| `appsettings.json` | Add `AzureNotificationHub:ConnectionString` and `AzureNotificationHub:HubName` |
| `Services/IPushNotificationService.cs` | Interface: `RegisterDeviceAsync(userId, platform, pushToken)`, `SendPushAsync(userId, title, body, data)`, `UnregisterDeviceAsync(userId)` |
| `Services/PushNotificationService.cs` | Implementation using `Microsoft.Azure.NotificationHubs` NuGet: tag-based registration per userId, template-based sends |
| `Controllers/PushController.cs` | `POST /api/push/register` (body: `{ platform, pushToken }`), `DELETE /api/push/unregister` |
| `Services/NotificationSchedulerService.cs` | After `_notificationRepository.AddAsync(...)`, call `_pushService.SendPushAsync(...)` if the user's preference has `PushEnabled = true` |
| `Program.cs` | Register `IPushNotificationService` as singleton |

**NuGet to add:**
```
dotnet add package Microsoft.Azure.NotificationHubs
```

#### 4.3 Frontend Changes (MAUI)

| File | Change |
|------|--------|
| `Platforms/Android/MainApplication.cs` | Add `[Application]` attribute, register Firebase with `FirebaseMessaging.Instance` |
| `Platforms/Android/Services/FirebaseMsgService.cs` | Extend `FirebaseMessagingService`: on `OnNewToken` ? call `POST /api/push/register`; on `OnMessageReceived` ? show local notification |
| `Platforms/Android/AndroidManifest.xml` | Add `<uses-permission android:name="com.google.android.c2dm.permission.RECEIVE" />` and Firebase service intent filter |
| `Platforms/iOS/AppDelegate.cs` | Override `RegisteredForRemoteNotifications` ? call `POST /api/push/register`; `ReceivedRemoteNotification` ? handle incoming |
| `Platforms/iOS/Info.plist` | Add `UIBackgroundModes` ? `remote-notification` |
| `Services/PushRegistrationService.cs` | Cross-platform service: on login ? register, on logout ? unregister, store token in `SecureStorage` |

**NuGet to add (Android):**
```
dotnet add package Xamarin.Firebase.Messaging  (or Plugin.Firebase)
```

#### 4.4 Testing Checklist

- [ ] Send test notification from Azure Portal ? Notification Hub ? Test Send
- [ ] Verify Android notification appears in system tray
- [ ] Verify iOS notification appears as banner
- [ ] Verify tapping notification opens the InboxPage
- [ ] Verify `PushEnabled = false` suppresses push (in-app notification still created)
- [ ] Verify device token refresh (FCM token rotation) re-registers correctly

---

### Phase 5 — Shell Tab Badge

> **Goal:** Show an unread count badge on the Inbox tab in the bottom navigation.

#### 5.1 Implementation

| File | Change |
|------|--------|
| `Views/Shared/AppShell.xaml` | Add `Shell.TabBarBadgeText` binding or custom handler |
| `Services/NotificationBadgeService.cs` | Singleton that polls `/api/notifications/user/{userId}/unread-count` every 60 s; exposes `UnreadCount` as `INotifyPropertyChanged` |
| `Views/Shared/AppShell.xaml.cs` | Subscribe to `NotificationBadgeService.UnreadCountChanged`; update tab badge via `ShellItem` API |

#### 5.2 Platform-Specific

- **Android:** Tab badge natively supported in Material bottom nav via Shell handler.
- **iOS:** Requires custom `ShellRenderer` or `UITabBarItem.BadgeValue` override in the Shell handler.
- **Windows:** Badge text on `NavigationView` item via custom handler.

---

### Phase 6 — Real-Time Updates (SignalR)

> **Goal:** Push new notifications to connected clients instantly instead of polling.

#### 6.1 Backend

| File | Change |
|------|--------|
| `Hubs/NotificationHub.cs` | `Hub` class with group management: `OnConnectedAsync` ? join group `user-{userId}` |
| `Program.cs` | `builder.Services.AddSignalR()` + `app.MapHub<NotificationHub>("/hubs/notifications")` |
| `Services/NotificationService.cs` | After creating notification, call `IHubContext<NotificationHub>.Clients.Group($"user-{userId}").SendAsync("NewNotification", notification)` |

#### 6.2 Frontend

| File | Change |
|------|--------|
| `Services/NotificationHubConnection.cs` | `HubConnectionBuilder` ? connect on login, reconnect on disconnect, handle `NewNotification` ? update badge + toast |
| `Views/Main/InboxPage.xaml.cs` | Subscribe to hub events ? prepend new notification to list without full reload |

**NuGet:**
```
dotnet add package Microsoft.AspNetCore.SignalR.Client
```

---

### Phase 7 — Polish & UX

| Feature | Description |
|---------|-------------|
| Swipe-to-dismiss | `SwipeView` on notification cards: swipe left ? delete, swipe right ? mark read |
| Notification grouping | Group by date (Today / Yesterday / This Week / Older) with section headers |
| Animations | Fade-in on new notifications, scale bounce on badge update |
| Haptic feedback | `HapticFeedback.Default.Perform(HapticFeedbackType.Click)` on mark-read / delete |
| Sound | Optional notification sound via `IAudioPlayer` on push receive |
| Deep linking | Tapping a notification with `RelatedDocumentId` opens the document detail page |

---

## Architecture Diagram

```
???????????????????????????????????????????????????????????
?                    .NET MAUI App                         ?
?                                                         ?
?  InboxPage ??? NotificationApiClient ??? REST API       ?
?  NotificationPreferencesPage ??????????? REST API       ?
?  PushRegistrationService ??????????????? POST /push     ?
?  NotificationHubConnection ????????????? SignalR Hub    ?
?  NotificationBadgeService ?????????????? GET /unread    ?
???????????????????????????????????????????????????????????
                              ?
                    ?????????????????????
                    ?  ASP.NET Core API  ?
                    ?                    ?
                    ? NotificationsCtrl  ?
                    ? PushController     ?
                    ? NotificationHub    ?
                    ?                    ?
                    ? NotificationSvc    ?
                    ? PushNotifSvc ???????????? Azure Notification Hub
                    ? SchedulerSvc (BG)  ?              ?
                    ?       ?            ?        ?????????????
                    ?       ?            ?        ?  FCM/APNs ?
                    ?  SQL Server        ?        ?  WNS      ?
                    ?  (Notifications,   ?        ?????????????
                    ?   Preferences)     ?
                    ??????????????????????
```

---

## Migration Commands

```bash
# Apply the notification tables migration
cd WarrancyBackend
dotnet ef database update

# If you need to revert
dotnet ef database update <PreviousMigrationName>
```

---

## Environment Variables / Config Needed (Future)

| Key | Where | Purpose |
|-----|-------|---------|
| `AzureNotificationHub:ConnectionString` | `appsettings.json` / Azure App Settings | NH connection string |
| `AzureNotificationHub:HubName` | `appsettings.json` / Azure App Settings | NH name |
| Firebase `google-services.json` | `Platforms/Android/` | FCM sender config |
| APNs `.p8` key or `.p12` cert | Azure NH settings | iOS push |
