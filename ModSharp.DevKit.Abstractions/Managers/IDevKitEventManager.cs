using Sharp.Shared.Enums;
using Sharp.Shared.Objects;
using Sharp.Shared.Types;

namespace ModSharp.DevKit.Abstractions.Managers;

/// <summary>
/// Event management manager
/// </summary>
public interface IDevKitEventManager
{
    /// <summary>
    /// Hook event and register processing (Pre: executes before event fires, can block)
    /// </summary>
    /// <param name="eventName">Event name (e.g., "player_death", "round_start")</param>
    /// <param name="callback">Callback function</param>
    /// <param name="priority">Priority (higher executes first)</param>
    void HookEvent(string eventName, Func<IGameEvent, HookReturnValue<bool>> callback, int priority = 0);

    /// <summary>
    /// Listen to event (Post: executes after event fires, cannot block)
    /// </summary>
    /// <param name="eventName">Event name (e.g., "player_death", "round_start")</param>
    /// <param name="callback">Callback function</param>
    /// <param name="priority">Priority (higher executes first)</param>
    void ListenEvent(string eventName, Action<IGameEvent> callback, int priority = 0);

    /// <summary>
    /// Unhook event
    /// </summary>
    void UnhookEvent(string eventName, Func<IGameEvent, HookReturnValue<bool>> callback);

    /// <summary>
    /// Unlisten event
    /// </summary>
    void UnlistenEvent(string eventName, Action<IGameEvent> callback);

    /// <summary>
    /// Hook typed event (Pre: executes before event fires, can block)
    /// </summary>
    void HookEvent<T>(Func<T, HookReturnValue<bool>> callback, int priority = 0) where T : class, IGameEvent;

    /// <summary>
    /// Listen to typed event (Post: executes after event fires, cannot block)
    /// </summary>
    void ListenEvent<T>(Action<T> callback, int priority = 0) where T : class, IGameEvent;

    /// <summary>
    /// Unhook typed event
    /// </summary>
    void UnhookEvent<T>(Func<T, HookReturnValue<bool>> callback) where T : class, IGameEvent;

    /// <summary>
    /// Unlisten typed event
    /// </summary>
    void UnlistenEvent<T>(Action<T> callback) where T : class, IGameEvent;

    /// <summary>
    /// Register both Pre (hook) and Post (listen) for event simultaneously
    /// </summary>
    /// <param name="eventName">Event name</param>
    /// <param name="preCallback">Pre processing (before event fires, can block)</param>
    /// <param name="postCallback">Post processing (after event fires, cannot block)</param>
    /// <param name="priority">Priority (higher executes first)</param>
    void HookEventPrePost(string eventName,
        Func<IGameEvent, HookReturnValue<bool>>? preCallback,
        Action<IGameEvent>? postCallback,
        int priority = 0);

    /// <summary>
    /// Register both Pre (hook) and Post (listen) for typed event simultaneously
    /// </summary>
    /// <param name="preCallback">Pre processing (before event fires, can block)</param>
    /// <param name="postCallback">Post processing (after event fires, cannot block)</param>
    /// <param name="priority">Priority (higher executes first)</param>
    void HookEventPrePost<T>(
        Func<T, HookReturnValue<bool>>? preCallback,
        Action<T>? postCallback,
        int priority = 0) where T : class, IGameEvent;
}