using UnityEngine;

namespace RaceLimit
{
    // The menus' look and pieces, laid out like a console racing game: pictures from the circuits behind everything, dark
    // glass panels, tiles with photos on them, and settings you step through with ‹ and ›. What you're on turns solid white,
    // whether you're using the mouse, the arrow keys or a pad; your team's paint is on the button that starts things.
    // Drawn through an IMenuPainter in pixels at 96 dpi; each piece says when it's clicked (or chosen with the keys or a pad).
    public static class MenuUi
    {
        public static readonly Color Ink = HudLayout.Hex(0x0B0D12), Text = HudLayout.Hex(0xF5F6F8), Soft = HudLayout.Hex(0xBCC2CC), Muted = HudLayout.Hex(0x959CA8), Bg = HudLayout.Hex(0x0B0D12);
        public static readonly Color Panel = new Color(0.035f, 0.042f, 0.06f, 0.86f), Line = new Color(1, 1, 1, 0.1f), Faint = new Color(1, 1, 1, 0.08f), InkSoft = HudLayout.Hex(0x4A505A);
        public static float RowH = 42;
        public static bool OnIt; // (whether the last setting drawn is the one you're on: its note goes beside the list)

        // the team's paint, its two stripe colours, and black or white: whichever reads on that paint
        public static Color Paint = HudLayout.Hex(0xFFA51F), Trim = HudLayout.Hex(0x16171B), Stripe = Color.white, OnPaint = Ink;
        public static float Light(Color c) { return 0.299f * c.r + 0.587f * c.g + 0.114f * c.b; }
        public static Color On_(Color paint) { return Light(paint) > 0.47f ? Ink : Color.white; }
        public static void Dress(TeamInfo t)
        {
            if (t == null) return; Paint = t.body; Trim = t.accent; Stripe = t.stripe; OnPaint = On_(Paint);
            HudLayout.Accent = Light(Paint) > 0.3f ? Paint : Light(Trim) > 0.3f ? Trim : HudLayout.Text; // (for words and thin lines on black)
        }

        // pixels at 96 dpi, more on a high-resolution screen (Windows' display scaling)
        public static float ScreenScale()
        {
            float dpi = Screen.dpi > 30 ? Screen.dpi : 96f * Screen.height / 1080f;
            return Mathf.Clamp(dpi / 96f, 0.75f, 3f);
        }

        public const float BarH = 60, HintH = 44;
        // the strip along the top: the game's name or the screen's, and who you are
        public static void Bar(IMenuPainter p, float W, float x, string title, TeamInfo team, string era)
        {
            p.Shade(new Rect(0, 0, W, 130), new Color(0, 0, 0, 0.62f), 2);
            p.Text(new Rect(x, 14, 600, BarH - 14), title, HudFont.X800, 28, Text, TextAnchor.MiddleLeft);
            if (team == null) return;
            string n = GameData.Said(team.name); float tw = Mathf.Max(p.Width(n, HudFont.B700, 16), p.Width(era, HudFont.B500, 13)), nx = W - x - 44;
            Plate(p, new Rect(nx, 18, 44, 40), team, 24);
            p.Text(new Rect(nx - 12 - tw - 8, 18, tw + 8, 22), n, HudFont.B700, 16, Text, TextAnchor.MiddleRight); p.Text(new Rect(nx - 12 - tw - 8, 39, tw + 8, 18), era, HudFont.B500, 13, Soft, TextAnchor.MiddleRight);
        }
        // a team's number on its paint, with its stripe along the bottom
        public static void Plate(IMenuPainter p, Rect r, TeamInfo t, float size)
        {
            p.Fill(r, t.body, 3); p.Fill(new Rect(r.x, r.yMax - 5, r.width, 3), t.accent, 0); p.Fill(new Rect(r.x, r.yMax - 2, r.width, 2), t.stripe, 0);
            p.Text(new Rect(r.x, r.y - 2, r.width - 2, r.height), t.number, HudFont.X800, size, On_(t.body), TextAnchor.MiddleCenter);
        }
        // which keys do what, along the bottom. Returns true if Back (or whatever the second one is) was clicked
        public static bool Hints(IMenuPainter p, float W, float H, float x, string back, bool steps = false)
        {
            float y = H - HintH; p.Shade(new Rect(0, H - 120, W, 120), new Color(0, 0, 0, 0.6f), 3); float cx = x;
            cx = Key(p, cx, y, "Enter", "Select"); if (steps) cx = Key(p, cx, y, "← →", "Change");
            if (string.IsNullOrEmpty(back)) return false;
            float w = Key(p, cx, y, "Esc", back) - 22 - cx; return p.Hit(new Rect(cx - 6, y + 2, w + 12, 32));
        }
        static float Key(IMenuPainter p, float x, float y, string key, string what)
        {
            float w = p.Width(key, HudFont.B600, 12) + 14; p.Border(new Rect(x, y + 7, w, 22), new Color(1, 1, 1, 0.55f), 4, 1); p.Text(new Rect(x, y + 7, w, 22), key, HudFont.B600, 12, Text, TextAnchor.MiddleCenter);
            float tw = p.Width(what, HudFont.B600, 14); p.Text(new Rect(x + w + 8, y + 7, tw + 6, 22), what, HudFont.B600, 14, Text, TextAnchor.MiddleLeft); return x + w + 8 + tw + 22;
        }

