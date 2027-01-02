using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // Where the marshals' light panels stand round a circuit, and what each one shows. Nothing Unity draws in here, so
    // scripts/unity/racelogic can check it. RLPanels builds and lights them.
    public static class PanelPlan
    {
        public enum Show { Dark, Yellow, DoubleYellow, Green, Blue, SafetyCar, Vsc, Chequered, Slippery, Rain, Red, StandingStart, RollingStart }
        public struct Spot { public int i; public int side; public float seen; public float post, up; } // the sample along the lap, 1 left or -1 right, how far off a driver can see it (m), and where it's fixed: its post out from the wall, its middle up from the foot of the wall

        // The real ones, as scripts/unity/marshals worked out from the FIA's circuit maps and put in the circuit's file: [sample, side, cm, cm, number x 10] each.
        // A circuit file from before that has none: then they're spread round here (below)
        public static List<Spot> Real(int[] p, int n)
        {
            var list = new List<Spot>(); if (p == null) return list; for (int k = 0; k + 4 < p.Length; k += 5) if (p[k] >= 0 && p[k] < n) list.Add(new Spot { i = p[k], side = p[k + 1] >= 0 ? 1 : -1, seen = 130f, post = p[k + 2] * 0.01f, up = p[k + 3] * 0.01f }); return list;
        }

        // One for about every 300 m (the FIA's guide asks for no more than 500), each where a driver coming along sees it from furthest away.
        public static List<Spot> Places(float[] x, float[] z, float[] wallL, float[] wallR, float length, bool[] roof)
        {
            int n = x.Length; float ds = length / n; int want = Mathf.Clamp(Mathf.RoundToInt(length / 300f), 8, 26), slack = Mathf.RoundToInt(95f / ds); var list = new List<Spot>();
            for (int k = 0; k < want; k++)
            {
                int mid = (int)((k + 0.35f) * n / want); var best = new Spot { i = -1, seen = -1 }; float top = -1;
                for (int o = -slack; o <= slack; o += Mathf.Max(1, slack / 7)) foreach (int side in new[] { 1, -1 })
                {
                    int i = ((mid + o) % n + n) % n; float w = side > 0 ? wallL[i] : wallR[i]; if (w > 48f) continue;
                    float s = Seen(x, z, wallL, wallR, n, ds, i, side * (w + 0.1f)), score = s - Mathf.Max(0, w - 9f) * 5f - (roof != null && roof.Length == n && roof[i] ? 60f : 0) - Mathf.Abs(o) * ds * 0.15f; if (score > top) { top = score; best = new Spot { i = i, side = side, seen = s, post = 0.93f, up = 2.45f }; }
                }
                if (best.i >= 0 && (list.Count == 0 || (best.i - list[list.Count - 1].i) * ds > 110f)) list.Add(best);
            }
            return list;
        }
        // how far back along the road there's a clear line to it, over nothing but the road and its run-off
        static float Seen(float[] x, float[] z, float[] wl, float[] wr, int n, float ds, int i, float lat)
        {
            Vector2 f = Dir(x, z, n, i); float px = x[i] + f.y * lat, pz = z[i] - f.x * lat, far = 0;
            for (float d = 20f; d <= 260f; d += 20f)
            {
                int j = ((i - Mathf.RoundToInt(d / ds)) % n + n) % n; bool clear = true;
                for (int q = 1; q < 10 && clear; q++)
                {
                    float t = q / 10f, ax = x[j] + (px - x[j]) * t, az = z[j] + (pz - z[j]) * t; int g = ((i - Mathf.RoundToInt(d * (1f - t) / ds)) % n + n) % n, b = g; float bd = 1e9f;
                    for (int e = -12; e <= 12; e++) { int h = ((g + e * 2) % n + n) % n; float dd = (x[h] - ax) * (x[h] - ax) + (z[h] - az) * (z[h] - az); if (dd < bd) { bd = dd; b = h; } }
                    Vector2 k = Dir(x, z, n, b); float l = (ax - x[b]) * k.y - (az - z[b]) * k.x; if (l > wl[b] + 0.05f || -l > wr[b] + 0.05f) clear = false;
                }
                if (!clear) break; far = d;
            }
            return far;
        }
        // (the way the road runs at a sample: along x, along z)
        public static Vector2 Dir(float[] x, float[] z, int n, int i) { int a = (i - 2 + n) % n, b = (i + 2) % n; float dx = x[b] - x[a], dz = z[b] - z[a], l = Mathf.Sqrt(dx * dx + dz * dz); return new Vector2(dx / Mathf.Max(1e-5f, l), dz / Mathf.Max(1e-5f, l)); }

        // What a panel `s` metres round the lap shows: race control's word first, then danger ahead, then blue for a car about to be
        // lapped, then the road itself. wet: how wet it is there, rain: how hard it's raining; green: a yellow there was just cleared
        public static Show For(RaceLogic g, float s, float wet, float rain, bool green)
        {
            if (g != null && (g.phase == RaceLogic.Phase.Racing || g.phase == RaceLogic.Phase.Finished))
            {
                if (g.control == RaceLogic.Control.Red || g.control == RaceLogic.Control.Waiting) return Show.Red; if (g.resuming && g.announced) return g.standing ? Show.StandingStart : Show.RollingStart;
                if (g.control == RaceLogic.Control.SafetyCar || g.control == RaceLogic.Control.ScIn) return Show.SafetyCar; if (g.control == RaceLogic.Control.Vsc || g.control == RaceLogic.Control.VscEnding) return Show.Vsc;
                int y = g.YellowAt(s + 1f); if (y == 2) return Show.DoubleYellow; if (y == 1) return Show.Yellow; if (green || g.control == RaceLogic.Control.Restart) return Show.Green;
                foreach (var c in g.cars) if (c.finished) return Show.Chequered;
                foreach (var c in g.cars)
                {
                    if (c.inPit || c.retired) continue; float to = g.Wrapped(s - c.s); if (to < 0 || to > 260f) continue;
                    foreach (var o in g.cars) { if (o == c || o.inPit || o.retired || o.s - c.s < g.L * 0.5f) continue; float gap = g.Wrapped(o.s - c.s); if (gap < 0 && gap > -60f) return Show.Blue; }
                }
            }
            else if (g != null && g.restarting && g.phase == RaceLogic.Phase.Formation) return Show.StandingStart;
            else if (g != null && g.phase == RaceLogic.Phase.Formation && g.phaseT < 12f) return Show.Green;
            return rain > 0.03f ? Show.Rain : wet > 0.1f ? Show.Slippery : Show.Dark;
        }

        // ---- the flags at the marshals' posts ----
        public enum Flag { None, Yellow, DoubleYellow, Green, Blue, SafetyCar, Vsc, Chequered, Slippery, White, Red }
        // What the marshals at a post do: what the panels say, but the chequered flag only at the line (first), and once you've finished every post waves a flag to you
        public static Flag Flags(RaceLogic g, float s, float wet, bool green, bool first, int post)
        {
            if (g != null && first) foreach (var c in g.cars) if (c.finished) return Flag.Chequered;
            if (g != null && g.player != null && g.player.finished) { float to = g.Wrapped(s - g.player.s); if (to > -30f && to < 420f) return post % 4 == 0 ? Flag.Yellow : post % 4 == 1 ? Flag.Blue : post % 4 == 2 ? Flag.Green : Flag.White; }
            switch (For(g, s, wet, 0, green)) { case Show.Yellow: return Flag.Yellow; case Show.DoubleYellow: return Flag.DoubleYellow; case Show.Green: return Flag.Green; case Show.Blue: return Flag.Blue; case Show.SafetyCar: return Flag.SafetyCar; case Show.Vsc: return Flag.Vsc; case Show.Slippery: return Flag.Slippery; case Show.Red: return Flag.Red; case Show.StandingStart: case Show.RollingStart: return g.control == RaceLogic.Control.ScIn && g.phase == RaceLogic.Phase.Racing ? Flag.SafetyCar : Flag.None; default: return Flag.None; }
        }
    }
}
