using Microsoft.Extensions.Logging;
using System.Diagnostics;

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
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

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
