using System.Windows;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using FloatingGuideBrowser.Interop;
using FloatingGuideBrowser.Models;

namespace FloatingGuideBrowser.Services;

public static class WindowService
{
    public static void RestoreBounds(Window window, AppSettings settings)
    {
        window.Width = NormalizeSize(
            settings.WindowWidth,
            AppDefaults.WindowWidth,
            AppDefaults.MinimumWindowWidth);
        window.Height = NormalizeSize(
            settings.WindowHeight,
            AppDefaults.WindowHeight,
            AppDefaults.MinimumWindowHeight);

        if (double.IsFinite(settings.WindowLeft) && double.IsFinite(settings.WindowTop))
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = settings.WindowLeft;
            window.Top = settings.WindowTop;
        }
        else
        {
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }

    public static void EnsureVisible(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle != IntPtr.Zero &&
            NativeMethods.MonitorFromWindow(handle, NativeMethods.MonitorDefaultToNull) != IntPtr.Zero)
        {
            return;
        }

        var workArea = SystemParameters.WorkArea;
        window.Left = workArea.Left + Math.Max(0, (workArea.Width - window.Width) / 2);
        window.Top = workArea.Top + Math.Max(0, (workArea.Height - window.Height) / 2);
        AppLogger.Log("Saved window bounds were off-screen; moved to primary display");
    }

    public static void CaptureBounds(Window window, AppSettings settings)
    {
        var bounds = window.WindowState == WindowState.Normal ?
            new Rect(window.Left, window.Top, window.Width, window.Height) :
            window.RestoreBounds;

        settings.WindowLeft = bounds.Left;
        settings.WindowTop = bounds.Top;
        settings.WindowWidth = Math.Max(AppDefaults.MinimumWindowWidth, bounds.Width);
        settings.WindowHeight = Math.Max(AppDefaults.MinimumWindowHeight, bounds.Height);
    }

    public static Rect GetCurrentWorkArea(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        var monitor = handle == IntPtr.Zero
            ? IntPtr.Zero
            : NativeMethods.MonitorFromWindow(handle, NativeMethods.MonitorDefaultToNearest);
        var monitorInfo = new NativeMethods.MonitorInfo
        {
            Size = Marshal.SizeOf<NativeMethods.MonitorInfo>()
        };

        if (monitor == IntPtr.Zero || !NativeMethods.GetMonitorInfo(monitor, ref monitorInfo))
        {
            return SystemParameters.WorkArea;
        }

        var transform = PresentationSource.FromVisual(window)?.CompositionTarget?.TransformFromDevice;
        if (transform is null)
        {
            return SystemParameters.WorkArea;
        }

        var topLeft = transform.Value.Transform(
            new Point(monitorInfo.WorkArea.Left, monitorInfo.WorkArea.Top));
        var bottomRight = transform.Value.Transform(
            new Point(monitorInfo.WorkArea.Right, monitorInfo.WorkArea.Bottom));
        return new Rect(topLeft, bottomRight);
    }

    private static double NormalizeSize(double value, double fallback, double minimum) =>
        double.IsFinite(value) ? Math.Max(minimum, value) : fallback;
}
