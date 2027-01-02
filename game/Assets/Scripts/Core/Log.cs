namespace MobileRP
{
    /// <summary>
    /// Centralized logging helper. Wraps UnityEngine.Debug with consistent
    /// "[MobileRP]" prefixing so all game logs are easy to filter in
    /// logcat/console. Every gameplay script should use MobileRP.Log instead of
    /// Debug.Log directly so logs are searchable and consistently tagged.
    /// </summary>
    public static class Log
    {
        public static void Write(string message) => UnityEngine.Debug.Log($"[MobileRP] {message}");
        public static void LogWarning(string message) => UnityEngine.Debug.LogWarning($"[MobileRP] {message}");
        public static void LogError(string message) => UnityEngine.Debug.LogError($"[MobileRP] {message}");
        public static void LogFormat(string format, params object[] args) =>
            UnityEngine.Debug.LogFormat($"[MobileRP] {format}", args);
    }
}
