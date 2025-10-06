using Microsoft.Extensions.Logging;
using ModSharp.DevKit.Abstractions.Managers;

namespace ModSharp.DevKit.Abstractions;

/// <summary>
/// ModSharp DevKit shared interface
/// </summary>
public interface IModSharpDevKit
{
    /// <summary>
    /// Interface identifier
    /// </summary>
    static string Identity => typeof(IModSharpDevKit).FullName ?? nameof(IModSharpDevKit);

    /// <summary>
    /// Get event management manager
    /// </summary>
    IDevKitEventManager GetEventManager();

    /// <summary>
    /// Get command management manager
    /// </summary>
    IDevKitCommandManager GetCommandManager();

    /// <summary>
    /// Get chat management manager
    /// </summary>
    IDevKitChatManager GetChatManager();

    /// <summary>
    /// Get timer management manager
    /// </summary>
    IDevKitTimerManager GetTimerManager();

    /// <summary>
    /// Get player cache management manager
    /// </summary>
    IDevKitPlayerCacheManager GetPlayerCacheManager();

    /// <summary>
    /// Get hook management manager
    /// </summary>
    IDevKitHookManager GetHookManager();

    /// <summary>
    /// Get logger factory configured with ZLogger for high-performance logging
    /// </summary>
    ILoggerFactory GetLoggerFactory();
}