# ModSharp DevKit

ModSharp DevKit is a library module designed to simplify ModSharp plugin development.

## Documentation

WIP

<!--
- **📚 [Getting Started Guide](docs/GettingStarted.md)** - Quick start guide with examples
- **📖 [API Reference](docs/API-Reference.md)** - Complete API documentation
- **📝 [Manager Documentation](Managers/README.md)** - Detailed documentation for each manager
- -->

## Overview

ModSharp DevKit is a helper library that makes commonly used features in plugin development easily accessible. This module is designed to be used as a library by other plugin modules, rather than functioning as a standalone plugin.

## Key Features

### 1. GameEventManager - Simplified Event Management (via Sharp.Extensions)

Easily manage event hooks and listeners using ModSharp's official GameEventManager extension.

```csharp
// Get GameEventManager from Sharp.Extensions
var eventManager = _sharedSystem.GetSharpModuleManager()
    .GetOptionalSharpModuleInterface<IGameEventManager>("Sharp.Extensions.GameEventManager.IGameEventManager")
    ?.Instance;

// Listen to event
eventManager.ListenEvent("player_death", e =>
{
    var victim = e.GetPlayerController("userid")?.PlayerName;
    var attacker = e.GetPlayerController("attacker")?.PlayerName;
    logger.LogInformation("{Victim} was killed by {Attacker}", victim, attacker);
});

// Hook event (can block)
eventManager.HookEvent("player_say", (e, ref serverOnly) =>
{
    var text = e.GetString("text");
    if (text.Contains("blocked"))
    {
        return new HookReturnValue<bool>(EHookAction.SkipCallReturnOverride);
    }
    return new HookReturnValue<bool>(EHookAction.Ignored);
});
```

### 2. CommandManager - Simplified Command Registration

Easily register server and client commands.

```csharp
// Register server command
commandManager.RegisterServerCommand("mycommand", cmd =>
{
    logger.LogInformation("Command executed!");
    return ECommandAction.Stopped;
}, "Command description", ConVarFlags.Release);

// Register client command
commandManager.RegisterClientCommand("hello", (client, cmd) =>
{
    modSharp.PrintChannelFilter(
        HudPrintChannel.Chat,
        $"Hello, {client.Name}!",
        new RecipientFilter(client.Slot));
    return ECommandAction.Stopped;
});

// Register command alias
commandManager.RegisterCommandAlias("hi", "hello");
```

### 3. TimerManager - Simplified Timer Management

Easily create and manage timers.

```csharp
// Delay timer (one-shot)
timerManager.CreateDelayTimer(5.0, () =>
{
    logger.LogInformation("Executed after 5 seconds!");
});

// Repeat timer
var timerId = timerManager.CreateRepeatTimer(10.0, () =>
{
    logger.LogInformation("Repeat timer tick!");
}, stopOnMapEnd: true);

// Conditional timer
timerManager.CreateTimer(2.0, () =>
{
    count++;
    return count < 5 ? TimerAction.Continue : TimerAction.Stop;
}, GameTimerFlags.Repeatable);

// Stop timer
timerManager.StopTimer(timerId);
```

### 4. PlayerCacheManager - Player Information Access

Efficiently access player connection information.

```csharp
// Get player cache information
var cache = playerCache.GetPlayerCache(client);
if (cache != null)
{
    logger.LogInformation("SteamID: {SteamId}, Slot: {Slot}, InServer: {InServer}",
        cache.SteamId, cache.Slot, cache.IsInServer);
}

// Check if player is in server
if (playerCache.IsPlayerInServer(client))
{
    logger.LogInformation("Player {Name} is ready for gameplay", client.Name);
}

// Get all active players (O(n) where n = active player count)
foreach (var playerInfo in playerCache.GetAllPlayerCaches())
{
    logger.LogInformation("Player in slot {Slot}: SteamID {SteamId}",
        playerInfo.Slot, playerInfo.SteamId);
}

// For custom per-player data, implement your own management system
// See PlayerCacheManager.md for detailed examples
```

### 5. ChatManager - Chat Message Management

Handle chat messages and commands with visibility control.

```csharp
// Register silent trigger (always hidden)
chatManager.RegisterSilentTrigger("/", (client, teamOnly, commandName, message) =>
{
    var command = message.Substring(1).Trim();
    client.PrintToChat($"Executing: {command}");
    return ECommandAction.Stopped;
});

// Register chat command with visibility control
chatManager.RegisterChatCommand("!help", (client, teamOnly, commandName, message) =>
{
    client.PrintToChat("Available commands: !help, !info");
    return ECommandAction.Handled;
}, ChatCommandVisibility.Both);
```

