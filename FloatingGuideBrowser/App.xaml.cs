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

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLogger.Log($"Unhandled UI error: {e.Exception}");
        MessageBox.Show(
            $"应用遇到了未处理的错误，但会尝试继续运行。\n\n{e.Exception.Message}",
            "Floating Guide Browser",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
