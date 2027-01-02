// The crews in the pit lane under a red flag, as the game builds them (PitLineShape.cs), for preview.mjs to draw (MARSHALS=out.json).
//   mcs -langversion:7.2 -out:/tmp/pitview.exe ../sim/SimUnity.cs ../puffs/More.cs PitView.cs ../../../unity/com.racelimit.game/Runtime/{MarshalShape,PitLineShape}.cs
//   mono /tmp/pitview.exe <circuit>.track.json out.json 'pd|#suit|#second|NAME' …        BLANKETS=1 TENT=0…1 (how far open) KIT=1 OFF=0…1 (stepping back)   GRID=1: in the first grid places instead, pd: which
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Globalization; using System.Text; using RaceLimit; using UnityEngine;
namespace RaceLimit { public enum SurfaceKind { Track } }
namespace UnityEngine { public struct Rect { public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } } }
static class PitView
{
    static float[] Arr(string j, string k) { int i = j.IndexOf("\"" + k + "\":[") + k.Length + 4, e = j.IndexOf(']', i); return j.Substring(i, e - i).Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); }
    static void Main(string[] a)
    {
        string J = File.ReadAllText(a[0]); float[] X = Arr(J, "pitX"), Y = Arr(J, "pitY"), Z = Arr(J, "pitZ"), D = Arr(J, "pitDist"); var all = new StringBuilder("{\"parts\":["); bool first = true; Func<string, bool> on = k => Environment.GetEnvironmentVariable(k) == "1"; float off = float.Parse(Environment.GetEnvironmentVariable("OFF") ?? "0", CultureInfo.InvariantCulture);
        float tent = float.Parse(Environment.GetEnvironmentVariable("TENT") ?? "0", CultureInfo.InvariantCulture), fold = 0.09f + 0.91f * tent * tent * (3 - 2 * tent), fw = tent * tent * (3 - 2 * tent); var names = new[] { "steel", "", "dark", "skin", "white", "roof", "sign", "fence" }; var spots = new List<string>();
        foreach (var q in a.Skip(2))
        {
            var p = q.Split('|'); float pd = float.Parse(p[0], CultureInfo.InvariantCulture); if (on("GRID")) { X = Arr(J, "x"); Y = Arr(J, "y"); Z = Arr(J, "z"); D = Enumerable.Range(0, X.Length).Select(n => (float)n).ToArray(); } int spot = (int)pd; float lat = 0; if (on("GRID")) { lat = spot % 2 == 0 ? 2.9f : -2.9f; pd = X.Length - 8 - 8 * spot; } int i = 0; while (i < D.Length - 2 && D[i + 1] < pd) i++; float t = (pd - D[i]) / (D[i + 1] - D[i]); Vector3 A = new Vector3(X[i], Y[i], Z[i]), B = new Vector3(X[i + 1], Y[i + 1], Z[i + 1]), o = A + (B - A) * t, f = new Vector3(B.x - A.x, 0, B.z - A.z).normalized, r = new Vector3(-f.z, 0, f.x); o = o - r * lat; // (three.js: right-handed)
            spots.Add(string.Format(CultureInfo.InvariantCulture, "[{0:0.###},{1:0.###},{2:0.###},{3:0.####},{4:0.####}]", o.x, o.y, o.z, f.x, f.z)); if (p.Length < 2) continue;
            foreach (int part in new[] { 0, 1, 2, 3, 4 })
            {
                if (part == 2 && !on("BLANKETS") || part == 3 && tent <= 0 || part == 4 && !on("KIT") || part < 2 && off >= 1) continue; var M = MarshalShape.New(); if (part == 0) PitLineShape.Crew(M, -1); else if (part == 1) PitLineShape.Crew(M, 1); else if (part == 2) PitLineShape.Blankets(M); else if (part == 3) PitLineShape.Gazebo(M); else PitLineShape.Kit(M); Vector3 at = o + r * (part == 0 ? -off * 1.1f : part == 1 ? off * 1.1f : part == 3 ? (1 - fw) * 2.25f : 0);
                for (int k = 0; k < M.Length; k++) { var m = M[k]; if (m.t.Count == 0) continue; if (!first) all.Append(','); first = false; Func<float, string> F = v => v.ToString("0.####", CultureInfo.InvariantCulture); Func<Vector3, Vector3> T = v => part == 3 ? r * (v.x * fold) + Vector3.up * (v.y * (0.82f + 0.18f * fw)) + f * (v.z * fold) : r * v.x + Vector3.up * v.y + f * v.z;
                    all.Append("{\"m\":\"" + (k == 1 ? p[1] : k == 5 && p.Length > 2 ? p[2] : k == 6 && p.Length > 3 ? "sign|" + p[2] + "|" + p[1] + "|" + p[3] : k == 7 ? "screen" : names[k]) + "\",\"v\":[" + string.Join(",", m.v.Select(v => { var w = at + T(v); return F(w.x) + "," + F(w.y) + "," + F(w.z); })) + "],\"n\":[" + string.Join(",", m.n.Select(v => { var w = T(v); return F(w.x) + "," + F(w.y) + "," + F(w.z); })) + "],\"uv\":[" + string.Join(",", m.uv.Select(v => F(v.x) + "," + F(v.y))) + "],\"t\":[" + string.Join(",", Enumerable.Range(0, m.t.Count / 3).Select(z => m.t[z * 3] + "," + m.t[z * 3 + 2] + "," + m.t[z * 3 + 1])) + "]}"); }
            }
        }
        File.WriteAllText(a[1], all + "],\"signs\":[],\"flag\":\"none\",\"spots\":[" + string.Join(",", spots) + "]}"); Console.WriteLine(spots.Count + " cars, " + new FileInfo(a[1]).Length / 1000 + " kB");
    }
}
