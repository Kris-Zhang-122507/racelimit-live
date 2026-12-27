using UnityEngine;

namespace RaceLimit
{
    // Draws HudLayout's (and the menus') boxes, text and the track map with Unity's immediate GUI, scaled from the web
    // page's pixels to the screen. Also the menus' buttons: Hit tells whether a click landed in a box.
    public class ImguiPainter : IMenuPainter
    {
        public float scale = 1;
        public float Opacity { get; set; }
        readonly System.Func<HudFont, Font> fonts;
        readonly System.Collections.Generic.Dictionary<int, GUIStyle> styles = new System.Collections.Generic.Dictionary<int, GUIStyle>();
        readonly GUIContent content = new GUIContent();
        class MapTex { public Color ink; public Texture2D tex; public int version = -1; public float drawn; }
        readonly System.Collections.Generic.Dictionary<HudMap, MapTex> maps = new System.Collections.Generic.Dictionary<HudMap, MapTex>();
        public ImguiPainter(System.Func<HudFont, Font> fontFor) { fonts = fontFor; Opacity = 1; }
        public Rect ToScreen(Rect r) { return S(r); }
        // ---- choosing with the keyboard or a controller: every box a menu asks about (Hit) can be moved to with the
        // arrows / d-pad / stick; Enter / A "clicks" the one that's lit. The mouse takes over again when it moves. ----
        readonly System.Collections.Generic.List<Rect> seen = new System.Collections.Generic.List<Rect>(), last = new System.Collections.Generic.List<Rect>();
        readonly System.Collections.Generic.List<Rect> seenSteps = new System.Collections.Generic.List<Rect>(), lastSteps = new System.Collections.Generic.List<Rect>(); int step; // (the ones left and right change instead of leaving)
        Rect focus; bool hasFocus, navOn, submit, haveMouse; Vector2 mouseAt;
        static bool Same(Rect a, Rect b) { return Mathf.Abs(a.x - b.x) < 1.5f && Mathf.Abs(a.y - b.y) < 1.5f && Mathf.Abs(a.width - b.width) < 1.5f && Mathf.Abs(a.height - b.height) < 1.5f; }
        public bool NavActive { get { return navOn; } }
        public Rect Focus { get { return focus; } }
        public void FocusOn(Rect r) { focus = r; hasFocus = true; }
        // call once a frame from Update with what RLKeys.Nav read
        public void Navigate(int dx, int dy, bool press)
        {
            if (dx == 0 && dy == 0 && !press) return;
            if (last.Count == 0) return;
            bool found = false; if (hasFocus) foreach (var r in last) if (Same(r, focus)) { found = true; break; }
            if (!navOn || !found)
            {
                // start at the top-left box (or stay where the mouse was)
                Rect best = last[0]; foreach (var r in last) if (r.y < best.y - 4 || (Mathf.Abs(r.y - best.y) <= 4 && r.x < best.x)) best = r;
                focus = best; hasFocus = true; navOn = true;
                if (press) submit = true;
                return;
            }
            if (press) { submit = true; return; }
            if (dx != 0) foreach (var r in lastSteps) if (Same(r, focus)) { step = dx; return; }
            // the nearest box in that direction, favouring ones in line with this one
            Vector2 c = focus.center; float bestScore = float.MaxValue; Rect pick = focus; bool any = false;
            foreach (var r in last)
            {
                if (Same(r, focus)) continue;
                Vector2 d = r.center - c; float along = dx != 0 ? d.x * dx : d.y * dy, across = dx != 0 ? Mathf.Abs(d.y) : Mathf.Abs(d.x);
                // (boxes that overlap this one's row or column count as in line)
                if (dx != 0 && r.yMax > focus.y && r.y < focus.yMax) across *= 0.2f;
                if (dy != 0 && r.xMax > focus.x && r.x < focus.xMax) across *= 0.2f;
                if (along <= 2) continue;
                float score = along + across * 2.5f;
                if (score < bestScore) { bestScore = score; pick = r; any = true; }
            }
            if (any) focus = pick;
        }
        // call at the end of a menu's OnGUI
        public void EndNav()
        {
            var e = Event.current; if (e == null) return;
            if (e.type == EventType.MouseDown) navOn = false;
            if (e.type != EventType.Repaint) return;
            if (haveMouse && (e.mousePosition - mouseAt).sqrMagnitude > 9) navOn = false;
            mouseAt = e.mousePosition; haveMouse = true;
            last.Clear(); last.AddRange(seen); seen.Clear(); lastSteps.Clear(); lastSteps.AddRange(seenSteps); seenSteps.Clear(); submit = false; step = 0;
        }
        // a click (mouse up) inside r, in the page's pixels, or Enter / A on the lit box; call during OnGUI
        public bool Hit(Rect r)
        {
            var e = Event.current; if (e == null) return false;
            if (e.type == EventType.Repaint) { seen.Add(r); if (submit && navOn && hasFocus && Same(r, focus)) { submit = false; return true; } }
            return e.type == EventType.MouseUp && e.button == 0 && S(r).Contains(e.mousePosition);
        }
        // a setting to step through: −1 or 1 when it's been stepped (left / right or Enter on it, or a click: on 'less' to go back), else 0
        public int Step(Rect r, Rect less)
        {
            var e = Event.current; if (e == null) return 0;
            if (e.type == EventType.Repaint) { seenSteps.Add(r); if (step != 0 && navOn && hasFocus && Same(r, focus)) { int d = step; step = 0; return d; } }
            return !Hit(r) ? 0 : e.type == EventType.MouseUp && S(less).Contains(e.mousePosition) ? -1 : 1;
        }
        public bool Hover(Rect r) { var e = Event.current; if (e == null) return false; if (navOn) return hasFocus && Same(r, focus); return S(r).Contains(e.mousePosition); }

