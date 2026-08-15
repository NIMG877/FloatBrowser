using System.Runtime.InteropServices;
using System.Windows.Interop;
using FloatingGuideBrowser.Interop;
using FloatingGuideBrowser.Models;

namespace FloatingGuideBrowser.Services;

public enum HotkeyAction
{
    TogglePlayPause,
    SeekBackward,
    SeekForward,
    IncreasePlaybackRate,
    DecreasePlaybackRate
}

public sealed class HotkeyService : IDisposable
{
    private readonly HwndSource _messageWindow;
    private readonly HashSet<uint> _pressedInputs = [];
    private IReadOnlyDictionary<HotkeyGesture, HotkeyAction> _bindings =
        new Dictionary<HotkeyGesture, HotkeyAction>();
    private readonly bool _registered;
    private HotkeyModifiers _activeModifiers;
    private bool _isEnabled = true;
    private bool _disposed;

    public HotkeyService()
    {
        _messageWindow = new HwndSource(new HwndSourceParameters($"{AppDefaults.DataFolderName}.RawInput")
        {
            ParentWindow = new IntPtr(-3) // HWND_MESSAGE
        });
        _messageWindow.AddHook(WindowHook);

        var devices = CreateRawInputDevices(NativeMethods.RidevInputSink, _messageWindow.Handle);
        _registered = NativeMethods.RegisterRawInputDevices(
            devices,
            (uint)devices.Length,
            (uint)Marshal.SizeOf<NativeMethods.RawInputDevice>());

        AppLogger.Log(_registered
            ? $"Raw keyboard and mouse input registered for HWND 0x{_messageWindow.Handle:X}"
            : $"Raw input registration failed: Win32 error {Marshal.GetLastWin32Error()}");
    }

