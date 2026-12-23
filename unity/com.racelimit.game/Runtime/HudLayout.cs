using UnityEngine;

namespace RaceLimit
{
    // The on-screen display's layout, in pixels at 96 dpi: RaceHud fills a HudState from the car and the session, and
    // draws this through a painter that scales it to the screen. (Kept apart from Unity's drawing so it can also be drawn
    // to a picture outside Unity, to check it: scripts/unity/hudpreview.)
    // It's laid out like a race broadcast's graphics: flat black strips and white type, colour only where it means
    // something, nothing in the middle of the view.
    //   top left    practice and time trials: the lap, live, with its sectors, last, best and predicted
    //               (in a race the running order is here instead: RaceDirector)
    //   top right   the track map, coloured by where you last used (orange) and recovered (blue) battery energy; in a
    //               race your lap times are under it
    //   bottom      revs, gear, speed and the pedals in the middle; the battery to the left; the tyres to the right;
    //               brake bias, overtake and the driver aids in the corner
    // Tab switches to a simpler version. Nothing flashes.
    public enum HudFont { B500, B600, B700, BC700, JB600 }

    public interface IHudPainter
    {
        void Fill(Rect r, Color c, float radius);
        void Border(Rect r, Color c, float radius, float width);
        void Text(Rect r, string s, HudFont f, float size, Color c, TextAnchor a);
        float Width(string s, HudFont f, float size);
        void Map(Rect r, HudMap m);
        // a colour fading away to nothing: strongest along one edge (0 left, 1 right, 2 top, 3 bottom)
        void Shade(Rect r, Color c, int edge);
        float Opacity { get; set; }
    }

    // ...and for the menus: where the mouse is, and clicks
    public interface IMenuPainter : IHudPainter
    {
        bool Hover(Rect r);
        bool Hit(Rect r);
    }

    // the track map in the web map's 200 × 200 box (x right, y down)
    public class HudMap
    {
        public Vector2[] lap, pit;      // the lap, and the pit lane
        public Vector2[][] segs;        // the lap in 24 m pieces
        public sbyte[] segState;        // per piece: 0 neither, 1 deployed, 2 harvested (the last time through)
        public int version;             // goes up when segState changes
        public Vector2 start; public float startAngle; // the start line marker (degrees)
        public Vector2 car;
        public bool showCar = true;
        public int others; public Vector2[] otherPos = new Vector2[24]; public Color[] otherCol = new Color[24]; // (a race: the other cars)
    }

    public class HudState
    {
        public bool simple, paused, race; // (race: the running order takes the top left corner)
        public float topInset;            // (room taken at the top centre by the rear-view strip)
        // timing
        public string lapLabel = "LAP 1", cur = "0:00.000", last = "", best = "", pred = "", delta = ""; public bool invalid; public int deltaCls; // 0 none, 1 good, 2 bad
        public string[] secTimes = { "––.–––", "––.–––", "––.–––" }; public int[] secCls = new int[3]; // 0 none, 1 purple, 2 green, 3 yellow, 4 deleted
        public float progress;
        // top centre
        public string session = "", nextName = "–", nextDist = "";
        // map
        public HudMap map; public string circuit = "";
        // message
        public string message; public int messageCls;
        // cluster
        public float rpm, throttle, brake, soc;
        public string battPct = "100%", mode = "Hold", modeKw = "", lapEnergy = ""; public int barCls; // 0 green, 1 deploy, 2 harvest
        public string[] tyres = { "–", "–", "–", "–" }; public int[] tyreCls = new int[4]; // 0 plain, 1 ok, 2 off track
        public string compLetter = "M", compName = "Medium", tyreSub = ""; public int compound = 1; public float wear; public bool hasBattery = true;
        public string gear = "N", speed = "0", rpmText = "0", delta2 = "–"; public int delta2Cls;
        public bool straightMode, onPit, pitLimiter;
        public int abs, tc, sc; // 0 standing by, 1 working, 2 off
        public string gearMode = "AUTO", bias = "62.0% front", top = "–", overtake = "–"; public int overtakeCls; // 0 muted, 1 ready, 2 on
        public string hint = ""; public float hintAlpha;
    }

