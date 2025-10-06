using Microsoft.Extensions.Logging;
using ModSharp.DevKit.Abstractions.Managers;
using Sharp.Shared.Enums;
using Sharp.Shared.Managers;
using Sharp.Shared.Objects;
using Sharp.Shared.Types;
using ZLinq;
using ZLogger;

namespace ModSharp.DevKit.Managers;

internal class DevKitCommandManager : IDevKitCommandManager
{
    private readonly IConVarManager _conVarManager;
    private readonly IClientManager _clientManager;
    private readonly ILogger<DevKitCommandManager> _logger;

    private readonly Dictionary<string, ServerCommandInfo> _serverCommands = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ClientCommandInfo> _clientCommands = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ConsoleCommandInfo> _consoleCommands = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, IClientManager.DelegateClientCommand> _clientHandlers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, IClientManager.DelegateClientCommand> _clientListeners = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _aliases = new(StringComparer.OrdinalIgnoreCase);

    public DevKitCommandManager(
        IConVarManager conVarManager,
        IClientManager clientManager,
        ILoggerFactory loggerFactory)
    {
        _conVarManager = conVarManager;
        _clientManager = clientManager;
        _logger = loggerFactory.CreateLogger<DevKitCommandManager>();
    }

    public void Shutdown()
    {
        foreach (var command in _serverCommands.Keys.AsValueEnumerable())
        {
            UnregisterServerCommand(command);
        }

        foreach (var command in _clientCommands.Keys.AsValueEnumerable())
        {
            UnregisterClientCommand(command);
        }

        foreach (var command in _consoleCommands.Keys.AsValueEnumerable())
        {
            UnregisterConsoleCommand(command);
        }

        foreach (var command in _clientListeners.Keys.AsValueEnumerable())
        {
            UnregisterCommandListener(command);
        }

        _aliases.Clear();
    }

    public void RegisterCommand(
        string command,
        CommandTarget target,
        Func<StringCommand, ECommandAction>? serverCallback = null,
        Func<IGameClient, StringCommand, ECommandAction>? clientCallback = null,
        string description = "",
        ConVarFlags flags = ConVarFlags.None,
        bool usePrefix = true)
    {
        if (target.HasFlag(CommandTarget.Server))
        {
            if (serverCallback == null)
            {
                throw new ArgumentNullException(nameof(serverCallback), "Server callback is required when target includes Server");
            }
            RegisterServerCommand(command, serverCallback, description, flags);
        }

        if (target.HasFlag(CommandTarget.Client))
        {
            if (clientCallback == null)
            {
                throw new ArgumentNullException(nameof(clientCallback), "Client callback is required when target includes Client");
            }
            RegisterClientCommand(command, clientCallback, usePrefix);
        }
    }

    public void RegisterServerCommand(
        string command,
        Func<StringCommand, ECommandAction> callback,
        string description = "",
        ConVarFlags flags = ConVarFlags.None)
    {
        if (_serverCommands.ContainsKey(command))
        {
            _logger.ZLogWarning($"Server command {command} is already registered");
            return;
        }

        ECommandAction Handler(StringCommand cmd)
        {
            try
            {
                return callback(cmd);
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error executing server command {command}");
                return ECommandAction.Stopped;
            }
        }

        _conVarManager.CreateServerCommand(command, Handler, description, flags);
        _serverCommands[command] = new ServerCommandInfo(callback, description, flags);
    }

    public void RegisterClientCommand(string command, Func<IGameClient, StringCommand, ECommandAction> callback, bool usePrefix = true)
    {
        if (_clientCommands.ContainsKey(command))
        {
            _logger.ZLogWarning($"Client command {command} is already registered");
            return;
        }

        ECommandAction Handler(IGameClient client, StringCommand cmd)
        {
            try
            {
                // Check for alias
                if (_aliases.TryGetValue(command, out var targetCommand))
                {
                    if (_clientCommands.TryGetValue(targetCommand, out var targetInfo))
                    {
                        return targetInfo.Callback(client, cmd);
                    }
                }

                return callback(client, cmd);
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error executing client command {command} for {client.Name}");
                return ECommandAction.Stopped;
            }
        }

        if (usePrefix)
        {
            _clientManager.InstallCommandCallback(command, Handler);
            _clientHandlers[command] = Handler;
        }
        else
        {
            _clientManager.InstallCommandListener(command, Handler);
            _clientListeners[command] = Handler;
        }

        _clientCommands[command] = new ClientCommandInfo(callback, usePrefix);

        _logger.ZLogDebug($"Registered client command: {command} (UsePrefix: {usePrefix})");
    }

