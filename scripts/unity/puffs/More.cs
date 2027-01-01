// (what RLPuffs needs besides ../sim/SimUnity.cs)
namespace UnityEngine
{
    public struct Vector4 { public float x, y, z, w; public Vector4(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; } }
    public struct Color { public float r, g, b, a; public Color(float R, float G, float B, float A = 1) { r = R; g = G; b = B; a = A; } public static Color white { get { return new Color(1, 1, 1); } } public static Color operator *(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a * k); } }
}
