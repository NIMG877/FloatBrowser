using System.Windows;

namespace FloatingGuideBrowser.Models;

public static class AppDefaults
{
    public const string DataFolderName = "FloatingGuideBrowser";
    public const string HomeUrl = "https://www.bilibili.com";
    public const double WindowWidth = 526;
    public const double WindowHeight = 330;
    public const double MinimumWindowWidth = 320;
    public const double MinimumWindowHeight = 180;
    public const bool Topmost = true;
    public const double SeekSeconds = 2;
    public const double MinimumSeekSeconds = 1;
    public const double MaximumSeekSeconds = 300;
    public const bool AutoRetractEnabled = true;
    public const double AutoRetractDelaySeconds = 5;
    public const double MinimumAutoRetractDelaySeconds = 1;
    public const double MaximumAutoRetractDelaySeconds = 300;
    public const double RetractedWindowOpacity = 0.25;
    public const double RetractedVisibleWidth = 28;
    public const double WindowTransitionDurationSeconds = 0.26;

    public static readonly DoubleRange SeekSecondsRange =
        new(MinimumSeekSeconds, MaximumSeekSeconds, SeekSeconds);
    public static readonly DoubleRange AutoRetractDelayRange =
        new(MinimumAutoRetractDelaySeconds, MaximumAutoRetractDelaySeconds, AutoRetractDelaySeconds);

    public static readonly CornerRadius WindowCornerRadius = new(8);

    public static readonly HotkeyConfiguration Hotkeys = new(
        new HotkeyGesture(HotkeyInputCodes.MouseMiddle, HotkeyModifiers.Alt),
        new HotkeyGesture(HotkeyInputCodes.WheelUp, HotkeyModifiers.Alt),
        new HotkeyGesture(HotkeyInputCodes.WheelDown, HotkeyModifiers.Alt),
        new HotkeyGesture(HotkeyInputCodes.ArrowUp, HotkeyModifiers.None),
        new HotkeyGesture(HotkeyInputCodes.ArrowDown, HotkeyModifiers.None));
}