    public void RegisterConsoleCommand(
        string command,
        Func<IGameClient?, StringCommand, ECommandAction> callback,
        string description = "",
        ConVarFlags flags = ConVarFlags.None)
    {
        if (_consoleCommands.ContainsKey(command))
        {
            _logger.ZLogWarning($"Console command {command} is already registered");
            return;
        }

        ECommandAction Handler(IGameClient? client, StringCommand cmd)
        {
            try
            {
                return callback(client, cmd);
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error executing console command {command}");
                return ECommandAction.Stopped;
            }
        }

        _conVarManager.CreateConsoleCommand(command, Handler, description, flags);
        _consoleCommands[command] = new ConsoleCommandInfo(callback, description, flags);
    }

    public void RegisterCommandListener(string command, Func<IGameClient, StringCommand, ECommandAction> callback)
    {
        if (_clientListeners.ContainsKey(command))
        {
            _logger.ZLogWarning($"Command listener {command} is already registered");
            return;
        }

        ECommandAction Handler(IGameClient client, StringCommand cmd)
        {
            try
            {
                return callback(client, cmd);
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error executing command listener {command} for {client.Name}");
                return ECommandAction.Stopped;
            }
        }

        _clientManager.InstallCommandListener(command, Handler);
        _clientListeners[command] = Handler;
    }

    public void UnregisterServerCommand(string command)
    {
        if (_serverCommands.Remove(command))
        {
            _conVarManager.ReleaseCommand(command);
        }
    }

    public void UnregisterClientCommand(string command)
    {
        if (_clientCommands.Remove(command, out var info))
        {
            if (info.UsePrefix)
            {
                if (_clientHandlers.Remove(command, out var handler))
                {
                    _clientManager.RemoveCommandCallback(command, handler);
                }
            }
            else
            {
                if (_clientListeners.Remove(command, out var listener))
                {
                    _clientManager.RemoveCommandListener(command, listener);
                }
            }
        }
    }

    public void UnregisterConsoleCommand(string command)
    {
        if (_consoleCommands.Remove(command))
        {
            _conVarManager.ReleaseCommand(command);
        }
    }

    public void UnregisterCommandListener(string command)
    {
        if (_clientListeners.Remove(command, out var listener))
        {
            _clientManager.RemoveCommandListener(command, listener);
        }
    }

    public void RegisterCommandAlias(string alias, string targetCommand)
    {
        if (_aliases.ContainsKey(alias))
        {
            _logger.ZLogWarning($"Command alias {alias} is already registered");
            return;
        }

        _aliases[alias] = targetCommand;

        // Register the alias as a client command that redirects to the target
        if (_clientCommands.ContainsKey(targetCommand))
        {
            RegisterClientCommand(alias, (client, cmd) =>
            {
                if (_clientCommands.TryGetValue(targetCommand, out var info))
                {
                    return info.Callback(client, cmd);
                }
                return ECommandAction.Skipped;
            });
        }
    }

    public bool IsCommandRegistered(string command)
    {
        return _serverCommands.ContainsKey(command) || _clientCommands.ContainsKey(command);
    }

    private record ServerCommandInfo(
        Func<StringCommand, ECommandAction> Callback,
        string Description,
        ConVarFlags Flags);

    private record ClientCommandInfo(Func<IGameClient, StringCommand, ECommandAction> Callback, bool UsePrefix = true);

    private record ConsoleCommandInfo(
        Func<IGameClient?, StringCommand, ECommandAction> Callback,
        string Description,
        ConVarFlags Flags);
}