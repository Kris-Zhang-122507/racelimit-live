using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The weather of a session: clouds and rain that drift over the circuit with the wind, how wet each part of the road is, and
    // what that does to each tyre. Nothing Unity draws in here (RLWeatherSky shows it), so scripts/unity/racelogic can run races in
    // it. One source for everything: what you see coming over the horizon is what wets the road and what the other cars plan for.
    //
    //  - a shower is a cell that forms, grows, crosses and fades: dark cloud, and rain under its middle
    //  - it takes its time, as real ones do: the cloud stands on the horizon 10 to 20 minutes before, it gets darker for several, and
    //    the first rain is drizzle. In a short race you may only see it coming
    //  - the road is kept in sections of about 30 m: rain wets them, they drain and dry, sooner on the racing line
    public class RLWeather
    {
        public const int DRY = 0, CHANGEABLE = 1, WET = 2, RANDOM = 3, STORM = 4, INTER = 3, FULLWET = 4; // (the last two: tyres)
        public static readonly string[] PlanNames = { "Dry", "Changeable", "Wet", "Random", "Thunderstorm" };

        public struct Cell { public float x, z, r, peak, born, full, fade, gone, seed; public bool thunder; } // where its middle is at the start (m), how big, how hard it rains, and when (s)
        public Cell[] cells = new Cell[0]; public Vector2 wind; public float clear = 0.3f, heavy = 0.5f; // (how much of the sky the other clouds cover: away from rain, and round it)
        public float t; public int plan; public bool on { get { return plan != DRY; } }

        readonly float[] sx, sz; readonly float len; public readonly int M; public Vector2 mid;
        public readonly float[] water, lineWater, rain;       // each section: 0 dry … 1 as wet as it gets; beside the line, on it; and how hard it's raining there
        public float meanWater, meanLine, meanRain;           // round the lap
        public float[] ahead = new float[31];                 // how wet the line should be, every 20 s from now (what the teams plan with)
        public float rainIn = -1, stopsIn = -1;               // seconds until it rains on the circuit, or stops (-1: not in the next half hour)
        float due, planned = -99;

        // ---- how much grip each tyre has left: soft, medium and hard (slicks), intermediates, full wets ----
        static readonly float[] AtW = { 0f, 0.06f, 0.14f, 0.3f, 0.5f, 0.75f, 1f };
        static readonly float[][] Left =
        {
            new[] { 1f, 0.955f, 0.875f, 0.73f, 0.6f, 0.51f, 0.45f },
            new[] { 0.86f, 0.89f, 0.905f, 0.895f, 0.855f, 0.745f, 0.65f },
            new[] { 0.78f, 0.81f, 0.835f, 0.85f, 0.842f, 0.815f, 0.77f },
        };
        public static float Grip(int tyre, float w)
        {
            if (w <= 0 && tyre < INTER) return 1f; var a = Left[tyre < INTER ? 0 : tyre == INTER ? 1 : 2]; w = Mathf.Clamp01(w);
            int i = 0; while (i < AtW.Length - 2 && AtW[i + 1] < w) i++; float f = Mathf.Clamp01((w - AtW[i]) / (AtW[i + 1] - AtW[i])); return a[i] + (a[i + 1] - a[i]) * f;
        }
        // standing water lifts a tyre off the road at speed (aquaplaning): what's left of its grip, v in m/s, standing 0 to 1. Deep grooves clear it, slicks can't
        public static float Floats(int tyre, float standing, float v) { return standing <= 0 ? 1f : 1f - Mathf.Clamp01(standing) * S(18f, 72f, v) * (tyre < INTER ? 0.6f : tyre == INTER ? 0.3f : 0.12f); }
        // wet tyres on a dry road overheat and wear out in a few laps
        public static float Wear(int tyre, float w) { return tyre < INTER ? 1f - 0.5f * Mathf.Clamp01(w * 3f) : 1f + (tyre == INTER ? 4f : 7f) * Mathf.Clamp01(1f - w / (tyre == INTER ? 0.13f : 0.3f)); }
        public static int Best(float w) { float g = Mathf.Max(Grip(0, w), 0); int b = 0; for (int k = INTER; k <= FULLWET; k++) if (Grip(k, w) > g) { g = Grip(k, w); b = k; } return b; }

        // x, z: the middle of the road, evenly along the lap. plan as chosen in the menu, chance: how often it rains here; secs: how long the session should last
        public RLWeather(float[] x, float[] z, float length, int want, float chance, float secs, System.Random rnd)
        {
            len = length; M = Mathf.Clamp(Mathf.RoundToInt(length / 30f), 40, 256); sx = new float[M]; sz = new float[M]; water = new float[M]; lineWater = new float[M]; rain = new float[M];
            for (int i = 0; i < M; i++) { int j = (int)((long)i * x.Length / M); sx[i] = x[j]; sz[i] = z[j]; mid += new Vector2(x[j], z[j]) * (1f / M); }
            System.Func<float> R = () => (float)rnd.NextDouble();
            if (want == RANDOM) { float u = R(); want = u < chance * 0.35f ? WET : u < chance ? CHANGEABLE : DRY; }
            plan = want; if (!on) { Plan(); return; }
            float a = R() * 6.2832f, speed = 8f + 6f * R(); Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), across = new Vector2(-dir.y, dir.x); wind = dir * speed;
            var list = new List<Cell>(); secs = Mathf.Clamp(secs, 240f, 7200f);
            System.Action<float, float, float> shower = (from, lasts, peak) =>
            {   // (rain falls under about the middle 0.75 of it)
                float r = Mathf.Max(2600f, lasts * speed / 1.5f); Vector2 c = mid - dir * (speed * from + 0.75f * r) + across * (r * 0.5f * (R() - 0.5f));
                list.Add(new Cell { x = c.x, z = c.y, r = r, peak = peak, born = from - 1500f - 600f * R(), full = from - 240f, fade = from + lasts * 0.8f, gone = from + lasts * 1.5f + 200f, seed = 7f + 50f * R(), thunder = peak > 0.78f && R() < 0.5f });
            };
            if (plan == CHANGEABLE)
            {
                float from = Mathf.Lerp(240f, Mathf.Max(960f, secs * 0.7f), R()), lasts = Mathf.Lerp(480f, 1700f, R()); shower(from, lasts, 0.4f + 0.6f * R());
                if (R() < 0.45f) { from += lasts + 500f + 900f * R(); shower(from, Mathf.Lerp(300f, 1000f, R()), 0.3f + 0.6f * R()); }
                clear = 0.26f + 0.14f * R(); heavy = 0.5f;
            }
            else
            {
                float r = 16000f + speed * secs; bool eases = R() < 0.4f; Vector2 c = mid - dir * (r * 0.35f); float end = eases ? secs * (0.45f + 0.3f * R()) : 99999f;
                float hard = plan == STORM ? 0.95f : 0.5f + 0.4f * R(); list.Add(new Cell { thunder = plan == STORM || hard > 0.78f && R() < 0.5f, x = c.x, z = c.y, r = r, peak = hard, born = -2000f, full = -1500f, fade = end, gone = end + 260f, seed = 7f + 50f * R() }); clear = 0.55f; heavy = 0.85f;
            }
            cells = list.ToArray();
            // (a wet day: it has been raining for a while)
            if (plan == WET || plan == STORM) for (int i = 0; i < M; i++) { rain[i] = Rain(sx[i], sz[i], 0); water[i] = Soaked(rain[i]); lineWater[i] = water[i] * 0.85f; }
            Means(); Plan();
        }

        static float S(float a, float b, float x) { float q = Mathf.Clamp01((x - a) / (b - a)); return q * q * (3f - 2f * q); }
        static float H(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f; } }
        static float Noise(float x, float y) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float a = x - i, b = y - j; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); return Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), a), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), a), b); }
        public static float Grown(Cell c, float at) { return S(c.born, c.full, at) * (1f - S(c.fade, c.gone, at)); }
        static float Edge(float d) { float q = Mathf.Clamp01((0.95f - d) / 0.62f); return q * q * (2.4f - 1.4f * q); } // (drizzle first, and harder towards the middle)
        // how hard it rains at a place (0 … 1), `at` seconds into the session
        public float Rain(float x, float z, float at)
        {
            float dry = 1f; foreach (var c in cells)
            {
                float g = Grown(c, at); if (g < 0.02f) continue; float dx = (x - c.x - wind.x * at) / c.r, dz = (z - c.z - wind.y * at) / c.r, d2 = dx * dx + dz * dz; if (d2 > 1.3f) continue;
                float d = Mathf.Sqrt(d2) + 0.26f * (Noise(dx * 2.3f + c.seed, dz * 2.3f + 9f) - 0.5f); float k = c.r / 1400f; float patchy = 0.55f + 0.9f * Noise(dx * k * 2f + c.seed, dz * k * 2f);
                dry *= 1f - Mathf.Clamp01(c.peak * S(0.25f, 0.9f, g) * Edge(d) * patchy);
            }
            return 1f - dry;
        }
        // how near a thunderstorm is: 0 none … 1 over this place
        public float Thunder(float x, float z) { float most = 0; foreach (var c in cells) if (c.thunder) { float dx = (x - c.x - wind.x * t) / c.r, dz = (z - c.z - wind.y * t) / c.r; most = Mathf.Max(most, Grown(c, t) * S(1.5f, 0.6f, Mathf.Sqrt(dx * dx + dz * dz))); } return most * S(0.3f, 0.7f, Hardest()); }
        float Hardest() { float m = 0; foreach (var c in cells) if (c.thunder) m = Mathf.Max(m, c.peak); return m; }
        // the rain lets up (while a start is delayed, or a race stopped, because of it)
        public void Ease(float dt, float to) { for (int i = 0; i < cells.Length; i++) cells[i].peak = Mathf.MoveTowards(cells[i].peak, Mathf.Min(cells[i].peak, to), dt * 0.0011f); }
        // how much of the sky is covered there
        public float Cover(float x, float z, float at)
        {
            float most = 0; foreach (var c in cells) { float dx = (x - c.x - wind.x * at) / c.r, dz = (z - c.z - wind.y * at) / c.r, d = Mathf.Sqrt(dx * dx + dz * dz); most = Mathf.Max(most, Grown(c, at) * S(1.45f, 0.85f, d)); }
            return Mathf.Lerp(clear, 1f, most);
        }

        // the road under a roof stays dry (each metre of the lap: has it got one?)
        public void Roofs(bool[] roof) { System.Array.Resize(ref covered, M); for (int i = 0; i < M; i++) { int n = 0, a = (int)((long)i * roof.Length / M), b = (int)((long)(i + 1) * roof.Length / M); for (int j = a; j < b; j++) if (roof[j]) n++; covered[i] = n * 2 > b - a; if (covered[i]) rain[i] = water[i] = lineWater[i] = 0; } Means(); }
        bool[] covered = new bool[0];
        static float Soaked(float r) { return r < 0.015f ? 0 : Mathf.Min(1f, Mathf.Pow(r, 0.8f)); }
        // `cars`: how many are out there (they dry the line)
        public void Step(float dt, int cars)
        {
            if (!on) return; t += dt; due += dt; if (due < 0.5f) return; float d = due; due = 0; float busy = Mathf.Clamp01(cars / 14f);
            for (int i = 0; i < M; i++) { rain[i] = covered.Length > i && covered[i] ? 0 : Rain(sx[i], sz[i], t); Wet(ref water[i], ref lineWater[i], rain[i], d, busy); }
            Means(); if (t - planned > 5f) Plan(busy);
        }
        static void Wet(ref float w, ref float l, float r, float d, float busy)
        {
            float to = Soaked(r), tl = to * (0.92f - 0.12f * busy);
            if (to > w) w += (to - w) * Mathf.Min(1f, d / 100f); else w = Mathf.Max(to, w - ((w - to) / 260f + 0.0009f) * d);
            if (tl > l) l += (tl - l) * Mathf.Min(1f, d / 120f); else l = Mathf.Max(tl, l - ((l - tl) / (230f - 90f * busy) + 0.0006f + 0.0005f * busy) * d);
        }
        void Means() { float a = 0, b = 0, c = 0; for (int i = 0; i < M; i++) { a += water[i]; b += lineWater[i]; c += rain[i]; } meanWater = a / M; meanLine = b / M; meanRain = c / M; }
        // what's coming: how hard it will rain on the circuit, and what that leaves on the road
        float Later(float at) { float q = 0; for (int i = 0; i < 6; i++) { int j = i * M / 6; q += Rain(sx[j], sz[j], at); } return q / 6f; }
        void Plan(float busy = 1f)
        {
            planned = t; float w = meanWater, l = meanLine; for (int k = 0; k < ahead.Length; k++) { ahead[k] = l; if (!on) continue; for (int q = 0; q < 2; q++) Wet(ref w, ref l, Later(t + k * 20f + q * 10f), 10f, busy); }
            rainIn = stopsIn = -1; if (!on) return; bool now = Later(t) > 0.03f;
            for (float s = 0; s < 1800f; s += s < 300f ? 10f : 30f) { bool r = Later(t + s) > 0.03f; if (!now && r) { rainIn = s; break; } if (now && !r) { stopsIn = s; break; } } if (now) rainIn = 0;
        }
        // the road where a tyre is: metres along the lap, and how far off the racing line
        public float WaterAt(float s, float offLine)
        {
            if (!on) return 0; float f = s / len * M; f -= Mathf.Floor(f / M) * M; int i = (int)f % M, j = (i + 1) % M; f -= Mathf.Floor(f); float k = S(0.9f, 2.6f, Mathf.Abs(offLine));
            return Mathf.Lerp(Mathf.Lerp(lineWater[i], lineWater[j], f), Mathf.Lerp(water[i], water[j], f), k);
        }
        public float RainAt(float s) { if (!on) return 0; float f = s / len; return rain[Mathf.Clamp((int)((f - Mathf.Floor(f)) * M), 0, M - 1)]; }
        // what it's doing, in a few words
        public string Forecast()
        {
            if (!on) return ""; if (meanRain > 0.02f || rainIn == 0) { string how = meanRain < 0.25f ? "Light rain" : meanRain < 0.6f ? "Rain" : "Heavy rain"; return stopsIn > 0 && stopsIn < 900f ? how + ", stops in " + Mins(stopsIn) : how; }
            return rainIn > 0 && rainIn < 1200f ? (rainIn < 30f ? "Rain any moment" : "Rain in " + Mins(rainIn)) : meanLine > 0.02f ? "Drying" : "No rain coming";
        }
        static string Mins(float s) { return s < 75f ? "1 min" : Mathf.RoundToInt(s / 60f) + " min"; }
        public static string Road(float w) { return w < 0.03f ? "Dry" : w < 0.13f ? "Damp" : w < 0.45f ? "Wet" : "Very wet"; }
    }
}
