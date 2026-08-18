using System.Windows.Input;

namespace FloatingGuideBrowser.Models;

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Control = 1,
    Alt = 2,
    Shift = 4,
    Windows = 8,
    All = Control | Alt | Shift | Windows
}

public static class HotkeyInputCodes
{
    public const uint ArrowUp = 0x26;
    public const uint ArrowDown = 0x28;
    public const uint MouseLeft = 0x100;
    public const uint MouseRight = 0x101;
    public const uint MouseMiddle = 0x102;
    public const uint WheelUp = 0x103;
    public const uint WheelDown = 0x104;

    public static bool IsMouse(uint inputCode) => inputCode is >= MouseLeft and <= WheelDown;

    public static uint WheelFromDelta(int delta) => delta > 0 ? WheelUp : WheelDown;
}

public readonly record struct HotkeyGesture(uint InputCode, HotkeyModifiers Modifiers)
{
    public bool IsValid =>
        (HotkeyInputCodes.IsMouse(InputCode) ||
         (InputCode is > 0 and < 0xFF && !TryGetModifier(InputCode, out _))) &&
        (Modifiers & ~HotkeyModifiers.All) == 0;

    private static readonly (HotkeyModifiers Flag, string Label)[] ModifierLabels =
    [
        (HotkeyModifiers.Control, "Ctrl"),
        (HotkeyModifiers.Alt, "Alt"),
        (HotkeyModifiers.Shift, "Shift"),
        (HotkeyModifiers.Windows, "Win")
    ];

    public override string ToString()
    {
        var parts = new List<string>(5);
        foreach (var (flag, label) in ModifierLabels)
        {
            if (Modifiers.HasFlag(flag))
            {
                parts.Add(label);
            }
        }

        var inputName = InputCode switch
        {
            HotkeyInputCodes.MouseLeft => "鼠标左键",
            HotkeyInputCodes.MouseRight => "鼠标右键",
            HotkeyInputCodes.MouseMiddle => "鼠标中键",
            HotkeyInputCodes.WheelUp => "滚轮向上",
            HotkeyInputCodes.WheelDown => "滚轮向下",
            _ => FormatKeyboardKey(InputCode)
        };
        parts.Add(inputName);
        return string.Join("+", parts);
    }

    private static string FormatKeyboardKey(uint inputCode)
    {
        var key = KeyInterop.KeyFromVirtualKey((int)inputCode);
        return key switch
        {
            Key.Up => "↑",
            Key.Down => "↓",
            Key.Left => "←",
            Key.Right => "→",
            Key.None => $"VK 0x{inputCode:X2}",
            _ => key.ToString()
        };
    }

    public static bool TryGetModifier(uint virtualKey, out HotkeyModifiers modifier)
    {
        modifier = virtualKey switch
        {
            0x10 or 0xA0 or 0xA1 => HotkeyModifiers.Shift,
            0x11 or 0xA2 or 0xA3 => HotkeyModifiers.Control,
            0x12 or 0xA4 or 0xA5 => HotkeyModifiers.Alt,
            0x5B or 0x5C => HotkeyModifiers.Windows,
            _ => HotkeyModifiers.None
        };
        return modifier != HotkeyModifiers.None;
    }
}
