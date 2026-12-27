using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The blocks TecproBarrier lays, made in code, after the real ones:
    //   Wall      the reinforced block (1.5 x 0.58 x 1.2 m) that takes the hit, plain grey: one end a round nose, the other
    //             a round hollow, so each locks into the next and the line can bend at the joints. A flush face with three
    //             shallow channels moulded in it; the three 15 cm straps run inside, and show only in the dip between two
    //             blocks. A shallow tray, two filler caps and two hand holds in the top, two slots for a pallet truck
    //   Absorber  the hollow red block that stands behind it at intervals and crumples
    //   Nose      the rounded piece that ends a line
    // Length along +Z, depth along X, standing on y = 0. They share one picture (RL_Tecpro/blocks), so a block is one draw.
    // `near`: every edge rounded; otherwise the same shape in a tenth of the triangles.
    public static class TecproModel
    {
        public enum Kind { Wall, Absorber, Nose }
        public enum Paint { Grey, Worn, Red }
        public const float Depth = 0.55f, Height = 1.2f;
        public const float Pitch = 1.32f;                            // joint to joint, along a line of wall blocks (the round nose is inside the next one)
        public const float AbsorberLength = 1.15f;
        static readonly float[] Straps = { 0.22f, 0.60f, 0.98f };    // the channels' middles
        const float STRAP = 0.075f, GROOVE = 0.007f, NOSE = 0.150f, HOLLOW = 0.168f, SEAM = 0.011f;

        // where things are in the picture (2048 x 1024, from the top left)
        const float TW = 2048f, TH = 1024f, CELL = 680f, SIDE = 544f, TOP = 264f;
        static Vector2 SideUv(Paint c, float z, float y, float len) { return Px((int)c * CELL + 5 + Mathf.Clamp01(z / len + 0.5f) * (CELL - 10), SIDE - 2 - Mathf.Clamp01(y / Height) * (SIDE - 4)); }
        static Vector2 TopUv(Paint c, float x, float z) { return Px((int)c * CELL + 5 + Mathf.Clamp01(z / 1.6f + 0.5f) * (CELL - 10), SIDE + 5 + Mathf.Clamp01(x / 0.62f + 0.5f) * (TOP - 10)); }
        static Vector2 Px(float x, float y) { return new Vector2(x / TW, 1f - y / TH); }
        static Vector2 Webbing(float u, float v) { return Px(8 + Mathf.Clamp01(u) * 1000, 818 + v * 68); }
        static readonly Vector2 Dark = Px(1248, 880);

        class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>();
            public int Add(Vector3 p, Vector3 nn, Vector2 u) { v.Add(p); n.Add(nn.normalized); uv.Add(u); return v.Count - 1; }
            // a triangle facing the way its corners' normals do
            public void Tri(int a, int b, int c)
            {
                Vector3 x = Vector3.Cross(v[b] - v[a], v[c] - v[a]); if (x.sqrMagnitude < 1e-14f) return;
                if (Vector3.Dot(x, n[a] + n[b] + n[c]) < 0) { t.Add(a); t.Add(c); t.Add(b); } else { t.Add(a); t.Add(b); t.Add(c); }
            }
            public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }
            public Mesh Done(string name) { var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
        }
        // a point of a block's outline seen from above: where, which way it faces, and whether it's on a long flat face
        struct Edge { public Vector2 p, n; public bool face; public Edge(float x, float z, float nx, float nz, bool f) { p = new Vector2(x, z); n = new Vector2(nx, nz); face = f; } }

        public static Mesh Make(Kind kind, Paint paint, bool near)
        {
            var b = new Builder();
            if (kind == Kind.Wall) Wall(b, paint, near); else if (kind == Kind.Absorber) Absorber(b, paint, near); else Nose(b, paint, near);
            return b.Done("RL_Tecpro" + kind + paint + (near ? "" : "Far"));
        }

        // ---- outlines (anticlockwise from above, starting on the +X face) ----
        static void Arc(List<Edge> o, float cx, float cz, float r, float a0, float a1, int steps, bool hollow)
        {
            for (int k = 0; k <= steps; k++) { float a = Mathf.Lerp(a0, a1, (float)k / steps) * Mathf.Deg2Rad, x = Mathf.Cos(a), z = Mathf.Sin(a); o.Add(new Edge(cx + x * r, cz + z * r, hollow ? -x : x, hollow ? -z : z, false)); }
        }
        static List<Edge> WallOutline(bool near)
        {
            var o = new List<Edge>(); float D = Depth / 2, L = Pitch / 2 - SEAM, r = 0.055f; int c = near ? 5 : 2;
            o.Add(new Edge(D, -L + r, 1, 0, true)); o.Add(new Edge(D, L - r, 1, 0, true));
            Arc(o, D - r, L - r, r, 0, 90, c, false);
            if (near) { float a = Mathf.Asin(Mathf.Clamp01(SEAM / NOSE)) * Mathf.Rad2Deg; o.Add(new Edge(NOSE + 0.004f, L, 0, 1, false)); Arc(o, 0, Pitch / 2, NOSE, -a, 180 + a, 8, false); o.Add(new Edge(-NOSE - 0.004f, L, 0, 1, false)); }
            Arc(o, -D + r, L - r, r, 90, 180, c, false);
            o.Add(new Edge(-D, L - r, -1, 0, true)); o.Add(new Edge(-D, -L + r, -1, 0, true));
            Arc(o, -D + r, -L + r, r, 180, 270, c, false);
            if (near) { float a = Mathf.Asin(Mathf.Clamp01(SEAM / HOLLOW)) * Mathf.Rad2Deg; o.Add(new Edge(-HOLLOW - 0.004f, -L, 0, -1, false)); Arc(o, 0, -Pitch / 2, HOLLOW, 180 - a, a, 8, true); o.Add(new Edge(HOLLOW + 0.004f, -L, 0, -1, false)); }
            Arc(o, D - r, -L + r, r, 270, 360, c, false);
            return o;
        }

        // ---- a ring of sides between two heights; the insets are how far in from the outline (`g` only on the long faces) ----
        static void Band(Builder b, List<Edge> o, float y0, float i0, float g0, float y1, float i1, float g1, float n0, float n1, System.Func<Edge, float, Vector2> uv, float taper = 0)
        {
            int m = o.Count, s = b.v.Count;
            for (int k = 0; k <= m; k++)
            {
                var e = o[k % m]; float a = i0 + (e.face ? g0 : 0), c = i1 + (e.face ? g1 : 0), t0 = 1 - taper * y0 / Height, t1 = 1 - taper * y1 / Height;
                b.Add(new Vector3((e.p.x - e.n.x * a) * t0, y0, (e.p.y - e.n.y * a) * t0), new Vector3(e.n.x, n0, e.n.y), uv(e, y0));
                b.Add(new Vector3((e.p.x - e.n.x * c) * t1, y1, (e.p.y - e.n.y * c) * t1), new Vector3(e.n.x, n1, e.n.y), uv(e, y1));
            }
            for (int k = 0; k < m; k++) { int q = s + 2 * k; if ((o[k].p - o[(k + 1) % m].p).sqrMagnitude < 1e-10f) continue; b.Quad(q, q + 2, q + 3, q + 1); }
        }
        // the top: in from the rounded edge to a shallow tray with a floor
        static void Lid(Builder b, List<Edge> o, float inset, float hx, float hz, float r, float deep, Paint c, float taper)
        {
            int m = o.Count, s = b.v.Count; float t = 1 - taper;
            for (int k = 0; k <= m; k++)
            {
                var e = o[k % m]; var p = new Vector2((e.p.x - e.n.x * inset) * t, (e.p.y - e.n.y * inset) * t);
                var q = new Vector2(Mathf.Clamp(p.x, -hx + r, hx - r), Mathf.Clamp(p.y, -hz + r, hz - r)); var d = p - q; q = q + (d.sqrMagnitude > 1e-8f ? d.normalized : new Vector2(1, 0)) * r; var i = q - (d.sqrMagnitude > 1e-8f ? d.normalized : new Vector2(1, 0)) * 0.012f;
                b.Add(new Vector3(p.x, Height, p.y), Vector3.up, TopUv(c, p.x, p.y)); b.Add(new Vector3(q.x, Height, q.y), Vector3.up, TopUv(c, q.x, q.y));
                Vector3 inw = new Vector3(-d.x, 0, -d.y).normalized; b.Add(new Vector3(q.x, Height, q.y), inw + Vector3.up * 0.6f, TopUv(c, q.x, q.y)); b.Add(new Vector3(i.x, Height - deep, i.y), inw + Vector3.up * 0.6f, TopUv(c, i.x, i.y)); b.Add(new Vector3(i.x, Height - deep, i.y), Vector3.up, TopUv(c, i.x, i.y));
            }
            int mid = b.Add(new Vector3(0, Height - deep, 0), Vector3.up, TopUv(c, 0, 0));
            for (int k = 0; k < m; k++) { int q = s + 5 * k; b.Quad(q, q + 5, q + 6, q + 1); b.Quad(q + 2, q + 7, q + 8, q + 3); b.Tri(q + 4, q + 9, mid); }
        }
        static void Flat(Builder b, List<Edge> o, float inset, float y, Paint c, float taper)
        {
            int m = o.Count, s = b.v.Count, mid = b.Add(new Vector3(0, y, 0), Vector3.up, TopUv(c, 0, 0));
            for (int k = 0; k <= m; k++) { var e = o[k % m]; float x = (e.p.x - e.n.x * inset) * (1 - taper), z = (e.p.y - e.n.y * inset) * (1 - taper); b.Add(new Vector3(x, y, z), Vector3.up, TopUv(c, x, z)); }
            for (int k = 0; k < m; k++) b.Tri(mid, s + 1 + k, s + 2 + k);
        }
        // the rounded top edge: quarter circle of radius r in a few steps
        static void Round(Builder b, List<Edge> o, float r, int steps, System.Func<Edge, float, Vector2> uv, float taper)
        {
            for (int k = 0; k < steps; k++) { float a = 90f * k / steps * Mathf.Deg2Rad, c = 90f * (k + 1) / steps * Mathf.Deg2Rad; Band(b, o, Height - r + r * Mathf.Sin(a), r * (1 - Mathf.Cos(a)), 0, Height - r + r * Mathf.Sin(c), r * (1 - Mathf.Cos(c)), 0, Mathf.Tan(Mathf.Min(a, 1.4f)), Mathf.Tan(Mathf.Min(c, 1.4f)), uv, taper); }
        }
        static void Cap(Builder b, float x, float y, float z, float r, float h)   // a round plug
        {
            const int S = 10; int s = b.v.Count;
            for (int k = 0; k <= S; k++) { float a = 2 * Mathf.PI * k / S; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); b.Add(new Vector3(x, y, z) + d * r, d, Dark); b.Add(new Vector3(x, y + h, z) + d * (r - 0.004f), d, Dark); b.Add(new Vector3(x, y + h, z) + d * (r - 0.004f), Vector3.up, Dark); }
            int mid = b.Add(new Vector3(x, y + h, z), Vector3.up, Dark); for (int k = 0; k < S; k++) { int q = s + 3 * k; b.Quad(q, q + 3, q + 4, q + 1); b.Tri(q + 2, q + 5, mid); }
        }
        // a flat box, all one bit of the picture
        static void Box(Builder b, Vector3 o, Vector3 s, System.Func<float, float, Vector2> uv, bool backToo = false)
        {
            foreach (var n in new[] { Vector3.right, -Vector3.right, Vector3.up, Vector3.forward, -Vector3.forward })
            {
                Vector3 a = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(n, a), c = o + Vector3.Scale(n, s) * 0.5f, ha = Vector3.Scale(a, s) * 0.5f, hb = Vector3.Scale(w, s) * 0.5f;
                b.Quad(b.Add(c - ha - hb, n, uv(0, 1)), b.Add(c + ha - hb, n, uv(0, 0)), b.Add(c + ha + hb, n, uv(1, 0)), b.Add(c - ha + hb, n, uv(1, 1)));
            }
        }

        static void Wall(Builder b, Paint c, bool near)
        {
            var o = WallOutline(near); System.Func<Edge, float, Vector2> uv = (e, y) => SideUv(c, e.p.y, y, Pitch);
            if (!near) { Band(b, o, 0, 0, 0, Height - 0.02f, 0, 0, 0, 0, uv); Band(b, o, Height - 0.02f, 0, 0, Height, 0.03f, 0, 0.7f, 2f, uv); Flat(b, o, 0.03f, Height, c, 0); return; }
            float y0 = 0.02f; Band(b, o, 0, 0.018f, 0, y0, 0, 0, -0.8f, -0.3f, uv);
            foreach (float yc in Straps)
            {
                float lo = yc - STRAP - 0.008f, hi = yc + STRAP + 0.008f;
                Band(b, o, y0, 0, 0, lo, 0, 0, 0, 0, uv);                                                       // plain, up to the groove
                Band(b, o, lo, 0, 0, lo + 0.032f, 0, GROOVE, 0.22f, 0.22f, uv); Band(b, o, lo + 0.032f, 0, GROOVE, hi - 0.032f, 0, GROOVE, 0, 0, uv); Band(b, o, hi - 0.032f, 0, GROOVE, hi, 0, 0, -0.22f, -0.22f, uv);
                y0 = hi;
            }
            const float R = 0.04f; Band(b, o, y0, 0, 0, Height - R, 0, 0, 0, 0, uv); Round(b, o, R, 3, uv, 0);
            Lid(b, o, R, 0.135f, 0.40f, 0.06f, 0.024f, c, 0);
            foreach (float z in new[] { -0.17f, 0.17f }) Cap(b, 0, Height - 0.026f, z, 0.042f, 0.014f);
            foreach (float z in new[] { -0.33f, 0.33f }) Box(b, new Vector3(0, Height - 0.026f, z), new Vector3(0.13f, 0.008f, 0.032f), (u, v) => Dark);
            // the straps, where they cross from one block into the next: down in the dip between the two
            foreach (float s in new[] { 1f, -1f }) foreach (float yc in Straps) Box(b, new Vector3(s * (Depth / 2 - 0.024f), yc, Pitch / 2), new Vector3(0.012f, 2 * STRAP - 0.01f, 0.12f), (u, v) => Webbing(u * 0.12f, v));
            // the slots for a pallet truck
            foreach (float s in new[] { 1f, -1f }) foreach (float z in new[] { -0.27f, 0.27f }) Box(b, new Vector3(s * (Depth / 2 + 0.0005f), 0.034f, z), new Vector3(0.004f, 0.052f, 0.15f), (u, v) => Dark);
        }

        // hollow: big soft corners, three flutes down each long side that let it fold, a waist, a hand hold through the top
        static void Absorber(Builder b, Paint c, bool near)
        {
            var o = new List<Edge>(); float D = Depth / 2 - 0.012f, L = AbsorberLength / 2, r = near ? 0.10f : 0.07f; int cs = near ? 4 : 1;
            System.Action<float> face = s =>
            {
                float z0 = -L + r, z1 = L - r; if (!near) { o.Add(new Edge(s * D, s > 0 ? z0 : z1, s, 0, true)); o.Add(new Edge(s * D, s > 0 ? z1 : z0, s, 0, true)); return; }
                const int S = 18; for (int k = 0; k <= S; k++) { float z = Mathf.Lerp(z0, z1, s > 0 ? (float)k / S : 1 - (float)k / S), ph = (z / (z1 - z0) + 0.5f) * 3f, w = Mathf.Max(0, Mathf.Cos((ph - Mathf.Floor(ph) - 0.5f) * 2 * Mathf.PI)), dw = w > 0 ? Mathf.Sin((ph - Mathf.Floor(ph) - 0.5f) * 2 * Mathf.PI) : 0; o.Add(new Edge(s * (D - 0.04f * w), z, s, -dw * 0.7f, false)); }
            };
            face(1); Arc(o, D - r, L - r, r, 0, 90, cs, false); Arc(o, -D + r, L - r, r, 90, 180, cs, false); face(-1); Arc(o, -D + r, -L + r, r, 180, 270, cs, false); Arc(o, D - r, -L + r, r, 270, 360, cs, false);
            System.Func<Edge, float, Vector2> uv = (e, y) => SideUv(c, e.p.y, y, AbsorberLength); const float T = 0.03f;
            if (!near) { Band(b, o, 0, 0, 0, Height, 0.01f, 0, 0, 0, uv, T); Flat(b, o, 0.01f, Height, c, T); return; }
            Band(b, o, 0, 0.03f, 0, 0.03f, 0, 0, -0.9f, -0.2f, uv, T); Band(b, o, 0.03f, 0, 0, 0.56f, 0, 0, 0, 0, uv, T); Band(b, o, 0.56f, 0, 0, 0.585f, 0.022f, 0, 0.9f, 0.9f, uv, T); Band(b, o, 0.585f, 0.022f, 0, 0.635f, 0.022f, 0, 0, 0, uv, T); Band(b, o, 0.635f, 0.022f, 0, 0.66f, 0, 0, -0.9f, -0.9f, uv, T);
            const float R = 0.07f; Band(b, o, 0.66f, 0, 0, Height - R, 0, 0, 0, 0, uv, T); Round(b, o, R, 4, uv, T);
            Lid(b, o, R, 0.10f, 0.30f, 0.05f, 0.03f, c, T); Cap(b, 0, Height - 0.032f, 0, 0.036f, 0.012f); foreach (float z in new[] { -0.2f, 0.2f }) Box(b, new Vector3(0, Height - 0.032f, z), new Vector3(0.09f, 0.008f, 0.03f), (u, v) => Dark);
        }

        // the end of a line: flat where it meets the last block (z = 0), rounded off at the other end
        static void Nose(Builder b, Paint c, bool near)
        {
            var o = new List<Edge>(); float D = Depth / 2, L = 0.16f; o.Add(new Edge(D, SEAM, 1, 0, true)); o.Add(new Edge(D, L, 1, 0, true));
            int S = near ? 20 : 6; for (int k = 0; k <= S; k++) { float a = Mathf.PI * k / S; o.Add(new Edge(Mathf.Cos(a) * D, L + Mathf.Sin(a) * 0.30f, Mathf.Cos(a), Mathf.Sin(a) * 0.92f, false)); }
            o.Add(new Edge(-D, L, -1, 0, true)); o.Add(new Edge(-D, SEAM, -1, 0, true)); o.Add(new Edge(-D, SEAM, 0, -1, false)); o.Add(new Edge(D, SEAM, 0, -1, false));
            // (plain plastic: the straps stop in the block before; painted from a part of the side between two straps)
            System.Func<Edge, float, Vector2> uv = (e, y) => SideUv(c, e.p.y + e.p.x * 0.6f, 0.70f + 0.17f * Mathf.Clamp01(y / Height), Pitch);
            if (!near) { Band(b, o, 0, 0, 0, Height, 0, 0, 0, 0, uv); Flat(b, o, 0, Height, c, 0); return; }
            Band(b, o, 0, 0.018f, 0, 0.02f, 0, 0, -0.8f, -0.3f, uv); Band(b, o, 0.02f, 0, 0, 0.36f, 0, 0, 0, 0, uv); Band(b, o, 0.36f, 0, 0, 0.37f, 0.01f, 0.01f, 0.8f, 0.8f, uv); Band(b, o, 0.37f, 0.01f, 0.01f, 0.41f, 0.01f, 0.01f, 0, 0, uv); Band(b, o, 0.41f, 0.01f, 0.01f, 0.42f, 0, 0, -0.8f, -0.8f, uv);
            Band(b, o, 0.42f, 0, 0, 0.78f, 0, 0, 0, 0, uv); Band(b, o, 0.78f, 0, 0, 0.79f, 0.01f, 0.01f, 0.8f, 0.8f, uv); Band(b, o, 0.79f, 0.01f, 0.01f, 0.83f, 0.01f, 0.01f, 0, 0, uv); Band(b, o, 0.83f, 0.01f, 0.01f, 0.84f, 0, 0, -0.8f, -0.8f, uv);
            const float R = 0.04f; Band(b, o, 0.84f, 0, 0, Height - R, 0, 0, 0, 0, uv); Round(b, o, R, 4, uv, 0); Flat(b, o, R, Height, c, 0);
        }
    }
}
