using Microsoft.Extensions.Logging;
using ModSharp.DevKit.Abstractions.Managers;
using Sharp.Shared.Enums;
using Sharp.Shared.Listeners;
using Sharp.Shared.Managers;
using Sharp.Shared.Objects;
using ZLinq;
using ZLogger;

namespace ModSharp.DevKit.Managers;

internal class DevKitChatManager : IDevKitChatManager, IClientListener
{
    private readonly IClientManager _clientManager;
    private readonly ILogger<DevKitChatManager> _logger;

    private readonly List<ChatListenerInfo> _listeners = new();
    private readonly Dictionary<string, SilentTriggerInfo> _silentTriggers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ChatCommandInfo> _chatCommands = new(StringComparer.Ordinal);
    private readonly Dictionary<string, WordTriggerInfo> _wordTriggers = new(StringComparer.OrdinalIgnoreCase);

    public DevKitChatManager(IClientManager clientManager, ILoggerFactory loggerFactory)
    {
        _clientManager = clientManager;
        _logger = loggerFactory.CreateLogger<DevKitChatManager>();
    }

    public void Initialize()
    {
        _clientManager.InstallClientListener(this);
    }

    public void Shutdown()
    {
        _clientManager.RemoveClientListener(this);
        _listeners.Clear();
        _silentTriggers.Clear();
        _chatCommands.Clear();
        _wordTriggers.Clear();
    }

    int IClientListener.ListenerVersion => IClientListener.ApiVersion;
    int IClientListener.ListenerPriority => int.MaxValue - 1000;

