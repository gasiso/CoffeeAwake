// =============================================================================
// CoffeeAwake — AwakeService.cs
// Manages the awake/sleep state via SetThreadExecutionState.
//
// Design principles:
//   • No polling timers used for the keep-awake mechanism — ES_CONTINUOUS suffices.
//   • System.Threading.Timer is used ONLY for timed sessions (1h / 2h / 4h).
//   • Win32 SetThreadExecutionState is per-thread: timed deactivation is always
//     marshaled back to the originating UI SynchronizationContext so the flag
//     is released on the exact thread that acquired it.
//   • Thread-safe transitions & crash-safe disposal.
// =============================================================================

using CoffeeAwake.Native;

namespace CoffeeAwake.Services;

/// <summary>
/// Raised whenever the awake state changes so UI components can react.
/// </summary>
public sealed class AwakeStateChangedEventArgs(bool isAwake) : EventArgs
{
    public bool IsAwake { get; } = isAwake;
}

/// <summary>
/// Encapsulates all logic for controlling the system's awake state.
/// </summary>
public sealed class AwakeService : IDisposable
{
    private readonly object _lock = new();
    private readonly SynchronizationContext? _uiContext;
    private bool _isAwake;
    private System.Threading.Timer? _sessionTimer;
    private bool _disposed;

    public AwakeService(SynchronizationContext? uiContext = null)
    {
        _uiContext = uiContext ?? SynchronizationContext.Current;
    }

    /// <summary>Raised when the awake state transitions.</summary>
    public event EventHandler<AwakeStateChangedEventArgs>? StateChanged;

    /// <summary>Whether the system is currently being kept awake.</summary>
    public bool IsAwake
    {
        get { lock (_lock) return _isAwake; }
    }

    /// <summary>Activates the keep-awake state indefinitely.</summary>
    public void Activate()
    {
        bool changed = false;
        lock (_lock)
        {
            ThrowIfDisposed();
            CancelSessionTimer();

            if (NativeMethods.KeepAwake())
            {
                changed = SetStateLocked(true);
            }
        }

        if (changed) RaiseStateChanged(true);
    }

    /// <summary>
    /// Activates the keep-awake state for a fixed duration, then auto-deactivates
    /// cleanly on the originating thread.
    /// </summary>
    public void ActivateFor(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be positive.");

        bool changed = false;
        lock (_lock)
        {
            ThrowIfDisposed();
            CancelSessionTimer();

            if (NativeMethods.KeepAwake())
            {
                changed = SetStateLocked(true);
                _sessionTimer = new System.Threading.Timer(
                    callback: _ => OnSessionTimerExpired(),
                    state: null,
                    dueTime: duration,
                    period: Timeout.InfiniteTimeSpan);
            }
        }

        if (changed) RaiseStateChanged(true);
    }

    /// <summary>Deactivates the keep-awake state and restores normal OS power management.</summary>
    public void Deactivate()
    {
        bool changed;
        lock (_lock)
        {
            if (_disposed) return;
            CancelSessionTimer();
            NativeMethods.ReleaseAwake();
            changed = SetStateLocked(false);
        }

        if (changed) RaiseStateChanged(false);
    }

    /// <summary>Atomically toggles between active and inactive states.</summary>
    public void Toggle()
    {
        bool targetState;
        bool changed = false;
        lock (_lock)
        {
            ThrowIfDisposed();
            CancelSessionTimer();

            if (_isAwake)
            {
                NativeMethods.ReleaseAwake();
                targetState = false;
                changed = SetStateLocked(false);
            }
            else
            {
                targetState = true;
                if (NativeMethods.KeepAwake())
                {
                    changed = SetStateLocked(true);
                }
            }
        }

        if (changed) RaiseStateChanged(targetState);
    }

    private void OnSessionTimerExpired()
    {
        // SetThreadExecutionState is per-thread: marshal deactivation back to the UI thread
        // that originally called KeepAwake().
        if (_uiContext is not null)
        {
            _uiContext.Post(_ => Deactivate(), null);
        }
        else
        {
            Deactivate();
        }
    }

    private bool SetStateLocked(bool newState)
    {
        if (_isAwake == newState) return false;
        _isAwake = newState;
        return true;
    }

    private void RaiseStateChanged(bool newState) =>
        StateChanged?.Invoke(this, new AwakeStateChangedEventArgs(newState));

    private void CancelSessionTimer()
    {
        _sessionTimer?.Dispose();
        _sessionTimer = null;
    }

    private void ThrowIfDisposed() =>
        ObjectDisposedException.ThrowIf(_disposed, nameof(AwakeService));

    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed) return;
            _disposed = true;
            CancelSessionTimer();
            NativeMethods.ReleaseAwake();
        }
    }
}
