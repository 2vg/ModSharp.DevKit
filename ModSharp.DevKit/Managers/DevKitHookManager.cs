using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using ModSharp.DevKit.Abstractions.Managers;
using Sharp.Shared;
using Sharp.Shared.Hooks;
using Sharp.Shared.Managers;
using ZLogger;

namespace ModSharp.DevKit.Managers;

public sealed class DevKitHookManager : IDevKitHookManager
{
    private readonly ILogger<DevKitHookManager> _logger;
    private readonly IHookManager _hookManager;
    private readonly IGameData _gameData;
    private readonly IModSharp _modSharp;
    private readonly List<IDevKitVirtualHook> _virtualHooks = new();
    private readonly List<IDevKitDetourHook> _detourHooks = new();

    public DevKitHookManager(
        ILoggerFactory loggerFactory,
        ISharedSystem sharedSystem)
    {
        _logger = loggerFactory.CreateLogger<DevKitHookManager>();
        _hookManager = sharedSystem.GetHookManager();
        _modSharp = sharedSystem.GetModSharp();
        _gameData = _modSharp.GetGameData();
    }

    /// <inheritdoc/>
    public IDevKitVirtualHook HookVirtual(string className, string functionName, nint hookFunctionPtr)
    {
        if (string.IsNullOrEmpty(className))
            throw new ArgumentNullException(nameof(className));
        if (string.IsNullOrEmpty(functionName))
            throw new ArgumentNullException(nameof(functionName));
        if (hookFunctionPtr == nint.Zero)
            throw new ArgumentException("Hook function pointer is invalid", nameof(hookFunctionPtr));

        try
        {
            var hook = _hookManager.CreateVirtualHook();

            var key = $"{className}::{functionName}";
            if (!_gameData.GetVFuncIndex(key, out var index))
            {
                throw new InvalidOperationException($"'{key}' not found in GameData");
            }

            var vTableAddress = _modSharp.GetVTableByClass("server", className);
            if (vTableAddress == nint.Zero)
            {
                throw new InvalidOperationException($"VTable for class '{className}' not found");
            }

            hook.Prepare(vTableAddress, index, hookFunctionPtr);

            if (!hook.Install())
            {
                throw new InvalidOperationException($"Failed to install hook: {className}::{functionName}");
            }

            var devKitHook = new DevKitVirtualHook(hook);
            _virtualHooks.Add(devKitHook);

            _logger.ZLogInformation($"Installed virtual function hook: {className}::{functionName} (Index: {index})");

            return devKitHook;
        }
        catch (Exception ex)
        {
            _logger.ZLogError(ex, $"Failed to create virtual function hook: {className}::{functionName}");
            throw;
        }
    }

    /// <inheritdoc/>
    public IDevKitVirtualHook HookVirtual(string className, int offset, nint hookFunctionPtr)
    {
        if (string.IsNullOrEmpty(className))
            throw new ArgumentNullException(nameof(className));
        if (hookFunctionPtr == nint.Zero)
            throw new ArgumentException("Hook function pointer is invalid", nameof(hookFunctionPtr));

        try
        {
            var hook = _hookManager.CreateVirtualHook();

            var vTableAddress = _modSharp.GetVTableByClass("server", className);
            if (vTableAddress == nint.Zero)
            {
                throw new InvalidOperationException($"VTable for class '{className}' not found");
            }

            hook.Prepare(vTableAddress, offset, hookFunctionPtr);

            if (!hook.Install())
            {
                throw new InvalidOperationException($"Failed to install hook: {className} (Offset: {offset})");
            }

            var devKitHook = new DevKitVirtualHook(hook);
            _virtualHooks.Add(devKitHook);

            _logger.ZLogInformation($"Installed virtual function hook: {className} (Offset: {offset})");

            return devKitHook;
        }
        catch (Exception ex)
        {
            _logger.ZLogError(ex, $"Failed to create virtual function hook: {className} (Offset: {offset})");
            throw;
        }
    }

    /// <inheritdoc/>
    public IDevKitVirtualHook HookVirtual(nint vTableAddress, int offset, nint hookFunctionPtr)
    {
        if (vTableAddress == nint.Zero)
            throw new ArgumentException("VTable address is invalid", nameof(vTableAddress));
        if (hookFunctionPtr == nint.Zero)
            throw new ArgumentException("Hook function pointer is invalid", nameof(hookFunctionPtr));

        try
        {
            var hook = _hookManager.CreateVirtualHook();

            hook.Prepare(vTableAddress, offset, hookFunctionPtr);

            if (!hook.Install())
            {
                throw new InvalidOperationException($"Failed to install hook (VTable: 0x{vTableAddress:X}, Offset: {offset})");
            }

            var devKitHook = new DevKitVirtualHook(hook);
            _virtualHooks.Add(devKitHook);

            _logger.ZLogInformation($"Installed virtual function hook (VTable: 0x{vTableAddress:X}, Offset: {offset})");

            return devKitHook;
        }
        catch (Exception ex)
        {
            _logger.ZLogError(ex, $"Failed to create virtual function hook (VTable: 0x{vTableAddress:X}, Offset: {offset})");
            throw;
        }
    }

