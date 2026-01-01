using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Services
{
    /// <summary>
    /// Service for displaying beautiful toast notifications throughout the app
    /// </summary>
    public static class ToastService
    {
        private static ToastNotification? _currentToast;
        private static ContentPage? _currentPage;

        /// <summary>
        /// Show a success toast notification
        /// </summary>
        public static async Task ShowSuccessAsync(string message, string title = "Success", int durationMs = 3000)
        {
            await ShowToastAsync(title, message, ToastNotification.ToastType.Success, durationMs);
        }

        /// <summary>
        /// Show an error toast notification
        /// </summary>
        public static async Task ShowErrorAsync(string message, string title = "Error", int durationMs = 4000)
        {
            await ShowToastAsync(title, message, ToastNotification.ToastType.Error, durationMs);
        }

        /// <summary>
        /// Show a warning toast notification
        /// </summary>
        public static async Task ShowWarningAsync(string message, string title = "Warning", int durationMs = 3500)
        {
            await ShowToastAsync(title, message, ToastNotification.ToastType.Warning, durationMs);
        }

        /// <summary>
        /// Show an info toast notification
        /// </summary>
        public static async Task ShowInfoAsync(string message, string title = "Info", int durationMs = 3000)
        {
            await ShowToastAsync(title, message, ToastNotification.ToastType.Info, durationMs);
        }

        /// <summary>
        /// Show a custom toast notification
        /// </summary>
        private static async Task ShowToastAsync(string title, string message, ToastNotification.ToastType type, int durationMs)
        {
            try
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    // Get current page
                    var page = GetCurrentPage();
                    if (page == null) return;

                    // Remove old toast if exists
                    if (_currentToast != null && _currentPage != null)
                    {
                        RemoveToastFromPage(_currentPage);
                    }

                    // Create new toast
                    _currentToast = new ToastNotification();
                    _currentPage = page;

                    // Add toast to page
                    AddToastToPage(page, _currentToast);

                    // Show toast
                    await _currentToast.ShowAsync(title, message, type, durationMs);

                    // Clean up after showing
                    RemoveToastFromPage(page);
                    _currentToast = null;
                    _currentPage = null;
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ToastService] Error showing toast: {ex.Message}");
            }
        }

        private static ContentPage? GetCurrentPage()
        {
            try
            {
                // Try to get the current page from the navigation stack
                if (Application.Current?.MainPage is Shell shell)
                {
                    return shell.CurrentPage as ContentPage;
                }
                else if (Application.Current?.MainPage is NavigationPage navPage)
                {
                    return navPage.CurrentPage as ContentPage;
                }
                else if (Application.Current?.MainPage is TabbedPage tabbedPage)
                {
                    return tabbedPage.CurrentPage as ContentPage;
                }
                else
                {
                    return Application.Current?.MainPage as ContentPage;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ToastService] Error getting current page: {ex.Message}");
                return null;
            }
        }

        private static void AddToastToPage(ContentPage page, ToastNotification toast)
        {
            try
            {
                // Add toast overlay on top of existing content
                if (page.Content is Grid grid)
                {
                    // If content is already a Grid, just add the toast
                    grid.Children.Add(toast);
                }
                else if (page.Content is AbsoluteLayout absoluteLayout)
                {
                    // If content is AbsoluteLayout, add the toast
                    absoluteLayout.Children.Add(toast);
                    AbsoluteLayout.SetLayoutFlags(toast, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.All);
                    AbsoluteLayout.SetLayoutBounds(toast, new Rect(0, 0, 1, 1));
                }
                else
                {
                    // Wrap existing content in a Grid and add toast
                    var existingContent = page.Content;
                    var wrapper = new Grid();
                    wrapper.Children.Add(existingContent);
                    wrapper.Children.Add(toast);
                    page.Content = wrapper;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ToastService] Error adding toast to page: {ex.Message}");
            }
        }

        private static void RemoveToastFromPage(ContentPage page)
        {
            try
            {
                if (page.Content is Grid grid && _currentToast != null)
                {
                    grid.Children.Remove(_currentToast);
                }
                else if (page.Content is AbsoluteLayout absoluteLayout && _currentToast != null)
                {
                    absoluteLayout.Children.Remove(_currentToast);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ToastService] Error removing toast from page: {ex.Message}");
            }
        }
    }
}
