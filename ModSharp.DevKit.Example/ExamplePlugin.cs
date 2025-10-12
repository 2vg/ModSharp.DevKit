using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ModSharp.DevKit.Abstractions;
using ModSharp.DevKit.Abstractions.Managers;
using Sharp.Extensions.GameEventManager;
using Sharp.Shared;
using Sharp.Shared.Enums;
using Sharp.Shared.GameEvents;
using Sharp.Shared.Listeners;
using Sharp.Shared.Managers;
using Sharp.Shared.Objects;
using Sharp.Shared.Types;

namespace ModSharp.DevKit.Example;

/// <summary>
/// Sample plugin demonstrating ModSharp DevKit usage examples
/// </summary>
public sealed class ExamplePlugin : IModSharpModule
{
    public string DisplayName => "DevKit Example Plugin";
    public string DisplayAuthor => "ModSharp Team";

    private readonly ILogger<ExamplePlugin> _logger;
    private readonly ISharedSystem _sharedSystem;

    private IGameEventManager? _eventManager;
    private IDevKitCommandManager? _commandManager;
    private IDevKitChatManager? _chatManager;
    private IDevKitTimerManager? _timerManager;
    private IDevKitPlayerCacheManager? _playerCache;
    
    // Custom player data management
    private readonly Dictionary<ulong, PlayerData> _playerDataStore = new();

    public ExamplePlugin(
        ISharedSystem sharedSystem,
        string? dllPath,
        string? sharpPath,
        Version? version,
        IConfiguration? coreConfiguration,
        bool hotReload)
    {
        _sharedSystem = sharedSystem;
        _logger = sharedSystem.GetLoggerFactory().CreateLogger<ExamplePlugin>();
    }

    public bool Init()
    {
        _logger.LogInformation("Initializing Example Plugin");
        return true;
    }

    public void PostInit()
    {
        _logger.LogInformation("Example Plugin PostInit");
    }

    public void Shutdown()
    {
        _logger.LogInformation("Shutting down Example Plugin");
    }

    public void OnAllModulesLoaded()
    {
        _logger.LogInformation("All modules loaded, initializing ModSharp DevKit integration...");
        _logger.LogInformation("Looking for interface with identity: {Identity}", IModSharpDevKit.Identity);

        try
        {
            if (_sharedSystem.GetSharpModuleManager().GetOptionalSharpModuleInterface<IModSharpDevKit>(IModSharpDevKit.Identity) is not { } devKit)
            {
                _logger.LogError("Couldn't found shared interface {s}", IModSharpDevKit.Identity);

                return;
            }

            if (devKit?.Instance is null)
            {
                _logger.LogError("ModSharp DevKit is not available!");
                return;
            }

            _logger.LogInformation("ModSharp DevKit found! Setting up examples...");

            // Get GameEventManager from Sharp.Extensions
            var eventManagerInterface = _sharedSystem.GetSharpModuleManager().GetOptionalSharpModuleInterface<IGameEventManager>("Sharp.Extensions.GameEventManager.IGameEventManager");
            _eventManager = eventManagerInterface?.Instance;

            // Get each manager
            _commandManager = devKit.Instance.GetCommandManager();
            _chatManager = devKit.Instance.GetChatManager();
            _timerManager = devKit.Instance.GetTimerManager();
            _playerCache = devKit.Instance.GetPlayerCacheManager();

            // Setup client listener for custom data management
            _sharedSystem.GetClientManager().InstallClientListener(new ExampleClientListener(this));

            SetupExamples();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize ModSharp DevKit integration");
        }
    }

    private void SetupExamples()
    {
        // Event management examples
        SetupEventExamples();

        // Command management examples
        SetupCommandExamples();

        // Chat management examples
        SetupChatExamples();

        // Timer management examples
        SetupTimerExamples();

        // Player cache examples
        SetupPlayerCacheExamples();
    }

    private void SetupEventExamples()
    {
        if (_eventManager is null) return;

        // Listen to event
        _eventManager.ListenEvent("player_death", e =>
        {
            var victim = e.GetPlayerController("userid")?.PlayerName ?? "Unknown";
            var attacker = e.GetPlayerController("attacker")?.PlayerName ?? "World";
            _logger.LogInformation("{Victim} was killed by {Attacker}", victim, attacker);
        });

        // Hook event (can be blocked)
        _eventManager.HookEvent("player_say", (e, ref serverOnly) =>
        {
            var text = e.GetString("text");
            if (text.Contains("blocked"))
            {
                _logger.LogInformation("Blocked message: {Text}", text);
                return new HookReturnValue<bool>(EHookAction.SkipCallReturnOverride);
            }
            return new HookReturnValue<bool>(EHookAction.Ignored);
        });

        _logger.LogInformation("Event examples setup complete");
    }

