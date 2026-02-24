# iOS Crash Fixes — Warrancy App (.NET 9 MAUI)

Reference document for all iOS crash bugs encountered and fixed. Use as context if new crashes appear.

## Environment
- .NET 9, MAUI 9.0.120, Xcode 16, iOS 18.2, arm64

---

## 1. Shell Freeze on iOS

**Symptom:** App launches to a dark blue screen and freezes. No crash, no error, no UI rendered.

**Cause:** `Shell` navigation is broken on .NET 9 MAUI iOS. Every Shell configuration (minimal, no resources, single content, inline pages) freezes.

**Fix:** Replaced `Shell` with `TabbedPage` (`MainTabbedPage.xaml`). Changed `App.xaml.cs` → `CreateWindow()` to return `new Window(new MainTabbedPage())`.

**Rule:** Never use `Shell` on .NET 9 iOS. Use `TabbedPage` + `NavigationPage` instead.

---

## 2. Task.Run Stripping SynchronizationContext

**Symptom:** Crash on startup when loading documents — UI update from background thread.

**Cause:** `Task.Run(LoadAllDocumentData)` runs on a threadpool thread, stripping the MAUI `SynchronizationContext`. Any UI work inside (like modifying `ObservableCollection`) crashes.

**Fix:** Changed to `await LoadAllDocumentData()` (no `Task.Run`), and wrapped collection mutations in `MainThread.InvokeOnMainThreadAsync`.

**Rule:** Never use `Task.Run` for methods that touch UI-bound objects. Use `MainThread.InvokeOnMainThreadAsync` for collection mutations.

---

## 3. Navigation.PushAsync Fails Without NavigationPage

**Symptom:** Crash or no-op when tapping "Add" button or navigating to detail pages from tab pages.

**Cause:** `TabbedPage` children don't have a navigation stack unless wrapped in `NavigationPage`. Calling `Navigation.PushAsync()` on a bare `ContentPage` child fails.

**Fix:** Wrapped each tab in `NavigationPage` in `MainTabbedPage.xaml`:
```xml
<NavigationPage Title="All Items" IconImageSource="documents.png">
    <x:Arguments><local:AllItemsPage /></x:Arguments>
</NavigationPage>
```
Added `NavigationPage.HasNavigationBar="False"` to all 14+ pages to hide the unwanted nav bar.

**Rule:** Always wrap TabbedPage children in `NavigationPage` when using `Navigation.PushAsync()`.

---

## 4. RemovePage in OnDisappearing

**Symptom:** Crash during page lifecycle — `RemovePage` called on a page that's still in the navigation stack.

**Fix:** Removed `RemovePage` calls from `OnDisappearing` overrides across Add/Edit pages. Let the framework manage page lifecycle.

**Rule:** Never call `RemovePage` inside `OnDisappearing`.

---

## 5. Async Void Lambda Crashes

**Symptom:** Unhandled exceptions from fire-and-forget async lambdas crash the app silently.

**Fix:** Wrapped `async void` event handler lambdas in try-catch blocks. For non-event-handler scenarios, switched to `async Task` with proper awaiting.

**Rule:** Always wrap `async void` event handlers in try-catch. Prefer `async Task` everywhere else.

---

## 6. SplashScreen Animation Disposal

**Symptom:** Crash during splash screen transition — animation targets a disposed view.

**Fix:** Added null/`IsLoaded` checks before animations. Cancel animations on `OnDisappearing` with `CancellationTokenSource`.

---

## 7. Health Polling Threading

**Symptom:** Timer callback executes on background thread, updates UI-bound properties → crash.

**Fix:** Wrapped health poll callback body in `MainThread.BeginInvokeOnMainThread`.

---

## 8. Concurrent Refresh Guard

**Symptom:** Pull-to-refresh spam causes concurrent `RefreshDataAsync` calls → race condition on collection mutations.

**Fix:** Added `_isRefreshingData` boolean guard at the top of `RefreshDataAsync()`.

---

## 9. BackgroundColor / Background Property Mixing on Border

**Symptom:** `NullReferenceException` at `MauiCALayer.DrawGradientPaint` when tapping filter buttons.