    public static class HudLayout
    {
        // white type on black, and one signal colour (Accent) for the player and what's chosen
        public static readonly Color Text = Hex(0xF4F2EE), Soft = Hex(0xC4C2BC), Muted = Hex(0x8E8C86), Accent = Hex(0xFF7414), Good = Hex(0x3CC46E), Bad = Hex(0xF0443A),
            Purple = Hex(0xA64DE0), Yellow = Hex(0xF2C21A), Ink = Hex(0x0E0F11), Strip = new Color(0.035f, 0.037f, 0.042f, 0.84f), Hair = new Color(1, 1, 1, 0.14f),
            Deploy = Hex(0xFF8A1F), Harvest = Hex(0x4C9BFF), LedOff = new Color(1, 1, 1, 0.17f), LedG = Hex(0x3CC46E), LedR = Hex(0xF0443A), LedB = Hex(0x4A7BFF);
        public static readonly Color[] CompCol = { Hex(0xF0443A), Hex(0xF2C21A), Hex(0xF4F2EE) };

        public static Color Hex(int rgb, float a = 1) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }

        // ---- figures: each digit in a place of its own width, so a running clock doesn't shiver ----
        static float Cell(char c, float size) { return size * (c >= '0' && c <= '9' ? 0.47f : c == '.' || c == ':' || c == ',' || c == ' ' ? 0.24f : c == '+' || c == '−' || c == '–' ? 0.46f : c == '%' ? 0.68f : c == 'm' || c == 'M' || c == 'W' ? 0.7f : 0.47f); }
        public static float NumWidth(string s, float size) { float w = 0; if (s != null) foreach (char c in s) w += Cell(c, size); return w; }
        static readonly string[] one = new string[128];
        static string One(char c) { if (c < 128) { if (one[c] == null) one[c] = c.ToString(); return one[c]; } return c.ToString(); }
        public static void Num(IHudPainter p, Rect r, string s, float size, Color c, TextAnchor a)
        {
            if (string.IsNullOrEmpty(s)) return;
            float w = NumWidth(s, size), x = a == TextAnchor.MiddleRight ? r.xMax - w : a == TextAnchor.MiddleCenter ? r.x + (r.width - w) / 2 : r.x;
            foreach (char ch in s) { float cw = Cell(ch, size); if (ch != ' ') p.Text(new Rect(x, r.y, cw, r.height), One(ch), HudFont.BC700, size, c, TextAnchor.MiddleCenter); x += cw; }
        }
        static void T(IHudPainter p, float x, float y, float w, float h, string s, float size, Color c, TextAnchor a = TextAnchor.MiddleLeft) { p.Text(new Rect(x, y, w, h), s, HudFont.B600, size, c, a); }

        public static void Draw(IHudPainter p, HudState s, float W, float H)
        {
            bool full = !s.simple;
            if (!s.race) Timing(p, s, full);
            Map(p, s, W, full);
            if (full && !s.race && string.IsNullOrEmpty(s.message)) NextCorner(p, s, W);
            Driving(p, s, W, H, full);
            if (!string.IsNullOrEmpty(s.message)) Message(p, s, W, H);
            if (s.hintAlpha > 0.01f && !string.IsNullOrEmpty(s.hint))
            {
                float o = p.Opacity; p.Opacity = s.hintAlpha;
                float hx = s.race ? W - 24 - 300 : 24, hy = s.race ? 330 : 236; // (under the lap times)
                p.Fill(new Rect(hx, hy, 300, 104), Strip, 0);
                p.Text(new Rect(hx + 14, hy + 11, 276, 88), s.hint, HudFont.B500, 14, Text, TextAnchor.UpperLeft);
                p.Opacity = o;
            }
        }

        static Color Sector(int cls) { return cls == 1 ? Purple : cls == 2 ? Good : cls == 3 ? Yellow : cls == 4 ? Bad : new Color(1, 1, 1, 0.2f); }

