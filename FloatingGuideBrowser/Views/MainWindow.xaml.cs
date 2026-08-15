using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using FloatingGuideBrowser.Models;
using FloatingGuideBrowser.Services;

namespace FloatingGuideBrowser.Views;

public partial class MainWindow : Window
{
    private readonly SettingsService _settingsService = new();
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _videoStatusTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private VideoController? _videoController;
    private HotkeyService? _hotkeyService;
    private bool _webViewInitializing;
    private bool _videoStatusUpdating;
    private bool _isFloating;
    private bool _isAutoFloating;
    private bool _suppressAutomaticFloating;
    private DateTime? _inactivePausedSinceUtc;
    private bool _isRetracted;
    private double _expandedWindowLeft;
    private long _windowTransitionVersion;
    private bool _windowTransitionRunning;
    private double _windowTransitionTargetLeft;
    private double _windowTransitionTargetOpacity;

    public MainWindow()
    {
        _settings = _settingsService.Load();
        InitializeComponent();
        _videoStatusTimer.Tick += VideoStatusTimer_Tick;
        Activated += Window_Activated;
        Deactivated += Window_Deactivated;

        Topmost = _settings.Topmost;
        TopmostCheckBox.IsChecked = Topmost;
        _settings.SeekSeconds = NormalizeSeekSeconds(_settings.SeekSeconds);
        _settings.AutoRetractDelaySeconds = NormalizeAutoRetractDelaySeconds(
            _settings.AutoRetractDelaySeconds);
        WindowService.RestoreBounds(this, _settings);

        if (_settingsService.LastError is not null)
        {
            StatusText.Text = _settingsService.LastError;
        }
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        WindowService.EnsureVisible(this);
        ApplyFloatingMode(_settings.FloatingMode);

        _hotkeyService = new HotkeyService();
        _hotkeyService.HotkeyPressed += HotkeyService_HotkeyPressed;
        var error = _hotkeyService.Configure(_settings);
        if (error is not null)
        {
            MessageBox.Show(
                "全局键盘监听未能启用：\n\n" + error,
                "快捷键不可用",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) => await InitializeBrowserAsync();

    private async Task InitializeBrowserAsync()
    {
        if (_webViewInitializing || Browser.CoreWebView2 is not null)
        {
            return;
        }

        _webViewInitializing = true;
        BrowserErrorPanel.Visibility = Visibility.Collapsed;
        Browser.Visibility = Visibility.Visible;
        StatusText.Text = "正在初始化 WebView2…";

        try
        {
            var userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                AppDefaults.DataFolderName,
                "WebView2");
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: userDataFolder);
            await Browser.EnsureCoreWebView2Async(environment);
            var core = Browser.CoreWebView2 ?? throw new InvalidOperationException("WebView2 core was not created.");

            core.NavigationStarting += CoreWebView2_NavigationStarting;
            core.NavigationCompleted += CoreWebView2_NavigationCompleted;
            core.NewWindowRequested += CoreWebView2_NewWindowRequested;
            core.ProcessFailed += CoreWebView2_ProcessFailed;
            core.Settings.AreDevToolsEnabled = false;

            _videoController = new VideoController(Browser);
            var initialUrl = NormalizeUrl(_settings.LastUrl);
            AddressBox.Text = initialUrl;
            core.Navigate(initialUrl);
            AppLogger.Log($"WebView initialized; navigate {initialUrl}");
        }
        catch (WebView2RuntimeNotFoundException ex)
        {
            ShowBrowserError("未检测到 Microsoft Edge WebView2 Runtime。请安装 Evergreen Runtime 后重试。", ex);
        }
        catch (Exception ex)
        {
            ShowBrowserError($"WebView2 初始化失败：{ex.Message}", ex);
        }
        finally
        {
            _webViewInitializing = false;
        }
    }

    private void ShowBrowserError(string message, Exception exception)
    {
        AppLogger.Log($"WebView initialization failed: {exception}");
        StatusText.Text = message;
        Browser.Visibility = Visibility.Collapsed;
        BrowserErrorText.Text = message;
        BrowserErrorPanel.Visibility = Visibility.Visible;
    }