        // a tile with a photo on it: a title at the bottom and a line under that
        public static bool Tile(IMenuPainter p, Rect r, string picture, string title, string sub, float size = 22)
        {
            bool on = p.Hover(r); p.Picture(r, picture, on ? 1 : 0.86f); p.Shade(new Rect(r.x, r.yMax - r.height * 0.72f, r.width, r.height * 0.72f), new Color(0, 0, 0, 0.9f), 3);
            float sy = string.IsNullOrEmpty(sub) ? 14 : 34; p.Text(new Rect(r.x + 14, r.yMax - sy - size * 1.3f, r.width - 28, size * 1.3f), title, HudFont.X800, size, Text, TextAnchor.MiddleLeft);
            if (!string.IsNullOrEmpty(sub)) p.Text(new Rect(r.x + 14, r.yMax - 32, r.width - 28, 20), sub, HudFont.B500, 14, Soft, TextAnchor.MiddleLeft);
            if (on) { p.Border(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Color.white, 0, 3); p.Fill(new Rect(r.x, r.yMax - 5, r.width, 5), HudLayout.Accent, 0); }
            return p.Hit(r);
        }

        // a word to choose: the one you're on is a solid white block
        public static bool Item(IMenuPainter p, float x, float y, float w, float h, string label, float size = 22, bool chosen = false)
        {
            var r = new Rect(x, y, w, h); bool on = p.Hover(r) || chosen; p.Fill(r, on ? Color.white : Faint, 0); if (on) p.Fill(new Rect(x, y, 5, h), HudLayout.Accent, 0);
            p.Text(new Rect(x + 18, y, w - 20, h), label, HudFont.X800, size, on ? Ink : Text, TextAnchor.MiddleLeft);
            return p.Hit(r);
        }

        public static bool Button(IMenuPainter p, Rect r, string label, bool primary, bool enabled = true)
        {
            bool on = enabled && p.Hover(r); float o = p.Opacity; if (!enabled) p.Opacity = o * 0.35f;
            p.Fill(r, primary ? Paint : on ? Color.white : new Color(1, 1, 1, 0.14f), 0); if (primary) p.Shade(new Rect(r.x, r.y, r.width, r.height), new Color(1, 1, 1, 0.16f), 2);
            if (on && primary) p.Border(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Color.white, 0, 3);
            p.Text(r, label, primary ? HudFont.X800 : HudFont.B700, primary ? 24 : 16, primary ? OnPaint : on ? Ink : Text, TextAnchor.MiddleCenter);
            p.Opacity = o;
            return enabled && p.Hit(r);
        }

        // one option of a few side by side (tabs, pages)
        public static float OptionWidth(IMenuPainter p, string label) { return p.Width(label, HudFont.B600, 15) + 26; }
        public static bool Option(IMenuPainter p, Rect r, string label, bool on, bool enabled = true)
        {
            bool hov = enabled && p.Hover(r); float o = p.Opacity; if (!enabled) p.Opacity = o * 0.35f;
            p.Fill(r, hov ? Color.white : Faint, 0); if (on) p.Fill(new Rect(r.x, r.yMax - 3, r.width, 3), HudLayout.Accent, 0);
            p.Text(r, label, HudFont.B600, 15, hov ? Ink : on ? Text : Soft, TextAnchor.MiddleCenter);
            p.Opacity = o;
            return enabled && p.Hit(r);
        }

