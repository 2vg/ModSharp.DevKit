using Microsoft.Extensions.Logging;
using ModSharp.DevKit.Abstractions.Managers;
using Sharp.Shared;
using Sharp.Shared.Enums;
using Sharp.Shared.GameEntities;
using Sharp.Shared.Listeners;
using Sharp.Shared.Managers;
using Sharp.Shared.Objects;
using Sharp.Shared.Units;
using ZLinq;
using ZLogger;

namespace ModSharp.DevKit.Managers;

internal class DevKitPlayerCacheManager : IDevKitPlayerCacheManager, IClientListener
{
    public IPlayerCacheInfo? GetPlayerCache(IGameClient client)
    {
        return GetPlayerCacheBySlot(client.Slot);
    }

    public IPlayerCacheInfo? GetPlayerCache(IPlayerController controller)
    {
        return GetPlayerCacheBySlot(controller.PlayerSlot);
    }

    public IPlayerCacheInfo? GetPlayerCacheBySlot(PlayerSlot slot)
    {
        var entry = _playerCache[slot];
        if (entry is null)
        {
            return null;
        }
        
        entry.Slot = slot;
        return entry;
    }

    public IPlayerCacheInfo? GetPlayerCacheBySteamId(ulong steamId)
    {
        var entry = _playerCache.AsValueEnumerable()
            .Select((e, i) => (entry: e, index: i))
            .FirstOrDefault(x => x.entry is not null && x.entry.SteamId == steamId);
        
        if (entry.entry is not null)
        {
            entry.entry.Slot = new PlayerSlot(entry.index);
            return entry.entry;
        }

        return null;
    }

    public IEnumerable<IPlayerCacheInfo> GetAllPlayerCaches()
    {
        var result = new IPlayerCacheInfo[_activePlayerCount];
        var resultIndex = 0;
        
        for (var i = 0; i < _playerCache.Length && resultIndex < _activePlayerCount; i++)
        {
            if (_playerCache[i] is { } entry)
            {
                entry.Slot = new PlayerSlot(i);
                result[resultIndex++] = entry;
            }
        }
        
        return result;
    }

    private readonly IClientManager _clientManager;
    private readonly ILogger<DevKitPlayerCacheManager> _logger;

    private readonly PlayerCacheEntry?[] _playerCache;
    private int _activePlayerCount;

    public DevKitPlayerCacheManager(IClientManager clientManager, ILoggerFactory loggerFactory)
    {
        _clientManager = clientManager;
        _logger = loggerFactory.CreateLogger<DevKitPlayerCacheManager>();
        
        _playerCache = new PlayerCacheEntry?[PlayerSlot.MaxPlayerSlot];
    }

    public void Initialize()
    {
        _clientManager.InstallClientListener(this);
    }

    public void Shutdown()
    {
        _clientManager.RemoveClientListener(this);
        
        // Clear all player caches
        for (var i = 0; i < _playerCache.Length; i++)
        {
            _playerCache[i] = null;
        }
        _activePlayerCount = 0;
    }

    int IClientListener.ListenerVersion => IClientListener.ApiVersion;
    int IClientListener.ListenerPriority => 0;

    public void OnClientConnected(IGameClient client)
    {
        if (_playerCache[client.Slot] is { } old)
        {
            if (old.SteamId == client.SteamId)
            {
                _logger.ZLogWarning($"Double connection with same slot and SteamID. Slot: {client.Slot}, SteamID: {client.SteamId}");
                return;
            }
            
            _logger.ZLogInformation($"Clearing old player cache for slot {client.Slot} (old SteamID: {old.SteamId}, new SteamID: {client.SteamId})");
        }
        else
        {
            _activePlayerCount++;
        }

        _playerCache[client.Slot] = new PlayerCacheEntry(client.SteamId);
    }

    public void OnClientPutInServer(IGameClient client)
    {
        if (_playerCache[client.Slot] is not { } entry || entry.SteamId != client.SteamId)
        {
            _logger.ZLogWarning($"Player cache mismatch on PutInServer. Slot: {client.Slot}, SteamID: {client.SteamId}");
            return;
        }

        entry.IsInServer = true;
    }

    public void OnClientDisconnected(IGameClient client, NetworkDisconnectionReason reason)
    {
        if (_playerCache[client.Slot] is { } entry && entry.SteamId == client.SteamId)
        {
            _playerCache[client.Slot] = null;
            _activePlayerCount--;
        }
    }

    public bool IsPlayerInServer(PlayerSlot slot)
    {
        var entry = _playerCache[slot];
        return entry is not null && entry.IsInServer;
    }

    public bool IsPlayerInServer(IGameClient client)
    {
        return IsPlayerInServer(client.Slot);
    }

    public bool IsPlayerInServer(IPlayerController controller)
    {
        return IsPlayerInServer(controller.PlayerSlot);
    }

    private sealed class PlayerCacheEntry : IPlayerCacheInfo
    {
        public ulong SteamId { get; }
        public bool IsInServer { get; set; }
        public PlayerSlot Slot { get; set; }

        public PlayerCacheEntry(ulong steamId)
        {
            SteamId = steamId;
            IsInServer = false;
            Slot = default;
        }
    }
}