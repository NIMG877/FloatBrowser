using System.Text.Json.Serialization;

namespace FloatingGuideBrowser.Models;

public sealed class AppSettings
{
    public double WindowLeft { get; set; } = double.NaN;
    public double WindowTop { get; set; } = double.NaN;
    public double WindowWidth { get; set; } = AppDefaults.WindowWidth;
    public double WindowHeight { get; set; } = AppDefaults.WindowHeight;
    public bool Topmost { get; set; } = AppDefaults.Topmost;
    public bool FloatingMode { get; set; }
    public string LastUrl { get; set; } = AppDefaults.HomeUrl;
    public double SeekSeconds { get; set; } = AppDefaults.SeekSeconds;
    public bool AutoRetractEnabled { get; set; } = AppDefaults.AutoRetractEnabled;
    public double AutoRetractDelaySeconds { get; set; } = AppDefaults.AutoRetractDelaySeconds;
    public uint PlayPauseHotkey { get; set; } = AppDefaults.Hotkeys.PlayPause.InputCode;
    public uint BackwardHotkey { get; set; } = AppDefaults.Hotkeys.Backward.InputCode;
    public uint ForwardHotkey { get; set; } = AppDefaults.Hotkeys.Forward.InputCode;
    public uint PlaybackRateUpHotkey { get; set; } = AppDefaults.Hotkeys.PlaybackRateUp.InputCode;
    public uint PlaybackRateDownHotkey { get; set; } = AppDefaults.Hotkeys.PlaybackRateDown.InputCode;
    public HotkeyModifiers PlayPauseHotkeyModifiers { get; set; } = AppDefaults.Hotkeys.PlayPause.Modifiers;
    public HotkeyModifiers BackwardHotkeyModifiers { get; set; } = AppDefaults.Hotkeys.Backward.Modifiers;
    public HotkeyModifiers ForwardHotkeyModifiers { get; set; } = AppDefaults.Hotkeys.Forward.Modifiers;
    public HotkeyModifiers PlaybackRateUpHotkeyModifiers { get; set; } = AppDefaults.Hotkeys.PlaybackRateUp.Modifiers;
    public HotkeyModifiers PlaybackRateDownHotkeyModifiers { get; set; } = AppDefaults.Hotkeys.PlaybackRateDown.Modifiers;

    // Structured view over the flat hotkey properties above, which are the on-disk JSON shape.
    [JsonIgnore]
    public HotkeyConfiguration Hotkeys
    {
        get => HotkeyConfiguration.FromSettings(this);
        set => value.ApplyTo(this);
    }
}
