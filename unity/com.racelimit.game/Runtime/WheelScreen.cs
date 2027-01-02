using UnityEngine;

namespace RaceLimit
{
    // The picture on the steering wheel's display, drawn straight into pixels, so which way up and which way round it is
    // never depends on the graphics card or on how the car's model was imported. Big figures on black, the ones that mean
    // something in solid coloured boxes, under a strip of fifteen shift lights. Nothing flashes.
    // The same picture as the web car's (drawWheelScreen in public/race/wheel.js), in its 768 × 496 units.
    // (Kept apart from the rest so it can also be drawn to a file outside Unity: scripts/unity/wheelpreview.)
    public class WheelScreen
    {
        public const float K = 0.75f; public const int W = 576, H = 372; const float UW = 768; public const float L = 48;
        public const float LightsShare = 48f / 496f; // how much of the picture's height is the lights
        public readonly Color32[] px = new Color32[W * H]; // (the bottom row first, as Unity's textures are)

        public struct Data
        {
            public float rpm, shiftRpm, kmh, delta, battery, wear, bias; public string gear, lapTime; public int lap, compound;
            public bool hasDelta, hasBattery, overtake, clipping, deploying, charging, limiter, pit, wingsOpen;
        }

        class Glyph { public int w, h, x, y; public float adv; public int at; }
        readonly System.Collections.Generic.Dictionary<int, Glyph> font = new System.Collections.Generic.Dictionary<int, Glyph>(); readonly byte[] ink;
        public WheelScreen(byte[] file)
        {
            ink = file; if (file == null || file.Length < 4) return;
            int n = System.BitConverter.ToInt32(file, 0), o = 4;
            for (int i = 0; i < n; i++)
            {
                int size = System.BitConverter.ToInt16(file, o), ch = System.BitConverter.ToUInt16(file, o + 2);
                var g = new Glyph { w = System.BitConverter.ToInt16(file, o + 4), h = System.BitConverter.ToInt16(file, o + 6), x = System.BitConverter.ToInt16(file, o + 8), y = System.BitConverter.ToInt16(file, o + 10), adv = System.BitConverter.ToSingle(file, o + 12), at = o + 16 };
                font[size << 16 | ch] = g; o += 16 + g.w * g.h;
            }
        }

