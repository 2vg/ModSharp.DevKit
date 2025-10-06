using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModSharp.DevKit.Abstractions;
using ModSharp.DevKit.Abstractions.Managers;
using ModSharp.DevKit.Managers;
using Sharp.Shared;
using ZLogger;

namespace ModSharp.DevKit;

/// <summary>
/// ModSharp DevKit
/// </summary>
public sealed class ModSharpDevKit : IModSharpModule, IModSharpDevKit
{
    public string DisplayName => "ModSharp DevKit";
    public string DisplayAuthor => "ModSharp Team";

    private readonly ILogger<ModSharpDevKit> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ServiceProvider _serviceProvider;

    private readonly DevKitEventManager _eventManager;
    private readonly DevKitCommandManager _commandManager;
    private readonly DevKitChatManager _chatManager;
    private readonly DevKitTimerManager _timerManager;
    private readonly DevKitPlayerCacheManager _playerCacheManager;
    private readonly DevKitHookManager _hookManager;

    public ModSharpDevKit(
        ISharedSystem sharedSystem,
        string? dllPath,
        string? sharpPath,
        Version? version,
        IConfiguration? coreConfiguration,
        bool hotReload)
    {
        ArgumentNullException.ThrowIfNull(sharedSystem);
        ArgumentNullException.ThrowIfNull(dllPath);
        ArgumentNullException.ThrowIfNull(sharpPath);
        ArgumentNullException.ThrowIfNull(version);

        _loggerFactory = sharedSystem.GetLoggerFactory();
        _logger = _loggerFactory.CreateLogger<ModSharpDevKit>();

        var services = new ServiceCollection();

        services.AddSingleton(sharedSystem);
        services.AddSingleton(sharedSystem.GetModSharp());
        services.AddSingleton(sharedSystem.GetEventManager());
        services.AddSingleton(sharedSystem.GetClientManager());
        services.AddSingleton(sharedSystem.GetConVarManager());
        services.AddSingleton(sharedSystem.GetLoggerFactory());

        // Register DevKit managers
        services.AddSingleton<DevKitEventManager>();
        services.AddSingleton<DevKitCommandManager>();
        services.AddSingleton<DevKitChatManager>();
        services.AddSingleton<DevKitTimerManager>();
        services.AddSingleton<DevKitPlayerCacheManager>();
        services.AddSingleton<DevKitHookManager>();

        services.AddSingleton<IDevKitEventManager>(sp => sp.GetRequiredService<DevKitEventManager>());
        services.AddSingleton<IDevKitCommandManager>(sp => sp.GetRequiredService<DevKitCommandManager>());
        services.AddSingleton<IDevKitChatManager>(sp => sp.GetRequiredService<DevKitChatManager>());
        services.AddSingleton<IDevKitTimerManager>(sp => sp.GetRequiredService<DevKitTimerManager>());
        services.AddSingleton<IDevKitPlayerCacheManager>(sp => sp.GetRequiredService<DevKitPlayerCacheManager>());
        services.AddSingleton<IDevKitHookManager>(sp => sp.GetRequiredService<DevKitHookManager>());

        _serviceProvider = services.BuildServiceProvider();

        _eventManager = _serviceProvider.GetRequiredService<DevKitEventManager>();
        _commandManager = _serviceProvider.GetRequiredService<DevKitCommandManager>();
        _chatManager = _serviceProvider.GetRequiredService<DevKitChatManager>();
        _timerManager = _serviceProvider.GetRequiredService<DevKitTimerManager>();
        _playerCacheManager = _serviceProvider.GetRequiredService<DevKitPlayerCacheManager>();
        _hookManager = _serviceProvider.GetRequiredService<DevKitHookManager>();
    }

    public bool Init()
    {
        var version = GetType().Assembly.GetName().Version;
        _logger.ZLogInformation($"Initializing ModSharp DevKit v{version}");

        try
        {
            _eventManager.Initialize();
            _chatManager.Initialize();
            _playerCacheManager.Initialize();

            _logger.ZLogInformation($"ModSharp DevKit initialized successfully");
            return true;
        }
        catch (Exception ex)
        {
            _logger.ZLogError(ex, $"Failed to initialize ModSharp DevKit");
            return false;
        }
    }

    public void PostInit()
    {
        // Register shared interface
        var sharedSystem = _serviceProvider.GetRequiredService<ISharedSystem>();
        var identity = IModSharpDevKit.Identity;
        
        _logger.ZLogInformation($"Registering ModSharp DevKit interface with identity: {identity}");
        
        sharedSystem.GetSharpModuleManager().RegisterSharpModuleInterface(this, identity, (IModSharpDevKit)this);

        _logger.ZLogInformation($"ModSharp DevKit is ready for use");
    }

    public void Shutdown()
    {
        _logger.ZLogInformation($"Shutting down ModSharp DevKit");

        try
        {
            _eventManager.Shutdown();
            _commandManager.Shutdown();
            _chatManager.Shutdown();
            _timerManager.Shutdown();
            _playerCacheManager.Shutdown();
            _hookManager.UnhookAll();

            _serviceProvider.Dispose();

            _logger.ZLogInformation($"ModSharp DevKit shutdown complete");
        }
        catch (Exception ex)
        {
            _logger.ZLogError(ex, $"Error during ModSharp DevKit shutdown");
        }
    }

    public void OnAllModulesLoaded()
    {
        _logger.ZLogInformation($"All modules loaded - ModSharp DevKit is fully operational");
    }

    // IModSharpDevKit implementation
    public IDevKitEventManager GetEventManager() => _eventManager;
    public IDevKitCommandManager GetCommandManager() => _commandManager;
    public IDevKitChatManager GetChatManager() => _chatManager;
    public IDevKitTimerManager GetTimerManager() => _timerManager;
    public IDevKitPlayerCacheManager GetPlayerCacheManager() => _playerCacheManager;
    public IDevKitHookManager GetHookManager() => _hookManager;
    
    /// <summary>
    /// Get logger factory configured with ZLogger for high-performance logging.
    /// Modules using DevKit can use this to create loggers that automatically benefit from ZLogger's performance.
    /// </summary>
    public ILoggerFactory GetLoggerFactory() => _loggerFactory;
}