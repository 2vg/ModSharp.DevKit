using Sharp.Shared.GameEntities;
using Sharp.Shared.Objects;
using Sharp.Shared.Units;

namespace ModSharp.DevKit.Abstractions.Managers;

/// <summary>
/// Player cache information
/// </summary>
public interface IPlayerCacheInfo
{
    /// <summary>
    /// Player's SteamID
    /// </summary>
    ulong SteamId { get; }
    
    /// <summary>
    /// Whether player is placed in server
    /// </summary>
    bool IsInServer { get; }
    
    /// <summary>
    /// Player slot
    /// </summary>
    PlayerSlot Slot { get; }
}

/// <summary>
/// Player cache management manager
/// </summary>
public interface IDevKitPlayerCacheManager
{
    /// <summary>
    /// Get player cache information
    /// </summary>
    IPlayerCacheInfo? GetPlayerCache(IGameClient client);
    
    /// <summary>
    /// Get player cache information
    /// </summary>
    IPlayerCacheInfo? GetPlayerCache(IPlayerController controller);
    
    /// <summary>
    /// Get player cache information from player slot
    /// </summary>
    IPlayerCacheInfo? GetPlayerCacheBySlot(PlayerSlot slot);
    
    /// <summary>
    /// Get player cache information from SteamID
    /// </summary>
    IPlayerCacheInfo? GetPlayerCacheBySteamId(ulong steamId);
    
    /// <summary>
    /// Get all active player cache information
    /// </summary>
    IEnumerable<IPlayerCacheInfo> GetAllPlayerCaches();
    
    /// <summary>
    /// Check if player is placed in server
    /// </summary>
    bool IsPlayerInServer(PlayerSlot slot);

    /// <summary>
    /// Check if player is placed in server
    /// </summary>
    bool IsPlayerInServer(IGameClient client);

    /// <summary>
    /// Check if player is placed in server
    /// </summary>
    bool IsPlayerInServer(IPlayerController controller);
}