    /// <inheritdoc/>
    public IDevKitDetourHook HookDetour(string gamedataKey, nint hookFunctionPtr)
    {
        if (string.IsNullOrEmpty(gamedataKey))
            throw new ArgumentNullException(nameof(gamedataKey));
        if (hookFunctionPtr == nint.Zero)
            throw new ArgumentException("Hook function pointer is invalid", nameof(hookFunctionPtr));

        try
        {
            var hook = _hookManager.CreateDetourHook();

            hook.Prepare(gamedataKey, hookFunctionPtr);

            if (!hook.Install())
            {
                throw new InvalidOperationException($"Failed to install detour hook: {gamedataKey}");
            }

            var devKitHook = new DevKitDetourHook(hook);
            _detourHooks.Add(devKitHook);

            _logger.ZLogInformation($"Installed detour hook: {gamedataKey}");

            return devKitHook;
        }
        catch (Exception ex)
        {
            _logger.ZLogError(ex, $"Failed to create detour hook: {gamedataKey}");
            throw;
        }
    }

    /// <inheritdoc/>
    public IDevKitDetourHook HookDetour(nint targetAddress, nint hookFunctionPtr)
    {
        if (targetAddress == nint.Zero)
            throw new ArgumentException("Target address is invalid", nameof(targetAddress));
        if (hookFunctionPtr == nint.Zero)
            throw new ArgumentException("Hook function pointer is invalid", nameof(hookFunctionPtr));

        try
        {
            var hook = _hookManager.CreateDetourHook();

            hook.Prepare(targetAddress, hookFunctionPtr);

            if (!hook.Install())
            {
                throw new InvalidOperationException($"Failed to install detour hook (Address: 0x{targetAddress:X})");
            }

            var devKitHook = new DevKitDetourHook(hook);
            _detourHooks.Add(devKitHook);

            _logger.ZLogInformation($"Installed detour hook (Address: 0x{targetAddress:X})");

            return devKitHook;
        }
        catch (Exception ex)
        {
            _logger.ZLogError(ex, $"Failed to create detour hook (Address: 0x{targetAddress:X})");
            throw;
        }
    }

    /// <inheritdoc/>
    public void UnhookAll()
    {
        _logger.ZLogInformation($"Uninstalling all hooks...");

        foreach (var hook in _virtualHooks)
        {
            try
            {
                hook.Dispose();
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error occurred while uninstalling virtual function hook");
            }
        }
        _virtualHooks.Clear();

        foreach (var hook in _detourHooks)
        {
            try
            {
                hook.Dispose();
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error occurred while uninstalling detour hook");
            }
        }
        _detourHooks.Clear();

        _logger.ZLogInformation($"Uninstalled all hooks");
    }

    private sealed class DevKitVirtualHook : IDevKitVirtualHook
    {
        private readonly IVirtualHook _hook;
        private bool _disposed;

        public DevKitVirtualHook(IVirtualHook hook)
        {
            _hook = hook;
        }

        public IVirtualHook InternalHook => _hook;

        public bool IsInstalled => !_disposed;

        public TDelegate GetTrampoline<TDelegate>() where TDelegate : Delegate
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(DevKitVirtualHook));

            var trampolinePtr = _hook.Trampoline;
            if (trampolinePtr == nint.Zero)
                throw new InvalidOperationException("Trampoline is invalid");

            return Marshal.GetDelegateForFunctionPointer<TDelegate>(trampolinePtr);
        }

        public void Unhook()
        {
            if (!_disposed)
            {
                _hook.Uninstall();
                _disposed = true;
            }
        }

        public void Dispose()
        {
            Unhook();
        }
    }

    private sealed class DevKitDetourHook : IDevKitDetourHook
    {
        private readonly IDetourHook _hook;
        private bool _disposed;

        public DevKitDetourHook(IDetourHook hook)
        {
            _hook = hook;
        }

        public IDetourHook InternalHook => _hook;

        public bool IsInstalled => !_disposed;

        public TDelegate GetTrampoline<TDelegate>() where TDelegate : Delegate
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(DevKitDetourHook));

            var trampolinePtr = _hook.Trampoline;
            if (trampolinePtr == nint.Zero)
                throw new InvalidOperationException("Trampoline is invalid");

            return Marshal.GetDelegateForFunctionPointer<TDelegate>(trampolinePtr);
        }

        public void Unhook()
        {
            if (!_disposed)
            {
                _hook.Uninstall();
                _disposed = true;
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                Unhook();
                _hook.Dispose();
                _disposed = true;
            }
        }
    }
}