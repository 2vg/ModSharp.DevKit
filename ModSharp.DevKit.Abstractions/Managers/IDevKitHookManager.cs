using System;
using Sharp.Shared.Hooks;

namespace ModSharp.DevKit.Abstractions.Managers;

/// <summary>
/// Manager for easily managing virtual function hooks
/// Provides ease of use equivalent to VirtualFunction
/// </summary>
public interface IDevKitHookManager
{
    /// <summary>
    /// Hook virtual function from GameData (function pointer version)
    /// </summary>
    /// <param name="className">Class name (e.g., "CCSPlayerController")</param>
    /// <param name="functionName">Function name (e.g., "SwitchTeam")</param>
    /// <param name="hookFunctionPtr">Hook function pointer (UnmanagedCallersOnly function)</param>
    /// <returns>Hook handle</returns>
    /// <exception cref="InvalidOperationException">When GameData is not found or hook fails</exception>
    IDevKitVirtualHook HookVirtual(string className, string functionName, nint hookFunctionPtr);

    /// <summary>
    /// Hook virtual function from GameData with offset specification (function pointer version)
    /// </summary>
    /// <param name="className">Class name</param>
    /// <param name="offset">Virtual function table offset</param>
    /// <param name="hookFunctionPtr">Hook function pointer (UnmanagedCallersOnly function)</param>
    /// <returns>Hook handle</returns>
    /// <exception cref="InvalidOperationException">When GameData is not found or hook fails</exception>
    IDevKitVirtualHook HookVirtual(string className, int offset, nint hookFunctionPtr);

    /// <summary>
    /// Hook virtual function by directly specifying VTable address and offset (function pointer version)
    /// </summary>
    /// <param name="vTableAddress">Virtual function table address</param>
    /// <param name="offset">Virtual function table offset</param>
    /// <param name="hookFunctionPtr">Hook function pointer (UnmanagedCallersOnly function)</param>
    /// <returns>Hook handle</returns>
    /// <exception cref="InvalidOperationException">When hook fails</exception>
    IDevKitVirtualHook HookVirtual(nint vTableAddress, int offset, nint hookFunctionPtr);

    /// <summary>
    /// Create detour hook from GameData (function pointer version)
    /// </summary>
    /// <param name="gamedataKey">GameData key (e.g., "CBaseFilter::InputTestActivator")</param>
    /// <param name="hookFunctionPtr">Hook function pointer (UnmanagedCallersOnly function)</param>
    /// <returns>Hook handle</returns>
    /// <exception cref="InvalidOperationException">When GameData is not found or hook fails</exception>
    IDevKitDetourHook HookDetour(string gamedataKey, nint hookFunctionPtr);

    /// <summary>
    /// Create detour hook by directly specifying address (function pointer version)
    /// </summary>
    /// <param name="targetAddress">Target function address to hook</param>
    /// <param name="hookFunctionPtr">Hook function pointer (UnmanagedCallersOnly function)</param>
    /// <returns>Hook handle</returns>
    /// <exception cref="InvalidOperationException">When hook fails</exception>
    IDevKitDetourHook HookDetour(nint targetAddress, nint hookFunctionPtr);

    /// <summary>
    /// Uninstall all hooks
    /// </summary>
    void UnhookAll();
}

/// <summary>
/// Virtual function hook handle
/// </summary>
public interface IDevKitVirtualHook : IDisposable
{
    /// <summary>
    /// Trampoline for calling original function
    /// </summary>
    /// <typeparam name="TDelegate">Delegate type</typeparam>
    /// <returns>Delegate of original function</returns>
    TDelegate GetTrampoline<TDelegate>() where TDelegate : Delegate;

    /// <summary>
    /// Uninstall hook
    /// </summary>
    void Unhook();

    /// <summary>
    /// Whether hook is installed
    /// </summary>
    bool IsInstalled { get; }

    /// <summary>
    /// Internal IVirtualHook instance
    /// </summary>
    IVirtualHook InternalHook { get; }
}

/// <summary>
/// Detour hook handle
/// </summary>
public interface IDevKitDetourHook : IDisposable
{
    /// <summary>
    /// Trampoline for calling original function
    /// </summary>
    /// <typeparam name="TDelegate">Delegate type</typeparam>
    /// <returns>Delegate of original function</returns>
    TDelegate GetTrampoline<TDelegate>() where TDelegate : Delegate;

    /// <summary>
    /// Uninstall hook
    /// </summary>
    void Unhook();

    /// <summary>
    /// Whether hook is installed
    /// </summary>
    bool IsInstalled { get; }

    /// <summary>
    /// Internal IDetourHook instance
    /// </summary>
    IDetourHook InternalHook { get; }
}