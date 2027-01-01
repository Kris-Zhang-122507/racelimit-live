// (for the console's errors in the debug report)
namespace UnityEngine
{
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    public class RuntimeInitializeOnLoadMethodAttribute : System.Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum LogType { Error, Assert, Warning, Log, Exception }
    public static partial class Application { public delegate void LogCallback(string condition, string stackTrace, LogType type); public static event LogCallback logMessageReceivedThreaded { add { } remove { } } public static string consoleLogPath { get { return ""; } } }
}
namespace UnityEditor { public static class EditorGUIUtility { public static string systemCopyBuffer; } }