        // ---- top left: the lap ----
        static void Timing(IHudPainter p, HudState s, bool full)
        {
            float x = 24, y = 22, w = 240;
            p.Fill(new Rect(x, y, w, 28), Hex(0xF4F2EE), 0);
            T(p, x + 12, y, 120, 28, s.lapLabel, 14, Ink); if (s.invalid) T(p, x + 100, y, w - 112, 28, "Lap deleted", 14, Hex(0xC22A20), TextAnchor.MiddleRight);
            y += 28;
            p.Fill(new Rect(x, y, w, 54), Strip, 0);
            Num(p, new Rect(x + 12, y, 160, 54), s.cur, 40, Text, TextAnchor.MiddleLeft);
            if (!string.IsNullOrEmpty(s.delta)) { float dw = NumWidth(s.delta, 20) + 12; p.Fill(new Rect(x + w - 10 - dw, y + 15, dw, 25), s.deltaCls == 1 ? Good : s.deltaCls == 2 ? Bad : Muted, 0); Num(p, new Rect(x + w - 10 - dw, y + 15, dw, 25), s.delta, 20, Ink, TextAnchor.MiddleCenter); }
            y += 54;
            float sw = (w - 4) / 3f;
            for (int i = 0; i < 3; i++)
            {
                float sx = x + i * (sw + 2); p.Fill(new Rect(sx, y, sw, 30), Strip, 0); p.Fill(new Rect(sx, y, sw, 4), Sector(s.secCls[i]), 0);
                Num(p, new Rect(sx, y + 4, sw, 26), s.secTimes[i], 17, s.secCls[i] > 0 ? Text : Muted, TextAnchor.MiddleCenter);
            }
            y += 32;
            int rows = full ? 3 : 2; p.Fill(new Rect(x, y, w, rows * 23 + 8), Strip, 0); y += 4;
            Row(p, x + 12, y, w - 24, "Last lap", s.last); y += 23; Row(p, x + 12, y, w - 24, "Best lap", s.best); y += 23;
            if (full) { Row(p, x + 12, y, w - 24, "Predicted", s.pred); y += 23; }
            p.Fill(new Rect(x, y + 4, w, 3), new Color(1, 1, 1, 0.2f), 0); p.Fill(new Rect(x, y + 4, w * Mathf.Clamp01(s.progress), 3), Accent, 0);
        }
        static void Row(IHudPainter p, float x, float y, float w, string k, string v) { T(p, x, y, w, 23, k, 13, Soft); Num(p, new Rect(x, y, w, 23), v, 18, Text, TextAnchor.MiddleRight); }

        // ---- top centre: the next corner ----
        static void NextCorner(IHudPainter p, HudState s, float W)
        {
            float wn = p.Width(s.nextName, HudFont.BC700, 19), wd = NumWidth(s.nextDist, 17), w = wn + wd + 40, x = W / 2 - w / 2, y = 22 + s.topInset;
            p.Fill(new Rect(x, y, w, 32), Strip, 0);
            p.Text(new Rect(x + 12, y, wn + 4, 32), s.nextName, HudFont.BC700, 19, Text, TextAnchor.MiddleLeft);
            Num(p, new Rect(x, y, w - 12, 32), s.nextDist, 17, Soft, TextAnchor.MiddleRight);
        }

        // ---- top right: the map, and in a race your own lap times ----
        static void Map(IHudPainter p, HudState s, float W, bool full)
        {
            float w = 196, x = W - 24 - w, y = 18;
            if (s.map != null) p.Map(new Rect(x, y, w, w), s.map);
            y += w + 8;
            if (s.race)
            {
                p.Fill(new Rect(x, y, w, 38), Strip, 0);
                Num(p, new Rect(x + 10, y, 110, 38), s.cur, 26, s.invalid ? Bad : Text, TextAnchor.MiddleLeft);
                if (!string.IsNullOrEmpty(s.delta)) Num(p, new Rect(x, y, w - 10, 38), s.delta, 20, s.deltaCls == 1 ? Good : s.deltaCls == 2 ? Bad : Soft, TextAnchor.MiddleRight);
                y += 38;
                if (full) { p.Fill(new Rect(x, y, w, 50), Strip, 0); Row(p, x + 10, y + 1, w - 20, "Last lap", s.last); Row(p, x + 10, y + 24, w - 20, "Best lap", s.best); }
            }
            else if (full && s.hasBattery)
            {
                p.Fill(new Rect(x, y, w, 24), Strip, 0);
                p.Fill(new Rect(x + 10, y + 10, 14, 4), Deploy, 0); T(p, x + 30, y, 70, 24, "Battery out", 12, Soft);
                p.Fill(new Rect(x + 108, y + 10, 14, 4), Harvest, 0); T(p, x + 128, y, 60, 24, "Back in", 12, Soft);
            }
        }

