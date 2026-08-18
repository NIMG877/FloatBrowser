namespace FloatingGuideBrowser.Models;

public readonly record struct HotkeyConfiguration(
    HotkeyGesture PlayPause,
    HotkeyGesture Backward,
    HotkeyGesture Forward,
    HotkeyGesture PlaybackRateUp,
    HotkeyGesture PlaybackRateDown)
{
    public HotkeyGesture this[HotkeyAction action] => action switch
    {
        HotkeyAction.TogglePlayPause => PlayPause,
        HotkeyAction.SeekBackward => Backward,
        HotkeyAction.SeekForward => Forward,
        HotkeyAction.IncreasePlaybackRate => PlaybackRateUp,
        HotkeyAction.DecreasePlaybackRate => PlaybackRateDown,
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
    };

    public HotkeyConfiguration With(HotkeyAction action, HotkeyGesture gesture) => action switch
    {
        HotkeyAction.TogglePlayPause => this with { PlayPause = gesture },
        HotkeyAction.SeekBackward => this with { Backward = gesture },
        HotkeyAction.SeekForward => this with { Forward = gesture },
        HotkeyAction.IncreasePlaybackRate => this with { PlaybackRateUp = gesture },
        HotkeyAction.DecreasePlaybackRate => this with { PlaybackRateDown = gesture },
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
    };

    public string? GetValidationError()
    {
        var configuration = this;
        var gestures = Enum.GetValues<HotkeyAction>().Select(action => configuration[action]).ToArray();
        if (gestures.Any(gesture => !gesture.IsValid))
        {
            return "每个快捷键都必须包含一个非修饰键。";
        }

        return gestures.Distinct().Count() == gestures.Length
            ? null
            : "五个功能不能使用相同的快捷键。";
    }

    internal static HotkeyConfiguration FromSettings(AppSettings settings) => new(
        new HotkeyGesture(settings.PlayPauseHotkey, settings.PlayPauseHotkeyModifiers),
        new HotkeyGesture(settings.BackwardHotkey, settings.BackwardHotkeyModifiers),
        new HotkeyGesture(settings.ForwardHotkey, settings.ForwardHotkeyModifiers),
        new HotkeyGesture(settings.PlaybackRateUpHotkey, settings.PlaybackRateUpHotkeyModifiers),
        new HotkeyGesture(settings.PlaybackRateDownHotkey, settings.PlaybackRateDownHotkeyModifiers));

    internal void ApplyTo(AppSettings settings)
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