    public event EventHandler<HotkeyAction>? HotkeyPressed;

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            _isEnabled = value;
            _pressedInputs.Clear();
        }
    }

    public string? Configure(AppSettings settings) => Configure(HotkeyConfiguration.FromSettings(settings));

    public string? Configure(HotkeyConfiguration hotkeys)
    {
        if (!_registered)
        {
            return "Raw Input 输入监听不可用。";
        }

        var validationError = hotkeys.GetValidationError();
        if (validationError is not null)
        {
            return validationError;
        }

        _pressedInputs.Clear();
        _bindings = new Dictionary<HotkeyGesture, HotkeyAction>
        {
            [hotkeys.PlayPause] = HotkeyAction.TogglePlayPause,
            [hotkeys.Backward] = HotkeyAction.SeekBackward,
            [hotkeys.Forward] = HotkeyAction.SeekForward,
            [hotkeys.PlaybackRateUp] = HotkeyAction.IncreasePlaybackRate,
            [hotkeys.PlaybackRateDown] = HotkeyAction.DecreasePlaybackRate
        };
        return null;
    }

    private IntPtr WindowHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != NativeMethods.WmInput)
        {
            return IntPtr.Zero;
        }

        uint dataSize = 0;
        var headerSize = (uint)Marshal.SizeOf<NativeMethods.RawInputHeader>();
        if (NativeMethods.GetRawInputData(lParam, NativeMethods.RidInput, IntPtr.Zero, ref dataSize, headerSize) == uint.MaxValue)
        {
            return IntPtr.Zero;
        }

        var buffer = Marshal.AllocHGlobal((int)dataSize);
        try
        {
            if (NativeMethods.GetRawInputData(lParam, NativeMethods.RidInput, buffer, ref dataSize, headerSize) == uint.MaxValue)
            {
                return IntPtr.Zero;
            }

            var header = Marshal.PtrToStructure<NativeMethods.RawInputHeader>(buffer);
            var inputData = IntPtr.Add(buffer, Marshal.SizeOf<NativeMethods.RawInputHeader>());
            if (header.Type == NativeMethods.RimTypeKeyboard)
            {
                var keyboard = Marshal.PtrToStructure<NativeMethods.RawKeyboard>(inputData);
                ProcessKey(keyboard.VirtualKey, keyboard.Message);
            }
            else if (header.Type == NativeMethods.RimTypeMouse)
            {
                var mouse = Marshal.PtrToStructure<NativeMethods.RawMouse>(inputData);
                ProcessMouse(mouse.ButtonFlags, mouse.ButtonData);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        return IntPtr.Zero;
    }

    private void ProcessKey(uint virtualKey, uint message)
    {
        if (HotkeyGesture.TryGetModifier(virtualKey, out var modifier))
        {
            if (message is NativeMethods.WmKeyDown or NativeMethods.WmSysKeyDown)
            {
                _activeModifiers |= modifier;
            }
            else if (message is NativeMethods.WmKeyUp or NativeMethods.WmSysKeyUp)
            {
                _activeModifiers &= ~modifier;
            }

            return;
        }

        if (message is NativeMethods.WmKeyUp or NativeMethods.WmSysKeyUp)
        {
            _pressedInputs.Remove(virtualKey);
            return;
        }

        if (message is NativeMethods.WmKeyDown or NativeMethods.WmSysKeyDown)
        {
            ProcessInputDown(virtualKey);
        }
    }

    private void ProcessMouse(ushort buttonFlags, ushort buttonData)
    {
        ProcessMouseButton(
            buttonFlags,
            NativeMethods.RiMouseLeftButtonDown,
            NativeMethods.RiMouseLeftButtonUp,
            HotkeyInputCodes.MouseLeft);
        ProcessMouseButton(
            buttonFlags,
            NativeMethods.RiMouseRightButtonDown,
            NativeMethods.RiMouseRightButtonUp,
            HotkeyInputCodes.MouseRight);
        ProcessMouseButton(
            buttonFlags,
            NativeMethods.RiMouseMiddleButtonDown,
            NativeMethods.RiMouseMiddleButtonUp,
            HotkeyInputCodes.MouseMiddle);

        if ((buttonFlags & NativeMethods.RiMouseWheel) != 0)
        {
            var delta = unchecked((short)buttonData);
            if (delta != 0)
            {
                DispatchGesture(new HotkeyGesture(
                    delta > 0 ? HotkeyInputCodes.WheelUp : HotkeyInputCodes.WheelDown,
                    _activeModifiers));
            }
        }
    }

    private void ProcessMouseButton(ushort flags, ushort downFlag, ushort upFlag, uint inputCode)
    {
        if ((flags & downFlag) != 0)
        {
            ProcessInputDown(inputCode);
        }

        if ((flags & upFlag) != 0)
        {
            _pressedInputs.Remove(inputCode);
        }
    }

    private void ProcessInputDown(uint inputCode)
    {
        if (!_bindings.Keys.Any(gesture => gesture.InputCode == inputCode) ||
            !_pressedInputs.Add(inputCode))
        {
            return;
        }

        DispatchGesture(new HotkeyGesture(inputCode, _activeModifiers));
    }

    private void DispatchGesture(HotkeyGesture gesture)
    {
        if (!IsEnabled || !_bindings.TryGetValue(gesture, out var action))
        {
            return;
        }

        _messageWindow.Dispatcher.BeginInvoke(() =>
        {
            if (!_disposed)
            {
                AppLogger.Log($"Global input received via RawInput: {gesture} -> {action}");
                HotkeyPressed?.Invoke(this, action);
            }
        });
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_registered)
        {
            var devices = CreateRawInputDevices(NativeMethods.RidevRemove, IntPtr.Zero);
            NativeMethods.RegisterRawInputDevices(
                devices,
                (uint)devices.Length,
                (uint)Marshal.SizeOf<NativeMethods.RawInputDevice>());
        }

        _messageWindow.RemoveHook(WindowHook);
        _messageWindow.Dispose();
    }

    private static NativeMethods.RawInputDevice[] CreateRawInputDevices(uint flags, IntPtr targetWindow) =>
    [
        new NativeMethods.RawInputDevice
        {
            UsagePage = 0x01,
            Usage = 0x06,
            Flags = flags,
            TargetWindow = targetWindow
        },
        new NativeMethods.RawInputDevice
        {
            UsagePage = 0x01,
            Usage = 0x02,
            Flags = flags,
            TargetWindow = targetWindow
        }
    ];
}
