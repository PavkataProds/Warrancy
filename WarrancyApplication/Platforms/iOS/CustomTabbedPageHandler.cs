using Microsoft.Maui.Controls.Handlers.Compatibility;
using Microsoft.Maui.Controls.Platform.Compatibility;
using UIKit;
using System.Diagnostics;

namespace WarrancyApplication.Platforms.iOS
{
    /// <summary>
    /// Custom TabbedRenderer for iOS that fixes displaced tab bar text labels.
    ///
    /// Bug: On iOS 18+ the UITabBar's internal layout engine does not compute the
    /// correct text label frames on the very first render. Selecting a tab forces
    /// a native layout pass that fixes it, but until then labels are off-centre.
    ///
    /// Fix strategy (three layers):
    /// 1. Explicitly set UITabBarAppearance with configured stacked/inline layout
    ///    so the system has full appearance metadata from the start.
    /// 2. In ViewDidLayoutSubviews, recursively force layout on every UITabBar
    ///    subview (the internal UITabBarButton views and their label children).
    /// 3. In ViewDidAppear, after a short delay, repeat the forced layout to
    ///    catch cases where images finish decoding after the first pass.
    /// </summary>
    public class CustomTabbedRenderer : TabbedRenderer
    {
        private bool _appearanceConfigured;
        private bool _initialFixApplied;

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            Debug.WriteLine("[CustomTabbedRenderer] ViewDidLoad - renderer is active");
        }

        public override void ViewWillAppear(bool animated)
        {
            base.ViewWillAppear(animated);

            if (!_appearanceConfigured)
            {
                _appearanceConfigured = true;
                ConfigureTabBarAppearance();
            }
        }

        public override void ViewDidLayoutSubviews()
        {
            base.ViewDidLayoutSubviews();
            ForceTabBarSubviewLayout();
        }

        public override void ViewDidAppear(bool animated)
        {
            base.ViewDidAppear(animated);

            if (!_initialFixApplied)
            {
                _initialFixApplied = true;

                // Multiple delayed passes to catch async image decoding.
                // The native tab bar sometimes needs more than one nudge.
                InvokeOnMainThread(async () =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        await Task.Delay(i == 0 ? 50 : 150);
                        ForceTabBarSubviewLayout();
                        ConfigureTabBarAppearance(); // re-apply appearance in case items changed
                    }
                });
            }
        }

        /// <summary>
        /// Configures a UITabBarAppearance with explicit stacked/inline layout
        /// settings so iOS doesn't fall back to its buggy default positioning.
        /// </summary>
        private void ConfigureTabBarAppearance()
        {
            var tabBar = TabBar;
            if (tabBar == null) return;

            var appearance = new UITabBarAppearance();
            appearance.ConfigureWithOpaqueBackground();
            appearance.BackgroundColor = UIColor.FromRGB(10, 14, 26); // #0a0e1a

            // Explicitly configure all layout variants so iOS 18 doesn't
            // compute positions lazily with a stale first-layout frame.
            ConfigureItemAppearance(appearance.StackedLayoutAppearance);
            ConfigureItemAppearance(appearance.InlineLayoutAppearance);
            ConfigureItemAppearance(appearance.CompactInlineLayoutAppearance);

            tabBar.StandardAppearance = appearance;
            tabBar.ScrollEdgeAppearance = appearance;

            Debug.WriteLine("[CustomTabbedRenderer] UITabBarAppearance applied");
        }

        private static void ConfigureItemAppearance(UITabBarItemAppearance item)
        {
            var normalColor = UIColor.FromRGB(100, 116, 139);   // #64748b
            var selectedColor = UIColor.FromRGB(167, 139, 250);  // #a78bfa

            item.Normal.TitleTextAttributes = new UIStringAttributes
            {
                ForegroundColor = normalColor,
                Font = UIFont.SystemFontOfSize(10)
            };
            item.Normal.IconColor = normalColor;

            item.Selected.TitleTextAttributes = new UIStringAttributes
            {
                ForegroundColor = selectedColor,
                Font = UIFont.SystemFontOfSize(10)
            };
            item.Selected.IconColor = selectedColor;
        }

        /// <summary>
        /// Recursively forces every UITabBar subview (UITabBarButton, label views,
        /// image views) to recalculate its layout. This is what a tab selection
        /// does internally — we just trigger it without changing the selection.
        /// </summary>
        private void ForceTabBarSubviewLayout()
        {
            var tabBar = TabBar;
            if (tabBar == null) return;

            // Force layout on the tab bar itself
            tabBar.SetNeedsLayout();
            tabBar.LayoutIfNeeded();

            // Force layout on every subview recursively (UITabBarButtons + their children)
            ForceLayoutRecursive(tabBar);
        }

        private static void ForceLayoutRecursive(UIView view)
        {
            foreach (var subview in view.Subviews)
            {
                subview.SetNeedsLayout();
                subview.LayoutIfNeeded();
                ForceLayoutRecursive(subview);
            }
        }
    }
}
