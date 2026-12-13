using BepInEx.Logging;

namespace CustomizeLib.BepInEx.Internal
{
    internal static class Logger
    {
        private static Lazy<ManualLogSource> LazyLogger { get; set; } = new(() => global::BepInEx.Logging.Logger.CreateLogSource("CustomizeLib"));
        private static ManualLogSource LogSource => LazyLogger.Value;

        internal static void Log(BepLogLevel level) => LogSource.Log(level, "");
        internal static void Log(BepLogLevel level, object message) => LogSource.Log(level, message);

        internal static void LogInfo() => LogSource.LogInfo("");
        internal static void LogInfo(object messaege) => LogSource.LogInfo(messaege);

        internal static void LogWarning() => LogSource.LogWarning("");
        internal static void LogWarning(object message) => LogSource.LogWarning(message);

        internal static void LogError() => LogSource.LogError("");
        internal static void LogError(object message) => LogSource.LogError(message);

        internal static void LogDebug() => LogSource.LogDebug("");
        internal static void LogDebug(object message) => LogSource.LogDebug(message);

        internal static void LogMessage() => LogSource.LogMessage("");
        internal static void LogMessage(object messaege) => LogSource.LogMessage(messaege);

        internal static void LogFatal() => LogSource.LogFatal("");
        internal static void LogFatal(object message) => LogSource.LogFatal(message);
    }
}
