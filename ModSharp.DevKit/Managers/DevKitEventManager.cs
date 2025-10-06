using Microsoft.Extensions.Logging;
using ModSharp.DevKit.Abstractions.Managers;
using Sharp.Shared.Enums;
using Sharp.Shared.Listeners;
using Sharp.Shared.Managers;
using Sharp.Shared.Objects;
using Sharp.Shared.Types;
using ZLinq;
using ZLogger;

namespace ModSharp.DevKit.Managers;

internal class DevKitEventManager : IDevKitEventManager, IEventListener
{
    private readonly IEventManager _eventManager;
    private readonly ILogger<DevKitEventManager> _logger;

    private readonly Dictionary<string, List<EventHookInfo>> _hooks = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<EventListenerInfo>> _listeners = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _registeredEvents = new(StringComparer.OrdinalIgnoreCase);

    public DevKitEventManager(IEventManager eventManager, ILoggerFactory loggerFactory)
    {
        _eventManager = eventManager;
        _logger = loggerFactory.CreateLogger<DevKitEventManager>();
    }

    public void Initialize()
    {
        _eventManager.InstallEventListener(this);
    }

    public void Shutdown()
    {
        _eventManager.RemoveEventListener(this);
        _hooks.Clear();
        _listeners.Clear();
        _registeredEvents.Clear();
    }

    int IEventListener.ListenerVersion => IEventListener.ApiVersion;
    int IEventListener.ListenerPriority => int.MaxValue - 1000;

    public bool HookFireEvent(IGameEvent e, ref bool serverOnly)
    {
        var eventName = e.Name;

        if (!_hooks.TryGetValue(eventName, out var callbacks))
        {
            return true;
        }

        var result = EHookAction.Ignored;

        foreach (var info in callbacks.AsValueEnumerable().OrderByDescending(x => x.Priority))
        {
            try
            {
                var hookResult = info.Callback(e);

                if (hookResult.Action > result)
                {
                    result = hookResult.Action;
                }

                if (hookResult.ReturnValue is bool value && value == false)
                {
                    serverOnly = false;
                }
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error in event hook callback for {eventName}");
            }
        }

        return result != EHookAction.SkipCallReturnOverride;
    }

    public void FireGameEvent(IGameEvent e)
    {
        var eventName = e.Name;

        if (!_listeners.TryGetValue(eventName, out var callbacks))
        {
            return;
        }

        foreach (var info in callbacks.AsValueEnumerable().OrderByDescending(x => x.Priority))
        {
            try
            {
                info.Callback(e);
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error in event listener callback for {eventName}");
            }
        }
    }

    public void HookEvent(string eventName, Func<IGameEvent, HookReturnValue<bool>> callback, int priority = 0)
    {
        EnsureEventRegistered(eventName);

        if (!_hooks.ContainsKey(eventName))
        {
            _hooks[eventName] = new List<EventHookInfo>();
        }

        _hooks[eventName].Add(new EventHookInfo(callback, priority));
    }

    public void ListenEvent(string eventName, Action<IGameEvent> callback, int priority = 0)
    {
        EnsureEventRegistered(eventName);

        if (!_listeners.ContainsKey(eventName))
        {
            _listeners[eventName] = new List<EventListenerInfo>();
        }

        _listeners[eventName].Add(new EventListenerInfo(callback, priority));
    }

    public void UnhookEvent(string eventName, Func<IGameEvent, HookReturnValue<bool>> callback)
    {
        if (_hooks.TryGetValue(eventName, out var callbacks))
        {
            callbacks.RemoveAll(x => x.Callback.Equals(callback));
        }
    }

    public void UnlistenEvent(string eventName, Action<IGameEvent> callback)
    {
        if (_listeners.TryGetValue(eventName, out var callbacks))
        {
            callbacks.RemoveAll(x => x.Callback.Equals(callback));
        }
    }

    public void HookEvent<T>(Func<T, HookReturnValue<bool>> callback, int priority = 0) where T : class, IGameEvent
    {
        var eventName = GetEventName<T>();
        HookEvent(eventName, e => callback((T)e), priority);
    }

    public void ListenEvent<T>(Action<T> callback, int priority = 0) where T : class, IGameEvent
    {
        var eventName = GetEventName<T>();
        ListenEvent(eventName, e => callback((T)e), priority);
    }

    public void UnhookEvent<T>(Func<T, HookReturnValue<bool>> callback) where T : class, IGameEvent
    {
        var eventName = GetEventName<T>();
        UnhookEvent(eventName, e => callback((T)e));
    }

    public void UnlistenEvent<T>(Action<T> callback) where T : class, IGameEvent
    {
        var eventName = GetEventName<T>();
        UnlistenEvent(eventName, e => callback((T)e));
    }

    public void HookEventPrePost(string eventName,
        Func<IGameEvent, HookReturnValue<bool>>? preCallback,
        Action<IGameEvent>? postCallback,
        int priority = 0)
    {
        if (preCallback is not null)
        {
            HookEvent(eventName, preCallback, priority);
        }

        if (postCallback is not null)
        {
            ListenEvent(eventName, postCallback, priority);
        }
    }

    public void HookEventPrePost<T>(
        Func<T, HookReturnValue<bool>>? preCallback,
        Action<T>? postCallback,
        int priority = 0) where T : class, IGameEvent
    {
        var eventName = GetEventName<T>();

        if (preCallback is not null)
        {
            HookEvent(eventName, e => preCallback((T)e), priority);
        }

        if (postCallback is not null)
        {
            ListenEvent(eventName, e => postCallback((T)e), priority);
        }
    }

    private void EnsureEventRegistered(string eventName)
    {
        if (_registeredEvents.Add(eventName))
        {
            _eventManager.HookEvent(eventName);
        }
    }

    private static string GetEventName<T>() where T : class, IGameEvent
    {
        const string EventPrefix = "IEvent";
        var typeName = typeof(T).Name;
        
        if (typeName.StartsWith(EventPrefix))
        {
            typeName = typeName.Substring(EventPrefix.Length);
        }

        // Convert PascalCase to snake_case
        return typeName.AsValueEnumerable()
            .Select((x, i) => i > 0 && char.IsUpper(x) ? "_" + x : x.ToString())
            .JoinToString("")
            .ToLower();
    }

    private record EventHookInfo(Func<IGameEvent, HookReturnValue<bool>> Callback, int Priority);
    private record EventListenerInfo(Action<IGameEvent> Callback, int Priority);
}