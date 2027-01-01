// Runs the game's particles (RLPuffs.cs) through a scene and writes what they'd draw, for preview.mjs (PUFFS=…):
//   mono puffs.exe <track.json> <out.json> <scene> <sample> <m left> <camera: sample@left> <height> <back> <ahead> <look left> <look height>
// (spray: rain, with WATER=0..1 and more cars as ALSO="metres ahead@m left;…"; V=m/s)
// scenes: spray, lock (fronts locked from 300 km/h), spin, gravel, grass, sparks, crash, start
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using UnityEngine; using RaceLimit;
static class Program
{
    static float[] Arr(string j, string k) { int i = j.IndexOf("\"" + k + "\":[") + k.Length + 4, e = j.IndexOf(']', i); return j.Substring(i, e - i).Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); }
    static float[] X, Y, Z; static int N; static int W(int i) { return ((i % N) + N) % N; }
    static void At(float s, float lat, out Vector3 p, out Vector3 f, out Vector3 l) { int i = (int)Math.Floor(s), j = W(i + 1); float t = s - i; i = W(i); int a = W(i - 2), b = W(i + 3); f = new Vector3(X[b] - X[a], 0, Z[b] - Z[a]); f = f * (1f / f.magnitude); l = new Vector3(f.z, 0, -f.x); p = new Vector3(X[i] + (X[j] - X[i]) * t, Y[i] + (Y[j] - Y[i]) * t, Z[i] + (Z[j] - Z[i]) * t) + l * lat; }
    static void Main(string[] a)
    {
        string J = File.ReadAllText(a[0]); X = Arr(J, "x"); Y = Arr(J, "y"); Z = Arr(J, "z"); N = X.Length; Func<int, float> F = (k) => float.Parse(a[k], CultureInfo.InvariantCulture); string sc = a[2]; float s1 = F(3), lat = F(4);
        var P = new RLPuffs(2800) { wind = new Vector3(0.9f, 0, 0.5f) }; float dt = 1f / 100f, T = sc == "crash" ? 0.5f : 2.6f, acc = 0, v1 = 0, v0 = 0; int most = 0;
        if (sc == "lock") { v0 = 70; acc = -17; } else if (sc == "spin") { v0 = 34; acc = -9; } else if (sc == "gravel") { v0 = 46; acc = -10; } else if (sc == "grass") { v0 = 62; acc = -3; } else if (sc == "sparks") v0 = 88; else if (sc == "crash") { v0 = 30; acc = -8; } else if (sc == "spray") v0 = float.Parse(Environment.GetEnvironmentVariable("V") ?? "65", CultureInfo.InvariantCulture); else if (sc == "start") { v0 = 0; acc = 9; }
        // (so that it ends at s1)
        float dist = v0 * T + 0.5f * acc * T * T; var last = new Vector3[4]; Vector3 cv = Vector3.zero; var clock = System.Diagnostics.Stopwatch.StartNew(); double draw = 0; var R = new System.Random(3);
        var cs = a[5].Split('@'); Vector3 cp, cf, cl; At(float.Parse(cs[0], CultureInfo.InvariantCulture), float.Parse(cs[1], CultureInfo.InvariantCulture), out cp, out cf, out cl); int ci = W((int)float.Parse(cs[0])); cp = cp - cf * F(7) + Vector3.up * F(6); Vector3 look = new Vector3(X[ci], Y[ci], Z[ci]) + cl * F(9) + cf * F(8) + Vector3.up * F(10), ah = look - cp; ah = ah * (1f / ah.magnitude); Vector3 rt = Vector3.Cross(Vector3.up, ah); rt = rt * (1f / rt.magnitude); Vector3 up = Vector3.Cross(ah, rt); bool follow = Environment.GetEnvironmentVariable("FOLLOW") != null;
        for (float t = 0; t < T; t += dt)
        {
            float s = s1 - dist + v0 * t + 0.5f * acc * t * t, v = v0 + acc * t; Vector3 p, f, l; At(s, lat, out p, out f, out l); Vector3 vel = f * v; if (follow) cv = vel; float yaw = sc == "spin" ? t * 3.4f : 0; Vector3 fx = f * Mathf.Cos(yaw) + l * Mathf.Sin(yaw), lx = l * Mathf.Cos(yaw) - f * Mathf.Sin(yaw);
            for (int k = 0; k < 4; k++)
            {
                Vector3 w = p + fx * (k < 2 ? 1.65f : -1.65f) + lx * (k % 2 == 0 ? 0.78f : -0.78f); if (t == 0) { last[k] = w; continue; }
                if (sc == "lock" && k < 2) P.Smoke(k, last[k], w, vel, 1f); if (sc == "spin") P.Smoke(k, last[k], w, vel, 0.9f); if (sc == "start" && k > 1 && v < 24) P.Smoke(k, last[k], w, vel, 0.55f * (1 - v / 30));
                if (sc == "gravel") P.Dust(k, last[k], w, vel, SurfaceKind.Gravel, false, 0.3f, Lin(RLPuffs.Gravel)); if (sc == "grass") P.Dust(k, last[k], w, vel, k % 2 == 0 ? SurfaceKind.Grass : SurfaceKind.Track, false, 0.2f, Lin(RLPuffs.Earth)); last[k] = w;
            }
            if (sc == "spray") foreach (var o9 in ("0@" + lat.ToString(CultureInfo.InvariantCulture) + ";" + (Environment.GetEnvironmentVariable("ALSO") ?? "")).Split(';').Where(x => x != "").Select((x, n) => new { n, d = x.Split('@').Select(y => float.Parse(y, CultureInfo.InvariantCulture)).ToArray() })) { Vector3 p2, f2, l2; At(s + o9.d[0], o9.d[1], out p2, out f2, out l2); P.Spray(o9.n, p2 - f2 * 1.9f, f2 * -1f, l2 * -1f, f2 * v, float.Parse(Environment.GetEnvironmentVariable("WATER") ?? "0.6", CultureInfo.InvariantCulture), dt); }
            if (sc == "sparks" && (t % 0.5f) > 0.12f) P.Sparks(p - f * 1.1f + Vector3.up * 0.03f, vel, Vector3.zero, 0.22f, R.Next(0, 16), p.y);
            if (sc == "crash" && t == 0) { P.Shards(p + f * 2.2f + l * 0.8f + Vector3.up * 0.3f, vel, l * -1f, 17, Lin(new Color(0.96f, 0.65f, 0.14f)), Lin(new Color(0.09f, 0.09f, 0.11f)), p.y); } if (sc == "crash" && t < 0.5f) P.Sparks(p + l * 0.95f + f * 1.6f + Vector3.up * 0.35f, vel, l * -1f, 0.1f, 14, p.y);
            P.Step(dt); var d0 = clock.Elapsed.TotalMilliseconds; P.Draw(cp, rt, up, ah, cv, Vector3.up, Color.white, Color.white); draw += clock.Elapsed.TotalMilliseconds - d0; most = Math.Max(most, P.n); v1 = v;
        }
        var q = Environment.GetEnvironmentVariable("SUN"); var S = q != null ? q.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray() : new float[] { 0.5f, 0.7f, 0.4f, 1.05f, 0.95f, 0.8f, 0.33f, 0.37f, 0.44f };
        P.Draw(cp, rt, up, ah, cv, new Vector3(S[0], S[1], S[2]), new Color(S[3], S[4], S[5]), new Color(S[6], S[7], S[8]));
        var b = new StringBuilder("{\"v\":["); int nq = P.quads * 4; Func<float, string> G = (x) => x.ToString("0.####", CultureInfo.InvariantCulture);
        b.Append(string.Join(",", P.v.Take(nq).SelectMany(x => new[] { G(x.x), G(x.y), G(x.z) }))); b.Append("],\"u\":["); b.Append(string.Join(",", P.uv.Take(nq).SelectMany(x => new[] { G(x.x), G(x.y), G(x.z), G(x.w) }))); b.Append("],\"c\":["); b.Append(string.Join(",", P.col.Take(nq).SelectMany(x => new[] { G(x.r), G(x.g), G(x.b), G(x.a) })));
        b.Append("],\"t\":["); b.Append(string.Join(",", P.tri.Take(P.quads * 6))); b.Append("],\"pic\":\"" + Convert.ToBase64String(RLPuffs.Picture(256)) + "\"}"); File.WriteAllText(a[1], b.ToString());
        Console.WriteLine(sc + ": " + P.n + " now, " + most + " at most, ends at " + (v1 * 3.6f).ToString("0") + " km/h, " + (draw / (T / dt)).ToString("0.00") + " ms to draw each time");
    }
    static Color Lin(Color c) { return new Color(Mathf.Pow(c.r, 2.2f), Mathf.Pow(c.g, 2.2f), Mathf.Pow(c.b, 2.2f)); }
}
