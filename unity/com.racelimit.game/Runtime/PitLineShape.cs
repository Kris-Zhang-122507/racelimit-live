using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The crew round a car that waits in the pit lane under a red flag, or on the grid when the start is delayed: two at each side, and blankets round the tyres
    // to keep them warm. In the rain each car has a gazebo in its team's colours over it, with what the team needs under and
    // behind it (Kit). In the car's own directions: x to its right, y up, z ahead; 0 is the ground under its middle. Plain
    // lists of triangles, as MarshalShape (whose people these are, in their team's colours), so scripts/unity/racelogic can draw it.
    public static class PitLineShape
    {
        const float FRONT = 1.72f, REAR = -1.68f, OUT = 0.8f;
        // side: 1 the right of the car, -1 the left
        public static void Crew(MarshalShape.Part[] P, int side)
        {
            MarshalShape.Man(P, new Vector3(side * 1.72f, 0, FRONT - 0.25f), new Vector3(-side, 0, 0.35f).normalized, 0);
            MarshalShape.Man(P, new Vector3(side * 1.78f, 0, REAR + 0.45f), new Vector3(-side, 0, -0.25f).normalized, 0);
            // the wheel guns on their stand
            MarshalShape.Box(P[MarshalShape.DARK], new Vector3(side * 1.95f, 0.2f, 0.1f), Vector3.right, Vector3.up, Vector3.forward, 0.34f, 0.4f, 0.5f); MarshalShape.Box(P[MarshalShape.STEEL], new Vector3(side * 1.95f, 0.45f, 0.1f), Vector3.right, Vector3.up, Vector3.forward, 0.1f, 0.1f, 0.34f);
        }
        // a padded ring round each tyre, in the team's colour with a dark band
        public static void Blankets(MarshalShape.Part[] P)
        {
            foreach (float z in new[] { FRONT, REAR }) foreach (int s in new[] { -1, 1 })
            {
                Cover(P, new Vector3(s * (z > 0 ? 0.73f : 0.71f), 0.352f, z > 0 ? 1.7f : -1.7f), Vector3.right, z > 0 ? 0.394f : 0.489f, 0.39f, 0.235f); // (loose enough for a car that stands a little off its spot)
                // (its control box and lead)
                MarshalShape.Box(P[MarshalShape.DARK], new Vector3(s * (OUT + 0.38f), 0.07f, z), Vector3.right, Vector3.up, Vector3.forward, 0.2f, 0.14f, 0.26f);
            }
        }
        // ---- in the rain ----
        // the gazebo: ORANGE the team's colour (the roof), ROOF its second one (the strip round the edge), SIGN its name (one picture, the whole of it)
        public const float WIDE = 3.9f, LONG = 5.9f, EAVE = 2.32f;
        public static void Gazebo(MarshalShape.Part[] P)
        {
            float x = WIDE / 2, z = LONG / 2, r = 1.25f, y = EAVE, top = EAVE + 0.72f; var st = P[MarshalShape.STEEL]; var whole = new Rect(0, 0, 1, 1);
            foreach (float sx in new[] { -1f, 1f }) foreach (float zz in new[] { -z, 0, z }) { MarshalShape.Bar(st, new Vector3(sx * x, 0, zz), new Vector3(sx * x, y, zz), 0.05f); MarshalShape.Box(P[MarshalShape.DARK], new Vector3(sx * x, 0.06f, zz), Vector3.right, Vector3.up, Vector3.forward, 0.26f, 0.12f, 0.26f); MarshalShape.Box(P[MarshalShape.DARK], new Vector3(sx * x, 1.86f, zz), Vector3.right, Vector3.up, Vector3.forward, 0.085f, 0.1f, 0.085f); }
            // the crossed bars it folds up with
            System.Action<Vector3, Vector3, int> cross = (a, b, n) => { for (int k = 0; k < n; k++) { Vector3 p = Vector3.Lerp(a, b, k / (float)n), q = Vector3.Lerp(a, b, (k + 1f) / n), d = Vector3.down * 0.4f; MarshalShape.Bar(st, p, q + d, 0.022f); MarshalShape.Bar(st, p + d, q, 0.022f); } };
            foreach (float sx in new[] { -1f, 1f }) cross(new Vector3(sx * x, y - 0.05f, -z), new Vector3(sx * x, y - 0.05f, z), 6); foreach (float sz in new[] { -1f, 0f, 1f }) cross(new Vector3(-x, y - 0.05f, sz * z), new Vector3(x, y - 0.05f, sz * z), 4);
            MarshalShape.Bar(st, new Vector3(0, top - 0.03f, -r), new Vector3(0, top - 0.03f, r), 0.04f); foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) MarshalShape.Bar(st, new Vector3(sx * x, y, sz * z), new Vector3(0, top - 0.03f, sz * r), 0.03f);
            // the roof, hanging a little between its bars
            float e = 0.06f; Vector3 R0 = new Vector3(0, top, -r), R1 = new Vector3(0, top, r); foreach (int s in new[] { -1, 1 })
            {
                Vector3 a = new Vector3(s * (x + e), y, -z - e), b = new Vector3(s * (x + e), y, z + e); const int N = 6;
                for (int k = 0; k < N; k++) for (int j = 0; j < 3; j++)
                {
                    System.Func<int, int, Vector3> at = (u, v) => { float f = u / (float)N, h = v / 3f; Vector3 o = Vector3.Lerp(Vector3.Lerp(a, b, f), Vector3.Lerp(R0, R1, f), h); o.y -= 0.07f * Mathf.Sin(h * Mathf.PI) * (0.55f + 0.45f * Mathf.Sin(f * Mathf.PI)); return o; };
                    MarshalShape.Tri(P[MarshalShape.ORANGE], at(k, j), at(k + 1, j), at(k + 1, j + 1)); MarshalShape.Tri(P[MarshalShape.ORANGE], at(k, j), at(k + 1, j + 1), at(k, j + 1));
                }
                Vector3 c = new Vector3(-x - e, y, s * (z + e)), d2 = new Vector3(x + e, y, s * (z + e)); MarshalShape.Tri(P[MarshalShape.ORANGE], c, d2, s > 0 ? R1 : R0);
            }
            // the strip round its edge, with the team's name on it
            const float H = 0.3f; foreach (int s in new[] { -1, 1 })
            {
                Vector3 m = new Vector3(s * (x + e), y - H / 2, 0), n = new Vector3(0, y - H / 2, s * (z + e)); MarshalShape.Box(P[MarshalShape.ROOF], m, Vector3.right, Vector3.up, Vector3.forward, 0.012f, H, LONG + 2 * e); MarshalShape.Box(P[MarshalShape.ROOF], n, Vector3.right, Vector3.up, Vector3.forward, WIDE + 2 * e, H, 0.012f);
                foreach (float zz in new[] { -z * 0.5f, z * 0.5f }) MarshalShape.Sheet(P[MarshalShape.SIGN], m + Vector3.forward * zz, Vector3.right, 2.0f, 0.25f, 0.009f, whole); MarshalShape.Sheet(P[MarshalShape.SIGN], n, Vector3.forward, 2.0f, 0.25f, 0.009f, whole);
            }
        }
        // a padded cover round a tyre: soft shoulders, a hem round the hole for the wheel, two seams and a strap. w: how wide the tyre is, R: its radius, hole: how big the hole is
        static void Cover(MarshalShape.Part[] P, Vector3 c, Vector3 axis, float w, float R, float hole)
        {
            const int N = 26; Vector3 a = Mathf.Abs(axis.y) > 0.5f ? Vector3.right : Vector3.up, b = Vector3.Cross(axis, a); float h = w / 2 + 0.02f, p = 0.05f; var at = new List<Vector3>(); var r = new List<Vector2>();
            System.Action<float, float> ring = (x, q) => { at.Add(c + axis * x); r.Add(new Vector2(q, q)); };
            // (from the hole on one side, over the shoulder, across, and down the other)
            for (int s = -1; s <= 1; s += 2) { var e = new List<Vector2> { new Vector2(h + 0.02f, hole), new Vector2(h + 0.019f, hole + 0.012f), new Vector2(h + 0.016f, hole + 0.05f), new Vector2(h + 0.013f, R - 0.07f) }; for (int k = 1; k <= 3; k++) { float t = k / 3f * Mathf.PI / 2; e.Add(new Vector2(h + 0.012f - p * (1 - Mathf.Cos(t)), R + 0.022f - p + p * Mathf.Sin(t) - 0.02f * (1 - k / 3f))); } e.Add(new Vector2(h * 0.45f, R + 0.03f)); if (s > 0) e.Reverse(); foreach (var q in e) ring(s * q.x, q.y); if (s < 0) ring(0, R + 0.032f); }
            MarshalShape.Tube(P[MarshalShape.ORANGE], at.ToArray(), r.ToArray(), a, b, N);
            System.Action<float, float, float, int> band = (x, wide, up, m) => MarshalShape.Tube(P[m], new[] { c + axis * (x - wide), c + axis * (x - wide * 0.8f), c + axis * (x + wide * 0.8f), c + axis * (x + wide) }, new[] { new Vector2(R + 0.02f, R + 0.02f), new Vector2(R + up, R + up), new Vector2(R + up, R + up), new Vector2(R + 0.02f, R + 0.02f) }, a, b, N);
            band(0, 0.032f, 0.039f, MarshalShape.DARK); foreach (float x in new[] { -0.55f, 0.55f }) band(x * h, 0.006f, 0.034f, MarshalShape.DARK);
            foreach (int s in new[] { -1, 1 }) MarshalShape.Tube(P[MarshalShape.DARK], new[] { c + axis * (s * (h + 0.027f)), c + axis * (s * (h + 0.026f)), c + axis * (s * (h + 0.016f)) }, new[] { new Vector2(hole - 0.004f, hole - 0.004f), new Vector2(hole + 0.014f, hole + 0.014f), new Vector2(hole + 0.022f, hole + 0.022f) }, a, b, N);
        }
        static void Tyre(MarshalShape.Part[] P, Vector3 c, Vector3 axis, float w) // (in its blanket: the wheel shows through the hole)
        {
            Cover(P, c, axis, w - 0.04f, 0.345f, 0.17f); Vector3 a = Mathf.Abs(axis.y) > 0.5f ? Vector3.right : Vector3.up, b = Vector3.Cross(axis, a); float h = w / 2;
            foreach (int s in new[] { -1, 1 }) { MarshalShape.Tube(P[MarshalShape.DARK], new[] { c + axis * (s * (h - 0.05f)), c + axis * (s * (h - 0.05f)) , c + axis * (s * (h - 0.045f)) }, new[] { new Vector2(0.19f, 0.19f), new Vector2(0.06f, 0.06f), new Vector2(0.005f, 0.005f) }, a, b, 24); MarshalShape.Tube(P[MarshalShape.STEEL], new[] { c + axis * (s * (h - 0.05f)), c + axis * (s * (h - 0.02f)), c + axis * (s * (h - 0.015f)) }, new[] { new Vector2(0.05f, 0.05f), new Vector2(0.045f, 0.045f), new Vector2(0.004f, 0.004f) }, a, b, 16); }
        }
        // a box with a round fan in it, blowing along f
        static void Fan(MarshalShape.Part[] P, Vector3 c, Vector3 f, float size)
        {
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized, u = Vector3.Cross(f, r); MarshalShape.Box(P[MarshalShape.DARK], c, r, u, f, size, size, size * 0.42f);
            MarshalShape.Tube(P[MarshalShape.STEEL], new[] { c - f * (size * 0.215f), c - f * (size * 0.235f), c - f * (size * 0.235f) }, new[] { new Vector2(size * 0.44f, size * 0.44f), new Vector2(size * 0.44f, size * 0.44f), new Vector2(size * 0.38f, size * 0.38f) }, r, u, 16); for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 4; Vector3 d = r * Mathf.Cos(a) + u * Mathf.Sin(a); MarshalShape.Bar(P[MarshalShape.STEEL], c - f * (size * 0.24f) - d * (size * 0.4f), c - f * (size * 0.24f) + d * (size * 0.4f), 0.012f); }
            MarshalShape.Box(P[MarshalShape.ORANGE], c + u * (size * 0.52f), r, u, f, size * 0.5f, size * 0.05f, size * 0.2f);
        }
        static void Lead(MarshalShape.Part[] P, params Vector3[] p) { for (int k = 0; k + 1 < p.Length; k++) MarshalShape.Bar(P[MarshalShape.DARK], p[k], p[k + 1], 0.028f); }
        // what stands round the car: a trolley with its generator, the next tyres in their blankets, fans on the sidepods and the front brakes, a laptop, and its engineer
        public static void Kit(MarshalShape.Part[] P)
        {
            Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; var d = P[MarshalShape.DARK]; var s = P[MarshalShape.STEEL]; var t = P[MarshalShape.ORANGE];
            // the trolley, behind the car: drawers, screens under a hood, big wheels and a handle
            Vector3 c = new Vector3(0.95f, 0, -3.75f); MarshalShape.Box(t, c + Y * 0.58f, X, Y, Z, 1.15f, 0.72f, 0.62f); MarshalShape.Box(d, c + Y * 0.97f, X, Y, Z, 1.2f, 0.05f, 0.66f); for (int k = 0; k < 3; k++) { MarshalShape.Box(d, c + new Vector3(0, 0.36f + k * 0.21f, 0.313f), X, Y, Z, 1.05f, 0.015f, 0.01f); MarshalShape.Box(s, c + new Vector3(0, 0.43f + k * 0.21f, 0.32f), X, Y, Z, 0.5f, 0.022f, 0.02f); }
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) MarshalShape.Tube(d, new[] { c + new Vector3(a * 0.5f - 0.04f, 0.13f, b * 0.24f), c + new Vector3(a * 0.5f - 0.04f, 0.13f, b * 0.24f), c + new Vector3(a * 0.5f + 0.04f, 0.13f, b * 0.24f), c + new Vector3(a * 0.5f + 0.04f, 0.13f, b * 0.24f) }, new[] { new Vector2(0.01f, 0.01f), new Vector2(0.13f, 0.13f), new Vector2(0.13f, 0.13f), new Vector2(0.01f, 0.01f) }, Y, Z, 12);
            MarshalShape.Box(d, c + new Vector3(-0.25f, 1.24f, -0.05f), X, new Vector3(0, 0.97f, -0.24f), new Vector3(0, 0.24f, 0.97f), 0.52f, 0.36f, 0.03f); MarshalShape.Box(P[MarshalShape.FENCE], c + new Vector3(-0.25f, 1.24f, -0.032f), X, new Vector3(0, 0.97f, -0.24f), new Vector3(0, 0.24f, 0.97f), 0.47f, 0.31f, 0.006f); MarshalShape.Box(d, c + new Vector3(0.32f, 1.08f, 0), X, Y, Z, 0.4f, 0.18f, 0.4f);
            foreach (int a in new[] { -1, 1 }) MarshalShape.Bar(s, c + new Vector3(0.58f, 0.85f, a * 0.25f), c + new Vector3(0.84f, 1.0f, a * 0.25f), 0.03f); MarshalShape.Bar(s, c + new Vector3(0.84f, 1.0f, -0.27f), c + new Vector3(0.84f, 1.0f, 0.27f), 0.035f);
            // the generator beside it, in a frame, and its leads to the car
            Vector3 g = new Vector3(-0.55f, 0, -3.8f); MarshalShape.Box(d, g + Y * 0.34f, X, Y, Z, 0.72f, 0.42f, 0.46f); MarshalShape.Box(t, g + Y * 0.58f, X, Y, Z, 0.66f, 0.08f, 0.42f); MarshalShape.Box(s, g + new Vector3(0.37f, 0.36f, 0), X, Y, Z, 0.02f, 0.26f, 0.32f);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { MarshalShape.Bar(s, g + new Vector3(a * 0.4f, 0.03f, b * 0.26f), g + new Vector3(a * 0.4f, 0.72f, b * 0.26f), 0.03f); if (a > 0) { MarshalShape.Bar(s, g + new Vector3(-0.4f, 0.72f, b * 0.26f), g + new Vector3(0.4f, 0.72f, b * 0.26f), 0.03f); MarshalShape.Bar(s, g + new Vector3(-0.4f, 0.05f, b * 0.26f), g + new Vector3(0.4f, 0.05f, b * 0.26f), 0.03f); } }
            Lead(P, g + new Vector3(0.1f, 0.3f, 0.24f), g + new Vector3(0.14f, 0.02f, 0.5f), new Vector3(-1.25f, 0.02f, -2.5f), new Vector3(-1.25f, 0.02f, 1.5f)); Lead(P, g + new Vector3(0.2f, 0.3f, 0.24f), g + new Vector3(0.3f, 0.02f, 0.5f), new Vector3(1.22f, 0.02f, -2.6f), new Vector3(1.22f, 0.02f, 1.4f));
            // the next set of tyres: two lying one on the other, twice
            Vector3 y0 = new Vector3(-1.62f, 0.2f, -3.35f); Tyre(P, y0, Y, 0.38f); Tyre(P, y0 + Y * 0.4f, Y, 0.38f); y0 = new Vector3(-1.62f, 0.17f, -4.2f); Tyre(P, y0, Y, 0.31f); Tyre(P, y0 + Y * 0.33f, Y, 0.31f);
            // the fans: into the sidepods, and into the front brakes through a duct
            foreach (int a in new[] { -1, 1 }) { Fan(P, new Vector3(a * 0.66f, 0.74f, 0.66f), -Z, 0.38f); MarshalShape.Bar(s, new Vector3(a * 0.66f, 0.55f, 0.72f), new Vector3(a * 0.78f, 0.02f, 0.84f), 0.03f); Fan(P, new Vector3(a * 1.2f, 0.26f, 1.16f), new Vector3(-a * 0.5f, 0, 0.87f), 0.3f); MarshalShape.Bar(d, new Vector3(a * 1.13f, 0.28f, 1.28f), new Vector3(a * 0.98f, 0.33f, 1.55f), 0.1f); }
            // the laptop on its stand, plugged into the car, and the engineer at it
            Vector3 l = new Vector3(1.5f, 0, -2.35f); MarshalShape.Bar(s, l, l + Y * 1.02f, 0.04f); foreach (int a in new[] { -1, 1 }) { MarshalShape.Bar(s, l + Y * 0.25f, l + new Vector3(a * 0.3f, 0.01f, 0.2f), 0.025f); } MarshalShape.Bar(s, l + Y * 0.25f, l + new Vector3(0, 0.01f, -0.33f), 0.025f); MarshalShape.Box(d, l + Y * 1.03f, X, Y, Z, 0.42f, 0.03f, 0.34f);
            Vector3 lu = new Vector3(-0.3f, 0.95f, 0), lr = Z, lf = Vector3.Cross(lr, lu).normalized; MarshalShape.Box(s, l + new Vector3(0, 1.055f, 0), X, Y, Z, 0.25f, 0.018f, 0.34f); MarshalShape.Box(d, l + new Vector3(-0.16f, 1.17f, 0), lr, lu.normalized, lf, 0.34f, 0.23f, 0.012f); MarshalShape.Box(P[MarshalShape.FENCE], l + new Vector3(-0.152f, 1.172f, 0), lr, lu.normalized, lf, 0.31f, 0.2f, 0.006f);
            Lead(P, l + new Vector3(-0.1f, 1.04f, 0.1f), new Vector3(1.0f, 0.55f, -1.9f), new Vector3(0.42f, 0.62f, -1.3f)); MarshalShape.Man(P, new Vector3(1.92f, 0, -2.33f), new Vector3(-1, 0, 0.06f).normalized, 0);
            // one in front of the car with an umbrella, out in the rain
            Vector3 m = new Vector3(-0.95f, 0, 4.2f), look = new Vector3(0.35f, 0, -0.94f); MarshalShape.Man(P, m, look, 1); Vector3 sh = MarshalShape.Shoulder(m, look, 1), hand = m + look * 0.3f + new Vector3(0, 1.28f, 0) + Vector3.Cross(Y, look) * 0.16f, el = (sh + hand) / 2 + Vector3.down * 0.13f; MarshalShape.Limb(t, sh, el, 0.062f, 0.052f); MarshalShape.Limb(t, el, hand, 0.052f, 0.043f); MarshalShape.Box(d, hand, X, Y, Z, 0.09f, 0.09f, 0.09f); MarshalShape.Bar(s, hand - Y * 0.12f, hand + Y * 0.98f, 0.022f);
            Canopy(P, hand + Y * 1.0f);
        }
        static void Canopy(MarshalShape.Part[] P, Vector3 top) { const int N = 10; for (int k = 0; k < N; k++) { float a = k * Mathf.PI * 2 / N, b = (k + 1) * Mathf.PI * 2 / N; System.Func<float, float, float, Vector3> at = (an, r, y) => top + new Vector3(Mathf.Cos(an) * r, y, Mathf.Sin(an) * r); var m = P[k % 2 == 0 ? MarshalShape.ORANGE : MarshalShape.ROOF]; Vector3 p = at(a, 0.42f, -0.08f), q = at(b, 0.42f, -0.08f); MarshalShape.Tri(m, top, p, q); MarshalShape.Tri(m, p, at(a, 0.76f, -0.3f), at(b, 0.76f, -0.3f)); MarshalShape.Tri(m, p, at(b, 0.76f, -0.3f), q); } }
    }
}
