// Just enough of UnityEngine (and of the game's own classes that need the engine) for the menus to draw outside Unity:
// MainMenu.cs, MenuUi.cs, HudLayout.cs, TrackRegistry.cs, RaceSettings.cs, GameData.cs and RLKeys.cs are the real files.
using System;
using System.Collections.Generic;
namespace UnityEngine
{
    public class Object { public string name; public static implicit operator bool(Object o) { return o != null; } }
    public class Component : Object { public Transform transform; public GameObject gameObject; }
    public class Behaviour : Component { public bool enabled; }
    public class MonoBehaviour : Behaviour { }
    public class GameObject : Object { }
    public class Transform : Component { public void Rotate(float x, float y, float z, Space s) { } public Vector3 position; public Quaternion rotation; }
    public struct Quaternion { public static Quaternion LookRotation(Vector3 a) { return new Quaternion(); } }
    public enum Space { World, Self }
    public class Texture : Object { public int width, height; } public class Texture2D : Texture { }
    public class RenderTexture : Texture { public RenderTexture(int w, int h, int d) { } public int antiAliasing; public void Release() { } }
    public class Font : Object { }
    public class Camera : Behaviour { public float fieldOfView; public RenderTexture targetTexture; }
    public class TextAsset : Object { public string text; }
    public class AsyncOperation { public float progress = 0.62f; public bool allowSceneActivation; }
    public struct Vector2 { public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t); } public float magnitude { get { return (float)System.Math.Sqrt(x * x + y * y); } } public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); } public static Vector2 operator *(Vector2 a, float k) { return new Vector2(a.x * k, a.y * k); } public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); } }
    public struct Vector3 { public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } }
    public struct Rect
    {
        public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float xMax { get { return x + width; } } public float yMax { get { return y + height; } } public Vector2 center { get { return new Vector2(x + width / 2, y + height / 2); } }
    }
    public struct Color { public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); } public float grayscale { get { return 0.299f * r + 0.587f * g + 0.114f * b; } } public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; } public static Color white = new Color(1, 1, 1, 1); }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public static class Mathf
    { public static float Pow(float a, float b) { return (float)Math.Pow(a, b); } public static float SmoothStep(float a, float b, float t) { t = t < 0 ? 0 : t > 1 ? 1 : t; t = t * t * (3 - 2 * t); return a + (b - a) * t; }
        public const float Rad2Deg = 57.29578f; public const float PI = 3.1415927f, Deg2Rad = 0.0174532925f;
        public static float MoveTowards(float a, float b, float d) { return Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d; } public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); } public static float Exp(float a) { return (float)Math.Exp(a); } public static float Sqrt(float a) { return (float)Math.Sqrt(a); } public static float Sin(float a) { return (float)Math.Sin(a); } public static float Cos(float a) { return (float)Math.Cos(a); } public static float Sign(float a) { return a >= 0 ? 1 : -1; } public static float Floor(float a) { return (float)Math.Floor(a); } public static int Abs(int a) { return Math.Abs(a); }
        public static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; } public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        public static int Clamp(int v, int a, int b) { return v < a ? a : v > b ? b : v; } public static int RoundToInt(float v) { return (int)Math.Round(v); } public static float Round(float v) { return (float)Math.Round(v); }
        public static float Min(float a, float b) { return Math.Min(a, b); } public static float Max(float a, float b) { return Math.Max(a, b); } public static int Max(int a, int b) { return Math.Max(a, b); } public static int Min(int a, int b) { return Math.Min(a, b); }
        public static int CeilToInt(float v) { return (int)Math.Ceiling(v); } public static int FloorToInt(float v) { return (int)Math.Floor(v); } public static float Atan2(float y, float x) { return (float)Math.Atan2(y, x); } public static float Abs(float v) { return Math.Abs(v); }
    }
    public static class Screen { public static int width = 1440, height = 860; public static float dpi = 96; }
    // (kept in memory, so the preview can set what's "saved")
    public static class PlayerPrefs
    {
        public static Dictionary<string, object> d = new Dictionary<string, object>();
        public static int GetInt(string k, int v) { object o; return d.TryGetValue(k, out o) ? (int)o : v; } public static void SetInt(string k, int v) { d[k] = v; }
        public static float GetFloat(string k, float v) { object o; return d.TryGetValue(k, out o) ? (float)o : v; } public static void SetFloat(string k, float v) { d[k] = v; }
        public static string GetString(string k, string v) { object o; return d.TryGetValue(k, out o) ? (string)o : v; } public static void SetString(string k, string v) { d[k] = v; }
        public static void DeleteKey(string k) { d.Remove(k); } public static void Save() { }
    }
    public static class Application { public static bool CanStreamedLevelBeLoaded(string s) { return true; } public static void Quit() { } }
    public static class Resources { public static T Load<T>(string p) where T : Object { return null; } }
    public static class JsonUtility { public static T FromJson<T>(string s) { return default(T); } }
    public static class Time { public static float time = 100, deltaTime, unscaledDeltaTime, unscaledTime, timeScale; public static int frameCount; }
    public static class AudioListener { public static bool pause; public static float volume; }
    public static class Debug { public static void LogError(object o) { } }
    public static class Random { public static int Range(int a, int b) { return a + 3 < b ? a + 3 : a; } }
    public enum KeyCode { T = 116, Y = 121, N = 110,  None, Backspace, Delete, Tab, Return, Escape, Space, UpArrow, DownArrow, LeftArrow, RightArrow, KeypadEnter, LeftBracket, RightBracket, RightShift, LeftShift, RightControl, LeftControl, Comma, Period, Slash, Semicolon, Minus, Equals,
        A, B, C, D, E, F, O, P, Q, R, S, W, JoystickButton0, JoystickButton1, JoystickButton2, JoystickButton3, JoystickButton4, JoystickButton5, JoystickButton6, JoystickButton7 }
    public static class Input { public static bool GetMouseButton(int b) { return false; } public static bool GetMouseButtonDown(int b) { return false; } public static float GetAxisRaw(string n) { return 0; } public static Vector2 mouseScrollDelta; public static bool GetKey(KeyCode k) { return false; } public static bool GetKeyDown(KeyCode k) { return false; } public static string[] GetJoystickNames() { return null; } }
    public enum EventType { Repaint, MouseUp, KeyDown }
    public class Event { public char character; public static Event current = new Event(); public EventType type; public KeyCode keyCode; public void Use() { } }
    public enum ScaleMode { ScaleAndCrop }
    public static class GUI { public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool a, float asp, Color c, float bw, float br) { } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
}
namespace UnityEngine.SceneManagement { public static class SceneManager { public static void LoadScene(string s) { } public static UnityEngine.AsyncOperation LoadSceneAsync(string s) { return new UnityEngine.AsyncOperation(); } } }
namespace RaceLimit
{ public static class RLMic { public static bool Possible = true; public static int Count = 190; }
    public class RaceCar { public TyreSet tyres = new TyreSet(); public static string[] CompoundNames = { "Soft", "Medium", "Hard", "Intermediate", "Wet" }; public bool abs, tractionControl, stabilityHelp, autoGears, lockUps; }
    public static class RLStudio { public static void Build(UnityEngine.Camera c) { } public static void Paint(TeamInfo t) { } }
    public class CarGarage : UnityEngine.MonoBehaviour { public void Build(int era, string team) { } }
    public enum MusicMood { None, Menu, Garage, Loading, Grid, Pause, Replay, Podium }
    public class RLCore { static RLCore i = new RLCore(); public static RLCore Get() { return i; } public void Music(MusicMood m) { } public void ApplyGraphics() { } public void ApplySound() { } public bool HasMusic { get { return false; } } public int MusicCount { get { return 0; } } }
    public static class RLDayNight { public static bool IsNight(string slug, int t) { if (t == 1) return false; if (t == 2) return true; var f = GameData.Circuit(slug); return f != null && f.night; } }
    public static class RaceSession { public static string Fmt(float t) { if (t < 0) return "–:––.–––"; int m = (int)(t / 60); float s = t - m * 60; return m + ":" + s.ToString("00.000", System.Globalization.CultureInfo.InvariantCulture); } }
    public class ImguiPainter : IMenuPainter
    { public int Step(UnityEngine.Rect r, UnityEngine.Rect l) { return 0; } public bool Picture(UnityEngine.Rect r, string n, float a) { return false; } public void Face(UnityEngine.Rect r, DialArt d, bool c) { } public float PixelScale { get { return 1; } }
        public float scale; public float Opacity { get; set; }
        public ImguiPainter(Func<HudFont, UnityEngine.Font> f) { }
        public UnityEngine.Rect ToScreen(UnityEngine.Rect r) { return r; }
        public void Fill(UnityEngine.Rect r, UnityEngine.Color c, float radius) { } public void Border(UnityEngine.Rect r, UnityEngine.Color c, float radius, float w) { }
        public void Text(UnityEngine.Rect r, string s, HudFont f, float size, UnityEngine.Color c, UnityEngine.TextAnchor a) { } public float Width(string s, HudFont f, float size) { return 0; }
        public void Shade(UnityEngine.Rect r, UnityEngine.Color c, int e) { } public void Map(UnityEngine.Rect r, HudMap m) { } public bool Hover(UnityEngine.Rect r) { return false; } public bool Hit(UnityEngine.Rect r) { return false; }
        public void Navigate(int dx, int dy, bool press) { } public void EndNav() { }
    }
    public class TrackInfo
    {
        public class Corner { public int n; public string name; public int i; }
        public class WallRun { public string name; public float thick; public float[] x, y, z, ox, oz; }
        public class Data
        {
            public string slug, name; public float half, len; public bool street; public int n;
            public float[] x, y, z, wallL, wallR, edgeL, edgeR, outL, outR; public int[] tecL, tecR; public float[] wallYL, wallYR;
            public Corner[] corners; public bool hasPit; public float pitLimitFrom, pitLimitTo; public float[] pitX, pitY, pitZ, pitDist, pitWallL, pitWallR;
            public WallRun[] walls; public float carEyeZ, wheelRadius;
        }
    }
}
namespace UnityEngine
{
    public struct Color32
    {
        public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } static byte B(float v) { return (byte)System.Math.Round(255 * System.Math.Max(0, System.Math.Min(1, v))); }
        public static implicit operator Color32(Color c) { return new Color32(B(c.r), B(c.g), B(c.b), B(c.a)); } public static implicit operator Color(Color32 c) { return new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); }
    }
}
