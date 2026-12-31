// Draws the start gantry's message screen to pictures, to look at it without Unity:
//   mcs -langversion:7.2 -out:/tmp/sp.exe scripts/unity/startpreview/Program.cs unity/com.racelimit.game/Runtime/StartBoard.cs && mono /tmp/sp.exe /tmp/sp
using System.IO; using UnityEngine; using RaceLimit;
static class StartPreview
{
    static void Main(string[] a)
    {
        Directory.CreateDirectory(a[0]); var b = new StartBoard(); Color32 A = StartBoard.Amber, W = StartBoard.White, G = StartBoard.Green, Y = StartBoard.Yellow; int n = 0;
        System.Action<string, string, Color32, Color32, bool> D = (s, t, c, d, f) =>
        {
            b.Draw(s, t, c, d, f); using (var o = File.Create(a[0] + "/" + n++ + ".ppm")) { var h = System.Text.Encoding.ASCII.GetBytes("P6 " + StartBoard.W + " " + StartBoard.H + " 255\n"); o.Write(h, 0, h.Length); for (int y = StartBoard.H - 1; y >= 0; y--) for (int x = 0; x < StartBoard.W; x++) { var c2 = b.px[y * StartBoard.W + x]; o.WriteByte(c2.r); o.WriteByte(c2.g); o.WriteByte(c2.b); } }
        };
        D("FORMATION LAP", "IN 3", A, W, false); D("FORMATION", "LAP", A, A, false); D("GRID", "READY", W, W, false); D("RACE", "5 LAPS", A, W, false); D("LAP", "2/5", A, W, false); D("SAFETY", "CAR", Y, Y, true);
        D("SAFETY CAR", "IN THIS LAP", Y, W, false); D("VSC", "", Y, Y, true); D("VSC", "ENDING", Y, W, false); D("RESTART", "", G, G, false); D("LAST LAP", "", W, W, false); D("FINISH", "", W, W, false);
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
