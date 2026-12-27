using UnityEngine;

namespace RaceLimit
{
    // The round speedometers' faces, drawn pixel by pixel so every curve has a smooth edge at any size. The face that never
    // changes is worked out once; after that only the pixels of the rings and the needle are touched, so it costs very little.
    // (No Unity drawing in here, so scripts/unity/uipreview shows exactly the same picture.)
    public class DialArt
    {
        public const float R = 116;              // the dial's radius, in the display's units
        public readonly int n; public readonly Color32[] px; readonly Color32[] face; readonly float k; readonly bool classic;
        struct Dot { public int at; public byte ring, zone; public float u, cover; }
        readonly System.Collections.Generic.List<Dot> dots = new System.Collections.Generic.List<Dot>();
        // rings: 0 revs, 1 brake, 2 throttle, 3 battery
        public struct Now { public float revs, brake, throttle, battery; public bool shift, hasBattery; public Color bar, needle; }
        Now was; bool drawn;

        public DialArt(bool classic, int size)
        {
            this.classic = classic; n = size; k = size / (2 * (R + 4)); px = new Color32[n * n]; face = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / k - R - 4, dy = (y + 0.5f) / k - R - 4, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg; // (clockwise from the top)
                Color c = new Color(0, 0, 0, 0);
                // a soft shadow, the glass (a little lighter towards its edge), and a thin rim
                Over(ref c, new Color(0, 0, 0, 0.34f * Mathf.Clamp01((R + 4 - r) / 5)));
                float g = Mathf.Clamp01((r - 40) / (R - 40)); Over(ref c, new Color(0.035f + 0.03f * g * g, 0.042f + 0.033f * g * g, 0.056f + 0.04f * g * g, 0.93f * In(r, 0, R)));
                Over(ref c, new Color(1, 1, 1, 0.2f * In(r, R - 1.6f, R)));
                int at = (n - 1 - y) * n + x;
                if (classic)
                {
                    // 0 to 13 thousand over 270 degrees: long marks for each thousand, short ones between, the red part from 11.8
                    float s = (a + 135) / 270 * 13; if (s > -0.2f && s < 13.2f)
                    {
                        if (s >= 11.8f && s <= 13) Over(ref c, new Color(0.94f, 0.25f, 0.21f, In(r, R - 14, R - 7)));
                        float near = Mathf.Round(s), off = Mathf.Abs(s - near) / 13 * 270 * Mathf.Deg2Rad * r; if (near >= 0 && near <= 13) Over(ref c, new Color(1, 1, 1, 0.95f * In(r, R - 19, R - 7) * Mathf.Clamp01((1.3f - off) * k + 0.5f)));
                        float half = Mathf.Floor(s) + 0.5f, of2 = Mathf.Abs(s - half) / 13 * 270 * Mathf.Deg2Rad * r; if (half > 0 && half < 13) Over(ref c, new Color(1, 1, 1, 0.5f * In(r, R - 13, R - 7) * Mathf.Clamp01((0.7f - of2) * k + 0.5f)));
                    }
                    Ring(ref c, at, 1, r, a, R - 13, R - 7, -178, -142, 0); Ring(ref c, at, 2, r, -a, R - 13, R - 7, -178, -142, 0);
                }
                else
                {
                    // revs: 52 fine pieces round the outside; the pedals: a slim line each, up the left and the right; the battery across the bottom
                    Ring(ref c, at, 0, r, a, R - 15, R - 6, -132, 132, 52); Ring(ref c, at, 1, r, a, R - 24, R - 20, -132, -14, 0); Ring(ref c, at, 2, r, -a, R - 24, R - 20, -132, -14, 0);
                    float b = a < 0 ? a + 360 : a; Ring(ref c, at, 3, r, -b, R - 15, R - 6, -221, -139, 0);
                }
                face[at] = c;
            }
        }
        // how much of a pixel lies between two radii
        float In(float r, float a, float b) { return Mathf.Clamp01((r - a) * k + 0.5f) * Mathf.Clamp01((b - r) * k + 0.5f); }
        // an arc from a0 to a1 (degrees), in one piece with round ends, or in so many small pieces: its unlit part goes on the face, and its pixels on the list
        void Ring(ref Color c, int at, byte ring, float r, float a, float r0, float r1, float a0, float a1, int pieces)
        {
            if (a < a0 - 4 || a > a1 + 4 || r < r0 - 2 || r > r1 + 2) return; float u = (a - a0) / (a1 - a0), arc = Mathf.Deg2Rad * r, cover;
            if (pieces > 0)
            {
                if (u < 0 || u > 1) return; float w = 1f / pieces, i = Mathf.Min(pieces - 1, Mathf.Floor(u * pieces)), mid = (i + 0.5f) * w, half = w * (a1 - a0) * arc / 2 - 0.8f; // (a 1.6 gap)
                cover = In(r, r0, r1) * Mathf.Clamp01((half - Mathf.Abs(u - mid) * (a1 - a0) * arc) * k + 0.5f); u = mid;
            }
            else { float m = (r0 + r1) / 2, h = (r1 - r0) / 2, along = Mathf.Max(0, Mathf.Max(a0 - a, a - a1) * arc + h); cover = Mathf.Clamp01((h - Mathf.Sqrt((r - m) * (r - m) + along * along)) * k + 0.5f); u = Mathf.Clamp(u, 0.001f, 0.999f); }
            if (cover <= 0.01f) return; bool red = ring == 0 && u > 0.87f;
            Over(ref c, red ? new Color(0.94f, 0.27f, 0.23f, 0.38f * cover) : new Color(1, 1, 1, 0.15f * cover)); dots.Add(new Dot { at = at, ring = ring, zone = (byte)(red ? 1 : 0), u = u, cover = cover });
        }
        static void Over(ref Color b, Color c) { float a = c.a + b.a * (1 - c.a); if (a <= 0) return; b = new Color((c.r * c.a + b.r * b.a * (1 - c.a)) / a, (c.g * c.a + b.g * b.a * (1 - c.a)) / a, (c.b * c.a + b.b * b.a * (1 - c.a)) / a, a); }

