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
    public enum HudFont { B500, B600, B700, BC700, JB600, X800 } // (Saira: three weights of text, the narrow one, a spare, the slanted one for titles: RLFonts)

    public interface IHudPainter
    {
        void Fill(Rect r, Color c, float radius);
        void Border(Rect r, Color c, float radius, float width);
        void Text(Rect r, string s, HudFont f, float size, Color c, TextAnchor a);
        float Width(string s, HudFont f, float size);
        void Map(Rect r, HudMap m);
        // a colour fading away to nothing: strongest along one edge (0 left, 1 right, 2 top, 3 bottom)
        void Shade(Rect r, Color c, int edge);
        // a picture from Resources/RL_Ui filling the box (false if there isn't one); a round speedometer's face (new: the picture has changed since the last time)
        bool Picture(Rect r, string name, float alpha);
        void Face(Rect r, DialArt art, bool changed);
        float PixelScale { get; } // (screen pixels to one of the display's)
        float Opacity { get; set; }
    }

    // ...and for the menus: where the mouse is, and clicks
    public interface IMenuPainter : IHudPainter
    {
        bool Hover(Rect r);
        bool Hit(Rect r);
        int Step(Rect r, Rect less); // (a setting stepped back or on: −1 or 1)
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
        public bool showCar = true, plain; public Color ink = new Color(0.957f, 0.949f, 0.933f, 1); // (plain: one line in that ink, for the menus)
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
        public float air, airLevel; public bool airDirty; // (behind another car: how much of the sign shows, how strong, and whether it's costing grip rather than giving speed)
        public bool straightMode, onPit, pitLimiter; public int dial; // (which speedometer: DialNames)
        public int abs, tc, sc; // 0 standing by, 1 working, 2 off
        public string gearMode = "AUTO", bias = "62.0% front", top = "–", overtake = "–"; public int overtakeCls; // 0 muted, 1 ready, 2 on
        public bool tyreHeat; public readonly float[] tyreState = new float[4]; // (each tyre against its range: under 0 cold, over 0 too hot)
        public bool weather, wxSoon; public string wxRoad = "", wxNext = ""; public float wxWater, wxRain; // (the weather: how the road is, what's coming)
        public string hint = ""; public float hintAlpha;
    }

    public static class HudLayout
    {
        // white type on black, and your team's paint for what's yours
        public static readonly Color Text = Hex(0xF4F2EE), Soft = Hex(0xC4C2BC), Muted = Hex(0x8E8C86), Good = Hex(0x3CC46E), Bad = Hex(0xF0443A),
            Purple = Hex(0xA64DE0), Yellow = Hex(0xF2C21A), Ink = Hex(0x0E0F11), Strip = new Color(0.035f, 0.04f, 0.05f, 0.94f), Hair = new Color(1, 1, 1, 0.14f),
            Deploy = Hex(0xFF8A1F), Harvest = Hex(0x4C9BFF), LedOff = new Color(1, 1, 1, 0.17f), LedG = Hex(0x3CC46E), LedR = Hex(0xF0443A), LedB = Hex(0x4A7BFF);
        public static Color Accent = Hex(0xFFA51F); // (your team's colour: MenuUi.Dress)
        public static readonly Color[] CompCol = { Hex(0xF0443A), Hex(0xF2C21A), Hex(0xF4F2EE), Hex(0x3DB54A), Hex(0x3F8CF0) };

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
            Map(p, s, W, H, full);
            if (full && !s.race && string.IsNullOrEmpty(s.message)) NextCorner(p, s, W);
            Driving(p, s, W, H, full);
            if (!string.IsNullOrEmpty(s.message)) Message(p, s, W, H);
            if (s.hintAlpha > 0.01f && !string.IsNullOrEmpty(s.hint))
            {
                float o = p.Opacity; p.Opacity = s.hintAlpha;
                float hx = 24, hy = s.race ? H - 24 - 196 - 116 - (s.weather && H >= 760 ? 58 : 0) : 250; // (under the lap times)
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
            p.Fill(new Rect(x, y, w, 34), Strip, 0); p.Fill(new Rect(x, y + 32, w, 2), Accent, 0);
            p.Text(new Rect(x + 12, y, 140, 32), s.lapLabel, HudFont.X800, 17, Text, TextAnchor.MiddleLeft); if (s.invalid) { p.Fill(new Rect(x + w - 104, y, 104, 32), Bad, 0); T(p, x + w - 104, y, 104, 32, "Lap deleted", 14, Color.white, TextAnchor.MiddleCenter); }
            y += 34;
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

        // ---- bottom left: the map (top right in a race on a low screen, where the running order needs the room); top right in a race: your own lap times ----
        public static float RightEnd = 110; // (where the right-hand column ends: the radio goes under it)
        static void Map(IHudPainter p, HudState s, float W, float H, bool full)
        {
            const float w = 196; bool low = H < 760 && s.race; float mx = low ? W - 24 - w : 24, my = low ? 18 : H - 24 - w; if (s.map != null) p.Map(new Rect(mx, my, w, w), s.map);
            float x = W - 24 - w, y = low ? 18 + w + 8 : 22;
            if (s.race)
            {
                p.Fill(new Rect(x, y, w, 38), Strip, 0);
                Num(p, new Rect(x + 10, y, 110, 38), s.cur, 26, s.invalid ? Bad : Text, TextAnchor.MiddleLeft);
                if (!string.IsNullOrEmpty(s.delta)) Num(p, new Rect(x, y, w - 10, 38), s.delta, 20, s.deltaCls == 1 ? Good : s.deltaCls == 2 ? Bad : Soft, TextAnchor.MiddleRight);
                y += 38;
                if (full) { p.Fill(new Rect(x, y, w, 50), Strip, 0); Row(p, x + 10, y + 1, w - 20, "Last lap", s.last); Row(p, x + 10, y + 24, w - 20, "Best lap", s.best); }
            }
            RightEnd = s.race ? y + (full ? 50 : 0) + (low && s.weather ? 58 : 0) : 22;
            // the weather, over the map (in a race on a low screen: under your lap times): how wet the road is, and what's coming
            if (s.weather)
            {
                float wy = low ? y + (full ? 58 : 8) : my - 8 - 50, wx = low ? x : mx; p.Fill(new Rect(wx, wy, w, 50), Strip, 0); Color wc = s.wxWater > 0.45f ? CompCol[4] : s.wxWater > 0.13f ? CompCol[3] : s.wxWater > 0.03f ? Yellow : Soft;
                T(p, wx + 10, wy + 2, w - 20, 23, "Road", 13, Soft); T(p, wx + 10, wy + 2, w - 20, 23, s.wxRoad, 14, s.wxWater > 0.03f ? wc : Text, TextAnchor.MiddleRight);
                T(p, wx + 10, wy + 22, w - 20, 22, s.wxNext, 13, s.wxSoon || s.wxRain > 0.02f ? Text : Soft); p.Fill(new Rect(wx, wy + 47, w, 3), new Color(1, 1, 1, 0.18f), 0); if (s.wxWater > 0.01f) p.Fill(new Rect(wx, wy + 47, w * Mathf.Clamp01(s.wxWater), 3), wc, 0);
            }
            if (!s.race && full && s.hasBattery)
            {
                p.Fill(new Rect(mx + w + 10, H - 24 - 46, 96, 46), Strip, 0); float kx = mx + w + 20, ky = H - 24 - 44;
                p.Fill(new Rect(kx, ky + 9, 12, 4), Deploy, 0); T(p, kx + 18, ky, 70, 22, "Using", 12, Soft); p.Fill(new Rect(kx, ky + 29, 12, 4), Harvest, 0); T(p, kx + 18, ky + 20, 70, 22, "Charging", 12, Soft);
            }
        }

        static void Message(IHudPainter p, HudState s, float W, float H)
        {
            float tw = p.Width(s.message, HudFont.B600, 19), w = Mathf.Min(tw + 40, W - 80), h = 42, x = W / 2 - w / 2, y = H * 0.17f + s.topInset * 0.5f;
            p.Fill(new Rect(x, y, w, h), Strip, 0); p.Fill(new Rect(x, y, 6, h), s.messageCls == 1 ? Purple : s.messageCls == 2 ? Bad : Accent, 0);
            p.Text(new Rect(x + 6, y, w - 6, h), s.message, HudFont.B600, 19, Text, TextAnchor.MiddleCenter);
        }

        // ---- bottom right: the speedometer, in one of four layouts (Settings, Speedometer), and beside it the car from above
        // with its tyres. The middle of the screen stays clear ----
        public static readonly string[] DialNames = { "Dial", "Classic", "Strip", "Plain" };
        public static readonly string[] DialAbout = { "Revs round the outside, with the gear in the middle. Your pedals are the two lines inside.", "A rev counter with a needle, like an older race car.", "Shift lights along the top and everything else in one low strip.", "Just the numbers, with nothing behind them." };
        static readonly DialArt[] arts = new DialArt[2];
        static Color BarCol(HudState s) { return s.barCls == 1 ? Deploy : s.barCls == 2 ? Harvest : Good; }
        static DialArt Art(IHudPainter p, HudState s, bool classic, Rect r)
        {
            int i = classic ? 1 : 0, size = Mathf.Clamp(Mathf.RoundToInt(r.width * p.PixelScale), 120, 640); if (arts[i] == null || arts[i].n != size) arts[i] = new DialArt(classic, size);
            float rv = classic ? s.rpm / 13000f : (s.rpm - 4000f) / 8000f; bool ch = arts[i].Draw(new DialArt.Now { revs = Mathf.Clamp01(rv), brake = s.brake, throttle = s.throttle, battery = s.soc, hasBattery = s.hasBattery, shift = s.rpm >= 11800, bar = BarCol(s), needle = Accent }); p.Face(r, arts[i], ch); return arts[i];
        }
        // draws it with its bottom right corner there; returns how wide it is
        public static float Speedometer(IHudPainter p, HudState s, float right, float bottom, int style)
        {
            Color gc = s.onPit ? Yellow : Text; const float R = DialArt.R;
            if (style == 0 || style == 1)
            {
                float cx = right - R, cy = bottom - R; Art(p, s, style == 1, new Rect(cx - R - 4, cy - R - 4, 2 * R + 8, 2 * R + 8));
                if (style == 0)
                {
                    p.Text(new Rect(cx - 62, cy - 72, 120, 92), s.gear, HudFont.X800, 82, gc, TextAnchor.MiddleCenter);
                    Num(p, new Rect(cx - 60, cy + 20, 120, 38), s.speed, 36, Text, TextAnchor.MiddleCenter); T(p, cx - 40, cy + 54, 80, 14, "km/h", 11, Soft, TextAnchor.MiddleCenter);
                    if (s.hasBattery) Num(p, new Rect(cx - 40, cy + 73, 80, 20), s.battPct, 15, s.barCls == 0 ? Text : BarCol(s), TextAnchor.MiddleCenter);
                }
                else
                {
                    for (int i = 2; i <= 12; i += 2) { float a = (-135 + 270f * i / 13) * Mathf.Deg2Rad, q = R - 32; Num(p, new Rect(cx + Mathf.Sin(a) * q - 16, cy - Mathf.Cos(a) * q - 11, 32, 22), i.ToString(), 17, i == 12 ? Bad : Text, TextAnchor.MiddleCenter); }
                    T(p, cx - 40, cy - 56, 80, 14, "x1000", 10, Soft, TextAnchor.MiddleCenter);
                    p.Text(new Rect(cx - 62, cy + 22, 56, 46), s.gear, HudFont.X800, 40, gc, TextAnchor.MiddleCenter); Num(p, new Rect(cx - 6, cy + 22, 70, 34), s.speed, 34, Text, TextAnchor.MiddleCenter); T(p, cx - 6, cy + 54, 70, 14, "km/h", 11, Soft, TextAnchor.MiddleCenter);
                    if (s.hasBattery) { const float bw = 76; p.Fill(new Rect(cx - bw / 2, cy + 80, bw, 5), new Color(1, 1, 1, 0.18f), 2.5f); p.Fill(new Rect(cx - bw / 2, cy + 80, Mathf.Max(5, bw * Mathf.Clamp01(s.soc)), 5), BarCol(s), 2.5f); }
                }
                return 2 * R;
            }
            // the shift lights (never flashing): green, red, then all blue when it's time to change up
            int lit = Mathf.Clamp(Mathf.RoundToInt((s.rpm - 8200f) / 3500f * 15f), 0, 15); bool all = s.rpm >= 11800;
            if (style == 2)
            {
                const float w = 372, h = 94; float x = right - w, y = bottom - h; p.Fill(new Rect(x, y, w, h), new Color(0.035f, 0.042f, 0.056f, 0.93f), 6);
                float lw = (w - 24 - 14 * 4) / 15; for (int i = 0; i < 15; i++) p.Fill(new Rect(x + 12 + i * (lw + 4), y + 9, lw, 8), all ? LedB : i < lit ? (i < 6 ? LedG : i < 11 ? LedR : LedB) : new Color(1, 1, 1, 0.14f), 3);
                p.Text(new Rect(x + 8, y + 19, 74, 70), s.gear, HudFont.X800, 60, gc, TextAnchor.MiddleCenter); p.Fill(new Rect(x + 90, y + 30, 1, h - 42), Hair, 0);
                Num(p, new Rect(x + 96, y + 24, 104, 44), s.speed, 46, Text, TextAnchor.MiddleRight); T(p, x + 96, y + 68, 102, 14, "km/h", 11, Soft, TextAnchor.MiddleRight);
                float bx = x + 220, bw = w - 220 - 16; string[] nm = { "Throttle", "Brake", "Battery" }; float[] v = { s.throttle, s.brake, s.hasBattery ? s.soc : 0 }; Color[] c = { Good, Bad, BarCol(s) };
                for (int i = 0; i < (s.hasBattery ? 3 : 2); i++) { float by = y + 26 + i * 20; T(p, bx, by, 60, 16, nm[i], 11, Soft); p.Fill(new Rect(bx + 54, by + 5, bw - 54, 6), new Color(1, 1, 1, 0.16f), 3); if (v[i] > 0.02f) p.Fill(new Rect(bx + 54, by + 5, Mathf.Max(6, (bw - 54) * Mathf.Clamp01(v[i])), 6), c[i], 3); }
                return w;
            }
            // plain: a dark edge round the figures, so white still reads over a bright track
            {
                const float w = 236, h = 92; float x = right - w, y = bottom - h; Color dark = new Color(0, 0, 0, 0.36f); p.Fill(new Rect(x - 2, bottom - 14, w + 4, 16), new Color(0, 0, 0, 0.4f), 5);
                for (int i = 0; i < 4; i++) { float ox = i == 0 ? -2 : i == 1 ? 2 : 0, oy = i == 2 ? 3 : i == 3 ? -1 : 1; Num(p, new Rect(x + ox, y + oy, 146, 66), s.speed, 68, dark, TextAnchor.MiddleRight); p.Text(new Rect(x + 152 + ox, y + oy, 80, 66), s.gear, HudFont.X800, 62, dark, TextAnchor.MiddleCenter); T(p, x + ox / 2, y + 60 + oy / 2, 144, 14, "km/h", 12, dark, TextAnchor.MiddleRight); }
                Num(p, new Rect(x, y, 146, 66), s.speed, 68, Text, TextAnchor.MiddleRight); T(p, x, y + 60, 144, 14, "km/h", 12, Text, TextAnchor.MiddleRight); p.Text(new Rect(x + 152, y, 80, 66), s.gear, HudFont.X800, 62, gc, TextAnchor.MiddleCenter);
                float u = Mathf.Clamp01((s.rpm - 4000f) / 8000f); p.Fill(new Rect(x, bottom - 12, w, 5), new Color(1, 1, 1, 0.28f), 2.5f); p.Fill(new Rect(x, bottom - 12, Mathf.Max(5, w * u), 5), all ? LedB : u > 0.87f ? LedR : Text, 2.5f);
                if (s.hasBattery) { p.Fill(new Rect(x, bottom - 4, w, 3), new Color(1, 1, 1, 0.2f), 1.5f); p.Fill(new Rect(x, bottom - 4, Mathf.Max(3, w * Mathf.Clamp01(s.soc)), 3), BarCol(s), 1.5f); }
                return w;
            }
        }
        static void Driving(IHudPainter p, HudState s, float W, float H, bool full)
        {
            Color glass = new Color(0.035f, 0.042f, 0.056f, 0.9f); float used = Speedometer(p, s, W - 24, H - 24, Mathf.Clamp(s.dial, 0, 3));
            if (s.onPit) { string t = s.pitLimiter ? "Pit limiter, 80 km/h" : "Pit lane"; float tw = p.Width(t, HudFont.B700, 17) + 32, py = H - 24 - 36; p.Fill(new Rect(W / 2 - tw / 2, py, tw, 36), Yellow, 4); p.Text(new Rect(W / 2 - tw / 2, py, tw, 36), t, HudFont.B700, 17, Ink, TextAnchor.MiddleCenter); }
            // the car from above, a colour on each tyre, and what's set
            const float pw = 262; float x = W - 24 - used - 14 - pw, h = full ? 150 : 74, y = H - 24 - h; if (x < 250) return; // (a narrow window: no room)
            p.Fill(new Rect(x, y, pw, h), glass, 6);
            // behind another car: the slipstream, or in a corner the dirty air, and how strong it is
            if (s.air > 0.01f)
            {
                float o = p.Opacity, ay = y - 8 - 30; p.Opacity = o * s.air; Color ac = s.airDirty ? Yellow : Harvest;
                p.Fill(new Rect(x, ay, pw, 30), glass, 6); p.Text(new Rect(x + 14, ay, 110, 30), s.airDirty ? "Dirty air" : "Slipstream", HudFont.B700, 15, Text, TextAnchor.MiddleLeft);
                p.Fill(new Rect(x + 118, ay + 12, pw - 132, 6), new Color(1, 1, 1, 0.18f), 3); if (s.airLevel > 0.04f) p.Fill(new Rect(x + 118, ay + 12, Mathf.Max(6, (pw - 132) * Mathf.Clamp01(s.airLevel)), 6), ac, 3);
                p.Opacity = o;
            }
            float wr = Mathf.Clamp01(s.wear); Color tc = wr > 0.75f ? Bad : wr > 0.5f ? Yellow : Good; Color cc = CompCol[Mathf.Clamp(s.compound, 0, 4)]; float kx = x + 100;
            if (full)
            {
                p.Picture(new Rect(x + 12, y + 8, 67, 134), "car-top", 0.9f);
                for (int k = 0; k < 4; k++) p.Fill(new Rect(x + 45.5f + (k % 2 == 0 ? -18.4f : 18.4f) - 4.7f, y + (k < 2 ? 41 : 121.5f) - 9, 9.4f, 18), s.tyreCls[k] == 2 ? Text : s.tyreHeat ? Warmth(s.tyreState[k]) : tc, 3); // (white: that wheel is off the track)
            }
            else kx = x + 16;
            float kw = x + pw - 14 - kx, ky = y + 9;
            Ring(p, kx, ky + 1, 24, cc, s.compLetter); p.Text(new Rect(kx + 32, ky, 90, 26), s.compName, HudFont.B700, 16, Text, TextAnchor.MiddleLeft); Num(p, new Rect(kx, ky, kw, 26), Mathf.RoundToInt(100 * (1 - wr)) + "%", 21, wr > 0.75f ? Bad : Text, TextAnchor.MiddleRight);
            p.Fill(new Rect(kx, ky + 32, kw, 5), new Color(1, 1, 1, 0.18f), 0); p.Fill(new Rect(kx, ky + 32, kw * (1 - wr), 5), tc, 0); ky += 42;
            if (!full) { Pair(p, kx, ky - 3, kw, "Overtake", s.hasBattery ? s.overtake : "None", s.overtakeCls == 2 ? Deploy : s.overtakeCls == 1 ? Good : Soft); return; }
            if (s.hasBattery) { Pair(p, kx, ky, kw, "Overtake", s.overtake, s.overtakeCls == 2 ? Deploy : s.overtakeCls == 1 ? Good : Soft); ky += 21; }
            Pair(p, kx, ky, kw, "Wings", s.straightMode ? "Open" : "Closed", s.straightMode ? Harvest : Text); ky += 21; Pair(p, kx, ky, kw, "Brake bias", s.bias, Text); ky += 24;
            string[] aid = { "ABS", "TC", "STAB" }; int[] st = { s.abs, s.tc, s.sc }; float aw = (kw - 8) / 3; // (lit yellow while it's working; faint when it's off)
            for (int i = 0; i < 3; i++) { var r = new Rect(kx + i * (aw + 4), ky, aw, 19); p.Fill(r, st[i] == 1 ? Yellow : new Color(1, 1, 1, st[i] == 2 ? 0.05f : 0.16f), 2); p.Text(r, aid[i], HudFont.B700, 12, st[i] == 1 ? Ink : st[i] == 2 ? new Color(1, 1, 1, 0.35f) : Text, TextAnchor.MiddleCenter); }
        }
        // how warm a tyre is: blue cold, green right, orange to red too hot
        public static Color Warmth(float t) { return t < 0 ? Color.Lerp(Good, CompCol[4], Mathf.Clamp01(-t * 2.2f)) : t < 0.5f ? Color.Lerp(Good, Yellow, t * 2f) : Color.Lerp(Yellow, Bad, t * 2f - 1f); }
        // a tyre's coloured ring with its letter
        public static void Ring(IHudPainter p, float x, float y, float d, Color c, string letter) { p.Fill(new Rect(x, y, d, d), c, d / 2); float t = d * 0.15f; p.Fill(new Rect(x + t, y + t, d - 2 * t, d - 2 * t), Ink, d / 2 - t); p.Text(new Rect(x, y, d, d), letter, HudFont.BC700, d * 0.56f, c, TextAnchor.MiddleCenter); }
        static void Pair(IHudPainter p, float x, float y, float w, string k, string v, Color c) { T(p, x, y, w, 20, k, 13, Soft); T(p, x, y, w, 20, v, 13, c, TextAnchor.MiddleRight); }
    }
}
