using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FloatingGuideBrowser.Models;

namespace FloatingGuideBrowser.Views;

public partial class SettingsWindow : Window
{
    private static readonly (ModifierKeys Wpf, HotkeyModifiers Hotkey)[] ModifierMappings =
    [
        (ModifierKeys.Control, HotkeyModifiers.Control),
        (ModifierKeys.Alt, HotkeyModifiers.Alt),
        (ModifierKeys.Shift, HotkeyModifiers.Shift),
        (ModifierKeys.Windows, HotkeyModifiers.Windows)
    ];

    private readonly Dictionary<HotkeyAction, TextBox> _hotkeyBoxes;
    private HotkeyConfiguration _hotkeys;

    public SettingsWindow(AppSettings settings)
    {
        _hotkeys = settings.Hotkeys;
        InitializeComponent();
        _hotkeyBoxes = new Dictionary<HotkeyAction, TextBox>
        {
            [HotkeyAction.TogglePlayPause] = PlayPauseHotkeyTextBox,
            [HotkeyAction.SeekBackward] = BackwardHotkeyTextBox,
            [HotkeyAction.SeekForward] = ForwardHotkeyTextBox,
            [HotkeyAction.IncreasePlaybackRate] = PlaybackRateUpHotkeyTextBox,
            [HotkeyAction.DecreasePlaybackRate] = PlaybackRateDownHotkeyTextBox
        };
        SeekSecondsTextBox.Text = settings.SeekSeconds.ToString(CultureInfo.CurrentCulture);
        AutoRetractCheckBox.IsChecked = settings.AutoRetractEnabled;
        AutoRetractDelayTextBox.Text = settings.AutoRetractDelaySeconds.ToString(CultureInfo.CurrentCulture);
        UpdateHotkeyTexts();
    }

    public double SeekSeconds { get; private set; }
    public bool AutoRetractEnabled { get; private set; }
    public double AutoRetractDelaySeconds { get; private set; }
    public HotkeyConfiguration Hotkeys => _hotkeys;

    private void DefaultsButton_Click(object sender, RoutedEventArgs e)
    {
        SeekSecondsTextBox.Text = AppDefaults.SeekSeconds.ToString(CultureInfo.CurrentCulture);
        AutoRetractCheckBox.IsChecked = AppDefaults.AutoRetractEnabled;
        AutoRetractDelayTextBox.Text = AppDefaults.AutoRetractDelaySeconds.ToString(CultureInfo.CurrentCulture);
        _hotkeys = AppDefaults.Hotkeys;
        UpdateHotkeyTexts();
    }

    private void HotkeyTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey,
            _ => e.Key
        };
        var virtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);
        if (virtualKey == 0 || HotkeyGesture.TryGetModifier(virtualKey, out _))
        {
            return;
        }

        AssignHotkey((TextBox)sender, new HotkeyGesture(virtualKey, GetCurrentModifiers()));
    }

    private void HotkeyTextBox_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        var textBox = BeginHotkeyCapture(sender, e);
        if (textBox is null)
        {
            return;
        }

        var inputCode = e.ChangedButton switch
        {
            MouseButton.Left => HotkeyInputCodes.MouseLeft,
            MouseButton.Right => HotkeyInputCodes.MouseRight,
            MouseButton.Middle => HotkeyInputCodes.MouseMiddle,
            _ => 0u
        };
        if (inputCode != 0)
        {
            AssignHotkey(textBox, new HotkeyGesture(inputCode, GetCurrentModifiers()));
        }
    }

    private void HotkeyTextBox_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        var textBox = BeginHotkeyCapture(sender, e);
        if (textBox is null)
        {
            return;
        }

        if (e.Delta != 0)
        {
            AssignHotkey(textBox, new HotkeyGesture(
                HotkeyInputCodes.WheelFromDelta(e.Delta),
                GetCurrentModifiers()));
        }
    }

    private static TextBox? BeginHotkeyCapture(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox textBox)
        {
            return null;
        }

        e.Handled = true;
        if (!textBox.IsKeyboardFocusWithin)
        {
            textBox.Focus();
            return null;
        }

        return textBox;
    }

    private void AssignHotkey(TextBox textBox, HotkeyGesture gesture)
    {
        var action = _hotkeyBoxes.Single(pair => pair.Value == textBox).Key;
        _hotkeys = _hotkeys.With(action, gesture);
        UpdateHotkeyTexts();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadSeconds(SeekSecondsTextBox, "快退/快进秒数", AppDefaults.SeekSecondsRange, out var seconds))
        {
            return;
        }

        var hotkeyError = _hotkeys.GetValidationError();
        if (hotkeyError is not null)
        {
            MessageBox.Show(hotkeyError, "设置无效",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryReadSeconds(AutoRetractDelayTextBox, "自动收起等待秒数", AppDefaults.AutoRetractDelayRange,
                out var autoRetractDelaySeconds))
        {
            return;
        }

        SeekSeconds = seconds;
        AutoRetractEnabled = AutoRetractCheckBox.IsChecked == true;
        AutoRetractDelaySeconds = autoRetractDelaySeconds;
        DialogResult = true;
    }

    private static bool TryReadSeconds(TextBox box, string fieldLabel, DoubleRange range, out double value)
    {
        if (double.TryParse(box.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) &&
            range.Contains(value))
        {
            return true;
        }

        MessageBox.Show(
            $"{fieldLabel}必须是 {range.Min:0} 到 {range.Max:0} 之间的数字。",
            "设置无效",
            MessageBoxButton.OK, MessageBoxImage.Warning);
        box.Focus();
        value = 0;
        return false;
    }

    private void UpdateHotkeyTexts()
    {
        foreach (var (action, box) in _hotkeyBoxes)
        {
            box.Text = _hotkeys[action].ToString();
        }
    }

    private static HotkeyModifiers GetCurrentModifiers()
    {
        var modifiers = HotkeyModifiers.None;
        foreach (var (wpf, hotkey) in ModifierMappings)
        {
            if (Keyboard.Modifiers.HasFlag(wpf))
            {
                modifiers |= hotkey;
            }
        }

        return modifiers;
    }
}
