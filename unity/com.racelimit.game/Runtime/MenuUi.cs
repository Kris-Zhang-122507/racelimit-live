using UnityEngine;

namespace RaceLimit
{
    // The menus' pieces: big words down the left to choose from, rows of a setting and its options, plain tables. No boxes
    // round things: what's chosen turns into a solid light block, like the graphics on a race broadcast. Drawn through an
    // ImguiPainter in pixels at 96 dpi; each piece says when it's clicked (or chosen with the keys or a controller).
    public static class MenuUi
    {
        public static readonly Color Bg = HudLayout.Hex(0x0B0B0D), Line = HudLayout.Hair, On = HudLayout.Text, Dark = HudLayout.Ink;
        public const float RowH = 44;

        // pixels at 96 dpi, more on a high-resolution screen (Windows' display scaling)
        public static float ScreenScale()
        {
            float dpi = Screen.dpi > 30 ? Screen.dpi : 96f * Screen.height / 1080f;
            return Mathf.Clamp(dpi / 96f, 0.75f, 3f);
        }

        // a word to choose, large: the one you're on is lit, with a bar beside it
        public static bool Item(IMenuPainter p, float x, float y, float w, string label, float size = 40, bool chosen = false)
        {
            var r = new Rect(x - 20, y, w + 20, size * 1.3f); bool hov = p.Hover(r);
            if (hov || chosen) p.Fill(new Rect(x - 20, y + size * 0.27f, 6, size * 0.76f), HudLayout.Accent, 0);
            p.Text(new Rect(x, y, w, size * 1.3f), label, HudFont.BC700, size, hov || chosen ? HudLayout.Text : HudLayout.Soft, TextAnchor.MiddleLeft);
            return p.Hit(r);
        }

        public static bool Button(IMenuPainter p, Rect r, string label, bool primary, bool enabled = true)
        {
            bool hov = enabled && p.Hover(r); float o = p.Opacity; if (!enabled) p.Opacity = o * 0.35f;
            if (primary) p.Fill(r, hov ? HudLayout.Accent : On, 0); else { p.Fill(r, new Color(0.035f, 0.037f, 0.042f, 0.6f), 0); p.Border(r, hov ? On : new Color(1, 1, 1, 0.32f), 0, 1); }
            p.Text(r, label, HudFont.BC700, primary ? 24 : 19, primary ? Dark : HudLayout.Text, TextAnchor.MiddleCenter);
            p.Opacity = o;
            return enabled && p.Hit(r);
        }

        // one option: a solid block when it's the chosen one
        public static float OptionWidth(IMenuPainter p, string label) { return p.Width(label, HudFont.B600, 15) + 22; }
        public static bool Option(IMenuPainter p, Rect r, string label, bool on, bool enabled = true)
        {
            bool hov = enabled && p.Hover(r); float o = p.Opacity; if (!enabled) p.Opacity = o * 0.35f;
            if (on) p.Fill(r, On, 0);
            if (hov) p.Border(on ? new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6) : r, on ? HudLayout.Accent : On, 0, on ? 2 : 1);
            p.Text(r, label, HudFont.B600, 15, on ? Dark : HudLayout.Soft, TextAnchor.MiddleCenter);
            p.Opacity = o;
            return enabled && p.Hit(r);
        }
        public static int Options(IMenuPainter p, float x, float y, string[] labels, int on, bool[] enabled = null)
        {
            int hit = -1;
            for (int i = 0; i < labels.Length; i++) { float w = OptionWidth(p, labels[i]); if (Option(p, new Rect(x, y, w, 28), labels[i], i == on, enabled == null || enabled[i])) hit = i; x += w + 4; }
            return hit;
        }

        // a setting: its name on the left, the options on the right, a line under it. Returns the option clicked (or -1)
        public static int Row(IMenuPainter p, float x, float y, float w, string label, string[] options, int on)
        {
            p.Text(new Rect(x, y, w, RowH - 1), label, HudFont.B600, 16, HudLayout.Text, TextAnchor.MiddleLeft);
            float tot = -4; foreach (var s in options) tot += OptionWidth(p, s) + 4;
            int hit = Options(p, x + w - tot, y + 8, options, on);
            p.Fill(new Rect(x, y + RowH - 1, w, 1), Line, 0);
            return hit;
        }
        // ...one that opens something else: what's chosen now, and "Change"
        public static bool Link(IMenuPainter p, float x, float y, float w, string label, string value, string action = "Change")
        {
            p.Text(new Rect(x, y, 130, RowH - 1), label, HudFont.B600, 16, HudLayout.Text, TextAnchor.MiddleLeft);
            float aw = OptionWidth(p, action); var r = new Rect(x + w - aw, y + 8, aw, 28); bool hov = p.Hover(r);
            p.Text(new Rect(x + 130, y, w - 130 - aw - 14, RowH - 1), value, HudFont.B600, 16, HudLayout.Soft, TextAnchor.MiddleRight);
            p.Border(r, hov ? On : new Color(1, 1, 1, 0.32f), 0, 1); p.Text(r, action, HudFont.B600, 15, HudLayout.Text, TextAnchor.MiddleCenter);
            p.Fill(new Rect(x, y + RowH - 1, w, 1), Line, 0);
            return p.Hit(r);
        }

        public static void Label(IMenuPainter p, float x, float y, float w, string s) { p.Text(new Rect(x, y, w, 20), s, HudFont.B600, 13, HudLayout.Muted, TextAnchor.MiddleLeft); }
        // a fact: a small name over its figure
        public static void Fact(IMenuPainter p, float x, float y, float w, string name, string value, float size = 26)
        {
            p.Text(new Rect(x, y, w, 18), name, HudFont.B600, 13, HudLayout.Soft, TextAnchor.MiddleLeft);
            p.Text(new Rect(x, y + 17, w, size * 1.3f), value, HudFont.BC700, size, HudLayout.Text, TextAnchor.MiddleLeft);
        }

        // a 0–10 level, in a setting's row; returns the new level
        public static int Level(IMenuPainter p, float x, float y, float w, string label, int value)
        {
            int v = value; float rx = x + w - 292;
            p.Text(new Rect(x, y, w, RowH - 1), label, HudFont.B600, 16, HudLayout.Text, TextAnchor.MiddleLeft);
            p.Text(new Rect(rx - 60, y, 46, RowH - 1), value == 0 ? "Off" : value.ToString(), HudFont.BC700, 20, HudLayout.Soft, TextAnchor.MiddleRight);
            if (Option(p, new Rect(rx, y + 8, 36, 28), "−", false, value > 0)) v = value - 1;
            for (int i = 0; i < 10; i++) p.Fill(new Rect(rx + 46 + i * 20, y + 12, 16, 20), i < value ? On : new Color(1, 1, 1, 0.16f), 0);
            if (Option(p, new Rect(rx + 256, y + 8, 36, 28), "+", false, value < 10)) v = value + 1;
            p.Fill(new Rect(x, y + RowH - 1, w, 1), Line, 0);
            return v;
        }
    }
}