        // true if the picture changed
        public bool Draw(Now q)
        {
            if (drawn && Mathf.Abs(q.revs - was.revs) < 0.002f && Mathf.Abs(q.brake - was.brake) < 0.01f && Mathf.Abs(q.throttle - was.throttle) < 0.01f && Mathf.Abs(q.battery - was.battery) < 0.004f && q.shift == was.shift && q.bar.Equals(was.bar) && q.needle.Equals(was.needle)) return false;
            was = q; drawn = true; System.Array.Copy(face, px, px.Length); Color white = new Color(0.96f, 0.965f, 0.975f, 1), red = new Color(0.96f, 0.25f, 0.2f, 1), blue = new Color(0.27f, 0.52f, 1, 1), green = new Color(0.2f, 0.8f, 0.44f, 1); // (shift lights are solid, never flashing)
            for (int i = 0; i < dots.Count; i++)
            {
                var d = dots[i]; float v = d.ring == 0 ? q.revs : d.ring == 1 ? q.brake : d.ring == 2 ? q.throttle : q.hasBattery ? q.battery : 0; if (d.ring == 0 && q.shift) v = 2; if (v <= 0.002f || d.u > v) continue;
                Color c = d.ring == 0 ? (q.shift ? blue : d.zone == 1 ? red : white) : d.ring == 1 ? red : d.ring == 2 ? green : q.bar; c.a = d.cover; Color b = px[d.at]; Over(ref b, c); px[d.at] = b;
            }
            if (classic) Needle(q.revs, q.shift ? blue : q.needle);
            return true;
        }
        void Needle(float v, Color c)
        {
            float a = (-135 + 270 * Mathf.Clamp01(v)) * Mathf.Deg2Rad, sx = Mathf.Sin(a), sy = -Mathf.Cos(a), m = R + 4;
            float ax = -18 * sx, ay = -18 * sy, bx = (R - 15) * sx, by = (R - 15) * sy; int x0 = Mathf.Max(0, (int)((Mathf.Min(ax, bx) + m - 10) * k)), x1 = Mathf.Min(n - 1, (int)((Mathf.Max(ax, bx) + m + 10) * k)), y0 = Mathf.Max(0, (int)((Mathf.Min(ay, by) + m - 10) * k)), y1 = Mathf.Min(n - 1, (int)((Mathf.Max(ay, by) + m + 10) * k));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float dx = (x + 0.5f) / k - m, dy = (y + 0.5f) / k - m, t = dx * sx + dy * sy, off = Mathf.Abs(dx * sy - dy * sx), w = Mathf.Lerp(3.2f, 1.1f, Mathf.Clamp01((t + 18) / (R + 3))), r = Mathf.Sqrt(dx * dx + dy * dy);
                float cover = Mathf.Clamp01((w - off) * k + 0.5f) * Mathf.Clamp01((t + 18) * k) * Mathf.Clamp01((R - 15 - t) * k), hub = Mathf.Clamp01((9 - r) * k + 0.5f), cap = Mathf.Clamp01((4 - r) * k + 0.5f); if (cover <= 0 && hub <= 0) continue;
                int at = (n - 1 - y) * n + x; Color b = px[at]; Color q = c; q.a = cover; Over(ref b, q); Over(ref b, new Color(0.12f, 0.13f, 0.15f, hub)); Over(ref b, new Color(0.75f, 0.78f, 0.82f, cap)); px[at] = b;
            }
        }
    }
}
