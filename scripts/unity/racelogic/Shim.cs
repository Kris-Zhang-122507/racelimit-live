// Just enough of UnityEngine for RaceLogic.cs to run outside Unity.
using System;
namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        public static int Clamp(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
        public static float Clamp01(float v) { return Clamp(v, 0, 1); }
        public static float Max(float a, float b) { return a > b ? a : b; } public static int Max(int a, int b) { return a > b ? a : b; }
        public static float Min(float a, float b) { return a < b ? a : b; } public static int Min(int a, int b) { return a < b ? a : b; }
        public static float Abs(float a) { return Math.Abs(a); } public static float Sign(float a) { return a >= 0 ? 1 : -1; }
        public static float Cos(float a) { return (float)Math.Cos(a); }
        public static float Sqrt(float a) { return (float)Math.Sqrt(a); } public static float Sin(float a) { return (float)Math.Sin(a); } public static float Exp(float a) { return (float)Math.Exp(a); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float MoveTowards(float a, float b, float d) { return Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d; }
        public static float Round(float a) { return (float)Math.Round(a); } public static int RoundToInt(float a) { return (int)Math.Round(a); }
        public static float Pow(float a, float b) { return (float)Math.Pow(a, b); }
        public static float Floor(float a) { return (float)Math.Floor(a); } public static int FloorToInt(float a) { return (int)Math.Floor(a); }
    }
    public struct Vector2 { public float x, y; public Vector2(float a, float b) { x = a; y = b; } public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); } public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); } public static Vector2 operator *(Vector2 a, float k) { return new Vector2(a.x * k, a.y * k); } public float magnitude { get { return (float)Math.Sqrt(x * x + y * y); } } }
}