        // a setting: its name on the left; on the right what it's set to, between ‹ and ›, with a mark for each choice under it.
        // Left and right (or a click) step through them. Returns the new choice, or -1
        const float Ctl = 236;
        static void Back_(IMenuPainter p, Rect r, bool on) { if (on) p.Fill(r, Color.white, 0); else p.Fill(new Rect(r.x, r.yMax - 1, r.width, 1), Line, 0); }
        public static int Row(IMenuPainter p, float x, float y, float w, string label, string[] options, int on)
        {
            var r = new Rect(x, y, w, RowH); bool here = OnIt = p.Hover(r); Back_(p, r, here); Color ink = here ? Ink : Text;
            p.Text(new Rect(x + 16, y, w - Ctl - 20, RowH), label, HudFont.B600, 16, here ? Ink : Soft, TextAnchor.MiddleLeft);
            float cx = x + w - Ctl; on = Mathf.Clamp(on, 0, options.Length - 1);
            p.Text(new Rect(cx, y - 1, 30, RowH), "‹", HudFont.B700, 24, ink, TextAnchor.MiddleCenter); p.Text(new Rect(x + w - 34, y - 1, 30, RowH), "›", HudFont.B700, 24, ink, TextAnchor.MiddleCenter);
            p.Text(new Rect(cx + 30, y - 3, Ctl - 64, RowH), options[on], HudFont.B700, 16, ink, TextAnchor.MiddleCenter);
            int n = options.Length; float mw = Mathf.Min(16, 110f / n), mx = cx + 30 + (Ctl - 64 - n * mw) / 2; for (int i = 0; i < n; i++) p.Fill(new Rect(mx + i * mw + 1.5f, y + RowH - 9, mw - 3, 2), i == on ? (here ? Ink : Text) : here ? new Color(0, 0, 0, 0.2f) : new Color(1, 1, 1, 0.24f), 0);
            int d = p.Step(r, new Rect(cx - 6, y, 44, RowH)); return d == 0 ? -1 : (on + d + n) % n;
        }
        // ...one that opens something else
        public static bool Link(IMenuPainter p, float x, float y, float w, string label, string value)
        {
            var r = new Rect(x, y, w, RowH); bool here = OnIt = p.Hover(r); Back_(p, r, here); Color ink = here ? Ink : Text;
            p.Text(new Rect(x + 16, y, w - Ctl - 20, RowH), label, HudFont.B600, 16, here ? Ink : Soft, TextAnchor.MiddleLeft);
            p.Text(new Rect(x + w - Ctl - 60, y, Ctl + 20, RowH), value, HudFont.B700, 16, ink, TextAnchor.MiddleRight); p.Text(new Rect(x + w - 34, y - 1, 30, RowH), "›", HudFont.B700, 24, ink, TextAnchor.MiddleCenter);
            return p.Hit(r);
        }
        // ...and a level from 0 to 10
        public static int Level(IMenuPainter p, float x, float y, float w, string label, int value)
        {
            var r = new Rect(x, y, w, RowH); bool here = OnIt = p.Hover(r); Back_(p, r, here); Color ink = here ? Ink : Text; float cx = x + w - Ctl;
            p.Text(new Rect(x + 16, y, w - Ctl - 20, RowH), label, HudFont.B600, 16, here ? Ink : Soft, TextAnchor.MiddleLeft);
            p.Text(new Rect(cx - 56, y, 44, RowH), value == 0 ? "Off" : value.ToString(), HudFont.B700, 16, ink, TextAnchor.MiddleRight);
            p.Text(new Rect(cx, y - 1, 30, RowH), "‹", HudFont.B700, 24, ink, TextAnchor.MiddleCenter); p.Text(new Rect(x + w - 34, y - 1, 30, RowH), "›", HudFont.B700, 24, ink, TextAnchor.MiddleCenter);
            float bw = (Ctl - 72) / 10; for (int i = 0; i < 10; i++) p.Fill(new Rect(cx + 34 + i * bw, y + RowH / 2 - 7, bw - 3, 14), i < value ? (here ? Ink : HudLayout.Accent) : here ? new Color(0, 0, 0, 0.16f) : new Color(1, 1, 1, 0.16f), 0);
            int d = p.Step(r, new Rect(cx - 6, y, 44, RowH)); return Mathf.Clamp(value + d, 0, 10);
        }

        public static void Label(IMenuPainter p, float x, float y, float w, string s) { p.Text(new Rect(x, y, w, 20), s, HudFont.B600, 13, Muted, TextAnchor.MiddleLeft); }
        // a fact: its figure with a small name over it
        public static void Fact(IMenuPainter p, float x, float y, float w, string name, string value, float size = 26)
        {
            p.Text(new Rect(x, y, w, 18), name, HudFont.B500, 13, Soft, TextAnchor.MiddleLeft);
            p.Text(new Rect(x, y + 17, w, size * 1.3f), value, HudFont.BC700, size, Text, TextAnchor.MiddleLeft);
        }
        // a measure out of 1, with its figure
        public static void Measure(IMenuPainter p, float x, float y, float w, string name, string value, float share)
        {
            p.Text(new Rect(x, y, w, 20), name, HudFont.B500, 14, Soft, TextAnchor.MiddleLeft); p.Text(new Rect(x, y, w, 20), value, HudFont.B700, 15, Text, TextAnchor.MiddleRight);
            p.Fill(new Rect(x, y + 23, w, 5), new Color(1, 1, 1, 0.16f), 0); p.Fill(new Rect(x, y + 23, w * Mathf.Clamp01(share), 5), HudLayout.Accent, 0);
        }
    }

    // The game's typeface, Saira: upright for words, narrow for figures, wide and slanted for titles (Runtime/Resources/RL_Fonts);
    // the fonts the scene was built with stand in if they aren't there.
    public static class RLFonts
    {
        static readonly string[] Files = { "Saira_500", "Saira_600", "Saira_700", "SairaCondensed_700", null, "SairaItalic_800" }; static readonly Font[] got = new Font[6]; static readonly bool[] looked = new bool[6];
        public static Font For(HudFont f, Font other)
        {
            int i = (int)f; if (i < Files.Length && !looked[i] && Files[i] != null) { looked[i] = true; got[i] = Resources.Load<Font>("RL_Fonts/" + Files[i]); }
            return i < got.Length && got[i] != null ? got[i] : other;
        }
    }
}