**Cause:** Setting both `BackgroundColor` (Color property) and `Background` (Brush property) on the same `Border` element. iOS `MauiCALayer` caches a single paint pointer — when both properties compete, the native layer holds a stale gradient paint reference with null internals.

**Fix:** Changed all filter `Border` elements to use only `Background` (never `BackgroundColor`). In XAML: `Background="#20ffffff"` instead of `BackgroundColor="#20ffffff"`. In C#: `border.Background = new SolidColorBrush(...)` instead of `border.BackgroundColor = ...`.

**Rule:** On any `Border` that ever gets a `LinearGradientBrush` assigned to `Background`, **never** set `BackgroundColor`. Use only one or the other, consistently.

**Files:** `AllItemsPage.xaml`, `AllItemsPage.xaml.cs`, `FilterOptionsPage.xaml`, `FilterOptionsPage.xaml.cs`

---

## 10. LinearGradientBrush with Data Bindings Inside CollectionView Item Template ⭐

**Symptom:** `NullReferenceException` at `MauiCALayer.DrawGradientPaint` after 2-4 filter clicks. Never crashes with empty list.

**Cause:** The status badge `Border` in the CollectionView `DataTemplate` used a `LinearGradientBrush` with **data-bound** `GradientStop.Color` values:
```xml
<!-- CRASHES on iOS during item recycling -->
<Border.Background>
    <LinearGradientBrush>
        <GradientStop Color="{Binding Status, Converter={StaticResource StatusToGradientStartConverter}}" />
        <GradientStop Color="{Binding Status, Converter={StaticResource StatusToGradientEndConverter}}" />
    </LinearGradientBrush>
</Border.Background>
```
When `FilteredDocuments.Clear()` runs, the CollectionView **recycles** item views. The managed `GradientStop` objects get their bindings detached, but the native `MauiCALayer` still holds the old gradient paint pointer. On the next render pass, `DrawGradientPaint` dereferences null internals → crash.

**Key diagnostic clue:** "Only crashes with documents visible, never with empty list" → the problem is in the item template, not the filter buttons.

**Fix:** Replaced the `LinearGradientBrush` with a simple `BackgroundColor="{Binding StatusBackgroundColor}"` binding and added a `StatusBackgroundColor` computed property to `DocumentViewModel`.

**Rule:** **Never use `LinearGradientBrush` with data-bound `GradientStop` colors inside a `CollectionView.ItemTemplate`** on iOS. The native layer cannot handle gradient paint recycling when bindings detach. Use `BackgroundColor` with a pre-computed color property instead.

**Files:** `AllItemsPage.xaml` (item template), `AllItemsPage.xaml.cs` (`DocumentViewModel`)

---

## 11. Shadowed PropertyChanged Event

**Symptom:** Replacing `ObservableCollection` instances for `FilteredDocuments`/`AllDocuments` and calling `OnPropertyChanged` doesn't update the UI.

**Cause:** `AllItemsPage` declares `public new event PropertyChangedEventHandler? PropertyChanged` which shadows `BindableObject.PropertyChanged`. MAUI's binding system subscribes to the **base** event, so it never sees the `new` event fire.

**Fix:** Instead of replacing collections, mutate the existing instances with `.Clear()` + `.Add()` in a loop.

**Rule:** Never replace an `ObservableCollection` bound to a CollectionView. Always mutate the existing instance. Avoid `public new event PropertyChanged`.

---

## General iOS MAUI Rules

1. **Never use `Shell`** on .NET 9 iOS
2. **Never mix `BackgroundColor` and `Background`** on the same element
3. **Never use `LinearGradientBrush` with data bindings** inside `CollectionView.ItemTemplate`
4. **Never use `Task.Run`** for methods that touch UI-bound objects
5. **Always wrap TabbedPage children** in `NavigationPage`
6. **Always use `MainThread.InvokeOnMainThreadAsync`** for collection mutations from async code
7. **Always mutate existing `ObservableCollection`** instances — never replace them
8. **Always wrap `async void` event handlers** in try-catch
