// The rest of the bits of Unity that TecproBarrier.cs and TecproModel.cs use (on top of ../sim/SimUnity.cs).
using System; using System.Collections.Generic; using UnityEngine.Rendering;
namespace UnityEngine
{
    public partial struct Vector3
    {
        public static Vector3 left { get { return new Vector3(-1, 0, 0); } } public static Vector3 down { get { return new Vector3(0, -1, 0); } } public static Vector3 back { get { return new Vector3(0, 0, -1); } } public static Vector3 one { get { return new Vector3(1, 1, 1); } }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a + (b - a) * Mathf.Clamp01(t); } public static Vector3 Scale(Vector3 a, Vector3 b) { return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); }
    }
    public static partial class Mathf { public const float PI = 3.14159274f; public static float Cos(float a) { return (float)Math.Cos(a); } public static int Max(int a, int b) { return a > b ? a : b; } public static int Min(int a, int b) { return a < b ? a : b; } public static float Floor(float a) { return (float)Math.Floor(a); } public static int FloorToInt(float a) { return (int)Math.Floor(a); } public static float Asin(float a) { return (float)Math.Asin(a); } public static int Abs(int a) { return Math.Abs(a); } public static int CeilToInt(float a) { return (int)Math.Ceiling(a); } }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); } public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); } public static Vector2 operator *(Vector2 a, float f) { return new Vector2(a.x * f, a.y * f); } public float sqrMagnitude { get { return x * x + y * y; } } public float magnitude { get { return (float)Math.Sqrt(x * x + y * y); } } public Vector2 normalized { get { return this * (1 / Math.Max(1e-6f, magnitude)); } } }
    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } }
    public struct Vector4 { public float x, y, z, w; public static implicit operator Vector3(Vector4 v) { return new Vector3(v.x, v.y, v.z); } }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; } public static Color white { get { return new Color(1, 1, 1); } } }
    public struct Matrix4x4
    {
        public Vector3 X, Y, Z, T; public static Matrix4x4 identity { get { return TRS(new Vector3(), Quaternion.identity, Vector3.one); } }
        public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) { return new Matrix4x4 { X = q * new Vector3(s.x, 0, 0), Y = q * new Vector3(0, s.y, 0), Z = q * new Vector3(0, 0, s.z), T = p }; }
        public Vector4 GetColumn(int i) { var v = i == 0 ? X : i == 1 ? Y : i == 2 ? Z : T; return new Vector4 { x = v.x, y = v.y, z = v.z }; }
        public Vector3 MultiplyPoint3x4(Vector3 v) { return X * v.x + Y * v.y + Z * v.z + T; }
    }
    public struct Bounds { public Vector3 center, e; public Bounds(Vector3 c, Vector3 s) { center = c; e = s * 0.5f; } public void Encapsulate(Vector3 p) { } public void Expand(float f) { } public Vector3 ClosestPoint(Vector3 p) { return p; } }
    public class Shader : Object { public static Shader Find(string n) { return new Shader(); } } public class Texture2D : Object { public int anisoLevel; } public static class Resources { public static T Load<T>(string n) where T : Object, new() { return new T { name = n }; } }
    public class Material : Object { public Material(Shader s) { } public Material(Material m) { color = m.color; } public bool enableInstancing, doubleSidedGI; public Color color; public Texture2D mainTexture; public void SetFloat(string n, float f) { } }
    public class Mesh : Object
    {
        public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int>[] t = { new List<int>(), new List<int>(), new List<int>() }; public int subMeshCount; public IndexFormat indexFormat;
        public void MarkDynamic() { } public void Clear() { v.Clear(); n.Clear(); uv.Clear(); foreach (var x in t) x.Clear(); } public void SetVertices(List<Vector3> a) { v = new List<Vector3>(a); } public void SetNormals(List<Vector3> a) { n = new List<Vector3>(a); } public void SetUVs(int c, List<Vector2> a) { uv = new List<Vector2>(a); } public void SetTriangles(List<int> a, int s) { t[s] = new List<int>(a); } public void RecalculateNormals() { } public void RecalculateBounds() { }
    }
    public class Camera : Behaviour { public static Camera main; } public enum ForceMode { Force, Impulse, VelocityChange }
    public class CapsuleCollider : Collider { public Vector3 center; public float radius, height; public int direction; }
    public partial class GameObject { public T[] GetComponents<T>() { return comps.FindAll(c => c is T).ConvertAll(c => (T)(object)c).ToArray(); } }
    public partial class Object { public static void Destroy(Object o) { var c = o as Component; if (c != null) c.gameObject.comps.Remove(c); } }
    public partial class Transform { public void SetParent(Transform p, bool w) { parent = p; } }
    public partial struct Quaternion { public static Quaternion FromToRotation(Vector3 a, Vector3 b) { var x = Vector3.Cross(a, b); float d = Vector3.Dot(a, b); if (x.magnitude < 1e-5f) return d > 0 ? identity : AngleAxis(180, Vector3.up); return AngleAxis((float)Math.Atan2(x.magnitude, d) * Mathf.Rad2Deg, x); } }
    public class RenderParams { public Material material; public Bounds worldBounds; public ShadowCastingMode shadowCastingMode; public bool receiveShadows; public RenderParams(Material m) { material = m; } }
    public static class Graphics
    {
        public class Call { public Mesh mesh; public int sub; public Material mat; public Matrix4x4[] m; } public static List<Call> calls = new List<Call>();
        public static void RenderMeshInstanced(RenderParams p, Mesh mesh, int sub, Matrix4x4[] m, int n) { var c = new Matrix4x4[n]; Array.Copy(m, c, n); calls.Add(new Call { mesh = mesh, sub = sub, mat = p.material, m = c }); }
        public static void RenderMesh(RenderParams p, Mesh mesh, int sub, Matrix4x4 m) { calls.Add(new Call { mesh = mesh, sub = sub, mat = p.material, m = new[] { m } }); }
    }
    public partial class Rigidbody { public Vector3 worldCenterOfMass { get { return WorldCoM; } } public void AddForce(Vector3 f, ForceMode m) { linearVelocity = linearVelocity + f; } public void AddForceAtPosition(Vector3 f, Vector3 p, ForceMode m) { linearVelocity = linearVelocity + f / mass; var r = Vector3.Cross(p - WorldCoM, f); angularVelocity = angularVelocity + new Vector3(0, r.y / inertiaTensor.y, 0); } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } } public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int i) { } }
}
namespace UnityEngine.Rendering { public enum ShadowCastingMode { On, Off } public enum IndexFormat { UInt16, UInt32 } }
namespace RaceLimit
{
    using UnityEngine;
    public class RaceCar : MonoBehaviour { public void Shoved() { } public void Shoved(object a) { } public void Shoved(object a, object b) { } public Rigidbody body; public void Knock(float dv, bool front, bool other) { Console.WriteLine("      damage from the foam: like a " + (dv * 3.6f).ToString("0") + " km/h stop"); } }
    public class TrackInfo : MonoBehaviour
    {
        public class Data { public string slug = "test"; public float half; public float[] x, y, z, wallL, wallR, wallYL, wallYR; public int[] tecL, tecR; } public Data data;
        public Vector3[] centre, forward, left; public float[] dist; public float length; public int N { get { return centre.Length; } }
        public bool Load() { int n = data.x.Length; centre = new Vector3[n]; forward = new Vector3[n]; left = new Vector3[n]; dist = new float[n]; for (int i = 0; i < n; i++) centre[i] = new Vector3(-data.x[i], data.y[i], data.z[i]);
            for (int i = 0; i < n; i++) { var f = centre[(i + 2) % n] - centre[(i - 2 + n) % n]; f.y = 0; f = f.normalized; forward[i] = f; left[i] = -Vector3.Cross(Vector3.up, f); if (i > 0) dist[i] = dist[i - 1] + Vector3.Distance(centre[i], centre[i - 1]); } length = dist[n - 1] + Vector3.Distance(centre[0], centre[n - 1]); return true; }
        public int Wrap(int i) { return ((i % N) + N) % N; }
        public Vector3 Beside(int i, float lat, float y) { var p = centre[i] + left[i] * lat; p.y = y; return p; }
        public float Lateral(Vector3 p, int i) { return Vector3.Dot(p - centre[i], left[i]); }
        public int Nearest(Vector3 p, int g, int w) { int b = 0; float bd = 1e9f; if (g < 0) { for (int i = 0; i < N; i++) { var d = p - centre[i]; d.y = 0; if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; b = i; } } return b; } for (int k = -w; k <= w; k++) { int i = Wrap(g + k); var d = p - centre[i]; d.y = 0; if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; b = i; } } return b; }
        public int Nearest(Vector3 p) { return Nearest(p, -1, 0); }
    }
}
