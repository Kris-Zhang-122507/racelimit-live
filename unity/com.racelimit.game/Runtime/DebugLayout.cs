using UnityEngine;

namespace RaceLimit
{
    // What the debug display's panel shows (RLDebug fills it in ten times a second) and how it's laid out: four pages in one place,
    // on the right between the lap times and the speedometer, in the display's own type and colours.
    public class DebugState
    {
        public int page = 1;                       // 1 car, 2 collisions, 3 race, 4 frame rate
        public string fps = "", foot = "", footR = "", foot2 = "", foot2R = ""; public int fpsCls; // 1 good, 2 middling, 3 bad
        // the car: front left, front right, rear left, rear right
        public string[] on = { "", "", "", "" }, travel = { "", "", "", "" }, load = { "", "", "", "" }, grip = { "", "", "", "" }, slip = { "", "", "", "" };
        public float[] travel01 = new float[4], grip01 = new float[4]; public float stop01 = 0.4f; public bool[] down = new bool[4];
        // names and values in two columns, for whichever page it is
        public string[] names = new string[24], vals = new string[24]; public int[] cls = new int[24]; public int n;
        public void Clear() { n = 0; }
        public void Add(string name, string val, int c = 0) { if (n >= names.Length) return; names[n] = name; vals[n] = val; cls[n++] = c; }
        // a table: the last hits, or the cars near you
        public string[] head = new string[0]; public float[] at = new float[0]; public string[,] cell = new string[8, 6]; public int rows; public int lit = -1; public string none = "";
        // the last frames, in milliseconds
        public float[] frames = new float[120]; public int newest;
    }

    public static class DebugLayout
    {
        public const float W = 460, TOP = 122; const float COL = 228, CW = 204;
        public static readonly string[] Titles = { "", "Car", "Collisions", "Race", "Frame rate" };
        static readonly string[] Wheels = { "Front left", "Front right", "Rear left", "Rear right" };
        static Color Cls(int c) { return c == 1 ? HudLayout.Good : c == 2 ? HudLayout.Yellow : c == 3 ? HudLayout.Bad : HudLayout.Text; }
        static void T(IHudPainter p, float x, float y, float w, string s, Color c, TextAnchor a = TextAnchor.MiddleLeft, HudFont f = HudFont.B600, float size = 13) { p.Text(new Rect(x, y, w, 18), s, f, size, c, a); }

        public static float Height(DebugState s) { int r = (s.n + 1) / 2; return 40 + (s.page == 1 ? 2 * 88 + 8 : 0) + (s.page == 4 ? 104 : 0) + r * 20 + 8 + (s.head.Length > 0 && (s.page == 2 || s.page == 3) ? 30 + Mathf.Max(1, s.rows) * 20 : 0) + 50; }

        public static void Draw(IHudPainter p, DebugState s, float screenW)
        {
            float x = screenW - 24 - W, y = TOP, h = Height(s); p.Fill(new Rect(x, y, W, h), HudLayout.Strip, 0);
            T(p, x + 14, y + 10, 200, Titles[s.page], HudLayout.Text, TextAnchor.MiddleLeft, HudFont.B700, 17); T(p, x + W - 214, y + 10, 200, s.fps, Cls(s.fpsCls), TextAnchor.MiddleRight, HudFont.B700, 15);
            for (int i = 1; i < 5; i++) p.Fill(new Rect(x + 14 + (i - 1) * 20, y + 33, 16, 3), i == s.page ? HudLayout.Accent : HudLayout.LedOff, 0);
            y += 44;
            if (s.page == 1) { for (int k = 0; k < 4; k++) Wheel(p, s, k, x + 14 + (k % 2) * COL, y + (k / 2) * 88); y += 2 * 88 + 4; }
            if (s.page == 4) { Graph(p, s, x + 14, y, W - 28, 92); y += 104; }
            for (int i = 0; i < s.n; i++) { float cx = x + 14 + (i % 2) * COL, cy = y + (i / 2) * 20; T(p, cx, cy, 130, s.names[i], HudLayout.Soft); T(p, cx + CW - 140, cy, 140, s.vals[i], Cls(s.cls[i]), TextAnchor.MiddleRight); }
            y += (s.n + 1) / 2 * 20 + 8;
            if (s.head.Length > 0 && (s.page == 2 || s.page == 3))
            {
                p.Fill(new Rect(x + 14, y, W - 28, 1), HudLayout.Hair, 0); y += 5; for (int c = 0; c < s.head.Length; c++) T(p, x + 14 + s.at[c], y, 150, s.head[c], HudLayout.Muted, TextAnchor.MiddleLeft, HudFont.B500, 12); y += 21;
                if (s.rows == 0) { T(p, x + 14, y, W - 28, s.none, HudLayout.Soft, TextAnchor.MiddleLeft, HudFont.B500); y += 20; }
                for (int r = 0; r < s.rows; r++) { if (r == s.lit) p.Fill(new Rect(x + 6, y - 1, W - 12, 20), new Color(1, 1, 1, 0.16f), 0); for (int c = 0; c < s.head.Length; c++) T(p, x + 14 + s.at[c], y, 190, s.cell[r, c], HudLayout.Text); y += 20; }
            }
            p.Fill(new Rect(x + 14, y + 2, W - 28, 1), HudLayout.Hair, 0);
            Foot(p, x + 14, y + 7, s.foot); Foot(p, x + 14 + COL, y + 7, s.footR); Foot(p, x + 14, y + 24, s.foot2); Foot(p, x + 14 + COL, y + 24, s.foot2R);
        }

