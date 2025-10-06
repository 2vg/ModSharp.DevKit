using Sharp.Shared.Enums;
using Sharp.Shared.Objects;
using Sharp.Shared.Types;

namespace ModSharp.DevKit.Abstractions.Managers;

/// <summary>
/// Command registration target
/// </summary>
[Flags]
public enum CommandTarget
{
    /// <summary>
    /// Server command
    /// </summary>
    Server = 1 << 0,
    
    /// <summary>
    /// Client command
    /// </summary>
    Client = 1 << 1,
    
    /// <summary>
    /// Both (server and client)
    /// </summary>
    Both = Server | Client
}

/// <summary>
/// Command management manager
/// </summary>
public interface IDevKitCommandManager
{
    /// <summary>
    /// Register command (unified method)
    /// </summary>
    void RegisterCommand(
        string command,
        CommandTarget target,
        Func<StringCommand, ECommandAction>? serverCallback = null,
        Func<IGameClient, StringCommand, ECommandAction>? clientCallback = null,
        string description = "",
        ConVarFlags flags = ConVarFlags.None,
        bool usePrefix = true);

    /// <summary>
    /// Register server command
    /// </summary>
    void RegisterServerCommand(string command, Func<StringCommand, ECommandAction> callback, string description = "", ConVarFlags flags = ConVarFlags.None);

    /// <summary>
    /// Register client command (Virtual Command)
    /// </summary>
    void RegisterClientCommand(string command, Func<IGameClient, StringCommand, ECommandAction> callback, bool usePrefix = true);

    /// <summary>
    /// Register console command (executable by both client and server, no prefix)
    /// </summary>
    void RegisterConsoleCommand(string command, Func<IGameClient?, StringCommand, ECommandAction> callback, string description = "", ConVarFlags flags = ConVarFlags.None);

    /// <summary>
    /// Register ConCommand Listener (for hooking existing commands)
    /// </summary>
    void RegisterCommandListener(string command, Func<IGameClient, StringCommand, ECommandAction> callback);

    /// <summary>
    /// Unregister server command
    /// </summary>
    void UnregisterServerCommand(string command);

    /// <summary>
    /// Unregister client command
    /// </summary>
    void UnregisterClientCommand(string command);

    /// <summary>
    /// Unregister console command
    /// </summary>
    void UnregisterConsoleCommand(string command);

    /// <summary>
    /// Unregister ConCommand Listener
    /// </summary>
    void UnregisterCommandListener(string command);

    /// <summary>
    /// Register command alias
    /// </summary>
    void RegisterCommandAlias(string alias, string targetCommand);

    /// <summary>
    /// Check if command is registered
    /// </summary>
    bool IsCommandRegistered(string command);
}