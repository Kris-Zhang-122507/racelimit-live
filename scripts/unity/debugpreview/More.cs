// (the bits of Unity that CarShape.cs and DebugDraw.cs need beyond ../sim/SimUnity.cs)
namespace UnityEngine
{
    public class CapsuleCollider : Collider { public int direction; public float radius, height; }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; } }
}
namespace RaceLimit
{
    public class CarGarage : UnityEngine.MonoBehaviour { public int era = 2026; } public static class RaceSettings { public static int Era = 2026; }
    public class CarInput : UnityEngine.MonoBehaviour { public float throttle, brake, steer; public bool analog, boost, lookBack, gearUp, gearDown, camera, reset, biasUp, biasDown, aero, info, pause; }
}