        static void Foot(IHudPainter p, float x, float y, string t) { T(p, x, y, W - 28, t, HudLayout.Soft, TextAnchor.MiddleLeft, HudFont.B500, 12); }

        // one wheel: how far its spring is squashed (the mark is its stop), the weight on it, how much of its grip it's using
        static void Wheel(IHudPainter p, DebugState s, int k, float x, float y)
        {
            const float w = CW; T(p, x, y, 110, Wheels[k], HudLayout.Text, TextAnchor.MiddleLeft, HudFont.B700, 13); T(p, x + w - 110, y, 110, s.on[k], s.down[k] ? HudLayout.Soft : HudLayout.Bad, TextAnchor.MiddleRight);
            T(p, x, y + 19, 100, "Spring", HudLayout.Soft); T(p, x + w - 100, y + 19, 100, s.travel[k], HudLayout.Text, TextAnchor.MiddleRight); Bar(p, x + 52, y + 26, 82, s.travel01[k], s.travel01[k] > s.stop01 ? HudLayout.Bad : HudLayout.Good); p.Fill(new Rect(x + 52 + 82 * s.stop01, y + 23, 2, 11), HudLayout.Text, 0);
            T(p, x, y + 38, 100, "Grip used", HudLayout.Soft); T(p, x + w - 100, y + 38, 100, s.grip[k], HudLayout.Text, TextAnchor.MiddleRight); Bar(p, x + 70, y + 45, 64, s.grip01[k], s.grip01[k] > 0.93f ? HudLayout.Bad : s.grip01[k] > 0.7f ? HudLayout.Yellow : HudLayout.Good);
            T(p, x, y + 57, 130, "Weight  " + s.load[k], HudLayout.Soft); T(p, x + w - 120, y + 57, 120, "Slip  " + s.slip[k], HudLayout.Soft, TextAnchor.MiddleRight);
        }
        static void Bar(IHudPainter p, float x, float y, float w, float v, Color c) { p.Fill(new Rect(x, y, w, 5), HudLayout.LedOff, 0); p.Fill(new Rect(x, y, w * Mathf.Clamp01(v), 5), c, 0); }

        // the last two seconds or so, a bar for each frame: the longer it took, the taller. Lines at 60 and 30 frames a second
        static void Graph(IHudPainter p, DebugState s, float x, float y, float w, float h)
        {
            p.Fill(new Rect(x, y, w, h), new Color(1, 1, 1, 0.05f), 0); int n = s.frames.Length; float bw = w / n;
            for (int i = 0; i < n; i++) { float ms = s.frames[(s.newest + 1 + i) % n]; if (ms <= 0) continue; float bh = h * Mathf.Min(1, ms / 50f); p.Fill(new Rect(x + i * bw, y + h - bh, Mathf.Max(1, bw - 0.6f), bh), ms < 18.5f ? HudLayout.Good : ms < 35f ? HudLayout.Yellow : HudLayout.Bad, 0); }
            foreach (float ms in new[] { 16.7f, 33.3f }) { float ly = y + h - h * ms / 50f; p.Fill(new Rect(x, ly, w, 1), new Color(1, 1, 1, 0.5f), 0); p.Fill(new Rect(x + 3, ly - 16, 42, 15), HudLayout.Strip, 0); T(p, x + 6, ly - 18, 60, ms < 20 ? "60 fps" : "30 fps", HudLayout.Text, TextAnchor.MiddleLeft, HudFont.B600, 11); }
        }
    }
}