    public ECommandAction OnClientSayCommand(IGameClient client, bool teamOnly, bool isCommand, string commandName, string message)
    {
        // 1. Check chat commands (by priority order)
        foreach (var cmd in _chatCommands.Values.AsValueEnumerable().OrderByDescending(x => x.Priority))
        {
            bool matches = cmd.IsPrefix ? message.StartsWith(cmd.Trigger) : message.Equals(cmd.Trigger, StringComparison.OrdinalIgnoreCase);

            if (matches)
            {
                // Process according to Visibility
                bool shouldHandle = cmd.Visibility switch
                {
                    ChatCommandVisibility.PublicOnly => !isCommand,
                    ChatCommandVisibility.SilentOnly => isCommand,
                    ChatCommandVisibility.Both => true,
                    _ => false
                };

                if (shouldHandle)
                {
                    try
                    {
                        var result = cmd.Callback(client, teamOnly, commandName, message);
                        if (result != ECommandAction.Skipped)
                        {
                            // Treat as Silent if SilentOnly or Both
                            if (cmd.Visibility.HasFlag(ChatCommandVisibility.SilentOnly))
                            {
                                return result == ECommandAction.Skipped ? ECommandAction.Handled : result;
                            }
                            return result;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.ZLogError(ex, $"Error in chat command callback for trigger {cmd.Trigger}");
                    }
                }
            }
        }

        // 2. Check word triggers (by priority order)
        foreach (var trigger in _wordTriggers.Values.AsValueEnumerable().OrderByDescending(x => x.Priority))
        {
            if (message.Contains(trigger.Word, StringComparison.OrdinalIgnoreCase))
            {
                bool shouldHandle = trigger.Visibility switch
                {
                    ChatCommandVisibility.PublicOnly => !isCommand,
                    ChatCommandVisibility.SilentOnly => isCommand,
                    ChatCommandVisibility.Both => true,
                    _ => false
                };

                if (shouldHandle)
                {
                    try
                    {
                        var result = trigger.Callback(client, teamOnly, commandName, message);
                        if (result != ECommandAction.Skipped)
                        {
                            if (trigger.Visibility.HasFlag(ChatCommandVisibility.SilentOnly))
                            {
                                return result == ECommandAction.Skipped ? ECommandAction.Handled : result;
                            }
                            return result;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.ZLogError(ex, $"Error in word trigger callback for word {trigger.Word}");
                    }
                }
            }
        }

        // 3. Check silent triggers (by priority order)
        foreach (var trigger in _silentTriggers.Values.AsValueEnumerable().OrderByDescending(x => x.Priority))
        {
            if (message.StartsWith(trigger.Prefix))
            {
                try
                {
                    var result = trigger.Callback(client, teamOnly, commandName, message);
                    if (result != ECommandAction.Skipped)
                    {
                        return result;
                    }
                }
                catch (Exception ex)
                {
                    _logger.ZLogError(ex, $"Error in silent trigger callback for prefix {trigger.Prefix}");
                }
            }
        }

        // 4. Regular chat listeners (by priority order)
        var finalResult = ECommandAction.Skipped;
        foreach (var listener in _listeners.AsValueEnumerable().OrderByDescending(x => x.Priority))
        {
            try
            {
                var result = listener.Callback(client, teamOnly, isCommand, commandName, message);
                if (result != ECommandAction.Skipped)
                {
                    finalResult = result;
                    if (result == ECommandAction.Stopped)
                    {
                        // Stop processing immediately if Stopped
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"Error in chat listener callback");
            }
        }

        return finalResult;
    }

    public void RegisterChatListener(Func<IGameClient, bool, bool, string, string, ECommandAction> callback, int priority = 0)
    {
        _listeners.Add(new ChatListenerInfo(callback, priority));
    }

    public void UnregisterChatListener(Func<IGameClient, bool, bool, string, string, ECommandAction> callback)
    {
        _listeners.RemoveAll(x => x.Callback.Equals(callback));
    }

    public void RegisterSilentTrigger(string prefix, Func<IGameClient, bool, string, string, ECommandAction> callback, int priority = 0)
    {
        if (string.IsNullOrEmpty(prefix))
        {
            throw new ArgumentException("Prefix cannot be null or empty", nameof(prefix));
        }

        if (_silentTriggers.ContainsKey(prefix))
        {
            _logger.ZLogWarning($"Silent trigger prefix {prefix} is already registered");
            return;
        }

        _silentTriggers[prefix] = new SilentTriggerInfo(prefix, callback, priority);
    }

    public void UnregisterSilentTrigger(string prefix)
    {
        _silentTriggers.Remove(prefix);
    }

    public void RegisterSilentTriggers(string[] prefixes, Func<IGameClient, bool, string, string, ECommandAction> callback, int priority = 0)
    {
        foreach (var prefix in prefixes)
        {
            RegisterSilentTrigger(prefix, callback, priority);
        }
    }

    public void RegisterChatCommand(
        string trigger,
        Func<IGameClient, bool, string, string, ECommandAction> callback,
        ChatCommandVisibility visibility = ChatCommandVisibility.Both,
        bool isPrefix = true,
        int priority = 0)
    {
        if (string.IsNullOrEmpty(trigger))
        {
            throw new ArgumentException("Trigger cannot be null or empty", nameof(trigger));
        }

        if (_chatCommands.ContainsKey(trigger))
        {
            _logger.ZLogWarning($"Chat command trigger {trigger} is already registered");
            return;
        }

        _chatCommands[trigger] = new ChatCommandInfo(trigger, callback, visibility, isPrefix, priority);
        _logger.ZLogDebug($"Registered chat command: {trigger} (Visibility: {visibility}, IsPrefix: {isPrefix})");
    }

    public void RegisterChatCommands(
        string[] triggers,
        Func<IGameClient, bool, string, string, ECommandAction> callback,
        ChatCommandVisibility visibility = ChatCommandVisibility.Both,
        bool isPrefix = true,
        int priority = 0)
    {
        foreach (var trigger in triggers)
        {
            RegisterChatCommand(trigger, callback, visibility, isPrefix, priority);
        }
    }

    public void UnregisterChatCommand(string trigger)
    {
        if (_chatCommands.Remove(trigger))
        {
            _logger.ZLogDebug($"Unregistered chat command: {trigger}");
        }
    }

    public void RegisterWordTrigger(
        string word,
        Func<IGameClient, bool, string, string, ECommandAction> callback,
        ChatCommandVisibility visibility = ChatCommandVisibility.Both,
        int priority = 0)
    {
        if (string.IsNullOrEmpty(word))
        {
            throw new ArgumentException("Word cannot be null or empty", nameof(word));
        }

        if (_wordTriggers.ContainsKey(word))
        {
            _logger.ZLogWarning($"Word trigger {word} is already registered");
            return;
        }

        _wordTriggers[word] = new WordTriggerInfo(word, callback, visibility, priority);
        _logger.ZLogDebug($"Registered word trigger: {word} (Visibility: {visibility})");
    }

    private record ChatListenerInfo(
        Func<IGameClient, bool, bool, string, string, ECommandAction> Callback,
        int Priority);

    private record SilentTriggerInfo(
        string Prefix,
        Func<IGameClient, bool, string, string, ECommandAction> Callback,
        int Priority);

    private record ChatCommandInfo(
        string Trigger,
        Func<IGameClient, bool, string, string, ECommandAction> Callback,
        ChatCommandVisibility Visibility,
        bool IsPrefix,
        int Priority);

    private record WordTriggerInfo(
        string Word,
        Func<IGameClient, bool, string, string, ECommandAction> Callback,
        ChatCommandVisibility Visibility,
        int Priority);
}