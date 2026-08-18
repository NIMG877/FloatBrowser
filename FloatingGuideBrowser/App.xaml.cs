using System.Windows;
using System.Windows.Threading;
using FloatingGuideBrowser.Services;

namespace FloatingGuideBrowser;

public partial class App : Application
{
    public App()
    {
        AppLogger.Log("Application start");
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    // Log only; do not mark the exception handled. An unhandled UI exception is an internal
    // error whose root cause should surface (process termination) instead of being masked
    // behind a message box while the app limps on with unknown state.
    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e) =>
        AppLogger.Log($"Unhandled UI error: {e.Exception}");
}
