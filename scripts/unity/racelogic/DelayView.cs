// The delayed start for the preview: the marshals sweeping (MarshalShape.Sweep), the water off their brooms (RLPuffs.Splash) and the
// television shots (DelayShots), a file of each for every thirtieth of a second: m0.json (MARSHALS=), p0.json (PUFFS=), c0.json (the camera).
//   mcs -langversion:7.2 -out:/tmp/delayview.exe ../sim/SimUnity.cs ../puffs/More.cs DelayView.cs ../../../unity/com.racelimit.game/Runtime/{MarshalShape,DelayShots,RLPuffs}.cs
//   mono /tmp/delayview.exe <track.json> <folder> <seconds into it> <frames> [<seconds into it> <frames> …]
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using UnityEngine; using RaceLimit;
namespace RaceLimit { public enum SurfaceKind { Track, Kerb, Line, Gravel, Grass, Sand, Runoff } }
namespace UnityEngine { public struct Rect { public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } } }
static class DelayView
{
    static float[] Arr(string j, string k) { int i = j.IndexOf("\"" + k + "\":[") + k.Length + 4, e = j.IndexOf(']', i); return j.Substring(i, e - i).Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); }
    static float[] X, Y, Z; static int N; static int W(int i) { return ((i % N) + N) % N; } static string G(float v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }
    static void At(float s, float lat, out Vector3 p, out Vector3 f, out Vector3 l) { int i = (int)Math.Floor(s), j = W(i + 1); float t = s - i; i = W(i); int a = W(i - 2), b = W(i + 3); f = new Vector3(X[b] - X[a], 0, Z[b] - Z[a]); f = f * (1f / f.magnitude); l = new Vector3(f.z, 0, -f.x); p = new Vector3(X[i] + (X[j] - X[i]) * t, Y[i] + (Y[j] - Y[i]) * t, Z[i] + (Z[j] - Z[i]) * t) + l * lat; }
    static Vector3 P(float s, float lat, float up) { Vector3 p, f, l; At(s, lat, out p, out f, out l); return p + Vector3.up * up; }
    static void Main(string[] a)
    {
        string J = File.ReadAllText(a[0]); X = Arr(J, "x"); Y = Arr(J, "y"); Z = Arr(J, "z"); N = X.Length; int hi = J.IndexOf("\"half\":") + 7; float half = float.Parse(J.Substring(hi, J.IndexOf(',', hi) - hi), CultureInfo.InvariantCulture); Directory.CreateDirectory(a[1]);
        string[] names = { "steel", "orange", "dark", "skin", "white", "roof", "sign", "fence" }; var pose = new MarshalShape.Part[MarshalShape.SWEEP][]; for (int i = 0; i < pose.Length; i++) { pose[i] = MarshalShape.New(); MarshalShape.Sweep(pose[i], i / (float)pose.Length); } int wrote = 0; var R = new System.Random(4); var men = MarshalShape.Sweepers(half);
        for (int c = 2; c + 1 < a.Length; c += 2)
        {
            float from = float.Parse(a[c], CultureInfo.InvariantCulture), dt = 1f / 60f; int frames = int.Parse(a[c + 1]); var F = new RLPuffs(1500) { wind = new Vector3(2.2f, 0, 1f) }; Vector3 cv = Vector3.zero;
            for (int n = -90; n < frames * 2; n++)
            {
                float t = from + n * dt; var parts = new List<string>(); bool shot = n >= 0 && n % 2 == 0;
                var V = new Dictionary<int, StringBuilder[]>(); var count = new int[names.Length]; for (int k = 0; k < names.Length; k++) V[k] = new[] { new StringBuilder(), new StringBuilder(), new StringBuilder() };
                foreach (var m in men)
                {
                    float u = Mathf.Repeat(t / MarshalShape.ROUND + m.w, 1f); Vector3 p, f, l; At(m.x + MarshalShape.WALK * t / MarshalShape.ROUND, m.y, out p, out f, out l); float tn = m.z * Mathf.Deg2Rad; Vector3 go = f * Mathf.Cos(tn) + l * Mathf.Sin(tn), rt = new Vector3(-go.z, 0, go.x); Vector2 b = MarshalShape.Broom(u);
                    if (b.y < 0.005f && Mathf.Repeat(u * 2f, 1f) > 0.06f && R.NextDouble() < dt * 34f) F.Splash(p + go * b.x, go, rt, MarshalShape.BROOM, 1f, p.y);
                    if (shot) { var M = pose[Mathf.FloorToInt(u * pose.Length) % pose.Length]; for (int k = 0; k < M.Length; k++) { foreach (var v in M[k].v) { var w = p + rt * v.x + Vector3.up * v.y + go * v.z; V[k][0].Append(G(w.x) + "," + G(w.y) + "," + G(w.z) + ","); } foreach (var v in M[k].n) { var w = rt * v.x + Vector3.up * v.y + go * v.z; V[k][1].Append(G(w.x) + "," + G(w.y) + "," + G(w.z) + ","); } for (int q = 0; q < M[k].t.Count; q += 3) V[k][2].Append((count[k] + M[k].t[q]) + "," + (count[k] + M[k].t[q + 2]) + "," + (count[k] + M[k].t[q + 1]) + ","); count[k] += M[k].v.Count; } }
                }
                F.Step(dt); if (!shot) continue; Vector3 eye, look; float fov; DelayShots.At(t, half, P, out eye, out look, out fov); Vector3 ah = (look - eye).normalized, right = Vector3.Cross(Vector3.up, ah).normalized, up = Vector3.Cross(ah, right);
                for (int k = 0; k < names.Length; k++) if (count[k] > 0) parts.Add("{\"m\":\"" + names[k] + "\",\"v\":[" + V[k][0].ToString().TrimEnd(',') + "],\"n\":[" + V[k][1].ToString().TrimEnd(',') + "],\"uv\":[" + string.Join(",", Enumerable.Repeat("0", count[k] * 2)) + "],\"t\":[" + V[k][2].ToString().TrimEnd(',') + "]}");
                File.WriteAllText(a[1] + "/m" + wrote + ".json", "{\"parts\":[" + string.Join(",", parts) + "],\"signs\":[],\"flag\":\"none\"}"); File.WriteAllText(a[1] + "/c" + wrote + ".json", "{\"t\":" + G(t) + ",\"eye\":[" + G(eye.x) + "," + G(eye.y) + "," + G(eye.z) + "],\"look\":[" + G(look.x) + "," + G(look.y) + "," + G(look.z) + "],\"fov\":" + G(fov) + "}");
                F.Draw(eye, right, up, ah, cv, new Vector3(0.3f, 0.9f, 0.2f), new Color(0.3f, 0.31f, 0.33f), new Color(0.5f, 0.53f, 0.57f)); int nq = F.quads * 4; var o = new StringBuilder("{\"v\":["); o.Append(string.Join(",", F.v.Take(nq).SelectMany(q => new[] { G(q.x), G(q.y), G(q.z) }))); o.Append("],\"u\":["); o.Append(string.Join(",", F.uv.Take(nq).SelectMany(q => new[] { G(q.x), G(q.y), G(q.z), G(q.w) }))); o.Append("],\"c\":["); o.Append(string.Join(",", F.col.Take(nq).SelectMany(q => new[] { G(q.r), G(q.g), G(q.b), G(q.a) }))); o.Append("],\"t\":["); o.Append(string.Join(",", F.tri.Take(F.quads * 6))); o.Append("],\"pic\":\"" + (wrote == 0 ? Convert.ToBase64String(RLPuffs.Picture(256)) : "") + "\"}"); File.WriteAllText(a[1] + "/p" + wrote + ".json", o.ToString()); wrote++;
            }
        }
        Console.WriteLine(wrote + " frames, half " + half + ", " + pose[0].Sum(q => q.v.Count) + " points a man");
    }
}