    private void SetupCommandExamples()
    {
        if (_commandManager is null) return;

        // Register server command
        _commandManager.RegisterServerCommand("devkit_test", cmd =>
        {
            _logger.LogInformation("DevKit test command executed!");
            return ECommandAction.Stopped;
        }, "Test command for DevKit", ConVarFlags.Release);

        // Register client command
        _commandManager.RegisterClientCommand("hello", (client, cmd) =>
        {
            var name = cmd.ArgCount > 0 ? cmd.GetArg(1) : client.Name;
            _sharedSystem.GetModSharp().PrintChannelFilter(
                HudPrintChannel.Chat,
                $"Hello, {name}!",
                new RecipientFilter(client.Slot));
            return ECommandAction.Stopped;
        });

        // Register command alias
        _commandManager.RegisterCommandAlias("hi", "hello");

        _logger.LogInformation("Command examples setup complete");
    }

    private void SetupChatExamples()
    {
        if (_chatManager is null) return;

        // Register silent trigger (always hidden)
        // Messages starting with "/" are never displayed in chat
        _chatManager.RegisterSilentTriggers(new[] { "/" }, (client, teamOnly, commandName, message) =>
        {
            // Remove prefix to get command
            var command = message.Substring(1).Trim();
            var parts = command.Split(' ', 2);
            var cmd = parts[0].ToLower();
            var args = parts.Length > 1 ? parts[1] : string.Empty;

            _logger.LogInformation("Silent command from {Name}: {Command}", client.Name, cmd);

            switch (cmd)
            {
                case "help":
                    _sharedSystem.GetModSharp().PrintChannelFilter(
                        HudPrintChannel.Chat,
                        "Available commands: /help, /info, /stats",
                        new RecipientFilter(client.Slot));
                    return ECommandAction.Stopped;

                case "info":
                    _sharedSystem.GetModSharp().PrintChannelFilter(
                        HudPrintChannel.Chat,
                        $"Server Info - Player: {client.Name}",
                        new RecipientFilter(client.Slot));
                    return ECommandAction.Stopped;

                case "stats":
                    if (_playerCache is not null)
                    {
                        var cache = _playerCache.GetPlayerCache(client);
                        if (cache is not null && _playerDataStore.TryGetValue(cache.SteamId, out var data))
                        {
                            _sharedSystem.GetModSharp().PrintChannelFilter(
                                HudPrintChannel.Chat,
                                $"Your stats - Kills: {data.KillCount}, Deaths: {data.DeathCount}",
                                new RecipientFilter(client.Slot));
                        }
                    }
                    return ECommandAction.Stopped;

                default:
                    // Always hide unknown commands
                    return ECommandAction.Stopped;
            }
        });

        // Regular chat listener (display control for messages starting with "!")
        _chatManager.RegisterChatListener((client, teamOnly, isCommand, commandName, message) =>
        {
            // Process only if starts with "!"
            if (!message.StartsWith("!"))
                return ECommandAction.Skipped;

            var command = message.Substring(1).Trim().ToLower();
            
            _logger.LogInformation("Public command from {Name}: {Command}", client.Name, command);

            switch (command)
            {
                case "time":
                    // This command is displayed in chat
                    _sharedSystem.GetModSharp().PrintChannelFilter(
                        HudPrintChannel.Chat,
                        $"Server time: {DateTime.Now:HH:mm:ss}",
                        new RecipientFilter(client.Slot));
                    return ECommandAction.Skipped; // Display in chat

                case "silent":
                    // This command is hidden from chat
                    _sharedSystem.GetModSharp().PrintChannelFilter(
                        HudPrintChannel.Chat,
                        "This is a silent response",
                        new RecipientFilter(client.Slot));
                    return ECommandAction.Stopped; // Hide from chat

                default:
                    return ECommandAction.Skipped;
            }
        }, priority: 50);

        // Register chat listener (monitor all chat messages)
        _chatManager.RegisterChatListener((client, teamOnly, isCommand, commandName, message) =>
        {
            // Log messages containing specific words
            if (message.Contains("admin", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Player {Name} mentioned 'admin' in chat: {Message}",
                    client.Name, message);
            }

            // Let chat message pass through
            return ECommandAction.Skipped;
        });

        // Example of blocking specific words
        _chatManager.RegisterChatListener((client, teamOnly, isCommand, commandName, message) =>
        {
            var blockedWords = new[] { "badword1", "badword2" };
            foreach (var word in blockedWords)
            {
                if (message.Contains(word, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Blocked message from {Name}: {Message}", client.Name, message);
                    _sharedSystem.GetModSharp().PrintChannelFilter(
                        HudPrintChannel.Chat,
                        "Your message contains blocked words.",
                        new RecipientFilter(client.Slot));
                    return ECommandAction.Stopped;
                }
            }
            return ECommandAction.Skipped;
        }, priority: 100); // Execute with high priority

        _logger.LogInformation("Chat examples setup complete");
    }

    private void SetupTimerExamples()
    {
        if (_timerManager is null) return;

        // Delay timer
        _timerManager.CreateDelayTimer(5.0, () =>
        {
            _logger.LogInformation("Delayed timer executed after 5 seconds!");
        });

        // Repeat timer
        var repeatTimer = _timerManager.CreateRepeatTimer(10.0, () =>
        {
            _logger.LogInformation("Repeat timer tick!");
        }, stopOnMapEnd: true);

        // Conditional timer
        var count = 0;
        _timerManager.CreateTimer(2.0, () =>
        {
            count++;
            _logger.LogInformation("Conditional timer tick {Count}", count);
            return count < 5 ? TimerAction.Continue : TimerAction.Stop;
        }, GameTimerFlags.Repeatable);

        _logger.LogInformation("Timer examples setup complete");
    }

    private void SetupPlayerCacheExamples()
    {
        if (_playerCache is null || _eventManager is null) return;

        // Initialize data on player spawn
        _eventManager.ListenEvent("player_spawn", e =>
        {
            var controller = e.GetPlayerController("userid");
            if (controller is null) return;

            var cache = _playerCache.GetPlayerCache(controller);
            if (cache is null) return;

            // Get or create player data using custom data store
            if (!_playerDataStore.TryGetValue(cache.SteamId, out var data))
            {
                data = new PlayerData
                {
                    ConnectTime = DateTime.Now,
                    KillCount = 0,
                    DeathCount = 0
                };
                _playerDataStore[cache.SteamId] = data;
                
                _logger.LogInformation("Player {Name} spawned, data initialized", controller.PlayerName);
            }
        });

        // Update data on kill
        _eventManager.ListenEvent("player_death", e =>
        {
            var killerController = e.GetPlayerController("attacker");
            if (killerController is not null)
            {
                var killerCache = _playerCache.GetPlayerCache(killerController);
                if (killerCache is not null && _playerDataStore.TryGetValue(killerCache.SteamId, out var killerData))
                {
                    killerData.KillCount++;
                    
                    _logger.LogInformation("Player {Name} kills: {Kills}, deaths: {Deaths}",
                        killerController.PlayerName,
                        killerData.KillCount,
                        killerData.DeathCount);
                }
            }

            var victimController = e.GetPlayerController("userid");
            if (victimController is not null)
            {
                var victimCache = _playerCache.GetPlayerCache(victimController);
                if (victimCache is not null && _playerDataStore.TryGetValue(victimCache.SteamId, out var victimData))
                {
                    victimData.DeathCount++;
                    
                    _logger.LogInformation("Player {Name} kills: {Kills}, deaths: {Deaths}",
                        victimController.PlayerName,
                        victimData.KillCount,
                        victimData.DeathCount);
                }
            }
        });

        // Example of team change processing (check if player is placed in server)
        _eventManager.ListenEvent("player_team", e =>
        {
            var controller = e.GetPlayerController("userid");
            if (controller is null) return;

            // Check if player is placed in server
            if (_playerCache.IsPlayerInServer(controller))
            {
                var cache = _playerCache.GetPlayerCache(controller);
                if (cache is not null && _playerDataStore.TryGetValue(cache.SteamId, out var data))
                {
                    var playTime = DateTime.Now - data.ConnectTime;
                    _logger.LogInformation("Player {Name} changed team. Play time: {Time}, K/D: {Kills}/{Deaths}",
                        controller.PlayerName,
                        playTime,
                        data.KillCount,
                        data.DeathCount);
                }
            }
        });

        _logger.LogInformation("Player cache examples setup complete");
    }
    
    // Custom client listener for managing player data lifecycle
    private class ExampleClientListener : IClientListener
    {
        private readonly ExamplePlugin _plugin;
        
        public ExampleClientListener(ExamplePlugin plugin)
        {
            _plugin = plugin;
        }
        
        int IClientListener.ListenerVersion => IClientListener.ApiVersion;
        int IClientListener.ListenerPriority => 0;
        
        public void OnClientConnected(IGameClient client)
        {
            _plugin._logger.LogInformation("Client connected: {Name} (SteamID: {SteamId})",
                client.Name, client.SteamId);
        }
        
        public void OnClientPutInServer(IGameClient client)
        {
            _plugin._logger.LogInformation("Client put in server: {Name}", client.Name);
        }
        
        public void OnClientDisconnected(IGameClient client, NetworkDisconnectionReason reason)
        {
            // Clean up custom player data when player disconnects
            _plugin._playerDataStore.Remove(client.SteamId);
            _plugin._logger.LogInformation("Client disconnected: {Name}, data cleaned up", client.Name);
        }
    }

    // Example player data
    private class PlayerData
    {
        public DateTime ConnectTime { get; set; }
        public int KillCount { get; set; }
        public int DeathCount { get; set; }
    }
}