    private void CoreWebView2_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        CancelInactivePauseRetraction();
        AddressBox.Text = e.Uri;
        StatusText.Text = "正在加载…";
        ResetFloatingVideoStatus("正在加载视频…");
        AppLogger.Log($"Navigate URL: {e.Uri}");
    }

    private void CoreWebView2_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (e.IsSuccess)
        {
            var currentUrl = Browser.Source?.AbsoluteUri;
            if (!string.IsNullOrWhiteSpace(currentUrl))
            {
                AddressBox.Text = currentUrl;
                _settings.LastUrl = currentUrl;
            }

            StatusText.Text = "页面加载完成";
            AppLogger.Log($"Navigation completed: {AddressBox.Text}");
            _ = RefreshFloatingVideoStatusAsync();
        }
        else
        {
            StatusText.Text = $"页面加载失败：{e.WebErrorStatus}";
            AppLogger.Log($"Navigation failed: {e.WebErrorStatus}");
        }
    }

    private void CoreWebView2_ProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        StatusText.Text = $"浏览器进程异常：{e.ProcessFailedKind}。可尝试刷新页面。";
        AppLogger.Log($"WebView process failed: {e.ProcessFailedKind}");
    }

    private void CoreWebView2_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        // Bilibili search results and some links use target="_blank"/window.open().
        // Keep this single-window browser in one WebView instead of allowing a popup.
        e.Handled = true;

        if (sender is not CoreWebView2 core || !IsHttpUrl(e.Uri))
        {
            StatusText.Text = "已阻止页面打开不受支持的外部窗口。";
            AppLogger.Log($"Blocked new window request: {e.Uri}");
            return;
        }

        try
        {
            core.Navigate(e.Uri);
            StatusText.Text = "正在当前窗口打开链接…";
            AppLogger.Log($"New window redirected to current WebView: {e.Uri}");
        }
        catch (Exception ex)
        {
            StatusText.Text = "无法在当前窗口打开链接。";
            AppLogger.Log($"New window redirect failed: {ex.Message}");
        }
    }

    private void AddressBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        Navigate(AddressBox.Text);
        Keyboard.ClearFocus();
        e.Handled = true;
    }

    private void Navigate(string input)
    {
        if (Browser.CoreWebView2 is null)
        {
            StatusText.Text = "浏览器尚未就绪。";
            return;
        }

        var candidate = input.Trim();
        if (!candidate.Contains("://", StringComparison.Ordinal))
        {
            candidate = "https://" + candidate;
        }

        if (!IsHttpUrl(candidate))
        {
            StatusText.Text = "请输入有效的 HTTP 或 HTTPS 地址。";
            return;
        }

        Browser.CoreWebView2.Navigate(candidate);
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2?.CanGoBack == true)
        {
            Browser.CoreWebView2.GoBack();
        }
    }

    private void ForwardButton_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2?.CanGoForward == true)
        {
            Browser.CoreWebView2.GoForward();
        }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2 is not null)
        {
            Browser.CoreWebView2.Reload();
        }
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_settings)
        {
            Owner = this
        };
        if (_hotkeyService is not null)
        {
            _hotkeyService.IsEnabled = false;
        }

        bool settingsAccepted;
        _suppressAutomaticFloating = true;
        try
        {
            settingsAccepted = dialog.ShowDialog() == true;
        }
        finally
        {
            _suppressAutomaticFloating = false;
            if (_hotkeyService is not null)
            {
                _hotkeyService.IsEnabled = true;
            }
        }

        if (!settingsAccepted)
        {
            return;
        }

        var hotkeys = dialog.Hotkeys;
        var hotkeysChanged = hotkeys != HotkeyConfiguration.FromSettings(_settings);
        if (hotkeysChanged && _hotkeyService is not null)
        {
            var error = _hotkeyService.Configure(hotkeys);
            if (error is not null)
            {
                MessageBox.Show(
                    "快捷键配置失败，已保留原配置：\n\n" + error,
                    "快捷键未更改",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }
        }

        _settings.SeekSeconds = dialog.SeekSeconds;
        _settings.AutoRetractEnabled = dialog.AutoRetractEnabled;
        _settings.AutoRetractDelaySeconds = dialog.AutoRetractDelaySeconds;
        if (!_settings.AutoRetractEnabled)
        {
            CancelInactivePauseRetraction();
        }

        hotkeys.ApplyTo(_settings);
        StatusText.Text = "设置已更新，将在退出时保存。";
    }

    private async void RetryBrowserButton_Click(object sender, RoutedEventArgs e) => await InitializeBrowserAsync();

    private async void HotkeyService_HotkeyPressed(object? sender, HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.TogglePlayPause:
                await RunVideoCommandAsync(
                    controller => controller.TogglePlayPauseAsync(),
                    resetsInactivePauseCountdown: true);
                break;
            case HotkeyAction.SeekBackward:
                await RunVideoCommandAsync(
                    controller => controller.SeekBackwardAsync(_settings.SeekSeconds),
                    resetsInactivePauseCountdown: true);
                break;
            case HotkeyAction.SeekForward:
                await RunVideoCommandAsync(
                    controller => controller.SeekForwardAsync(_settings.SeekSeconds),
                    resetsInactivePauseCountdown: true);
                break;
            case HotkeyAction.IncreasePlaybackRate:
                await RunVideoCommandAsync(controller => controller.IncreasePlaybackRateAsync());
                break;
            case HotkeyAction.DecreasePlaybackRate:
                await RunVideoCommandAsync(controller => controller.DecreasePlaybackRateAsync());
                break;
        }
    }

    private async Task RunVideoCommandAsync(
        Func<VideoController, Task<VideoCommandResult>> command,
        bool resetsInactivePauseCountdown = false)
    {
        if (_videoController is null)
        {
            StatusText.Text = "WebView 尚未初始化。";
            return;
        }

        var result = await command(_videoController);
        if (result == VideoCommandResult.Success && resetsInactivePauseCountdown)
        {
            _inactivePausedSinceUtc = DateTime.UtcNow;
            RestoreRetractedWindow();
        }

        StatusText.Text = result switch
        {
            VideoCommandResult.Success => "视频命令已执行",
            VideoCommandResult.NoVideoFound => "当前页面没有找到 HTML5 视频。",
            VideoCommandResult.WebViewNotReady => "WebView 尚未初始化。",
            _ => "视频控制失败，请刷新页面后重试。"
        };
    }

    private void ToggleFloatingButton_Click(object sender, RoutedEventArgs e)
    {
        _isAutoFloating = false;
        ApplyFloatingMode(!_isFloating);
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        if (_suppressAutomaticFloating || _isFloating)
        {
            return;
        }

        _isAutoFloating = true;
        ApplyFloatingMode(true, persistSetting: false);
    }

    private void Window_Activated(object? sender, EventArgs e)
    {
        if (!_isAutoFloating)
        {
            CancelInactivePauseRetraction();
            return;
        }

        _isAutoFloating = false;
        ApplyFloatingMode(false, persistSetting: false);
    }

    private void ApplyFloatingMode(bool floating, bool persistSetting = true)
    {
        if (!floating)
        {
            CancelInactivePauseRetraction();
        }

        _isFloating = floating;
        if (persistSetting)
        {
            _settings.FloatingMode = floating;
        }

        NormalToolbar.Visibility = floating ? Visibility.Collapsed : Visibility.Visible;
        NormalStatusBar.Visibility = floating ? Visibility.Collapsed : Visibility.Visible;
        FloatingHeader.Visibility = floating ? Visibility.Visible : Visibility.Collapsed;

        if (floating)
        {
            _videoStatusTimer.Start();
            _ = RefreshFloatingVideoStatusAsync();
        }
        else
        {
            _videoStatusTimer.Stop();
        }
    }

    private async void VideoStatusTimer_Tick(object? sender, EventArgs e) =>
        await RefreshFloatingVideoStatusAsync();

    private async Task RefreshFloatingVideoStatusAsync()
    {
        if (!_isFloating || _videoStatusUpdating || _videoController is null)
        {
            return;
        }

        _videoStatusUpdating = true;
        try
        {
            var status = await _videoController.GetStatusAsync();
            if (status is null)
            {
                return;
            }

            FloatingTitleText.Text = status.Title;
            FloatingTitleText.ToolTip = status.Title;
            FloatingEpisodeText.Text = status.Episode ?? string.Empty;
            FloatingEpisodeText.ToolTip = status.Episode;
            FloatingEpisodeText.Visibility = string.IsNullOrWhiteSpace(status.Episode)
                ? Visibility.Collapsed
                : Visibility.Visible;
            FloatingTimeText.Text = status.HasVideo
                ? $"{FormatVideoTime(status.CurrentTime)} / {FormatVideoTime(status.Duration, unknownWhenZero: true)}"
                : "--:-- / --:--";
            FloatingRateText.Text = status.HasVideo
                ? status.PlaybackRate.ToString("0.##", CultureInfo.InvariantCulture) + "x"
                : string.Empty;
            UpdateInactivePauseRetraction(status);
        }
        finally
        {
            _videoStatusUpdating = false;
        }
    }

    private void ResetFloatingVideoStatus(string title)
    {
        FloatingTitleText.Text = title;
        FloatingTitleText.ToolTip = title;
        FloatingEpisodeText.Text = string.Empty;
        FloatingEpisodeText.ToolTip = null;
        FloatingEpisodeText.Visibility = Visibility.Collapsed;
        FloatingTimeText.Text = "--:-- / --:--";
        FloatingRateText.Text = string.Empty;
    }

    private void UpdateInactivePauseRetraction(VideoStatus status)
    {
        if (!_settings.AutoRetractEnabled || !status.HasVideo || !status.IsPaused || IsActive)
        {
            CancelInactivePauseRetraction();
            return;
        }

        var now = DateTime.UtcNow;
        _inactivePausedSinceUtc ??= now;
        if (now - _inactivePausedSinceUtc >= TimeSpan.FromSeconds(_settings.AutoRetractDelaySeconds))
        {
            RetractWindow();
        }
    }

    private void RetractWindow()
    {
        if (_isRetracted)
        {
            return;
        }

        if (!_windowTransitionRunning)
        {
            _expandedWindowLeft = Left;
        }

        var workArea = WindowService.GetCurrentWorkArea(this);
        var windowWidth = ActualWidth > 0 ? ActualWidth : Width;
        var retractToLeft = Left + (windowWidth / 2) <= workArea.Left + (workArea.Width / 2);
        var targetLeft = retractToLeft
            ? workArea.Left - windowWidth + AppDefaults.RetractedVisibleWidth
            : workArea.Right - AppDefaults.RetractedVisibleWidth;
        _isRetracted = true;
        FloatingHeader.IsHitTestVisible = false;
        WindowResizeBar.IsHitTestVisible = false;
        AnimateWindowTo(targetLeft, AppDefaults.RetractedWindowOpacity);
        AppLogger.Log($"Paused inactive window retracted to {(retractToLeft ? "left" : "right")}");
    }

    private void RestoreRetractedWindow(bool animate = true)
    {
        if (!_isRetracted)
        {
            return;
        }

        _isRetracted = false;
        FloatingHeader.IsHitTestVisible = true;
        WindowResizeBar.IsHitTestVisible = true;
        AnimateWindowTo(_expandedWindowLeft, 1, animate);
        AppLogger.Log("Retracted window restored");
    }

    private void AnimateWindowTo(double targetLeft, double targetOpacity, bool animate = true)
    {
        var startLeft = Left;
        var startOpacity = Opacity;
        CancelWindowTransitionAtCurrentValue();

        if (!animate)
        {
            Left = targetLeft;
            Opacity = targetOpacity;
            return;
        }

        var transitionVersion = _windowTransitionVersion;
        _windowTransitionRunning = true;
        _windowTransitionTargetLeft = targetLeft;
        _windowTransitionTargetOpacity = targetOpacity;

        var duration = TimeSpan.FromMilliseconds(AppDefaults.WindowTransitionDurationMilliseconds);
        var easing = new CubicEase { EasingMode = EasingMode.EaseInOut };
        var leftAnimation = new DoubleAnimation(startLeft, targetLeft, duration)
        {
            EasingFunction = easing,
            FillBehavior = FillBehavior.HoldEnd
        };
        var opacityAnimation = new DoubleAnimation(startOpacity, targetOpacity, duration)
        {
            EasingFunction = easing,
            FillBehavior = FillBehavior.HoldEnd
        };
        var remainingAnimations = 2;

        void AnimationCompleted(object? sender, EventArgs e)
        {
            if (transitionVersion != _windowTransitionVersion || !_windowTransitionRunning)
            {
                return;
            }

            remainingAnimations--;
            if (remainingAnimations == 0)
            {
                CompleteWindowTransition();
            }
        }

        leftAnimation.Completed += AnimationCompleted;
        opacityAnimation.Completed += AnimationCompleted;
        BeginAnimation(LeftProperty, leftAnimation);
        BeginAnimation(OpacityProperty, opacityAnimation);
    }

    private void CancelWindowTransitionAtCurrentValue()
    {
        var currentLeft = Left;
        var currentOpacity = Opacity;

        _windowTransitionVersion++;
        // Update the base values while the old animation still supplies the same effective values.
        // Removing its clocks afterward therefore cannot make the native window jump.
        Left = currentLeft;
        Opacity = currentOpacity;
        BeginAnimation(LeftProperty, null);
        BeginAnimation(OpacityProperty, null);
        _windowTransitionRunning = false;
    }

    private void CompleteWindowTransition()
    {
        if (!_windowTransitionRunning)
        {
            return;
        }

        _windowTransitionVersion++;
        // Both animations are holding their end values here, so committing the matching base
        // values before removing the clocks keeps the rendered position and opacity unchanged.
        Left = _windowTransitionTargetLeft;
        Opacity = _windowTransitionTargetOpacity;
        BeginAnimation(LeftProperty, null);
        BeginAnimation(OpacityProperty, null);
        _windowTransitionRunning = false;
    }

    private void CancelInactivePauseRetraction()
    {
        _inactivePausedSinceUtc = null;
        RestoreRetractedWindow();
    }

    private static string FormatVideoTime(double seconds, bool unknownWhenZero = false)
    {
        if (!double.IsFinite(seconds) || seconds < 0 || (unknownWhenZero && seconds <= 0))
        {
            return "--:--";
        }

        var time = TimeSpan.FromSeconds(Math.Floor(seconds));
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }

    private void WindowHeader_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed &&
            sender is DependencyObject header &&
            !HasInteractiveAncestor(e.OriginalSource as DependencyObject, header))
        {
            CancelWindowTransitionAtCurrentValue();
            DragMove();
        }
    }

    private void WindowChrome_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var radius = AppDefaults.WindowCornerRadius.TopLeft;
        if (WindowChrome.Clip is not RectangleGeometry clip)
        {
            clip = new RectangleGeometry();
            WindowChrome.Clip = clip;
        }

        clip.Rect = new Rect(e.NewSize);
        clip.RadiusX = radius;
        clip.RadiusY = radius;
    }

    private static bool HasInteractiveAncestor(DependencyObject? source, DependencyObject header)
    {
        for (var current = source; current is not null && current != header; current = GetVisualOrLogicalParent(current))
        {
            if (current is ButtonBase or TextBoxBase)
            {
                return true;
            }
        }

        return false;
    }

    private static DependencyObject? GetVisualOrLogicalParent(DependencyObject child) => child switch
    {
        Visual => VisualTreeHelper.GetParent(child),
        FrameworkContentElement contentElement => contentElement.Parent,
        _ => LogicalTreeHelper.GetParent(child)
    };

    private void ResizeThumb_DragDelta(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
    {
        Width = Math.Max(MinWidth, Width + e.HorizontalChange);
        Height = Math.Max(MinHeight, Height + e.VerticalChange);
    }

    private void TopmostCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        Topmost = TopmostCheckBox.IsChecked == true;
        _settings.Topmost = Topmost;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _videoStatusTimer.Stop();
        RestoreRetractedWindow(animate: false);
        CompleteWindowTransition();
        WindowService.CaptureBounds(this, _settings);
        if (Browser.Source is { IsAbsoluteUri: true } currentUri && IsHttpUrl(currentUri.AbsoluteUri))
        {
            _settings.LastUrl = currentUri.AbsoluteUri;
        }

        Browser.Dispose();
        _hotkeyService?.Dispose();
        if (!_settingsService.Save(_settings))
        {
            MessageBox.Show(
                _settingsService.LastError ?? "设置保存失败。",
                "无法保存设置",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private static string NormalizeUrl(string? value) => IsHttpUrl(value) ? value! : AppDefaults.HomeUrl;

    private static bool IsHttpUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static double NormalizeSeekSeconds(double value) =>
        double.IsFinite(value) &&
        value is >= AppDefaults.MinimumSeekSeconds and <= AppDefaults.MaximumSeekSeconds
            ? value
            : AppDefaults.SeekSeconds;

    private static double NormalizeAutoRetractDelaySeconds(double value) =>
        double.IsFinite(value) &&
        value is >= AppDefaults.MinimumAutoRetractDelaySeconds and <= AppDefaults.MaximumAutoRetractDelaySeconds
            ? value
            : AppDefaults.AutoRetractDelaySeconds;

}