        Rect S(Rect r) { return new Rect(r.x * scale, r.y * scale, r.width * scale, r.height * scale); }
        Color A(Color c) { c.a *= Opacity; return c; }

        public void Fill(Rect r, Color c, float radius) { GUI.DrawTexture(S(r), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, A(c), 0, radius * scale); }
        public void Border(Rect r, Color c, float radius, float width) { GUI.DrawTexture(S(r), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, A(c), Mathf.Max(1, width * scale), radius * scale); }

        // a picture from Resources/RL_Ui, filling the box (cut at the sides or the top and bottom if it has to be)
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> pictures = new System.Collections.Generic.Dictionary<string, Texture2D>();
        public bool Picture(Rect r, string name, float alpha)
        {
            Texture2D t; if (!pictures.TryGetValue(name, out t)) pictures[name] = t = Resources.Load<Texture2D>("RL_Ui/" + name);
            if (t == null) return false;
            float a = r.width / Mathf.Max(1, r.height), b = (float)t.width / t.height; var uv = a > b ? new Rect(0, (1 - b / a) / 2, 1, b / a) : new Rect((1 - a / b) / 2, 0, a / b, 1);
            var was = GUI.color; GUI.color = new Color(1, 1, 1, alpha * Opacity); GUI.DrawTextureWithTexCoords(S(r), t, uv, true); GUI.color = was; return true;
        }
        // a round speedometer's face, copied to the graphics card only when it has changed
        readonly System.Collections.Generic.Dictionary<DialArt, Texture2D> faces = new System.Collections.Generic.Dictionary<DialArt, Texture2D>();
        public float PixelScale { get { return scale; } }
        public void Face(Rect r, DialArt art, bool changed)
        {
            Texture2D t; if (!faces.TryGetValue(art, out t))
            {
                foreach (var old in new System.Collections.Generic.List<DialArt>(faces.Keys)) if (old.n != art.n) { Object.Destroy(faces[old]); faces.Remove(old); } // (the window's size changed)
                faces[art] = t = new Texture2D(art.n, art.n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave }; changed = true;
            }
            if (changed) { t.SetPixels32(art.px); t.Apply(false); } GUI.DrawTexture(S(r), t, ScaleMode.StretchToFill, true, 0, A(Color.white), 0, 0);
        }

        static readonly Texture2D[] ramps = new Texture2D[4];
        public void Shade(Rect r, Color c, int edge)
        {
            var t = ramps[edge];
            if (t == null)
            {
                const int N = 64; bool across = edge < 2; t = ramps[edge] = new Texture2D(across ? N : 1, across ? 1 : N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var q = new Color32[N]; for (int i = 0; i < N; i++) { float u = i / (N - 1f), k = edge == 0 || edge == 3 ? 1 - u : u; k = k * k * (3 - 2 * k); q[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * k)); } // (row 0 of a texture is at the bottom)
                t.SetPixels32(q); t.Apply(false);
            }
            GUI.DrawTexture(S(r), t, ScaleMode.StretchToFill, true, 0, A(c), 0, 0);
        }

        Font FontFor(HudFont f) { return fonts != null ? fonts(f) : null; }
        GUIStyle Style(HudFont f, float size, TextAnchor a)
        {
            int px = Mathf.Max(6, Mathf.RoundToInt(size * scale)), key = ((int)f * 1000 + px) * 16 + (int)a;
            GUIStyle st;
            if (!styles.TryGetValue(key, out st))
            {
                st = new GUIStyle(GUI.skin.label) { fontSize = px, alignment = a, wordWrap = a == TextAnchor.UpperLeft, clipping = TextClipping.Overflow, richText = false, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
                var font = FontFor(f); if (font != null) st.font = font; else st.fontStyle = f == HudFont.B500 ? FontStyle.Normal : FontStyle.Bold;
                styles[key] = st;
            }
            return st;
        }
        public void Text(Rect r, string s, HudFont f, float size, Color c, TextAnchor a)
        {
            if (string.IsNullOrEmpty(s)) return;
            var st = Style(f, size, a); st.normal.textColor = A(c); content.text = s;
            GUI.Label(S(r), content, st);
        }
        public float Width(string s, HudFont f, float size)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            content.text = s; return Style(f, size, TextAnchor.MiddleLeft).CalcSize(content).x / scale;
        }

