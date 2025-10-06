using Sharp.Shared.Enums;
using Sharp.Shared.Objects;

namespace ModSharp.DevKit.Abstractions.Managers;

/// <summary>
/// Chat command visibility mode
/// </summary>
[Flags]
public enum ChatCommandVisibility
{
    /// <summary>
    /// Public only (displayed in chat)
    /// </summary>
    PublicOnly = 1 << 0,
    
    /// <summary>
    /// Silent only (not displayed in chat)
    /// </summary>
    SilentOnly = 1 << 1,
    
    /// <summary>
    /// Both (default)
    /// </summary>
    Both = PublicOnly | SilentOnly
}

/// <summary>
/// Chat management manager
/// </summary>
public interface IDevKitChatManager
{
    /// <summary>
    /// Register chat listener
    /// </summary>
    void RegisterChatListener(Func<IGameClient, bool, bool, string, string, ECommandAction> callback, int priority = 0);

    /// <summary>
    /// Unregister chat listener
    /// </summary>
    void UnregisterChatListener(Func<IGameClient, bool, bool, string, string, ECommandAction> callback);

    /// <summary>
    /// Register silent trigger prefix
    /// </summary>
    void RegisterSilentTrigger(string prefix, Func<IGameClient, bool, string, string, ECommandAction> callback, int priority = 0);

    /// <summary>
    /// Unregister silent trigger prefix
    /// </summary>
    void UnregisterSilentTrigger(string prefix);

    /// <summary>
    /// Register multiple silent trigger prefixes at once
    /// </summary>
    void RegisterSilentTriggers(string[] prefixes, Func<IGameClient, bool, string, string, ECommandAction> callback, int priority = 0);

    /// <summary>
    /// Register chat command (unified method)
    /// </summary>
    /// <param name="trigger">Trigger string (prefix or regular word)</param>
    /// <param name="callback">Callback function</param>
    /// <param name="visibility">Visibility mode (Public/Silent/Both)</param>
    /// <param name="isPrefix">Treat as prefix (false = regular word trigger)</param>
    /// <param name="priority">Priority</param>
    void RegisterChatCommand(
        string trigger,
        Func<IGameClient, bool, string, string, ECommandAction> callback,
        ChatCommandVisibility visibility = ChatCommandVisibility.Both,
        bool isPrefix = true,
        int priority = 0);

    /// <summary>
    /// Register same command with multiple triggers
    /// </summary>
    void RegisterChatCommands(
        string[] triggers,
        Func<IGameClient, bool, string, string, ECommandAction> callback,
        ChatCommandVisibility visibility = ChatCommandVisibility.Both,
        bool isPrefix = true,
        int priority = 0);

    /// <summary>
    /// Unregister chat command
    /// </summary>
    void UnregisterChatCommand(string trigger);

    /// <summary>
    /// Register regular word trigger (no prefix)
    /// </summary>
    void RegisterWordTrigger(
        string word,
        Func<IGameClient, bool, string, string, ECommandAction> callback,
        ChatCommandVisibility visibility = ChatCommandVisibility.Both,
        int priority = 0);
}