### 6. HookManager - Virtual Function Hooking

Hook virtual functions and create detours with ease.

```csharp
// Hook virtual function
unsafe
{
    var hook = hookManager.HookVirtual(
        "CCSPlayerController",
        "SwitchTeam",
        (nint)(delegate* unmanaged[Thiscall]<nint, int, void>)&OnSwitchTeam
    );
    
    var trampoline = hook.GetTrampoline<SwitchTeamDelegate>();
}

[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvThiscall) })]
private static void OnSwitchTeam(nint pThis, int team)
{
    Console.WriteLine($"Player switching to team {team}");
    // Call original function
    s_switchTeamTrampoline?.Invoke(pThis, team);
}
```

## Usage

### 1. Add Project Reference

Add the following to your plugin project's `.csproj` file:

```xml
<ItemGroup>
    <ProjectReference Include="../ModSharp.DevKit/ModSharp.DevKit.csproj">
        <Private>false</Private>
        <ExcludeAssets>runtime</ExcludeAssets>
    </ProjectReference>
</ItemGroup>
```

### 2. Use in Your Plugin

```csharp
using Sharp.Extensions.GameEventManager;

public class MyPlugin : IModSharpModule
{
    private IGameEventManager? _eventManager;
    private IDevKitCommandManager? _commandManager;
    private IDevKitTimerManager? _timerManager;
    private IDevKitPlayerCacheManager? _playerCache;
    private IDevKitChatManager? _chatManager;
    private IDevKitHookManager? _hookManager;

    public void OnAllModulesLoaded()
    {
        // Get ModSharp DevKit interface
        var devKit = _sharedSystem.GetSharpModuleManager()
            .GetOptionalSharpModuleInterface<IModSharpDevKit>(IModSharpDevKit.Identity);

        if (devKit?.Instance is null)
        {
            _logger.LogError("ModSharp DevKit is not available!");
            return;
        }

        // Get GameEventManager from Sharp.Extensions
        var eventManagerInterface = _sharedSystem.GetSharpModuleManager()
            .GetOptionalSharpModuleInterface<IGameEventManager>("Sharp.Extensions.GameEventManager.IGameEventManager");
        _eventManager = eventManagerInterface?.Instance;

        // Get DevKit managers
        _commandManager = devKit.Instance.GetCommandManager();
        _timerManager = devKit.Instance.GetTimerManager();
        _playerCache = devKit.Instance.GetPlayerCacheManager();
        _chatManager = devKit.Instance.GetChatManager();
        _hookManager = devKit.Instance.GetHookManager();

        // Use managers from here
        SetupEvents();
        SetupCommands();
        SetupTimers();
    }
}
```

## Examples

For complete usage examples, see:
- [`ModSharp.DevKit.Example`](../ModSharp.DevKit.Example) - Sample plugin project
<!--
- [Getting Started Guide](docs/GettingStarted.md) - Detailed guide with sample code
- [API Reference](docs/API-Reference.md) - Complete API documentation
-->

## Benefits

- **Concise Code**: No need to write boilerplate code
- **Error Handling**: Automatic error handling and logging
- **Memory Management**: Automatic cleanup of player data
- **Priority Management**: Easy priority settings for events and callbacks
- **Framework Compatibility**: Support for command prefix aliases (css_, sm_)
- **Official Integration**: GameEventManager is officially maintained by ModSharp team

<!--
## Available Managers

| Manager | Description | Documentation |
|---------|-------------|---------------|
| **EventManager** | Subscribe to game events with Pre/Post processing | [EventManager.md](docs/EventManager.md) |
| **CommandManager** | Register console commands (Server/Client/Console) | [CommandManager.md](docs/CommandManager.md) |
| **ChatManager** | Handle chat messages and commands | [ChatManager.md](docs/ChatManager.md) |
| **TimerManager** | Create and manage timers | [TimerManager.md](docs/TimerManager.md) |
| **PlayerCacheManager** | Store per-player data efficiently | [PlayerCacheManager.md](docs/PlayerCacheManager.md) |
| **HookManager** | Hook virtual functions and create detours | [HookManager.md](docs/HookManager.md) |
-->
