namespace FloatingGuideBrowser.Models;

public readonly record struct HotkeyConfiguration(
    HotkeyGesture PlayPause,
    HotkeyGesture Backward,
    HotkeyGesture Forward,
    HotkeyGesture PlaybackRateUp,
    HotkeyGesture PlaybackRateDown)
{
    public static HotkeyConfiguration FromSettings(AppSettings settings) => new(
        new HotkeyGesture(settings.PlayPauseHotkey, settings.PlayPauseHotkeyModifiers),
        new HotkeyGesture(settings.BackwardHotkey, settings.BackwardHotkeyModifiers),
        new HotkeyGesture(settings.ForwardHotkey, settings.ForwardHotkeyModifiers),
        new HotkeyGesture(settings.PlaybackRateUpHotkey, settings.PlaybackRateUpHotkeyModifiers),
        new HotkeyGesture(settings.PlaybackRateDownHotkey, settings.PlaybackRateDownHotkeyModifiers));

    public string? GetValidationError()
    {
        HotkeyGesture[] gestures = [PlayPause, Backward, Forward, PlaybackRateUp, PlaybackRateDown];
        if (gestures.Any(gesture => !gesture.IsValid))
        {
            return "每个快捷键都必须包含一个非修饰键。";
        }

        return gestures.Distinct().Count() == gestures.Length
            ? null
            : "五个功能不能使用相同的快捷键。";
    }

    public void ApplyTo(AppSettings settings)
    {
        settings.PlayPauseHotkey = PlayPause.InputCode;
        settings.PlayPauseHotkeyModifiers = PlayPause.Modifiers;
        settings.BackwardHotkey = Backward.InputCode;
        settings.BackwardHotkeyModifiers = Backward.Modifiers;
        settings.ForwardHotkey = Forward.InputCode;
        settings.ForwardHotkeyModifiers = Forward.Modifiers;
        settings.PlaybackRateUpHotkey = PlaybackRateUp.InputCode;
        settings.PlaybackRateUpHotkeyModifiers = PlaybackRateUp.Modifiers;
        settings.PlaybackRateDownHotkey = PlaybackRateDown.InputCode;
        settings.PlaybackRateDownHotkeyModifiers = PlaybackRateDown.Modifiers;
    }
}
