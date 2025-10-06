using Sharp.Shared.Enums;

namespace ModSharp.DevKit.Abstractions.Managers;

/// <summary>
/// Timer management manager
/// </summary>
public interface IDevKitTimerManager
{
    /// <summary>
    /// Create a timer
    /// </summary>
    Guid CreateTimer(double interval, Action callback, GameTimerFlags flags = GameTimerFlags.None);

    /// <summary>
    /// Create a timer (control timer continuation via return value)
    /// </summary>
    Guid CreateTimer(double interval, Func<TimerAction> callback, GameTimerFlags flags = GameTimerFlags.None);

    /// <summary>
    /// Create a delay timer (execute once only)
    /// </summary>
    Guid CreateDelayTimer(double delay, Action callback);

    /// <summary>
    /// Create a repeat timer
    /// </summary>
    Guid CreateRepeatTimer(double interval, Action callback, bool stopOnMapEnd = true, bool stopOnRoundEnd = false);

    /// <summary>
    /// Stop a timer
    /// </summary>
    void StopTimer(Guid timerId);

    /// <summary>
    /// Check if timer is valid
    /// </summary>
    bool IsTimerValid(Guid timerId);

    /// <summary>
    /// Stop all timers
    /// </summary>
    void StopAllTimers();

    /// <summary>
    /// Get remaining time of timer (in seconds)
    /// </summary>
    double GetTimerRemaining(Guid timerId);
}