        static void Message(IHudPainter p, HudState s, float W, float H)
        {
            float tw = p.Width(s.message, HudFont.B600, 19), w = Mathf.Min(tw + 40, W - 80), h = 42, x = W / 2 - w / 2, y = H * 0.17f + s.topInset * 0.5f;
            p.Fill(new Rect(x, y, w, h), Strip, 0); p.Fill(new Rect(x, y, 6, h), s.messageCls == 1 ? Purple : s.messageCls == 2 ? Bad : Accent, 0);
            p.Text(new Rect(x + 6, y, w - 6, h), s.message, HudFont.B600, 19, Text, TextAnchor.MiddleCenter);
        }

        // ---- bottom: driving ----
        static void Driving(IHudPainter p, HudState s, float W, float H, bool full)
        {
            float cx = W / 2, b = H - 24;
            p.Shade(new Rect(0, H - 170, W, 170), new Color(0, 0, 0, 0.62f), 3);
            // revs: fifteen lights, green, red, then all blue when it's time to change up (solid, never flashing)
            int lit = Mathf.Clamp(Mathf.RoundToInt((s.rpm - 9400f) / 2300f * 15f), 0, 15); bool all = s.rpm >= 11800;
            float lw = 23, gap = 4, rx = cx - (15 * lw + 14 * gap) / 2;
            for (int i = 0; i < 15; i++) p.Fill(new Rect(rx + i * (lw + gap), b - 112, lw, 9), all ? LedB : i < lit ? (i < 5 ? LedG : i < 10 ? LedR : LedB) : LedOff, 0);
            // gear, speed, and how the lap is going
            p.Text(new Rect(cx - 50, b - 100, 100, 84), s.gear, HudFont.BC700, 88, Text, TextAnchor.MiddleCenter);
            Num(p, new Rect(cx - 210, b - 90, 158, 50), s.speed, 50, Text, TextAnchor.MiddleRight); T(p, cx - 150, b - 40, 96, 18, "km/h", 13, Soft, TextAnchor.MiddleRight);
            if (s.onPit) { string t = s.pitLimiter ? "Limiter 80" : "Pit lane"; float tw = p.Width(t, HudFont.BC700, 22) + 20; p.Fill(new Rect(cx + 54, b - 80, tw, 34), Yellow, 0); p.Text(new Rect(cx + 54, b - 80, tw, 34), t, HudFont.BC700, 22, Ink, TextAnchor.MiddleCenter); }
            else
            {
                Num(p, new Rect(cx + 54, b - 86, 160, 42), s.delta2 == "–" ? "" : s.delta2, 34, s.delta2Cls == 1 ? Good : s.delta2Cls == 2 ? Bad : Text, TextAnchor.MiddleLeft);
                T(p, cx + 54, b - 40, 170, 18, s.delta2 == "–" ? s.rpmText + " rpm" : "to your best lap", 13, Soft);
            }
            // the pedals: brake to the left, throttle to the right
            float pl = 196; p.Fill(new Rect(cx - 3 - pl, b - 10, pl, 7), new Color(1, 1, 1, 0.2f), 0); p.Fill(new Rect(cx + 3, b - 10, pl, 7), new Color(1, 1, 1, 0.2f), 0);
            float br = pl * Mathf.Clamp01(s.brake), th = pl * Mathf.Clamp01(s.throttle); if (br > 1) p.Fill(new Rect(cx - 3 - br, b - 10, br, 7), Bad, 0); if (th > 1) p.Fill(new Rect(cx + 3, b - 10, th, 7), Good, 0);
            // the battery
            float ex = cx - 262 - 190;
            if (s.hasBattery)
            {
                T(p, ex, b - 84, 100, 20, "Battery", 13, Soft); Num(p, new Rect(ex, b - 88, 190, 28), s.battPct, 24, Text, TextAnchor.MiddleRight);
                p.Fill(new Rect(ex, b - 56, 190, 10), new Color(1, 1, 1, 0.2f), 0); p.Fill(new Rect(ex, b - 56, 190 * Mathf.Clamp01(s.soc), 10), s.barCls == 1 ? Deploy : s.barCls == 2 ? Harvest : Text, 0);
                Color mc = s.mode == "Deploy" || s.mode == "Overtake" ? Deploy : s.mode == "Harvest" || s.mode == "Clipping" ? Harvest : Soft;
                T(p, ex, b - 40, 120, 18, s.mode == "Deploy" ? "Using" : s.mode == "Harvest" ? "Charging" : s.mode == "Clipping" ? "Charging, flat out" : s.mode == "Hold" ? "Holding" : s.mode, 13, mc); T(p, ex, b - 40, 190, 18, s.modeKw, 13, mc, TextAnchor.MiddleRight);
                if (full) T(p, ex, b - 20, 190, 18, s.lapEnergy, 13, Soft);
            }
            // the tyres: which wheels are off the track, the compound, and how worn they are
            float tx = cx + 262;
            for (int k = 0; k < 4; k++) p.Fill(new Rect(tx + (k % 2) * 24, b - 86 + (k / 2) * 36, 13, 26), s.tyreCls[k] == 2 ? Bad : s.tyreCls[k] == 1 ? Hex(0xF4F2EE) : Muted, 2);
            { Color c = CompCol[Mathf.Clamp(s.compound, 0, 2)]; float ix = tx + 54; p.Fill(new Rect(ix, b - 82, 22, 22), c, 11); p.Fill(new Rect(ix + 3, b - 79, 16, 16), Ink, 8); p.Text(new Rect(ix, b - 82, 22, 22), s.compLetter, HudFont.BC700, 13, c, TextAnchor.MiddleCenter);
              p.Text(new Rect(ix + 30, b - 84, 110, 26), s.compName, HudFont.BC700, 20, Text, TextAnchor.MiddleLeft);
              p.Fill(new Rect(ix, b - 52, 136, 6), new Color(1, 1, 1, 0.2f), 0); p.Fill(new Rect(ix, b - 52, 136 * Mathf.Clamp01(1 - s.wear), 6), s.wear > 0.75f ? Bad : s.wear > 0.5f ? Yellow : Text, 0);
              T(p, ix, b - 40, 160, 18, s.tyreSub, 13, s.wear > 0.75f ? Bad : Soft); }
            if (!full) return;
            // the rest, in the corner
            float qx = W - 24 - 176, qw = 176, qy = b - 104;
            if (qx < tx + 210) return; // (a narrow window: no room)
            Pair(p, qx, qy, qw, "Brake bias", s.bias, Text); qy += 21;
            if (s.hasBattery) { Pair(p, qx, qy, qw, "Overtake", s.overtake, s.overtakeCls == 2 ? Deploy : s.overtakeCls == 1 ? Good : Soft); qy += 21; }
            Pair(p, qx, qy, qw, "Top speed", s.top, Text); qy += 21;
            Pair(p, qx, qy, qw, "Wings", s.straightMode ? "Open" : "Closed", s.straightMode ? Harvest : Text); qy += 21;
            string[] aid = { "ABS", "TC", "Stability" }; int[] st = { s.abs, s.tc, s.sc }; float ax = qx + qw;
            for (int i = 2; i >= 0; i--) { float aw = p.Width(aid[i], HudFont.B600, 13); T(p, ax - aw - 2, qy, aw + 4, 20, aid[i], 13, st[i] == 1 ? Accent : st[i] == 2 ? new Color(1, 1, 1, 0.3f) : Text); if (st[i] == 2) p.Fill(new Rect(ax - aw - 2, qy + 10, aw, 1), new Color(1, 1, 1, 0.45f), 0); ax -= aw + 12; }
        }
        static void Pair(IHudPainter p, float x, float y, float w, string k, string v, Color c) { T(p, x, y, w, 20, k, 13, Soft); T(p, x, y, w, 20, v, 13, c, TextAnchor.MiddleRight); }
    }
}
