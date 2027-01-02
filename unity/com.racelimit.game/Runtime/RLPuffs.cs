using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // Smoke, dust, sparks, stones, grass and broken bits: where each is, how it moves and how it's drawn, all in one list and one
    // mesh. No Unity objects in here, so scripts/unity/puffs can run it and take pictures of it. RLFx puts it in the scene.
    public class RLPuffs
    {
        public enum Kind { Smoke, Dust, Spray, Spark, Bit, Shard } // (the first three are soft clouds)
        public struct P { public Kind k; public Vector3 p, v, axis; public float age, life, size, grow, alpha, rot, spin, drag, ground; public int pic; public Color c; }

        public readonly P[] q; public int n; readonly System.Random rnd = new System.Random(5); public Vector3 wind;
        readonly float[] far; readonly int[] idx; readonly Dictionary<int, float> owed = new Dictionary<int, float>();
        public readonly Vector3[] v; public readonly Vector4[] uv; public readonly Color[] col; public readonly int[] tri; public int quads;
        public RLPuffs(int max) { q = new P[max]; far = new float[max]; idx = new int[max]; v = new Vector3[max * 4]; uv = new Vector4[max * 4]; col = new Color[max * 4]; tri = new int[max * 6]; }

        float R() { return (float)rnd.NextDouble(); }
        float R(float a, float b) { return a + (b - a) * (float)rnd.NextDouble(); }
        Vector3 Ball() { Vector3 b; int i = 0; do { b = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1)); } while (b.sqrMagnitude > 1f && ++i < 8); return b; }
        void Add(P a) { if (n < q.Length) { q[n++] = a; return; } int o = 0; float w = -1; for (int i = 0; i < 24; i++) { int j = rnd.Next(n); float t = q[j].age / q[j].life + (q[j].k == Kind.Shard ? -1f : 0); if (t > w) { w = t; o = j; } } q[o] = a; } // (full: in place of one that's nearly gone)
        // how many are due from something that gives `rate` of them, for this source
        int Due(int key, float rate) { float o; owed.TryGetValue(key, out o); o += rate; int k = Mathf.FloorToInt(o); owed[key] = o - k; return k > 24 ? 24 : k; }

        // ---- where it comes from ----
        // A tyre this moment, from `a` to `b` on the ground: hard (0..1) is how much it slides. Smoke on the road, dust and stones off it.
        public static readonly Color Sand = new Color(0.72f, 0.62f, 0.47f), Gravel = new Color(0.68f, 0.62f, 0.52f), Earth = new Color(0.42f, 0.36f, 0.26f), Grass = new Color(0.24f, 0.33f, 0.11f), SmokeC = new Color(0.86f, 0.87f, 0.89f);
        public void Smoke(int key, Vector3 a, Vector3 b, Vector3 vel, float hard)
        {
            float len = (b - a).magnitude, sp = vel.magnitude; int k = Due(key, Mathf.Max(len / 0.6f, hard > 0.5f ? 0.1f : 0) * Mathf.Clamp01(0.35f + hard));
            for (int i = 0; i < k; i++)
            {
                float s = R(0.35f, 0.6f); Vector3 o = Ball();
                Add(new P { k = Kind.Smoke, p = Vector3.Lerp(a, b, (i + R()) / k) + new Vector3(o.x * 0.1f, s * 0.42f, o.z * 0.1f), v = vel * R(0.1f, 0.24f) + new Vector3(o.x * 1.1f, 0.5f + R() * 0.9f, o.z * 1.1f), life = R(1.1f, 2.5f) * (0.6f + 0.5f * hard), size = s, grow = R(1.5f, 2.7f) * (0.7f + 0.4f * hard), alpha = (0.1f + 0.38f * hard) * Mathf.Clamp01(0.4f + sp / 25f), rot = R(0, 6.28f), spin = R(-0.8f, 0.8f), drag = 1.9f, ground = b.y, pic = rnd.Next(4), c = SmokeC });
            }
        }
        public void Dust(int key, Vector3 a, Vector3 b, Vector3 vel, SurfaceKind on, bool sandy, float hard, Color ground)
        {
            float len = (b - a).magnitude, sp = vel.magnitude; if (sp < 5f) return; bool stones = on == SurfaceKind.Gravel; float how = Mathf.Clamp01((sp - 5f) / 40f) * (stones ? 1f : sandy ? 0.9f : 0.3f + 0.5f * hard);
            int k = Due(key, len / 0.55f * (0.3f + 0.7f * how));
            for (int i = 0; i < k; i++)
            {
                float s = R(0.5f, 0.9f); Vector3 o = Ball();
                Add(new P { k = Kind.Dust, p = Vector3.Lerp(a, b, (i + R()) / k) + new Vector3(o.x * 0.15f, s * 0.35f, o.z * 0.15f), v = vel * R(0.12f, 0.34f) + new Vector3(o.x * 1.6f, 0.9f + R() * 2.2f * (0.4f + how), o.z * 1.6f), life = R(1.4f, 3f) * (0.5f + 0.6f * how), size = s, grow = R(1.6f, 3.1f) * (0.5f + 0.7f * how), alpha = (stones || sandy ? 0.62f : 0.34f) * (0.25f + 0.75f * how), rot = R(0, 6.28f), spin = R(-0.6f, 0.6f), drag = 1.5f, ground = b.y, pic = rnd.Next(4), c = ground * R(0.92f, 1.1f) });
            }
            // what it throws up: stones from the gravel, earth and torn blades from the grass
            k = Due(key + 1000000, len * (stones ? 2.4f : 0.9f) * (0.25f + how + 0.6f * hard));
            for (int i = 0; i < k; i++)
            {
                Vector3 o = Ball(); bool blade = !stones && !sandy && R() < 0.6f; float up = R(1f, stones ? 6.5f : 4.5f) * (0.5f + how);
                Add(new P { k = Kind.Bit, p = Vector3.Lerp(a, b, R()) + new Vector3(o.x * 0.15f, 0.05f, o.z * 0.15f), v = vel * R(0.25f, 0.75f) + new Vector3(o.x * 2.6f, up, o.z * 2.6f), axis = Ball(), life = R(0.7f, 1.6f), size = blade ? R(0.03f, 0.07f) : stones ? R(0.012f, 0.034f) : R(0.012f, 0.045f), grow = blade ? 0.25f : R(0.6f, 1f), alpha = 1, rot = R(0, 6.28f), spin = R(-14f, 14f), drag = blade ? 1.6f : 0.25f, ground = b.y, c = blade ? Grass * R(0.7f, 1.25f) : stones ? ground * R(0.6f, 1.15f) : Earth * R(0.6f, 1.1f) });
            }
        }
        // Water thrown up behind a car on a wet road. Three things: sheets off the tyres, low and quick; the tall plume the wing and the
        // diffuser pull up behind it (at speed, higher than the car and many lengths long); and a fine mist that hangs over the road
        // after it's gone. water: 0 to 1, deep: how much it's going through a pool of standing water
        static readonly Color SprayC = new Color(0.8f, 0.83f, 0.87f);
        public void Spray(int key, Vector3 at, Vector3 back, Vector3 right, Vector3 vel, float water, float dt, float deep = 0)
        {
            float sp = vel.magnitude, how = Mathf.Clamp01((sp - 9f) / 58f); if (how <= 0 || water < 0.04f) return; float much = Mathf.Sqrt(Mathf.Clamp01(water * 1.25f + deep * 0.5f)); int k = Due(key, dt * (22f + 46f * how) * much * (1f + deep));
            for (int i = 0; i < k; i++)
            {
                float u = R(); Vector3 o = Ball();
                if (u < 0.34f)
                {   // off a tyre: out to the side and back
                    float side = R() < 0.5f ? -0.8f : 0.8f; Add(new P { k = Kind.Spray, p = at + right * (side + o.x * 0.12f) + back * R(-0.3f, 0.8f) + Vector3.up * 0.22f, v = vel * R(0.25f, 0.55f) + right * (Mathf.Sign(side) * R(0.4f, 2.6f) * (0.5f + deep)) + Vector3.up * R(0.8f, 3.2f) * (0.4f + 0.6f * how) + o * 0.5f, life = R(0.5f, 1.1f), size = R(0.35f, 0.6f), grow = R(1.5f, 2.6f) * (0.5f + 0.5f * how), alpha = (0.2f + 0.2f * how) * much, rot = R(0, 6.28f), spin = R(-0.7f, 0.7f), drag = 1.9f, ground = at.y, pic = rnd.Next(4), c = SprayC });
                }
                else if (u < 0.82f || how < 0.25f)
                {   // the plume
                    Add(new P { k = Kind.Spray, p = at + right * (o.x * 0.55f) + back * R(0.1f, 2.2f) + Vector3.up * R(0.35f, 0.9f), v = vel * R(0.24f, 0.58f) + Vector3.up * R(2.4f, 8.6f) * (0.25f + 0.75f * how) + o * (0.8f + how), life = R(1.3f, 2.9f) * (0.45f + 0.55f * how), size = R(0.6f, 1.1f), grow = R(3.3f, 5.6f) * (0.35f + 0.65f * how), alpha = (0.14f + 0.3f * how) * much, rot = R(0, 6.28f), spin = R(-0.6f, 0.6f), drag = 1.35f, ground = at.y, pic = rnd.Next(4), c = SprayC });
                }
                else
                {   // the mist left hanging
                    Add(new P { k = Kind.Spray, p = at + right * (o.x * 1.1f) + back * R(0.5f, 3f) + Vector3.up * R(0.6f, 1.6f), v = vel * R(0.08f, 0.2f) + Vector3.up * R(0.5f, 1.6f) + o * 0.7f, life = R(2.6f, 4.6f) * (0.5f + 0.5f * how), size = R(1.4f, 2.2f), grow = R(3.2f, 5f) * (0.4f + 0.6f * how), alpha = (0.06f + 0.11f * how) * much, rot = R(0, 6.28f), spin = R(-0.25f, 0.25f), drag = 1.1f, ground = at.y, pic = rnd.Next(4), c = SprayC });
                }
            }
        }
        // water pushed along by a broom: a low wash in front of it, with drops flying off
        public void Splash(Vector3 at, Vector3 along, Vector3 right, float wide, float hard, float ground)
        {
            for (int i = 0; i < 2; i++) { Vector3 o = Ball(); Add(new P { k = Kind.Spray, p = at + right * (R(-0.5f, 0.5f) * wide) + along * R(0.02f, 0.2f) + Vector3.up * 0.03f, v = along * (R(0.7f, 1.7f) * hard) + Vector3.up * (R(0.3f, 1.1f) * hard) + o * 0.25f, life = R(0.25f, 0.55f), size = R(0.08f, 0.17f), grow = R(0.35f, 0.8f), alpha = R(0.35f, 0.6f) * hard, rot = R(0, 6.28f), spin = R(-1f, 1f), drag = 1.6f, ground = ground, pic = rnd.Next(4), c = new Color(0.8f, 0.84f, 0.88f) }); }
        }
        // Skid blocks on the road, metal along a barrier: n of them, sent off along `dir`
        public void Sparks(Vector3 at, Vector3 vel, Vector3 dir, float wide, int count, float ground)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 o = Ball(); float hot = R();
                Add(new P { k = Kind.Spark, p = at + new Vector3(o.x, 0, o.z) * wide, v = vel * R(0.3f, 0.95f) + dir * R(0.5f, 5f) + new Vector3(o.x * 3.2f, R(0.2f, 1f) * R(0.5f, 5.5f), o.z * 3.2f), life = R(0.2f, 0.95f) * (0.6f + hot * 0.6f), size = R(0.002f, 0.007f), alpha = 1, drag = 0.9f, ground = ground, c = new Color(1f, 0.62f + 0.3f * hot, 0.22f + 0.45f * hot) });
            }
        }
        // Broken bits of bodywork: mostly carbon, some in the car's colours
        public void Shards(Vector3 at, Vector3 vel, Vector3 away, float hard, Color a, Color b, float ground)
        {
            int k = Mathf.Min(70, Mathf.RoundToInt(5 + hard * 2.6f));
            for (int i = 0; i < k; i++)
            {
                Vector3 o = Ball(); float big = R() < 0.16f ? R(0.1f, 0.24f) : R(0.02f, 0.08f), t = R(); float g = R(0.02f, 0.075f);
                Add(new P { k = Kind.Shard, p = at + o * 0.35f, v = vel * R(0.25f, 0.9f) + away * R(0.5f, 2.5f + hard * 0.22f) + new Vector3(o.x * 3.4f, R(0.6f, 3.4f + hard * 0.16f), o.z * 3.4f), axis = Ball(), life = R(14f, 26f), size = big, grow = R(0.25f, 0.9f), alpha = 1, rot = R(0, 6.28f), spin = R(-16f, 16f), drag = big > 0.09f ? 0.9f : 0.35f, ground = ground, c = t < 0.66f ? new Color(g, g, g * 1.06f) : t < 0.9f ? a * R(0.8f, 1f) : b * R(0.8f, 1f) });
            }
            // a breath of carbon dust with it
            for (int i = 0; i < 2 + hard * 0.25f && i < 9; i++) { Vector3 o = Ball(); Add(new P { k = Kind.Dust, p = at + o * 0.4f, v = vel * 0.25f + o * 1.8f + Vector3.up * 0.6f, life = R(0.7f, 1.6f), size = R(0.4f, 0.8f), grow = R(1.2f, 2.2f), alpha = 0.2f, rot = R(0, 6.28f), spin = R(-1, 1), drag = 2.2f, ground = ground, pic = rnd.Next(4), c = new Color(0.42f, 0.42f, 0.43f) }); }
        }

        // ---- what becomes of it ----
        public void Step(float dt)
        {
            if (dt <= 0) return;
            for (int i = 0; i < n; i++)
            {
                P a = q[i]; a.age += dt; if (a.age >= a.life) { q[i] = q[--n]; i--; continue; }
                float keep = Mathf.Exp(-a.drag * dt);
                if (a.k <= Kind.Spray) { a.v = (a.v - wind) * keep + wind; if (a.k == Kind.Spray) a.v.y -= 1.6f * dt; a.p += a.v * dt; a.rot += a.spin * dt; if (a.p.y < a.ground + 0.1f) a.p.y = a.ground + 0.1f; }
                else if (a.spin != 0 || a.v.sqrMagnitude > 0 || a.k == Kind.Spark)
                {
                    a.v *= keep; a.v.y -= 9.81f * dt; a.p += a.v * dt; a.rot += a.spin * dt; float floor = a.ground + (a.k == Kind.Spark ? 0.01f : 0.012f);
                    if (a.p.y < floor)
                    {
                        a.p.y = floor; if (a.v.y < 0) a.v.y *= a.k == Kind.Spark ? -0.45f : -0.28f; float slow = a.k == Kind.Spark ? 0.85f : 0.55f; a.v.x *= slow; a.v.z *= slow; a.spin *= 0.6f;
                        if (a.k != Kind.Spark && a.v.sqrMagnitude < 0.25f) { a.v = Vector3.zero; a.spin = 0; a.axis = new Vector3(a.axis.x * 0.12f, 1, a.axis.z * 0.12f); } // (come to rest, lying flat)
                    }
                }
                q[i] = a;
            }
        }

        // ---- how it looks from here ----
        // sun: its colour times its strength, day: the light from the sky; camV how fast the camera goes (a spark's streak is what it moves while the shutter is open)
        public void Draw(Vector3 cam, Vector3 right, Vector3 up, Vector3 ahead, Vector3 camV, Vector3 toSun, Color sun, Color day)
        {
            int m = 0; for (int i = 0; i < n; i++) { Vector3 d = q[i].p - cam; float z = d.x * ahead.x + d.y * ahead.y + d.z * ahead.z; if (z < -3f || z > 420f) continue; far[m] = -d.sqrMagnitude; idx[m++] = i; }
            System.Array.Sort(far, idx, 0, m); quads = m; // (the furthest first)
            for (int s = 0; s < m; s++)
            {
                P a = q[idx[s]]; int o = s * 4; float t = a.age / a.life, dist = Mathf.Sqrt(-far[s]); Color c = a.c; Vector3 x, y; float kind = 0, al = a.alpha;
                if (a.k <= Kind.Spray)
                {
                    float r = (a.size + a.grow * Mathf.Sqrt(a.age)) * 0.5f, cs = Mathf.Cos(a.rot) * r, sn = Mathf.Sin(a.rot) * r; x = right * cs + up * sn; y = up * cs - right * sn;
                    al *= Mathf.Clamp01(a.age / 0.07f) * Mathf.Pow(1f - t, 1.4f) * Mathf.Clamp01((dist - 0.5f - r * 0.5f) / 2.2f) * Mathf.Clamp01(3.2f - dist / 130f);
                    float ux = (a.pic & 1) * 0.5f, uy = (a.pic >> 1) * 0.5f, e = 0.004f, soft = 1f / Mathf.Max(0.12f, r * 0.8f);
                    for (int k = 0; k < 4; k++)
                    {
                        float X = k == 1 || k == 3 ? 1 : -1, Y = k >= 2 ? 1 : -1; Vector3 w = x * X + y * Y; float lit = 0.5f + 0.34f * (w.x * toSun.x + w.y * toSun.y + w.z * toSun.z) / (r * 1.42f);
                        v[o + k] = a.p + w; uv[o + k] = new Vector4(ux + (X > 0 ? 0.5f - e : e), uy + (Y > 0 ? 0.5f - e : e), 0, (a.p.y + w.y - a.ground) * soft + 0.12f);
                        col[o + k] = new Color(c.r * (sun.r * lit + day.r), c.g * (sun.g * lit + day.g), c.b * (sun.b * lit + day.b), al);
                    }
                }
                else
                {
                    if (a.k == Kind.Spark)
                    {
                        Vector3 streak = (a.v - camV) * 0.008f; float l = streak.magnitude; if (l > 0.9f) { streak *= 0.9f / l; l = 0.9f; } if (l < 0.02f) { streak = up * 0.02f; } y = streak * 0.5f; x = Vector3.Cross(ahead, streak); float xl = x.magnitude; x = xl > 1e-5f ? x * ((a.size + dist * 0.00055f) / xl) : right * a.size;
                        kind = 1; float heat = 1f - t; al = Mathf.Clamp01(heat * 2.2f); float glow = 3.4f * heat * heat + 0.9f; c = new Color(c.r * glow, c.g * glow * (0.25f + 0.5f * heat), c.b * glow * heat * heat * 0.6f, al); x *= 2f;
                    }
                    else
                    {
                        Vector3 f = a.axis; float fl = f.magnitude; f = fl > 1e-4f ? f * (1f / fl) : Vector3.up; Vector3 h = Mathf.Abs(f.y) < 0.9f ? Vector3.up : Vector3.right; Vector3 g1 = Vector3.Cross(h, f); g1 *= 1f / Mathf.Max(1e-4f, g1.magnitude); Vector3 g2 = Vector3.Cross(f, g1); float cs = Mathf.Cos(a.rot), sn = Mathf.Sin(a.rot);
                        float px = Mathf.Max(a.size, dist * 0.0006f); x = (g1 * cs + g2 * sn) * px; y = (g2 * cs - g1 * sn) * px * a.grow; kind = 2; al *= Mathf.Clamp01((1f - t) * (a.k == Kind.Shard ? 6f : 3f)) * Mathf.Clamp01(2.2f - dist / 90f) * Mathf.Min(1f, a.size / (dist * 0.0006f) + 0.25f);
                        float lit = Mathf.Abs(f.x * toSun.x + f.y * toSun.y + f.z * toSun.z); c = new Color(c.r * (sun.r * lit + day.r), c.g * (sun.g * lit + day.g), c.b * (sun.b * lit + day.b), al);
                    }
                    for (int k = 0; k < 4; k++) { float X = k == 1 || k == 3 ? 1 : -1, Y = k >= 2 ? 1 : -1; v[o + k] = a.p + x * X + y * Y; uv[o + k] = new Vector4(X, Y, kind, 1); col[o + k] = c; if (kind == 1) col[o + k].a = al; }
                }
                int z2 = s * 6; tri[z2] = o; tri[z2 + 1] = o + 2; tri[z2 + 2] = o + 1; tri[z2 + 3] = o + 1; tri[z2 + 4] = o + 2; tri[z2 + 5] = o + 3;
            }
        }

        // The clouds' picture: four different puffs in one square, how thick each is at every point
        public static byte[] Picture(int size)
        {
            var px = new byte[size * size]; int h = size / 2;
            for (int k = 0; k < 4; k++) for (int y = 0; y < h; y++) for (int x = 0; x < h; x++)
            {
                float u = (x + 0.5f) / h * 2 - 1, w = (y + 0.5f) / h * 2 - 1, bend = Noise(u * 1.7f + k * 7.3f, w * 1.7f + 3.1f) - 0.5f, d = Mathf.Sqrt(u * u + w * w) + bend * 0.5f;
                float f = 0, amp = 0.5f, fr = 2.3f; for (int o = 0; o < 5; o++) { f += amp * Noise(u * fr + k * 13.7f + o * 5.1f, w * fr - k * 9.2f + o * 2.7f); amp *= 0.5f; fr *= 2.05f; }
                float edge = Mathf.Clamp01((0.94f - d) / 0.72f); edge = edge * edge * (3 - 2 * edge); float rim = Mathf.Clamp01((1f - Mathf.Sqrt(u * u + w * w)) / 0.12f); float a = Mathf.Clamp01(edge * (0.35f + 1.35f * (f - 0.18f))) * rim;
                px[((k >> 1) * h + y) * size + (k & 1) * h + x] = (byte)Mathf.RoundToInt(a * 255f);
            }
            return px;
        }
        static float Hash(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f; } }
        static float Noise(float x, float y) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float a = x - i, b = y - j; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); return Mathf.Lerp(Mathf.Lerp(Hash(i, j), Hash(i + 1, j), a), Mathf.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), a), b); }
    }
}
