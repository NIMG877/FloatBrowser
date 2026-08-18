using System.Windows;
using System.Windows.Media.Animation;
using FloatingGuideBrowser.Models;

namespace FloatingGuideBrowser.Services;

// Retracts a floating window that stays paused and inactive past the configured delay,
// and owns the window position/opacity transitions around retract and restore.
public sealed class WindowAutoRetractBehavior
{
    private readonly Window _window;
    private readonly AppSettings _settings;
    private readonly UIElement _floatingHeader;
    private DateTime? _inactivePausedSinceUtc;
    private bool _isRetracted;
    private double _expandedWindowLeft;
    private bool _windowTransitionRunning;
    private double _windowTransitionTargetLeft;
    private double _windowTransitionTargetOpacity;

    public WindowAutoRetractBehavior(Window window, AppSettings settings, UIElement floatingHeader)
    {
        _window = window;
        _settings = settings;
        _floatingHeader = floatingHeader;
    }

    public void Update(VideoStatus status)
    {
        if (!_settings.AutoRetractEnabled || !status.HasVideo || !status.IsPaused || _window.IsActive)
        {
            Cancel();
            return;
        }

        var now = DateTime.UtcNow;
        _inactivePausedSinceUtc ??= now;
        if (now - _inactivePausedSinceUtc >= TimeSpan.FromSeconds(_settings.AutoRetractDelaySeconds))
        {
            Retract();
        }
    }

    public void ResetInactivePauseCountdown()
    {
        _inactivePausedSinceUtc = DateTime.UtcNow;
        Restore();
    }

    public void Cancel()
    {
        _inactivePausedSinceUtc = null;
        Restore();
    }

    public void Restore(bool animate = true)
    {
        if (!_isRetracted)
        {
            return;
        }

        _isRetracted = false;
        _floatingHeader.IsHitTestVisible = true;
        AnimateWindowTo(_expandedWindowLeft, 1, animate);
        AppLogger.Log("Retracted window restored");
    }

    public void CancelTransitionAtCurrentValue()
    {
        // The Left/Opacity getters return the values the running animations currently present,
        // so committing them as base values before removing the clocks cannot make the native
        // window jump.
        EndWindowTransition(_window.Left, _window.Opacity);
    }

    public void CommitRunningTransition()
    {
        if (!_windowTransitionRunning)
        {
            return;
        }

        // Both animations are holding their end values here, so committing those values before
        // removing the clocks keeps the rendered position and opacity unchanged.
        EndWindowTransition(_windowTransitionTargetLeft, _windowTransitionTargetOpacity);
    }

    private void Retract()
    {
        if (_isRetracted)
        {
            return;
        }

        if (!_windowTransitionRunning)
        {
            _expandedWindowLeft = _window.Left;
        }

        var workArea = WindowService.GetCurrentWorkArea(_window);
        var windowWidth = _window.ActualWidth;
        var retractToLeft = _window.Left + (windowWidth / 2) <= workArea.Left + (workArea.Width / 2);
        var targetLeft = retractToLeft
            ? workArea.Left - windowWidth + AppDefaults.RetractedVisibleWidth
            : workArea.Right - AppDefaults.RetractedVisibleWidth;
        _isRetracted = true;
        _floatingHeader.IsHitTestVisible = false;
        AnimateWindowTo(targetLeft, AppDefaults.RetractedWindowOpacity);
        AppLogger.Log($"Paused inactive window retracted to {(retractToLeft ? "left" : "right")}");
    }

    private void AnimateWindowTo(double targetLeft, double targetOpacity, bool animate = true)
    {
        var startLeft = _window.Left;
        var startOpacity = _window.Opacity;
        CancelTransitionAtCurrentValue();

        if (!animate)
        {
            _window.Left = targetLeft;
            _window.Opacity = targetOpacity;
            return;
        }

        _windowTransitionRunning = true;
        _windowTransitionTargetLeft = targetLeft;
        _windowTransitionTargetOpacity = targetOpacity;

        var duration = TimeSpan.FromSeconds(AppDefaults.WindowTransitionDurationSeconds);
        var easing = new CubicEase { EasingMode = EasingMode.EaseInOut };
        var leftAnimation = new DoubleAnimation(startLeft, targetLeft, duration) { EasingFunction = easing };
        var opacityAnimation = new DoubleAnimation(startOpacity, targetOpacity, duration) { EasingFunction = easing };

        // Both animations share one duration and easing function, so they finish in the same
        // frame and a single completion handler marks the end of the whole transition.
        leftAnimation.Completed += (_, _) => CommitRunningTransition();

        _window.BeginAnimation(Window.LeftProperty, leftAnimation);
        _window.BeginAnimation(Window.OpacityProperty, opacityAnimation);
    }

    private void EndWindowTransition(double left, double opacity)
    {
        // Clear the flag before removing the clocks so they cannot trigger a completion commit.
        _windowTransitionRunning = false;
        _window.Left = left;
        _window.Opacity = opacity;
        _window.BeginAnimation(Window.LeftProperty, null);
        _window.BeginAnimation(Window.OpacityProperty, null);
    }
}
