using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FloatingGuideBrowser.Models;

namespace FloatingGuideBrowser.Views;

public partial class SettingsWindow : Window
{
    private HotkeyConfiguration _hotkeys;

    public SettingsWindow(AppSettings settings)
    {
        _hotkeys = HotkeyConfiguration.FromSettings(settings);
        InitializeComponent();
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

        AssignHotkey(sender as TextBox, new HotkeyGesture(virtualKey, GetCurrentModifiers()));
    }

    private void HotkeyTextBox_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not TextBox textBox)
        {
            return;
        }

        e.Handled = true;
        if (!textBox.IsKeyboardFocusWithin)
        {
            textBox.Focus();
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
        if (sender is not TextBox textBox)
        {
            return;
        }

        e.Handled = true;
        if (!textBox.IsKeyboardFocusWithin)
        {
            textBox.Focus();
            return;
        }

        if (e.Delta != 0)
        {
            AssignHotkey(textBox, new HotkeyGesture(
                e.Delta > 0 ? HotkeyInputCodes.WheelUp : HotkeyInputCodes.WheelDown,
                GetCurrentModifiers()));
        }
    }

    private void AssignHotkey(TextBox? textBox, HotkeyGesture gesture)
    {
        _hotkeys = textBox?.Name switch
        {
            nameof(PlayPauseHotkeyTextBox) => _hotkeys with { PlayPause = gesture },
            nameof(BackwardHotkeyTextBox) => _hotkeys with { Backward = gesture },
            nameof(ForwardHotkeyTextBox) => _hotkeys with { Forward = gesture },
            nameof(PlaybackRateUpHotkeyTextBox) => _hotkeys with { PlaybackRateUp = gesture },
            nameof(PlaybackRateDownHotkeyTextBox) => _hotkeys with { PlaybackRateDown = gesture },
            _ => _hotkeys
        };

        UpdateHotkeyTexts();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(SeekSecondsTextBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var seconds) ||
            !double.IsFinite(seconds) ||
            seconds is < AppDefaults.MinimumSeekSeconds or > AppDefaults.MaximumSeekSeconds)
        {
            MessageBox.Show(
                $"快退/快进秒数必须是 {AppDefaults.MinimumSeekSeconds:0} 到 " +
                $"{AppDefaults.MaximumSeekSeconds:0} 之间的数字。",
                "设置无效",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            SeekSecondsTextBox.Focus();
            return;
        }

        var hotkeyError = _hotkeys.GetValidationError();
        if (hotkeyError is not null)
        {
            MessageBox.Show(hotkeyError, "设置无效",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!double.TryParse(
                AutoRetractDelayTextBox.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out var autoRetractDelaySeconds) ||
            !double.IsFinite(autoRetractDelaySeconds) ||
            autoRetractDelaySeconds is < AppDefaults.MinimumAutoRetractDelaySeconds or
                > AppDefaults.MaximumAutoRetractDelaySeconds)
        {
            MessageBox.Show(
                $"自动收起等待秒数必须是 {AppDefaults.MinimumAutoRetractDelaySeconds:0} 到 " +
                $"{AppDefaults.MaximumAutoRetractDelaySeconds:0} 之间的数字。",
                "设置无效",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            AutoRetractDelayTextBox.Focus();
            return;
        }

        SeekSeconds = seconds;
        AutoRetractEnabled = AutoRetractCheckBox.IsChecked == true;
        AutoRetractDelaySeconds = autoRetractDelaySeconds;
        DialogResult = true;
    }

    private void UpdateHotkeyTexts()
    {
        PlayPauseHotkeyTextBox.Text = _hotkeys.PlayPause.ToString();
        BackwardHotkeyTextBox.Text = _hotkeys.Backward.ToString();
        ForwardHotkeyTextBox.Text = _hotkeys.Forward.ToString();
        PlaybackRateUpHotkeyTextBox.Text = _hotkeys.PlaybackRateUp.ToString();
        PlaybackRateDownHotkeyTextBox.Text = _hotkeys.PlaybackRateDown.ToString();
    }

    private static HotkeyModifiers GetCurrentModifiers()
    {
        var modifiers = HotkeyModifiers.None;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            modifiers |= HotkeyModifiers.Control;
        }

        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))
        {
            modifiers |= HotkeyModifiers.Alt;
        }

        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            modifiers |= HotkeyModifiers.Shift;
        }

        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Windows))
        {
            modifiers |= HotkeyModifiers.Windows;
        }

        return modifiers;
    }
}
