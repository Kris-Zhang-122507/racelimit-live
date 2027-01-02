using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The marshals' posts as plain lists of triangles: the tower, the two marshals on it, and a flag in the air. In the tower's own
    // directions: x along the road, y up, z to the road; the origin on the ground under the middle of the deck. Nothing here
    // needs Unity running, so scripts/unity/racelogic/MarshalView.cs can draw the same shapes. RLMarshals puts them round the circuit.
    public static class MarshalShape
    {
        public const int STEEL = 0, ORANGE = 1, DARK = 2, SKIN = 3, WHITE = 4, ROOF = 5, SIGN = 6, FENCE = 7, KINDS = 8;
        public class Part { public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>(); }
        public static Part[] New() { var p = new Part[KINDS]; for (int k = 0; k < KINDS; k++) p[k] = new Part(); return p; }
        // where things are on a tower: the man with the flag, the other one (their feet), and which way they look. cars: 1 if the cars come from +x, or -1
        public static Vector3 Man1(float deck, int cars, bool big) { return new Vector3(cars * (big ? 0.42f : 0.22f), deck, big ? 0.42f : 0.1f); }
        public static Vector3 Man2(float deck, int cars, bool big) { return new Vector3(-cars * (big ? 0.5f : 0.3f), deck, big ? -0.42f : -0.15f); }
        public static Vector3 Looks(int cars) { return new Vector3(cars * 0.72f, 0, 0.69f).normalized; }

        public static float Lean(int cars, int man, bool pair) { return !pair ? 0 : cars * (man == 0 ? -0.5f : 0.5f); } // (the first man's to the road, the other's away from it)

        static void Quad(Part p, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Rect uv)
        {
            int o = p.v.Count; p.v.Add(a); p.v.Add(b); p.v.Add(c); p.v.Add(d); for (int k = 0; k < 4; k++) p.n.Add(n); p.uv.Add(new Vector2(uv.x, uv.y)); p.uv.Add(new Vector2(uv.x + uv.width, uv.y)); p.uv.Add(new Vector2(uv.x + uv.width, uv.y + uv.height)); p.uv.Add(new Vector2(uv.x, uv.y + uv.height));
            bool turn = Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0; foreach (int q in turn ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) p.t.Add(o + q);
        }
        public static void Tri(Part p, Vector3 a, Vector3 b, Vector3 c) { Vector3 n = Vector3.Cross(b - a, c - a).normalized; if (n.y < 0) { n = -n; var q = b; b = c; c = q; } foreach (int s in new[] { 1, -1 }) { int o = p.v.Count; p.v.Add(a); p.v.Add(b); p.v.Add(c); for (int k = 0; k < 3; k++) { p.n.Add(n * s); p.uv.Add(new Vector2(0, 0)); } p.t.Add(o); p.t.Add(o + (s > 0 ? 1 : 2)); p.t.Add(o + (s > 0 ? 2 : 1)); } } // (both sides)
        static readonly Rect Whole = new Rect(0, 0, 1, 1);
        public static void Box(Part p, Vector3 c, Vector3 x, Vector3 y, Vector3 z, float w, float h, float d) { var a = new[] { x * (w / 2), y * (h / 2), z * (d / 2) }; for (int k = 0; k < 3; k++) foreach (float s in new[] { -1f, 1f }) { Vector3 m = c + a[k] * s, q = a[(k + 1) % 3], r = a[(k + 2) % 3]; Quad(p, m - q - r, m + q - r, m + q + r, m - q + r, (a[k] * s).normalized, Whole); } }
        static void Box(Part p, float x, float y, float z, float w, float h, float d) { Box(p, new Vector3(x, y, z), Vector3.right, Vector3.up, Vector3.forward, w, h, d); }
        public static void Bar(Part p, Vector3 a, Vector3 b, float w) { Vector3 y = (b - a).normalized, x = Vector3.Cross(y, Mathf.Abs(y.y) > 0.9f ? Vector3.forward : Vector3.up).normalized; Box(p, (a + b) / 2, x, y, Vector3.Cross(x, y), w, (b - a).magnitude, w); }
        // rings one above another along a line: limbs, a body, a head. r: how wide each is (x: to the side, y: front to back), round: closed at both ends
        public static void Tube(Part p, Vector3[] c, Vector2[] r, Vector3 side, Vector3 front, int sides)
        {
            int o = p.v.Count, m = c.Length;
            for (int k = 0; k < m; k++) for (int j = 0; j < sides; j++)
            {
                float a = j * Mathf.PI * 2 / sides; Vector3 d = side * (Mathf.Cos(a) * r[k].x) + front * (Mathf.Sin(a) * r[k].y), n = (side * (Mathf.Cos(a) / Mathf.Max(0.004f, r[k].x)) + front * (Mathf.Sin(a) / Mathf.Max(0.004f, r[k].y))).normalized; int k0 = Mathf.Max(0, k - 1), k1 = Mathf.Min(m - 1, k + 1); Vector3 ax = c[k1] - c[k0]; float len = ax.magnitude, dr = (r[k1].x + r[k1].y - r[k0].x - r[k0].y) / 2; if (len > 1e-4f) n = (n - ax / len * (dr / len)).normalized; p.v.Add(c[k] + d); p.n.Add(n); p.uv.Add(new Vector2((float)j / sides, (float)k / (m - 1)));
            }
            for (int k = 0; k + 1 < m; k++) for (int j = 0; j < sides; j++)
            {
                int a = o + k * sides + j, b = o + k * sides + (j + 1) % sides, d = a + sides, e = b + sides; Vector3 mid = (p.n[a] + p.n[b] + p.n[d] + p.n[e]); bool turn = Vector3.Dot(Vector3.Cross(p.v[b] - p.v[a], p.v[e] - p.v[a]) + Vector3.Cross(p.v[e] - p.v[a], p.v[d] - p.v[a]), mid) < 0;
                foreach (int q in turn ? new[] { a, e, b, a, d, e } : new[] { a, b, e, a, e, d }) p.t.Add(q);
            }
        }
        public static void Limb(Part p, Vector3 a, Vector3 b, float ra, float rb) { Vector3 y = (b - a).normalized, x = Vector3.Cross(y, Mathf.Abs(y.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, z = Vector3.Cross(x, y); Tube(p, new[] { a - y * (ra * 0.95f), a - y * (ra * 0.6f), a, b, b + y * (rb * 0.6f), b + y * (rb * 0.95f) }, new[] { new Vector2(0.004f, 0.004f), new Vector2(ra * 0.8f, ra * 0.8f), new Vector2(ra, ra), new Vector2(rb, rb), new Vector2(rb * 0.8f, rb * 0.8f), new Vector2(0.004f, 0.004f) }, x, z, 8); }

        // letters on both sides of a thin board facing along f
        public static void Sheet(Part p, Vector3 c, Vector3 f, float w, float h, float off, Rect uv) { Vector3 r0 = Vector3.Cross(Vector3.up, f).normalized; foreach (int s in new[] { 1, -1 }) { Vector3 q = c + f * (s * off), rr = r0 * (w / 2 * s), u = Vector3.up * (h / 2); Quad(p, q + rr - u, q - rr - u, q - rr + u, q + rr + u, f * s, uv); } }

        // sign: the piece of the sign picture with this post's number
        public static void Tower(Part[] P, float deck, int cars, bool big, Rect sign)
        {
            var st = P[STEEL]; float hx = big ? 1.0f : 0.56f, hz = big ? 0.85f : 0.42f, top = deck + 1.05f;
            foreach (float x in new[] { -hx, hx }) foreach (float z in new[] { -hz, hz }) { float up = top; Box(st, x, (up - 0.4f) / 2, z, 0.06f, up + 0.4f, 0.06f); if (deck > 0.8f) Box(st, x, 0.03f, z, 0.24f, 0.06f, 0.24f); }
            Box(st, 0, deck - 0.03f, 0, hx * 2 + 0.06f, 0.06f, hz * 2 + 0.06f); foreach (float z in new[] { -hz, hz }) Box(st, 0, deck - 0.13f, z, hx * 2, 0.14f, 0.05f);
            foreach (float y in new[] { 0.55f, 1.03f }) { Box(st, 0, deck + y, hz, hx * 2, 0.045f, 0.045f); foreach (float x in new[] { -hx, hx }) Box(st, x, deck + y, 0, 0.045f, 0.045f, hz * 2); } Box(st, 0, deck + 0.07f, hz + 0.02f, hx * 2, 0.14f, 0.02f);
            if (deck > 1.5f) { float y0 = 0.35f, y1 = deck - 0.25f; foreach (float x in new[] { -hx, hx }) Bar(st, new Vector3(x, y0, -hz), new Vector3(x, y1, hz), 0.035f); Bar(st, new Vector3(-hx, y0, -hz), new Vector3(hx, y1, -hz), 0.035f); Bar(st, new Vector3(hx, y0, hz), new Vector3(-hx, y1, hz), 0.035f); }
            // the ladder up the back, on the far side from the cars
            if (deck > 0.7f) { float lx = -cars * (hx - 0.3f); foreach (float s in new[] { -0.2f, 0.2f }) Bar(st, new Vector3(lx + s, 0, -hz - 0.45f - deck * 0.04f), new Vector3(lx + s, deck + 0.9f, -hz - 0.05f), 0.04f); for (float y = 0.3f; y < deck; y += 0.3f) { float f = y / (deck + 0.9f); Box(st, lx, y, Mathf.Lerp(-hz - 0.45f - deck * 0.04f, -hz - 0.05f, f), 0.4f, 0.03f, 0.03f); } }
            // canvas round the back, against the wind (no roof: the flags need the room)
            Box(P[ROOF], 0, deck + 0.54f, -hz - 0.03f, hx * 2, 0.92f, 0.015f); Box(P[ROOF], -cars * (hx + 0.03f), deck + 0.54f, -hz * 0.35f, 0.015f, 0.92f, hz * 1.3f);
            // its number, on a board at the far front corner, where it hides neither the flag nor the man
            Vector3 f0 = new Vector3(cars * 0.9f, 0, 0.44f).normalized, r0 = Vector3.Cross(Vector3.up, f0), m0 = new Vector3(-cars * hx, deck + 1.3f, hz); Box(st, m0.x, deck + 1.2f, m0.z, 0.045f, 0.5f, 0.045f); Box(P[WHITE], m0 + f0 * 0.05f, r0, Vector3.up, f0, 0.74f, 0.36f, 0.025f);
            Sheet(P[SIGN], m0 + f0 * 0.05f, f0, 0.7f, 0.32f, 0.0145f, sign);
        }
        // An opening in the circuit's fence, for a post that stands right behind the barrier: the fence goes round behind it instead.
        // foot: the barrier's foot, up from the ground under the post; zf: where the fence ran. GAP: how far to each side it's open
        public const float GAP = 3.1f;
        public static void Screen(Part[] P, bool big, float foot, float zf)
        {
            float back = -(big ? 0.85f : 0.42f) - 0.75f, h = foot + 4f; System.Action<Vector3, Vector3> wall = (a, b) => { Vector3 up = Vector3.up * h; float l = (b - a).magnitude / 3f; int o = P[FENCE].v.Count; Quad(P[FENCE], a, b, b + up, a + up, Vector3.Cross(Vector3.up, b - a).normalized, Whole); P[FENCE].uv[o] = new Vector2(0, 0); P[FENCE].uv[o + 1] = new Vector2(0, l); P[FENCE].uv[o + 2] = new Vector2(h / 4f * 1.3f, l); P[FENCE].uv[o + 3] = new Vector2(h / 4f * 1.3f, 0); };
            Vector3 p0 = new Vector3(-GAP, 0, zf), p1 = new Vector3(-GAP, 0, back), p2 = new Vector3(GAP, 0, back), p3 = new Vector3(GAP, 0, zf); wall(p0, p1); wall(p1, p2); wall(p2, p3);
            foreach (var q in new[] { p0, p1, p2, p3, new Vector3(0, 0, back) }) Box(P[STEEL], q.x, h / 2 - 0.2f, q.z, 0.11f, h + 0.5f, 0.11f); Box(P[STEEL], 0, h, back, GAP * 2, 0.05f, 0.05f);
        }
        // a marshal in orange overalls; free: how many of the arms are drawn by Arm instead (the right one, or both)
        public static void Man(Part[] P, Vector3 at, Vector3 front, int free)
        {
            Vector3 up = Vector3.up, side = Vector3.Cross(up, front).normalized; System.Func<float, float, float, Vector3> L = (x, y, z) => at + side * x + up * y + front * z; // (side: his right)
            foreach (int s in new[] { -1, 1 }) { Limb(P[ORANGE], L(s * 0.1f, 0.9f, 0), L(s * 0.12f, 0.5f, 0.015f), 0.095f, 0.075f); Limb(P[ORANGE], L(s * 0.12f, 0.5f, 0.015f), L(s * 0.125f, 0.13f, -0.01f), 0.075f, 0.065f); Limb(P[DARK], L(s * 0.125f, 0.06f, -0.03f), L(s * 0.14f, 0.05f, 0.14f), 0.058f, 0.046f); }
            Body(P, L, side, up, front);
            if (free < 2) { Limb(P[ORANGE], L(-0.215f, 1.43f, 0), L(-0.285f, 1.17f, 0.06f), 0.062f, 0.052f); Limb(P[ORANGE], L(-0.285f, 1.17f, 0.06f), L(-0.24f, 1.07f, 0.27f), 0.05f, 0.042f); Limb(P[DARK], L(-0.238f, 1.068f, 0.29f), L(-0.23f, 1.06f, 0.34f), 0.043f, 0.036f); }
            if (free < 1) { Limb(P[ORANGE], L(0.215f, 1.43f, 0), L(0.265f, 1.15f, 0.0f), 0.062f, 0.052f); Limb(P[ORANGE], L(0.265f, 1.15f, 0.0f), L(0.27f, 0.92f, 0.07f), 0.05f, 0.042f); Limb(P[DARK], L(0.27f, 0.9f, 0.075f), L(0.27f, 0.85f, 0.09f), 0.043f, 0.036f); }
        }
        // his body above the legs, his head and his cap
        static void Body(Part[] P, System.Func<float, float, float, Vector3> L, Vector3 side, Vector3 up, Vector3 front)
        {
            Tube(P[ORANGE], new[] { L(0, 0.82f, 0), L(0, 0.86f, 0), L(0, 1.0f, 0), L(0, 1.18f, 0.005f), L(0, 1.34f, 0.01f), L(0, 1.45f, 0), L(0, 1.51f, -0.005f), L(0, 1.54f, -0.005f) }, new[] { new Vector2(0.05f, 0.04f), new Vector2(0.17f, 0.125f), new Vector2(0.165f, 0.12f), new Vector2(0.18f, 0.125f), new Vector2(0.205f, 0.13f), new Vector2(0.195f, 0.11f), new Vector2(0.1f, 0.075f), new Vector2(0.055f, 0.055f) }, side, front, 12);
            Tube(P[WHITE], new[] { L(0, 1.075f, 0.002f), L(0, 1.08f, 0.002f), L(0, 1.13f, 0.004f), L(0, 1.135f, 0.004f) }, new[] { new Vector2(0.168f, 0.12f), new Vector2(0.18f, 0.129f), new Vector2(0.184f, 0.131f), new Vector2(0.17f, 0.12f) }, side, front, 12);
            Limb(P[SKIN], L(0, 1.5f, 0), L(0, 1.58f, 0.01f), 0.05f, 0.05f); Tube(P[SKIN], new[] { L(0, 1.545f, 0.02f), L(0, 1.57f, 0.02f), L(0, 1.64f, 0.015f), L(0, 1.71f, 0.01f), L(0, 1.77f, 0) }, new[] { new Vector2(0.02f, 0.025f), new Vector2(0.055f, 0.07f), new Vector2(0.076f, 0.095f), new Vector2(0.078f, 0.1f), new Vector2(0.03f, 0.04f) }, side, front, 10);
            Tube(P[WHITE], new[] { L(0, 1.69f, 0), L(0, 1.7f, 0), L(0, 1.77f, 0), L(0, 1.82f, -0.005f), L(0, 1.835f, -0.005f) }, new[] { new Vector2(0.088f, 0.112f), new Vector2(0.1f, 0.125f), new Vector2(0.09f, 0.113f), new Vector2(0.05f, 0.065f), new Vector2(0.005f, 0.005f) }, side, front, 12); Box(P[WHITE], L(0, 1.7f, 0.135f), side, up, front, 0.13f, 0.012f, 0.07f);
        }

        // ---- sweeping water off the road, both hands on a wide broom ----
        // u: 0 to 1 once round (ROUND seconds), two long strokes and a step with each foot, while he walks WALK metres. At the origin, looking along +z
        public const float WALK = 0.92f, ROUND = 3.5f, BROOM = 1.05f; public const int SWEEP = 32; // (how wide the broom is; pictures in one time round)
        static float Ease(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        const float NEAR = 0.58f, FAR = 2.08f;
        // where the broom is (ahead of him, m), and how far off the ground
        public static Vector2 Broom(float u) { float q = Mathf.Repeat(u * 2f, 1f); return q < 0.55f ? new Vector2(Mathf.Lerp(NEAR, FAR, Ease(0, 0.55f, q)), 0) : new Vector2(Mathf.Lerp(FAR, NEAR, Ease(0.55f, 1f, q)), 0.16f * Mathf.Sin((q - 0.55f) / 0.45f * Mathf.PI)); }
        static Vector3 Knee(Vector3 a, Vector3 b, float l, Vector3 to) { Vector3 d = b - a; float h = Mathf.Sqrt(Mathf.Max(0.0004f, l * l - d.sqrMagnitude / 4f)); to -= d * (Vector3.Dot(to, d) / Mathf.Max(1e-6f, d.sqrMagnitude)); return (a + b) / 2f + to.normalized * h; }
        public static void Sweep(Part[] P, float u)
        {
            Vector2 br = Broom(u); float k = (br.x - NEAR) / (FAR - NEAR), lean = 0.08f + 0.5f * k, turn = 0.34f - 0.62f * k; Vector3 hip = new Vector3(0, 0.87f - 0.11f * k, 0.17f * k), ahead = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)), side = new Vector3(Mathf.Cos(turn), 0, -Mathf.Sin(turn)), up = Vector3.up * Mathf.Cos(lean) + ahead * Mathf.Sin(lean), front = ahead * Mathf.Cos(lean) - Vector3.up * Mathf.Sin(lean); // (he winds up, then throws his whole back into it)
            System.Func<float, float, float, Vector3> L = (x, y, z) => hip + side * x + up * (y - 0.9f) + front * z;
            foreach (int s in new[] { -1, 1 })
            {
                float q = Mathf.Repeat(u + (s > 0 ? 0.5f : 0), 1f), z = q < 0.76f ? 0.42f - WALK * q : Mathf.Lerp(0.42f - WALK * 0.76f, 0.42f, Ease(0.76f, 1f, q)), y = q < 0.76f ? 0 : 0.09f * Mathf.Sin((q - 0.76f) / 0.24f * Mathf.PI);
                Vector3 h = hip + side * (s * 0.1f) + Vector3.up * 0.02f, a = new Vector3(s * 0.15f, 0.12f + y, z), n = Knee(h, a, 0.425f, Vector3.forward); Limb(P[ORANGE], h, n, 0.095f, 0.075f); Limb(P[ORANGE], n, a, 0.075f, 0.065f); Limb(P[WHITE], Vector3.Lerp(n, a, 0.5f), Vector3.Lerp(n, a, 0.53f), 0.0725f, 0.072f); /* (the bright strips on his wet-weather suit) */ Limb(P[DARK], a + new Vector3(0, -0.06f, -0.03f), a + new Vector3(s * 0.015f, -0.07f, 0.15f), 0.06f, 0.048f);
            }
            Body(P, L, side, up, front);
            // the broom: a long handle from his hands down to a wide rubber blade
            Vector3 foot = new Vector3(Mathf.Lerp(0.3f, -0.3f, k), 0.07f + br.y, br.x), top = L(0.12f, 1.2f - 0.06f * k, 0.24f + 0.26f * k), d = (top - foot).normalized, bx = new Vector3(Mathf.Cos(turn * 0.6f), 0, -Mathf.Sin(turn * 0.6f)), bz = new Vector3(Mathf.Sin(turn * 0.6f), 0, Mathf.Cos(turn * 0.6f)); Bar(P[WHITE], foot, foot + d * 1.52f, 0.03f); Box(P[STEEL], foot, bx, Vector3.up, bz, BROOM, 0.05f, 0.05f); Box(P[DARK], foot + bz * 0.012f + Vector3.down * 0.045f, bx, Vector3.up, bz, BROOM, 0.06f, 0.016f);
            foreach (int s in new[] { -1, 1 }) Bar(P[STEEL], foot + bx * (s * 0.3f) + Vector3.up * 0.01f, foot + d * 0.26f, 0.016f);
            foreach (int s in new[] { -1, 1 })
            {   // (the right hand near the top, the left one further down)
                Vector3 hand = s > 0 ? top - d * 0.02f : top - d * 0.42f, sh = L(0.215f * s, 1.43f, 0.01f), to = hand - sh; if (to.magnitude > 0.6f) hand = sh + to.normalized * 0.6f; Vector3 n = Knee(sh, hand, 0.305f, side * (s * 0.7f) + new Vector3(0, -0.6f, -0.35f));
                Limb(P[ORANGE], sh, n, 0.062f, 0.052f); Limb(P[WHITE], Vector3.Lerp(sh, n, 0.62f), Vector3.Lerp(sh, n, 0.66f), 0.058f, 0.0575f); Limb(P[ORANGE], n, Vector3.Lerp(n, hand, 0.86f), 0.052f, 0.043f); Limb(P[DARK], Vector3.Lerp(n, hand, 0.9f), hand + (hand - n).normalized * 0.03f, 0.046f, 0.04f);
            }
        }
        // (a row across the road, each pushing the water on to the next one, and a few more further on.) Where they start: how far past the line (m), how far to the left of the middle, which way they look (degrees to the left of along the road), and how far round their stroke they are
        public static Vector4[] Sweepers(float half)
        {
            var l = new List<Vector4>(); int n = Mathf.Clamp(Mathf.RoundToInt(half / 1.25f), 4, 7); for (int k = 0; k < n; k++) l.Add(new Vector4(7f + (n - 1 - k) * 1.3f, Mathf.Lerp(half - 1.3f, -half + 1.5f, k / (n - 1f)), -15f, Mathf.Repeat(k * 0.37f, 1f)));
            for (int k = 0; k < 3; k++) l.Add(new Vector4(29f + k * 1.6f, half - 1.6f - k * 1.75f, 13f, Mathf.Repeat(0.2f + k * 0.41f, 1f))); return l.ToArray();
        }
        public static Vector3 Shoulder(Vector3 at, Vector3 front, int side) { return at + Vector3.Cross(Vector3.up, front).normalized * (0.215f * side) + Vector3.up * 1.43f; }
        public const float REACH = 0.52f; // from his shoulder to his hand
        // an arm held out straight along +y from the shoulder at the origin
        public static void Arm(Part[] P) { Limb(P[ORANGE], Vector3.zero, new Vector3(0, 0.27f, 0), 0.062f, 0.052f); Limb(P[ORANGE], new Vector3(0, 0.27f, 0), new Vector3(0, 0.46f, 0), 0.052f, 0.043f); Limb(P[DARK], new Vector3(0, 0.49f, 0), new Vector3(0, 0.55f, 0), 0.043f, 0.038f); }

        // ---- a flag ----
        public const int NS = 12, NT = 7; public const float LONG = 1.42f, TALL = 1.08f, POLE = 1.5f; // (squares along and across the cloth; its size and the pole's length in metres)
        // which way the arm and the pole point `t` seconds into waving (wide: how far to each side, in radians; lean: and how far to his right the middle of it is, so two flags side by side keep apart): from side to side over his head, a little forward, a little lower at each end
        public static Vector3 Wave(float t, Vector3 front, float wide, float lean) { float w = t * Mathf.PI * 2 * 0.85f, a = lean + Mathf.Sin(w) * wide, f = 0.42f + 0.13f * Mathf.Cos(2 * w); Vector3 side = Vector3.Cross(Vector3.up, front).normalized; return (Vector3.up * Mathf.Cos(a) + side * Mathf.Sin(a) + front * f).normalized; }
        // held out still, for a flag that isn't waved
        public static Vector3 Held(Vector3 front) { return (Vector3.up * 0.75f + front * 0.55f + Vector3.Cross(Vector3.up, front).normalized * 0.45f).normalized; }
        // the cloth's corners: along it row by row from the bottom of the pole up. Each bit trails after where the pole has just been, and hangs when it's slow.
        public static void Cloth(Vector3[] v, Vector3 shoulder, System.Func<float, Vector3> dir, float time, Vector3 wind, float seed)
        {
            const float lag = 0.042f; float step = LONG / NS;
            for (int j = 0; j <= NT; j++)
            {
                float h = REACH + POLE - TALL * (1 - (float)j / NT); Vector3 was = shoulder + dir(time) * h, p = was; int o = j * (NS + 1); v[o] = p; Vector3 go = Vector3.zero;
                for (int k = 1; k <= NS; k++)
                {
                    Vector3 then = shoulder + dir(time - k * lag) * h, d = (then - was) * 11f + Vector3.down * (0.32f + 0.03f * k) + wind * 0.16f; was = then; float rip = Mathf.Sin(k * 0.95f - time * 10.68f + seed + j * 0.25f) * (0.1f + 0.02f * k); Vector3 pole = dir(time); d += Vector3.Cross(pole, d.normalized) * rip; go = k == 1 ? d.normalized : (go * 0.45f + d.normalized * 0.55f).normalized; p += go * step; v[o + k] = p;
                }
            }
        }
        // both sides of the cloth, each with its own corners and its own way to face (leaning to the sky, as light comes through the cloth)
        public static int[] ClothTris()
        {
            var t = new List<int>(); int m = (NS + 1) * (NT + 1); for (int j = 0; j < NT; j++) for (int k = 0; k < NS; k++) { int a = j * (NS + 1) + k, b = a + 1, c = a + NS + 1, d = c + 1; foreach (int q in new[] { a, c, b, b, c, d }) t.Add(q); foreach (int q in new[] { a, b, c, b, d, c }) t.Add(q + m); } return t.ToArray();
        }
        public static void ClothNormals(Vector3[] v, Vector3[] n)
        {
            int m = (NS + 1) * (NT + 1); for (int j = 0; j <= NT; j++) for (int k = 0; k <= NS; k++) { int i = j * (NS + 1) + k, l = k > 0 ? i - 1 : i, r = k < NS ? i + 1 : i, u = j < NT ? i + NS + 1 : i, d = j > 0 ? i - NS - 1 : i; Vector3 q = Vector3.Cross(v[u] - v[d], v[r] - v[l]).normalized; n[i] = (q + Vector3.up * 0.55f).normalized; n[i + m] = (Vector3.up * 0.55f - q).normalized; v[i + m] = v[i] - q * 0.0015f; }
            for (int i = 0; i < m; i++) v[i] += (v[i] - v[i + m]); // (and the near side as far the other way)
        }
        public static Vector2[] ClothUv() { int m = (NS + 1) * (NT + 1); var u = new Vector2[m * 2]; for (int j = 0; j <= NT; j++) for (int k = 0; k <= NS; k++) u[j * (NS + 1) + k] = u[j * (NS + 1) + k + m] = new Vector2((float)k / NS, (float)j / NT); return u; }
    }
}
