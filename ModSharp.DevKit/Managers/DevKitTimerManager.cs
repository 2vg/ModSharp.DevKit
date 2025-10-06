using Microsoft.Extensions.Logging;
using ModSharp.DevKit.Abstractions.Managers;
using Sharp.Shared;
using Sharp.Shared.Enums;
using ZLogger;

namespace ModSharp.DevKit.Managers;

internal class DevKitTimerManager : IDevKitTimerManager
{
    private readonly IModSharp _modSharp;
    private readonly ILogger<DevKitTimerManager> _logger;

    private readonly Dictionary<Guid, TimerInfo> _timers = new();

    public DevKitTimerManager(IModSharp modSharp, ILoggerFactory loggerFactory)
    {
        _modSharp = modSharp;
        _logger = loggerFactory.CreateLogger<DevKitTimerManager>();
    }

    public void Shutdown()
    {
        foreach (var timer in _timers.Values.ToArray())
        {
            StopTimer(timer.Id);
        }
        _timers.Clear();
    }

    public Guid CreateTimer(double interval, Action callback, GameTimerFlags flags = GameTimerFlags.None)
    {
        var timerId = _modSharp.PushTimer(() =>
        {
            try
            {
                callback();
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error in timer callback");
            }
        }, interval, flags);

        _timers[timerId] = new TimerInfo(timerId, interval, flags, _modSharp.EngineTime());

        return timerId;
    }

    public Guid CreateTimer(double interval, Func<TimerAction> callback, GameTimerFlags flags = GameTimerFlags.None)
    {
        var timerId = _modSharp.PushTimer(() =>
        {
            try
            {
                return callback();
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error in timer callback");
                return TimerAction.Stop;
            }
        }, interval, flags);

        _timers[timerId] = new TimerInfo(timerId, interval, flags, _modSharp.EngineTime());

        return timerId;
    }

    public Guid CreateDelayTimer(double delay, Action callback)
    {
        return CreateTimer(delay, callback, GameTimerFlags.None);
    }

    public Guid CreateRepeatTimer(double interval, Action callback, bool stopOnMapEnd = true, bool stopOnRoundEnd = false)
    {
        var flags = GameTimerFlags.Repeatable;

        if (stopOnMapEnd)
        {
            flags |= GameTimerFlags.StopOnMapEnd;
        }

        if (stopOnRoundEnd)
        {
            flags |= GameTimerFlags.StopOnRoundEnd;
        }

        return CreateTimer(interval, callback, flags);
    }

    public void StopTimer(Guid timerId)
    {
        if (_timers.Remove(timerId))
        {
            _modSharp.StopTimer(timerId);
        }
    }

    public bool IsTimerValid(Guid timerId)
    {
        return _timers.ContainsKey(timerId) && _modSharp.IsValidTimer(timerId);
    }

    public void StopAllTimers()
    {
        foreach (var timer in _timers.Values.ToArray())
        {
            StopTimer(timer.Id);
        }
    }

    public double GetTimerRemaining(Guid timerId)
    {
        if (!_timers.TryGetValue(timerId, out var info))
        {
            return 0;
        }

        var elapsed = _modSharp.EngineTime() - info.StartTime;
        var remaining = info.Interval - (elapsed % info.Interval);

        return remaining > 0 ? remaining : 0;
    }

    private record TimerInfo(Guid Id, double Interval, GameTimerFlags Flags, double StartTime);
}