        public void Map(Rect r, HudMap m)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            const int T = 332;
            MapTex mt; if (!maps.TryGetValue(m, out mt)) { maps[m] = mt = new MapTex { tex = new Texture2D(T, T, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear } }; }
            if (mt.version < 0 || !mt.ink.Equals(m.ink) || (mt.version != m.version && Time.unscaledTime - mt.drawn > 0.25f)) { Raster(m, T, mt.tex); mt.version = m.version; mt.ink = m.ink; mt.drawn = Time.unscaledTime; }
            GUI.DrawTexture(S(r), mt.tex, ScaleMode.StretchToFill, true, 0, A(Color.white), 0, 0);
            if (!m.showCar) return;
            float k = r.width / 200f;
            // the other cars in a race: small dots in their team colours
            for (int i = 0; i < m.others; i++) { var o = new Vector2(r.x + m.otherPos[i].x * k, r.y + m.otherPos[i].y * k); Fill(new Rect(o.x - 4.4f * k, o.y - 4.4f * k, 8.8f * k, 8.8f * k), HudLayout.Hex(0x0B0D12), 4.4f * k); Fill(new Rect(o.x - 3.2f * k, o.y - 3.2f * k, 6.4f * k, 6.4f * k), m.otherCol[i], 3.2f * k); }
            // your car: a bigger dot with a white rim
            var c = new Vector2(r.x + m.car.x * k, r.y + m.car.y * k);
            Fill(new Rect(c.x - 6 * k, c.y - 6 * k, 12 * k, 12 * k), HudLayout.Text, 6 * k);
            Fill(new Rect(c.x - 4.4f * k, c.y - 4.4f * k, 8.8f * k, 8.8f * k), HudLayout.Accent, 4.4f * k);
        }
        Color32[] px;
        void Raster(HudMap m, int T, Texture2D mapTex)
        {
            if (px == null || px.Length != T * T) px = new Color32[T * T];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);
            float k = T / 200f;
            if (m.plain) Poly(m.lap, m.ink, 5.4f * k, k, T, false);
            else
            {
            if (m.pit != null) Poly(m.pit, HudLayout.Hex(0x8E8C86), 2f * k, k, T, false);
            Poly(m.lap, HudLayout.Hex(0x0E0F11), 8.5f * k, k, T, false);
            if (m.segs != null) for (int s = 0; s < m.segs.Length; s++) Poly(m.segs[s], m.segState[s] == 1 ? HudLayout.Deploy : m.segState[s] == 2 ? HudLayout.Harvest : HudLayout.Text, 3.4f * k, k, T, true);
            }
            // the start line: a short orange bar across the track
            float a = m.startAngle * Mathf.Deg2Rad; Vector2 dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 5f; // (the web's rect, rotated: 3 wide, 10 long)
            Line(m.start - dir, m.start + dir, m.plain ? m.ink : HudLayout.Accent, 3f * k, k, T, true);
            // (y down in the box, but row 0 of a texture is at the bottom)
            var flip = new Color32[T * T]; for (int y = 0; y < T; y++) System.Array.Copy(px, y * T, flip, (T - 1 - y) * T, T);
            mapTex.SetPixels32(flip); mapTex.Apply(false);
        }
        void Poly(Vector2[] p, Color c, float w, float k, int T, bool round) { for (int i = 1; i < p.Length; i++) Line(p[i - 1], p[i], c, w, k, T, true); }
        // an antialiased thick line (round ends, so the pieces join smoothly), painted over what's there
        void Line(Vector2 a0, Vector2 b0, Color c, float w, float k, int T, bool round)
        {
            Vector2 a = a0 * k, b = b0 * k; float h = w / 2;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - h - 1)), x1 = Mathf.Min(T - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + h + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - h - 1)), y1 = Mathf.Min(T - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + h + 1));
            Vector2 ab = b - a; float L2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                Vector2 q = new Vector2(x + 0.5f, y + 0.5f); float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / L2);
                float d = (q - (a + ab * t)).magnitude, cov = Mathf.Clamp01(h + 0.5f - d);
                if (cov <= 0) continue;
                int i = y * T + x; Color o = px[i]; float al = cov * c.a, oa = o.a;
                float na = al + oa * (1 - al);
                Color n = na > 0 ? new Color((c.r * al + o.r * oa * (1 - al)) / na, (c.g * al + o.g * oa * (1 - al)) / na, (c.b * al + o.b * oa * (1 - al)) / na, na) : o;
                px[i] = n;
            }
        }
    }
}