        static Color32 C(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8 & 255), (byte)(rgb & 255), 255); }
        static readonly Color32 White = C(0xFFFFFF), Black = C(0), Grey = C(0xA9ACB2), Green = C(0x12B34B), Red = C(0xE0262B), Yellow = C(0xF0C419), Blue = C(0x2F6BFF), Orange = C(0xF07A12), Dark = C(0x26282C), Off = C(0x1B1C1F);
        static readonly Color32[] Comp = { C(0xF0443A), C(0xF2C21A), C(0xF4F2EE), C(0x3DB54A), C(0x3F8CF0) }; static readonly string[] CompName = { "SOFT", "MED", "HARD", "INTER", "WET" };

        void Dot(int x, int y, Color32 c, int a)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || a <= 0) return; int i = (H - 1 - y) * W + x; if (a >= 255) { px[i] = c; return; }
            Color32 b = px[i]; int q = 255 - a; px[i] = new Color32((byte)((c.r * a + b.r * q) / 255), (byte)((c.g * a + b.g * q) / 255), (byte)((c.b * a + b.b * q) / 255), 255);
        }
        public void Box(float x, float y, float w, float h, Color32 c)
        {
            int x0 = Mathf.Clamp(Mathf.RoundToInt(x * K), 0, W), x1 = Mathf.Clamp(Mathf.RoundToInt((x + w) * K), 0, W), y0 = Mathf.Clamp(Mathf.RoundToInt((y + L) * K), 0, H), y1 = Mathf.Clamp(Mathf.RoundToInt((y + L + h) * K), 0, H);
            for (int j = y0; j < y1; j++) { int r = (H - 1 - j) * W; for (int i = x0; i < x1; i++) px[r + i] = c; }
        }
        // a lozenge with round ends (the shift lights)
        void Light(float x, float y, float w, float h, Color32 c)
        {
            float x0 = x * K, y0 = y * K, x1 = (x + w) * K, y1 = (y + h) * K, r = 6;
            for (int j = (int)y0; j <= (int)y1; j++) for (int i = (int)x0; i <= (int)x1; i++)
            {
                float dx = Mathf.Max(x0 + r - i - 0.5f, i + 0.5f - (x1 - r)), dy = Mathf.Max(y0 + r - j - 0.5f, j + 0.5f - (y1 - r));
                float d = Mathf.Sqrt(Mathf.Max(0, dx) * Mathf.Max(0, dx) + Mathf.Max(0, dy) * Mathf.Max(0, dy)) + Mathf.Min(0, Mathf.Max(dx, dy)) - r; Dot(i, j, c, (int)(255 * Mathf.Clamp01(0.5f - d)));
            }
        }
        // al: 0 left, 1 centre, 2 right; figures keep the same width each, so a running clock doesn't shiver
        public void Text(string s, float x, float y, int size, Color32 c, int al)
        {
            if (string.IsNullOrEmpty(s)) return; float w = 0; foreach (char ch in s) w += Adv(size, ch);
            float at = x * K - (al == 1 ? w / 2 : al == 2 ? w : 0); int cy = Mathf.RoundToInt((y + L) * K);
            foreach (char ch in s)
            {
                Glyph g; float a = Adv(size, ch);
                if (font.TryGetValue(size << 16 | ch, out g) && g.w > 0) { int gx = Mathf.RoundToInt(at + (a - g.adv) / 2) + g.x, gy = cy + g.y; for (int j = 0; j < g.h; j++) for (int i = 0; i < g.w; i++) Dot(gx + i, gy + j, c, ink[g.at + j * g.w + i]); }
                at += a;
            }
        }
        float Adv(int size, char ch) { Glyph g; if (ch >= '0' && ch <= '9' && size < 300) ch = '0'; return font.TryGetValue(size << 16 | ch, out g) ? g.adv : 0; }

        // a word on a plain ground in the middle of the picture, for boards and signs: w x h dots of it, the bottom row first
        public Color32[] Word(string s, int w, int h, Color32 ground, Color32 ink)
        {
            for (int i = 0; i < px.Length; i++) px[i] = ground; Text(s, UW / 2, H / K / 2 - L, 46, ink, 1); var o = new Color32[w * h]; int x0 = (W - w) / 2, y0 = (H - h) / 2; for (int j = 0; j < h; j++) System.Array.Copy(px, (y0 + j) * W + x0, o, j * w, w); return o;
        }

        public void Draw(Data d)
        {
            for (int i = 0; i < px.Length; i++) px[i] = Black;
            int lit = Mathf.Clamp(Mathf.RoundToInt((d.rpm - 9400f) / Mathf.Max(1, d.shiftRpm - 9400f) * 15f), 0, 15); bool all = d.rpm >= d.shiftRpm;
            for (int k = 0; k < 15; k++) Light(10 + k * 50, 9, 40, 30, !(all || k < lit) ? Off : all || k >= 10 ? Blue : k < 5 ? C(0x17D65B) : C(0xFF2A2A));
            // the lap, its time, and how far ahead (green) or behind (red)
            Text("LAP " + Mathf.Max(1, d.lap), 16, 38, 46, White, 0); Text(d.lapTime, UW / 2, 38, 60, White, 1);
            if (d.hasDelta) { Box(UW - 186, 6, 180, 64, d.delta <= 0 ? Green : Red); Text((d.delta <= 0 ? "−" : "+") + Mathf.Min(99.99f, Mathf.Abs(d.delta)).ToString("0.00"), UW - 96, 38, 60, White, 1); }
            // speed, gear, battery
            Text(Mathf.RoundToInt(d.kmh).ToString(), 122, 176, 128, White, 1); Text("km/h", 122, 256, 34, Grey, 1);
            bool lane = d.limiter || d.pit; Color32 lc = d.limiter ? Yellow : C(0x33353A), lt = d.limiter ? Black : White;
            if (lane) Box(262, 84, 244, 252, lc); Text(d.gear, UW / 2, 210, 300, lane ? lt : White, 1);
            if (d.hasBattery)
            {
                float e = Mathf.Clamp01(d.battery); Color32 ec = d.overtake ? Orange : d.deploying ? Yellow : d.charging || d.clipping ? Blue : Green;
                Text(Mathf.RoundToInt(e * 100).ToString(), UW - 118, 176, 128, White, 1); Box(UW - 218, 236, 200, 40, Dark); Box(UW - 218, 236, 200 * e, 40, ec);
                Text(d.overtake ? "OVERTAKE" : d.clipping ? "CLIP" : d.deploying ? "DEPLOY" : d.charging ? "CHARGE" : "BATTERY", UW - 118, 304, 34, Grey, 1);
            }
            // along the bottom: the pit lane, or the tyres, the brake bias and the wings
            if (lane) { Box(0, 356, UW, 92, lc); Text(d.limiter ? "PIT LIMITER 80" : "PIT LANE", UW / 2, 402, 76, lt, 1); return; }
            int cp = Mathf.Clamp(d.compound, 0, 4); int left = Mathf.RoundToInt(100 * (1 - Mathf.Clamp01(d.wear)));
            Box(6, 356, 290, 88, Comp[cp]); Text(CompName[cp], 26, 400, 46, Black, 0); Text(left + "%", 280, 400, 60, Black, 2);
            Box(302, 356, 260, 88, Dark); Text("BIAS", 320, 400, 34, Grey, 0); Text(d.bias.ToString("0.0"), 546, 400, 60, White, 2);
            Box(568, 356, 194, 88, d.wingsOpen ? Blue : Dark); Text(d.wingsOpen ? "OPEN" : "WINGS", 665, 400, 46, d.wingsOpen ? White : Grey, 1);
        }
    }
}
