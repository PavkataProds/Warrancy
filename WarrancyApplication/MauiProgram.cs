using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using WarrancyApplication.Services;

namespace WarrancyApplication
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("FluentSystemIcons-Regular.ttf", "FluentUI");
                })
                .ConfigureMauiHandlers(handlers =>
                {
#if IOS
                    // Replace the default TabbedRenderer with our custom one that
                    // fixes iOS 18+ tab bar text label displacement.
                    handlers.AddHandler<TabbedPage, WarrancyApplication.Platforms.iOS.CustomTabbedRenderer>();

                    // Remove native iOS Entry border/underline
                    Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoBorder", (handler, view) =>
                    {
                        handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                    });

                    // Remove native iOS Picker background/border
                    Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("NoBorder", (handler, view) =>
                    {
                        handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                        handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                    });

                    // Remove native iOS DatePicker background and border
                    Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("NoBorder", (handler, view) =>
                    {
                        handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                        handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                    });
#endif
#if ANDROID
                    // Remove the Material Design bottom underline from all text-input controls.
                    // BackgroundTintList drives the bottom-line colour on AppCompatEditText;
                    // setting it to Transparent removes the line without affecting the text.
                    Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
                    {
                        handler.PlatformView.BackgroundTintList =
                            Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                    });

                    Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
                    {
                        handler.PlatformView.BackgroundTintList =
                            Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                    });

                    // Picker renders as an AppCompatEditText on Android and inherits the same
                    // tinted bottom line — remove it for Category, Status, Currency, Type, etc.
                    Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
                    {
                        handler.PlatformView.BackgroundTintList =
                            Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                    });

                    // DatePicker (Start Date, End Date, etc.) has the same native treatment.
                    Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
                    {
                        handler.PlatformView.BackgroundTintList =
                            Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                    });
#endif
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            // Register platform-specific services
#if IOS || MACCATALYST
            builder.Services.AddSingleton<IAppleSignInService, AppleSignInService>();
#endif
            builder.Services.AddSingleton<IGoogleSignInService, GoogleSignInService>();

            // Set up global exception handlers to prevent crashes
            SetupExceptionHandling();

            return builder.Build();
        }

        private static void SetupExceptionHandling()
        {
            // Handle exceptions from background threads
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                var exception = args.ExceptionObject as Exception;
                Debug.WriteLine($"[CRASH PREVENTED] Unhandled AppDomain exception: {exception?.Message}");
                Debug.WriteLine($"[CRASH PREVENTED] Stack trace: {exception?.StackTrace}");
                
                // Don't let TaskCanceledException or OperationCanceledException crash the app
                if (exception is TaskCanceledException || exception is OperationCanceledException)
                {
                    Debug.WriteLine("[CRASH PREVENTED] Ignoring cancellation exception");
                    return;
                }
            };

            // Handle exceptions from tasks that weren't awaited properly
            TaskScheduler.UnobservedTaskException += (sender, args) =>
            {
                Debug.WriteLine($"[CRASH PREVENTED] Unobserved task exception: {args.Exception?.Message}");
                Debug.WriteLine($"[CRASH PREVENTED] Stack trace: {args.Exception?.StackTrace}");
                
                // Mark the exception as observed to prevent app crash
                args.SetObserved();
            };
        }
    }
}
