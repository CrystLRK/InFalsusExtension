using System;
#if MELONLOADER
using MelonLoader;
#elif BEPINEX
using BepInEx.Logging;
#endif

namespace InFalsusChartExt
{
    /// <summary>
    /// Keep the existing Msg/Warning/Error call sites while allowing either
    /// MelonLoader or BepInEx to own the underlying logger.
    /// </summary>
    internal sealed class PluginLog
    {
#if MELONLOADER
        private readonly MelonLogger.Instance _logger;

        internal PluginLog(MelonLogger.Instance logger)
        {
            _logger = logger;
        }
#elif BEPINEX
        private readonly ManualLogSource _logger;

        internal PluginLog(ManualLogSource logger)
        {
            _logger = logger;
        }
#endif

        internal void Msg(string message)
        {
            if (_logger is null || message is null) return;
            message = ToAscii(message);
#if MELONLOADER
            _logger.Msg(message);
#elif BEPINEX
            _logger.LogMessage(message);
#endif
        }

        internal void Warning(string message)
        {
            if (_logger is null || message is null) return;
            message = ToAscii(message);
#if MELONLOADER
            _logger.Warning(message);
#elif BEPINEX
            _logger.LogWarning(message);
#endif
        }

        internal void Error(string message)
        {
            if (_logger is null || message is null) return;
            message = ToAscii(message);
#if MELONLOADER
            _logger.Error(message);
#elif BEPINEX
            _logger.LogError(message);
#endif
        }

        // A shared final boundary for both loader backends. Preserve dynamic
        // Unicode data reversibly while keeping normal ASCII logs allocation-free.
        internal static string ToAscii(string message)
        {
            if (message is null) return null;
            int first = 0;
            while (first < message.Length && message[first] <= 0x7f) first++;
            if (first == message.Length) return message;
            const string hex = "0123456789ABCDEF";
            var output = new System.Text.StringBuilder(message.Length + 16);
            output.Append(message, 0, first);
            for (int i = first; i < message.Length; i++)
            {
                char value = message[i];
                if (value <= 0x7f) output.Append(value);
                else
                {
                    output.Append('\\');
                    output.Append('u');
                    output.Append(hex[(value >> 12) & 15]);
                    output.Append(hex[(value >> 8) & 15]);
                    output.Append(hex[(value >> 4) & 15]);
                    output.Append(hex[value & 15]);
                }
            }
            return output.ToString();
        }
    }
}
