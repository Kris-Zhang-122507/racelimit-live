// Draws the steering wheel's display (Runtime/WheelScreen.cs) to pictures, the right way up, to check it outside Unity.
using System.IO; using RaceLimit; using UnityEngine;
static class P
{
    static void Main(string[] a)
    {
        var s = new WheelScreen(File.ReadAllBytes(a[0])); var d = new WheelScreen.Data { rpm = 10900, shiftRpm = 11800, kmh = 247, delta = -0.12f, battery = 0.62f, wear = 0.18f, bias = 62, gear = "6", lapTime = "0:41.207", lap = 7, compound = 1, hasDelta = true, hasBattery = true, deploying = true };
        Save(s, d, a[1] + "-drive.ppm"); d.limiter = d.pit = true; d.gear = "2"; d.kmh = 80; d.rpm = 7000; d.deploying = false; d.hasDelta = false; Save(s, d, a[1] + "-pit.ppm"); d.limiter = d.pit = false; d.kmh = 322; d.gear = "8"; d.rpm = 11900; d.overtake = true; d.wingsOpen = true; d.delta = 0.31f; d.hasDelta = true; d.compound = 0; Save(s, d, a[1] + "-straight.ppm");
    }
    static void Save(WheelScreen s, WheelScreen.Data d, string f)
    {
        s.Draw(d); int W = WheelScreen.W, H = WheelScreen.H; using (var o = File.Create(f)) { var h = System.Text.Encoding.ASCII.GetBytes("P6 " + W + " " + H + " 255\n"); o.Write(h, 0, h.Length); for (int y = H - 1; y >= 0; y--) for (int x = 0; x < W; x++) { var c = s.px[y * W + x]; o.WriteByte(c.r); o.WriteByte(c.g); o.WriteByte(c.b); } }
    }
}
// (just enough of Unity for it)
namespace UnityEngine
{
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public static class Mathf
    {
        public const float PI = 3.14159274f; public static float Abs(float v) { return System.Math.Abs(v); } public static float Sqrt(float v) { return (float)System.Math.Sqrt(v); } public static float Min(float a, float b) { return a < b ? a : b; } public static float Max(float a, float b) { return a > b ? a : b; } public static int Max(int a, int b) { return a > b ? a : b; }
        public static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; } public static int Clamp(int v, int a, int b) { return v < a ? a : v > b ? b : v; } public static int RoundToInt(float v) { return (int)System.Math.Round(v); }
    }
}
