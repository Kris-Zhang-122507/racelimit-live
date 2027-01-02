// The marshals' posts of a circuit as the game builds them (MarshalShape.cs), written out for preview.mjs to draw (MARSHALS=out.json).
//   mcs -langversion:7.2 -out:/tmp/marshals.exe ../sim/SimUnity.cs MarshalView.cs ../../../unity/com.racelimit.game/Runtime/MarshalShape.cs
//   python3 prep.py <circuit> > c.txt ; FLAG=yellow|two|green|blue|sc|vsc|finish|slippery|white|none CLOCK=seconds mono /tmp/marshals.exe c.txt out.json
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Globalization; using System.Text; using RaceLimit; using UnityEngine;
namespace RaceLimit { public enum SurfaceKind { Track } }
namespace UnityEngine { public struct Color { } public struct Rect { public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } } }
static class MarshalView
{
    static void Main(string[] a)
    {
        var d = new Dictionary<string, float[]>(); foreach (var ln in File.ReadAllLines(a[0])) { var p = ln.Split(' '); d[p[0]] = p.Skip(1).Where(s => s.Length > 0).Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray(); }
        string flag = Environment.GetEnvironmentVariable("FLAG") ?? "yellow"; float clock = float.Parse(Environment.GetEnvironmentVariable("CLOCK") ?? "10", CultureInfo.InvariantCulture); float[] x = d["x"], z = d["z"], P = d["posts"]; int n = x.Length; var all = new StringBuilder("{\"parts\":["); var signs = new List<string>(); bool first = true;
        Action<MarshalShape.Part, string, Vector3, Vector3, Vector3, Vector3> put = (q, mat, o, ax, ay, az) =>
        {
            if (q.t.Count == 0) return; if (!first) all.Append(','); first = false; Func<float, string> F = v => v.ToString("0.####", CultureInfo.InvariantCulture); Func<Vector3, Vector3> T = v => ax * v.x + ay * v.y + az * v.z;
            all.Append("{\"m\":\"" + mat + "\",\"v\":[" + string.Join(",", q.v.Select(v => { var w = o + T(v); return F(-w.x) + "," + F(w.y) + "," + F(w.z); })) + "],\"n\":[" + string.Join(",", q.n.Select(v => { var w = T(v); return F(-w.x) + "," + F(w.y) + "," + F(w.z); })) + "],\"uv\":[" + string.Join(",", q.uv.Select(v => F(v.x) + "," + F(v.y))) + "],\"t\":[" + string.Join(",", Enumerable.Range(0, q.t.Count / 3).Select(k => q.t[k * 3] + "," + q.t[k * 3 + 2] + "," + q.t[k * 3 + 1])) + "]}");
        };
        var names = new[] { "steel", "orange", "dark", "skin", "white", "roof", "sign", "fence" }; Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        int only = int.Parse(Environment.GetEnvironmentVariable("ONLY") ?? "-1"); for (int k = 0; k < P.Length / 7; k++)
        {
            signs.Add(k == 0 && P[k * 7 + 5] == 0 ? "FINISH" : "M" + (int)P[k * 7 + 5] % 1000 / 10 + ((int)P[k * 7 + 5] % 10 == 0 ? "" : P[k * 7 + 5] >= 1000 ? ((char)('A' + (int)P[k * 7 + 5] % 10 - 1)).ToString() : "." + (int)P[k * 7 + 5] % 10)); if (only >= 0 && k != only) continue;
            int i = (int)P[k * 7], side = (int)P[k * 7 + 1], i0 = (i + n - 2) % n, i1 = (i + 2) % n; Vector3 f = new Vector3(-(x[i1] - x[i0]), 0, z[i1] - z[i0]).normalized, left = Vector3.Cross(f, Y); float lat = side * P[k * 7 + 2] / 100f, gy = P[k * 7 + 3] / 100f, deck = (P[k * 7 + 4] - P[k * 7 + 3]) / 100f; bool big = ((int)P[k * 7 + 6] & 1) != 0, open = P[k * 7 + 6] >= 2; float foot = (side > 0 ? d["wallYL"] : d["wallYR"])[i] - gy;
            Vector3 o = new Vector3(-x[i], gy, z[i]) + left * lat, az = -left * side, ax = Vector3.Cross(Y, az); int cars = Vector3.Dot(ax, f) < 0 ? 1 : -1;  var cell = new Rect((k % 8 * 128 + 1) / 1024f, (k / 8 * 51 + 1) / 512f, 126 / 1024f, 49 / 512f);
            var M = MarshalShape.New(); Vector3 look = MarshalShape.Looks(cars), lw = ax * look.x + az * look.z; Vector3 m1 = MarshalShape.Man1(deck, cars, big), m2 = MarshalShape.Man2(deck, cars, big); MarshalShape.Tower(M, deck, cars, big, cell); if (open) MarshalShape.Screen(M, big, foot, 0.3f); MarshalShape.Man(M, m1, look, 1); MarshalShape.Man(M, m2, look, 1); for (int j = 0; j < M.Length; j++) put(M[j], names[j], o, ax, Y, az);
            for (int h = 0; h < 2; h++)
            {
                int hh = h; Vector3 sh = o + ax * (h == 0 ? m1 : m2).x + Y * deck + az * (h == 0 ? m1 : m2).z; sh = MarshalShape.Shoulder(sh, lw, 1); bool board = flag == "sc" || flag == "vsc", up = flag != "none" && (h == 0 || flag == "two" || board), cloth = up && !(h == 1 && board); float t0 = clock + k * 1.37f;
                Func<float, Vector3> way = t => !up ? (Vector3.up * -1f + lw * 0.16f + Vector3.Cross(Y, lw) * 0.2f).normalized : h == 1 && board ? (Y + lw * 0.25f).normalized : flag == "slippery" ? MarshalShape.Held(lw) : MarshalShape.Wave(t, lw, flag == "two" || board ? 0.6f : 0.95f, MarshalShape.Lean(cars, hh, flag == "two" || board));
                Vector3 dir = way(t0), bx = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Z : Y).normalized, bz = Vector3.Cross(bx, dir); var A = MarshalShape.New(); MarshalShape.Arm(A); if (cloth) MarshalShape.Box(A[MarshalShape.WHITE], new Vector3(0, MarshalShape.REACH + MarshalShape.POLE / 2 - 0.08f, 0), X, Y, Z, 0.024f, MarshalShape.POLE + 0.16f, 0.024f); for (int j = 0; j < A.Length; j++) put(A[j], names[j], sh, bx, dir, bz);
                if (cloth) { var q = new MarshalShape.Part(); int c = (MarshalShape.NS + 1) * (MarshalShape.NT + 1); var v = new Vector3[c * 2]; var nn = new Vector3[c * 2]; MarshalShape.Cloth(v, Vector3.zero, way, t0, new Vector3(1.6f, 0, 0.9f), k); MarshalShape.ClothNormals(v, nn); q.v.AddRange(v); q.n.AddRange(nn); q.uv.AddRange(MarshalShape.ClothUv()); q.t.AddRange(MarshalShape.ClothTris()); put(q, "flag", sh, X, Y, Z); }
                if (h == 1 && board) { var q = MarshalShape.New(); MarshalShape.Box(q[MarshalShape.DARK], Vector3.zero, X, Y, Z, 0.98f, 0.46f, 0.02f); MarshalShape.Box(q[MarshalShape.DARK], new Vector3(0, -0.34f, 0), X, Y, Z, 0.03f, 0.3f, 0.03f); int cc = P.Length / 7 + (flag == "vsc" ? 1 : 0); MarshalShape.Sheet(q[MarshalShape.SIGN], Vector3.zero, Z, 0.92f, 0.4f, 0.013f, new Rect((cc % 8 * 128 + 1) / 1024f, (cc / 8 * 51 + 1) / 512f, 126 / 1024f, 49 / 512f)); for (int j = 0; j < q.Length; j++) put(q[j], names[j], sh + dir * (MarshalShape.REACH + 0.42f), Vector3.Cross(Y, lw), Y, lw); }
            }
        }
        signs.Add("SC"); signs.Add("VSC"); File.WriteAllText(a[1], all + "],\"signs\":[" + string.Join(",", signs.Select(s => "\"" + s + "\"")) + "],\"flag\":\"" + flag + "\"}"); Console.WriteLine(P.Length / 7 + " posts, " + new FileInfo(a[1]).Length / 1000 + " kB");
    }
}
