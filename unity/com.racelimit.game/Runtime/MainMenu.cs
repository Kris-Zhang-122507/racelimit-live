using UnityEngine;
using UnityEngine.SceneManagement;

namespace RaceLimit
{
    // The menus, over a live picture of the car in the studio:
    //   Main menu      carry on where you left off, race, practice, time trial, garage, settings
    //   Set-up         the circuit, the car, the kind of session and (for a race) its rules → Start
    //   Circuits       every circuit in calendar order; the chosen one's map and facts on the right
    //   Garage         the car: its era (1998 V10 … 2026) and the team's livery
    //   Settings       driving, graphics, sound, controls (click a key to change it)
    //   Loading        the circuit's facts and a tip while it loads
    // Mouse, keyboard (arrows, Enter, Esc) or a controller (d-pad / stick, A, B) all work everywhere.
    // What you choose is saved (RaceSettings) and is there the next time.
    public class MainMenu : MonoBehaviour
    {
        public Font barlow500, barlow600, barlow700, barlowCondensed700, jetBrainsMono600;
        [Tooltip("The camera that films the car for the cards")] public Camera studioCamera;
        [Tooltip("The car on the turntable")] public Transform turntable;
        [Tooltip("Puts the chosen era and team on the turntable's car")] public CarGarage garage;

        enum Screen_ { Main, Weekend, Tracks, Cars, Settings, Loading }
        Screen_ screen = Screen_.Main, carsBack = Screen_.Main;
        ImguiPainter ip; IMenuPainter p;
        RenderTexture studio;
        TrackList tracks; HudMap[] maps; int pick, page, tab;
        int bindAction = -1, bindSlot;
        AsyncOperation loading; float loadStart; string tip = ""; TrackEntry loadingTrack; HudMap loadingMap;

        void Start()
        {
            p = ip = new ImguiPainter((f) => RLFonts.For(f, f == HudFont.B500 ? barlow500 : f == HudFont.B600 ? barlow600 : f == HudFont.B700 || f == HudFont.X800 ? barlow700 : f == HudFont.BC700 ? barlowCondensed700 : jetBrainsMono600));
            tracks = TrackRegistry.Load();
            // the calendar's order, then the circuits made with the Track Builder
            System.Array.Sort(tracks.tracks, (a, b) => { int c = GameData.CircuitOrder(a.kind == "Track Builder" ? "" : a.slug).CompareTo(GameData.CircuitOrder(b.kind == "Track Builder" ? "" : b.slug)); return c != 0 ? c : string.CompareOrdinal(a.name, b.name); });
            maps = new HudMap[tracks.tracks.Length];
            for (int i = 0; i < maps.Length; i++) { maps[i] = TrackRegistry.MapOf(tracks.tracks[i]); maps[i].plain = true; maps[i].ink = MenuUi.Text; }
            string last = RaceSettings.LastTrack;
            for (int i = 0; i < tracks.tracks.Length; i++) if (tracks.tracks[i].scene == last) pick = i;
            if (studioCamera != null) { FitStudio(); RLStudio.Build(studioCamera); }
            Time.timeScale = 1; AudioListener.pause = false;
            var core = RLCore.Get(); core.ApplyGraphics(); core.ApplySound(); core.Music(MusicMood.Menu);
            if (garage != null) garage.Build(RaceSettings.Era, RaceSettings.Team); RLStudio.Paint(GameData.Team(RaceSettings.Team));
        }

        void OnDestroy() { if (studio != null) { if (studioCamera != null) studioCamera.targetTexture = null; studio.Release(); } }
        void OnDisable() { PlayerPrefs.Save(); }

        void Update()
        {
            if (turntable != null) turntable.Rotate(0, (screen == Screen_.Cars ? 12f : 3f) * Time.unscaledDeltaTime, 0, Space.World);
            FitStudio();
            if (screen == Screen_.Loading)
            {
                // (shown for at least a couple of seconds, so there's time to read it)
                if (loading != null && loading.progress >= 0.9f && Time.unscaledTime - loadStart > 2.2f) loading.allowSceneActivation = true;
                return;
            }
            if (bindAction >= 0) return; // (waiting for a key for the controls: it isn't a menu move)
            int dx, dy; bool submit, back; RLKeys.Nav(out dx, out dy, out submit, out back);
            if (back) { Back(); return; }
            if (ip != null) ip.Navigate(dx, dy, submit);
        }

        void Back()
        {
            if (screen == Screen_.Tracks) Go(Screen_.Weekend);
            else if (screen == Screen_.Cars) Go(carsBack);
            else if (screen != Screen_.Main) Go(Screen_.Main);
        }
        void Go(Screen_ s)
        {
            screen = s; bindAction = -1;
            RLCore.Get().Music(s == Screen_.Cars ? MusicMood.Garage : MusicMood.Menu);
            if (s == Screen_.Tracks) page = PageOf(pick);
        }

        void OnGUI()
        {
            float sc = MenuUi.ScreenScale(); ip.scale = sc; p = ip; p.Opacity = 1;
            float W = Screen.width / sc, H = Screen.height / sc;
            p.Fill(new Rect(0, 0, W, H), MenuUi.Bg, 0);
            MenuUi.Dress(GameData.Team(RaceSettings.Team)); MenuUi.RowH = 42; note = ""; CatchKey();
            switch (screen)
            {
                case Screen_.Main: Main(W, H); break;
                case Screen_.Weekend: Weekend(W, H); break;
                case Screen_.Tracks: Tracks(W, H); break;
                case Screen_.Cars: Cars(W, H); break;
                case Screen_.Settings: Settings(W, H); break;
                default: Loading(W, H); break;
            }
            ip.EndNav();
        }

        // ---- the team's garage, with the car in it, filling the screen behind the main menu and the garage ----
        float side = 1; bool sideSet;
        void FitStudio()
        {
            if (studioCamera == null) return;
            int w = Mathf.Clamp(Screen.width, 640, 2560), h = Mathf.Clamp(Screen.height, 360, 1440);
            if (studio == null || studio.width != w || studio.height != h) { var old = studio; studio = new RenderTexture(w, h, 24) { antiAliasing = RaceSettings.Graphics == 0 ? 2 : 4 }; studioCamera.targetTexture = studio; if (old != null) old.Release(); }
            float want = screen == Screen_.Cars ? 0 : 1; // (0 in the middle of the garage screen, 1 above the main menu's tiles)
            if (!sideSet) { side = want; sideSet = true; } side = Mathf.MoveTowards(side, want, Time.unscaledDeltaTime * 2.2f); float k = Mathf.SmoothStep(0, 1, side);
            studioCamera.fieldOfView = Mathf.Lerp(35f, 25f, k); studioCamera.transform.position = new Vector3(Mathf.Lerp(0.12f, 0, k), Mathf.Lerp(1.35f, 1.2f, k), -10.2f); studioCamera.transform.rotation = Quaternion.LookRotation(new Vector3(0, Mathf.Lerp(-0.075f, -0.112f, k), 1));
        }
        void Studio(float W, float H)
        {
            var r = new Rect(0, 0, W, H);
            if (studio != null && ip != null) { if (Event.current.type == EventType.Repaint) GUI.DrawTexture(ip.ToScreen(r), studio, ScaleMode.ScaleAndCrop, false, 0, Color.white, 0, 0); }
            else p.Fill(r, HudLayout.Hex(0x0C0E13), 0);
        }
        // ---- shared pieces ----
        const float X = 48; // (the left edge everything lines up on)
        string note = "";   // (what the setting you're on does)

        // the name of the screen and who you are along the top; the keys, and Back, along the bottom
        float Header(float W, float H, string title, bool steps)
        {
            MenuUi.Bar(p, W, X, title, GameData.Team(RaceSettings.Team), GameData.Era(RaceSettings.Era).label);
            if (MenuUi.Hints(p, W, H, X, "Back", steps)) Back();
            return MenuUi.BarH + 24;
        }
        // a picture of the circuit (Resources/RL_Ui), or any circuit for one made with the Track Builder
        static string Photo(TrackEntry e) { return Fact(e) != null ? "c_" + e.slug : "practice"; }
        void Backdrop(float W, float H, string picture, float dim) { var r = new Rect(0, 0, W, H); p.Fill(r, MenuUi.Bg, 0); p.Picture(r, picture, 1); if (dim > 0) p.Fill(r, new Color(0.02f, 0.025f, 0.04f, dim), 0); }

        TrackEntry Picked { get { var T = tracks.tracks; return T.Length == 0 ? null : T[Mathf.Clamp(pick, 0, T.Length - 1)]; } }
        static CircuitFact Fact(TrackEntry e) { return e == null || e.kind == "Track Builder" ? null : GameData.Circuit(e.slug); }
        static string Place(TrackEntry e) { var f = Fact(e); return f != null ? f.country : "Made with the Track Builder"; }
        static string Slug(TrackEntry e) { return string.IsNullOrEmpty(e.slug) ? e.scene : e.slug; }
        static string Time_(float t) { return t > 0 ? RaceSession.Fmt(t) : "None yet"; }
        static string CarName() { return GameData.Said(RaceSettings.Team) + ", " + GameData.Era(RaceSettings.Era).label; }
        static string ShortName(TrackEntry e) { var f = Fact(e); return f != null ? f.shortName : e.name; }

        // ---- main menu: your car in the garage, and a row of pictures along the bottom ----
        void Main(float W, float H)
        {
            Studio(W, H); p.Shade(new Rect(0, H * 0.45f, W, H * 0.55f), new Color(0, 0, 0, 0.85f), 3);
            MenuUi.Bar(p, W, X, "RaceLimit", GameData.Team(RaceSettings.Team), GameData.Era(RaceSettings.Era).label);
            var e = Picked; bool had = RaceSettings.LastTrack != "" && e != null; const float gap = 14; float th = Mathf.Clamp(H * 0.29f, 176, 264), y = H - MenuUi.HintH - 14 - th, u = (W - 2 * X - 4 * gap) / (had ? 5.55f : 4.75f), x = X;
            float big = u * 1.75f;
            if (had) { float best = RaceSettings.Best(Slug(e), RaceSettings.Era, false); if (MenuUi.Tile(p, new Rect(x, y, big, th), Photo(e), "Carry on: " + ShortName(e), RaceSettings.SessionName(RaceSettings.Session) + (best > 0 ? ", your best " + RaceSession.Fmt(best) : ""), 26)) { StartWeekend(); return; } x += big + gap; }
            float w = had ? u : big; if (MenuUi.Tile(p, new Rect(x, y, w, th), "race", "Race", "Against 9 or 19 others", had ? 22 : 26)) { RaceSettings.Session = 3; Go(Screen_.Weekend); } x += w + gap;
            if (MenuUi.Tile(p, new Rect(x, y, u, th), "practice", "Practice", "Learn a circuit")) { if (RaceSettings.Session > 1) RaceSettings.Session = 0; Go(Screen_.Weekend); } x += u + gap;
            if (MenuUi.Tile(p, new Rect(x, y, u, th), "trial", "Time trial", "One perfect lap")) { RaceSettings.Session = 2; Go(Screen_.Weekend); } x += u + gap;
            float sw = W - X - x, sh = (th - 3 * 6) / 4;
            if (MenuUi.Item(p, x, y, sw, sh, "Garage", 18)) { carsBack = Screen_.Main; Go(Screen_.Cars); }
            if (MenuUi.Item(p, x, y + (sh + 6), sw, sh, "Circuits", 18)) Go(Screen_.Tracks);
            if (MenuUi.Item(p, x, y + 2 * (sh + 6), sw, sh, "Settings", 18)) Go(Screen_.Settings);
            if (MenuUi.Item(p, x, y + 3 * (sh + 6), sw, sh, "Quit", 18)) Quit();
            MenuUi.Hints(p, W, H, X, "");
            p.Text(new Rect(W - X - 620, H - 37, 620, 22), "Teams, sponsors and brands are made up. Map data © OpenStreetMap contributors.", HudFont.B500, 12, MenuUi.Muted, TextAnchor.MiddleRight);
        }

        // ---- setting up a session ----
        void Weekend(float W, float H)
        {
            bool race = RaceSettings.Session == 3; var e = Picked; Backdrop(W, H, Photo(e), 0.12f); p.Shade(new Rect(0, 0, W * 0.8f, H), new Color(0, 0, 0, 0.5f), 0);
            float y = Header(W, H, race ? "Race" : RaceSettings.Session == 2 ? "Time trial" : "Practice", true), w = Mathf.Clamp(W * 0.42f, 470, 640), top = y; int c, n = race ? 14 : 6;
            float rh = MenuUi.RowH = Mathf.Clamp((H - MenuUi.HintH - 20 - y) / n, 32, 46); p.Fill(new Rect(X, y, w, n * rh), MenuUi.Panel, 0);
            if (e == null) p.Text(new Rect(X + 16, y + 8, w - 32, 90), "No circuits yet. In the Unity editor, use RaceLimit > Build all circuits, or make one with RaceLimit > Track Builder and press Make it playable.", HudFont.B500, 15, MenuUi.Text, TextAnchor.UpperLeft);
            if (e == null) y += 90; else { if (MenuUi.Link(p, X, y, w, "Circuit", ShortName(e))) Go(Screen_.Tracks); y += rh; }
            if (MenuUi.Link(p, X, y, w, "Car", CarName())) { carsBack = Screen_.Weekend; Go(Screen_.Cars); } y += rh;
            c = MenuUi.Row(p, X, y, w, "Session", new[] { "Practice", "Hot laps", "Time trial", "Race" }, RaceSettings.Session); if (c >= 0) RaceSettings.Session = c; y += rh;
            if (race)
            {
                c = MenuUi.Row(p, X, y, w, "Laps", new[] { "3", "5", "10", "Quarter", "Full" }, RaceSettings.RaceLaps); if (c >= 0) RaceSettings.RaceLaps = c; y += rh;
                c = MenuUi.Row(p, X, y, w, "Other drivers", RaceSettings.LevelNames, RaceSettings.AiLevel); if (c >= 0) RaceSettings.AiLevel = c; y += rh;
                c = MenuUi.Row(p, X, y, w, "Cars", new[] { "10", "20" }, RaceSettings.GridSize); if (c >= 0) RaceSettings.GridSize = c; y += rh;
                c = MenuUi.Row(p, X, y, w, "You start", new[] { "Pole", "Middle", "Back" }, RaceSettings.GridStart); if (c >= 0) RaceSettings.GridStart = c; y += rh;
                c = MenuUi.Row(p, X, y, w, "Formation lap", OffOn, RaceSettings.FormationLap ? 1 : 0); if (c >= 0) RaceSettings.FormationLap = c == 1; y += rh;
                c = MenuUi.Row(p, X, y, w, "Flags and safety car", OffOn, RaceSettings.SafetyCar ? 1 : 0); if (c >= 0) RaceSettings.SafetyCar = c == 1; y += rh;
                c = MenuUi.Row(p, X, y, w, "Damage", RaceSettings.DamageNames, RaceSettings.Damage); if (c >= 0) RaceSettings.Damage = c; y += rh;
                c = MenuUi.Row(p, X, y, w, "Start with the clutch", OffOn, RaceSettings.ClutchStart ? 1 : 0); if (c >= 0) RaceSettings.ClutchStart = c == 1; y += rh;
            }
            if (RaceSettings.Session == 2) MenuUi.Row(p, X, y, w, "Weather", new[] { "Always dry" }, 0); else { c = MenuUi.Row(p, X, y, w, "Weather", RLWeather.PlanNames, RaceSettings.Weather); if (c >= 0) RaceSettings.Weather = c; } y += rh;
            c = MenuUi.Row(p, X, y, w, "Assists", new[] { "Lots", "Some", "None" }, RaceSettings.Assists); if (c >= 0) RaceSettings.Assists = c; y += rh;
            c = MenuUi.Row(p, X, y, w, "Gears", new[] { "Automatic", "Manual" }, RaceSettings.AutoGears ? 0 : 1); if (c >= 0) RaceSettings.AutoGears = c == 0; y += rh;
            // the circuit on the right: its shape over its picture, its facts, and the way in
            float cw = Mathf.Min(420, W - 2 * X - w - 40), cx = W - X - cw, cy = H - MenuUi.HintH - 20 - 68;
            if (MenuUi.Button(p, new Rect(cx, cy, cw, 68), "Start", true, e != null)) { StartWeekend(); return; }
            if (e == null) return;
            var f = Fact(e); float best = RaceSettings.Best(Slug(e), RaceSettings.Era, RaceSettings.Session == 2), ah = 84, fy = cy - 24 - ah; p.Fill(new Rect(cx, top, cw, cy - 12 - top), MenuUi.Panel, 0);
            p.Text(new Rect(cx + 18, fy - 6, cw - 36, ah), About(e), HudFont.B500, 14, MenuUi.Soft, TextAnchor.UpperLeft); fy -= 64;
            MenuUi.Fact(p, cx + 18, fy, cw / 3, "Lap", e.km.ToString("0.000") + " km", 22); MenuUi.Fact(p, cx + 18 + (cw - 36) * 0.33f, fy, cw / 3, "Corners", e.corners.ToString(), 22); MenuUi.Fact(p, cx + 18 + (cw - 36) * 0.6f, fy, cw / 3, "Your best", Time_(best), 22); fy -= 50;
            p.Text(new Rect(cx + 18, fy, cw - 36, 22), Place(e) + (f != null && f.street ? ", street circuit" : ""), HudFont.B500, 15, MenuUi.Soft, TextAnchor.MiddleLeft); fy -= 42;
            p.Text(new Rect(cx + 18, fy, cw - 36, 44), e.name, HudFont.X800, Mathf.Min(32, 32 * (cw - 36) / Mathf.Max(1, p.Width(e.name, HudFont.X800, 32))), MenuUi.Text, TextAnchor.MiddleLeft);
            float ms = Mathf.Min(cw - 36, fy - top - 20); if (ms > 90) p.Map(new Rect(cx + (cw - ms) / 2, top + 12, ms, ms), maps[Mathf.Clamp(pick, 0, maps.Length - 1)]);
        }
        static readonly string[] OffOn = { "Off", "On" };
        string About(TrackEntry e)
        {
            int s = RaceSettings.Session; var f = e != null ? GameData.Circuit(Slug(e)) : null;
            string t = s == 3 ? RaceSettings.LapsFor(RaceSettings.RaceLaps, f != null ? f.raceLaps : 20) + " laps. " + (RaceSettings.ClutchStart ? "Hold the clutch (" + RLKeys.Names(RLAction.Clutch) + ") under the red lights and let go when they go out: too early is a jump start." : "Rev the engine under the red lights; the car goes when they go out.") + (RaceSettings.SafetyCar ? " No overtaking under yellow flags or the safety car." : "") + (RaceSettings.Damage == 2 ? " A big crash ends your race." : RaceSettings.Damage == 1 ? " A hit slows the car until you pit, but never puts you out." : "")
                : s == 2 ? "You start rolling, 350 m before the line. Every lap begins with a full battery."
                : s == 1 ? "You start rolling, 350 m before the line, at 200 km/h." : "You start from the grid. The clock starts at the line.";
            return t + (RaceSettings.Assists == 0 ? " Lots of assists: ABS, traction control and stability help." : RaceSettings.Assists == 1 ? " Some assists: ABS and traction control." : " No assists.");
        }

        // ---- circuits: a list in calendar order ----
        int perPage = 27;
        int PageOf(int i) { return perPage > 0 ? i / perPage : 0; }
        void Tracks(float W, float H)
        {
            var T = tracks.tracks; if (T.Length == 0) { Go(Screen_.Weekend); return; }
            pick = Mathf.Clamp(pick, 0, T.Length - 1); var e = T[pick]; var fe = Fact(e); Backdrop(W, H, Photo(e), 0.5f);
            float y = Header(W, H, "Circuits", false), bottom = H - MenuUi.HintH - 20, dw = Mathf.Clamp(W * 0.29f, 330, 460), gx = X + dw + 28, gw = W - X - gx; const float gap = 10;
            // the pictures, in calendar order
            int cols = Mathf.Max(2, Mathf.RoundToInt(gw / 190f)); float cw = (gw - (cols - 1) * gap) / cols, ch = cw * 0.56f; int rows = Mathf.Max(1, Mathf.FloorToInt((bottom - y + gap) / (ch + gap)));
            if (rows * cols < T.Length && Mathf.CeilToInt(T.Length / (float)cols) * (cw * 0.44f + gap) <= bottom - y + gap) { rows = Mathf.CeilToInt(T.Length / (float)cols); ch = (bottom - y + gap) / rows - gap; }
            bool paged = rows * cols < T.Length; if (paged) { rows = Mathf.Max(1, Mathf.FloorToInt((bottom - 40 - y + gap) / (ch + gap))); }
            perPage = rows * cols; int pages = (T.Length + perPage - 1) / perPage; page = Mathf.Clamp(page, 0, pages - 1);
            for (int k = 0; k < perPage; k++)
            {
                int i = page * perPage + k; if (i >= T.Length) break; var r = new Rect(gx + (k % cols) * (cw + gap), y + (k / cols) * (ch + gap), cw, ch); bool on = i == pick, hov = p.Hover(r);
                p.Picture(r, Photo(T[i]), on || hov ? 1 : 0.72f); p.Shade(new Rect(r.x, r.yMax - ch * 0.62f, cw, ch * 0.62f), new Color(0, 0, 0, 0.88f), 3);
                p.Text(new Rect(r.x + 10, r.yMax - 28, cw - 20, 24), ShortName(T[i]), HudFont.X800, 16, MenuUi.Text, TextAnchor.MiddleLeft);
                if (hov) p.Border(new Rect(r.x - 3, r.y - 3, cw + 6, ch + 6), Color.white, 0, 3); if (on) p.Fill(new Rect(r.x, r.yMax - 4, cw, 4), HudLayout.Accent, 0);
                if (p.Hit(r)) { if (on) { Choose(); return; } pick = i; }
            }
            if (paged)
            {
                if (MenuUi.Option(p, new Rect(gx, bottom - 30, 90, 30), "Earlier", false, page > 0)) page--;
                p.Text(new Rect(gx + 96, bottom - 30, 100, 30), (page + 1) + " of " + pages, HudFont.B600, 14, MenuUi.Soft, TextAnchor.MiddleCenter);
                if (MenuUi.Option(p, new Rect(gx + 202, bottom - 30, 90, 30), "Later", false, page < pages - 1)) page++;
            }
            // the chosen one: its shape and its facts
            float sy = y, hw = (dw - 36) / 2, ix = X + 18, iw = dw - 36; p.Fill(new Rect(X, y, dw, bottom - y), MenuUi.Panel, 0);
            p.Text(new Rect(ix, sy + 12, iw, 40), e.name, HudFont.X800, Mathf.Min(28, 28 * iw / Mathf.Max(1, p.Width(e.name, HudFont.X800, 28))), MenuUi.Text, TextAnchor.MiddleLeft);
            p.Text(new Rect(ix, sy + 50, iw, 22), Place(e) + (fe != null && fe.street ? ", street circuit" : ""), HudFont.B500, 15, MenuUi.Soft, TextAnchor.MiddleLeft);
            float facts = 3 * 58 + 46 + 84, ms = Mathf.Clamp(bottom - y - 84 - facts, 90, iw); p.Map(new Rect(X + (dw - ms) / 2, sy + 80, ms, ms), maps[pick]); sy = bottom - facts;
            int bestEra; float best = RaceSettings.BestAny(Slug(e), out bestEra);
            MenuUi.Fact(p, ix, sy, hw, "Lap", e.km.ToString("0.000") + " km", 23); MenuUi.Fact(p, ix + hw, sy, hw, "Corners", e.corners.ToString(), 23); sy += 58;
            MenuUi.Fact(p, ix, sy, hw, "Race", (fe != null ? fe.raceLaps : Mathf.CeilToInt(305f / Mathf.Max(1, e.km))) + " laps", 23); MenuUi.Fact(p, ix + hw, sy, hw, "Highest to lowest", Mathf.RoundToInt(e.climb) + " m", 23); sy += 58;
            MenuUi.Fact(p, ix, sy, hw, "Lap record" + (fe != null && fe.record != "" ? ", " + fe.recordYear : ""), fe != null && fe.record != "" ? fe.record : "None yet", 23); MenuUi.Fact(p, ix + hw, sy, hw, "Your best" + (best > 0 ? ", " + GameData.Era(bestEra).label : ""), Time_(best), 23); sy += 56;
            MenuUi.RowH = 40; int c = MenuUi.Row(p, X, sy, dw, "Time", new[] { "As it is", "Day", "Night" }, RaceSettings.TimeOfDay); if (c >= 0) RaceSettings.TimeOfDay = c;
            if (MenuUi.Button(p, new Rect(ix, bottom - 18 - 54, iw, 54), "Choose", true)) Choose();
        }
        void Choose() { var e = Picked; if (e != null) RaceSettings.LastTrack = e.scene; PlayerPrefs.Save(); Go(Screen_.Weekend); }

        // ---- garage: the car's era and the team ----
        void Cars(float W, float H)
        {
            Studio(W, H); p.Shade(new Rect(0, H * 0.6f, W, H * 0.4f), new Color(0, 0, 0, 0.8f), 3);
            float y = Header(W, H, "Garage", false); int eraNow = RaceSettings.Era; string teamNow = RaceSettings.Team; bool changed = false;
            // the years
            float iy = y, rh = Mathf.Clamp((H - 330 - y) / 6, 42, 60); const float lw = 236;
            foreach (var q in GameData.Eras)
            {
                bool on = q.year == eraNow; var r = new Rect(X, iy, lw, rh - 5); bool hov = p.Hover(r); p.Fill(r, hov ? Color.white : MenuUi.Panel, 0); if (on) p.Fill(new Rect(X, iy, 5, rh - 5), HudLayout.Accent, 0);
                p.Text(new Rect(X + 18, iy + (rh - 5) / 2 - 22, lw - 20, 26), q.label, HudFont.X800, 20, hov ? MenuUi.Ink : on ? MenuUi.Text : MenuUi.Soft, TextAnchor.MiddleLeft);
                p.Text(new Rect(X + 18, iy + (rh - 5) / 2 + 3, lw - 20, 18), q.engine.Replace(", 350 kW battery", ""), HudFont.B500, 13, hov ? MenuUi.InkSoft : MenuUi.Soft, TextAnchor.MiddleLeft);
                if (p.Hit(r) && !on) { RaceSettings.Era = q.year; changed = true; }
                iy += rh;
            }
            // the teams: a row of cards in their own paint
            const float gap = 8; int n = GameData.Teams.Length; float cw = (W - 2 * X - (n - 1) * gap) / n, ch = 104, ty = H - MenuUi.HintH - 18 - ch, tx = X;
            foreach (var t in GameData.Teams)
            {
                bool on = t.name == teamNow; float up = on ? 14 : 0; var r = new Rect(tx, ty - up, cw, ch + up); bool hov = p.Hover(new Rect(tx, ty, cw, ch)); Color ink = MenuUi.On_(t.body);
                p.Fill(r, t.body, 0); p.Fill(new Rect(tx, r.yMax - 9, cw, 6), t.accent, 0); p.Fill(new Rect(tx, r.yMax - 3, cw, 3), t.stripe, 0);
                p.Text(new Rect(tx, r.y + 6, cw - 4, 56), t.number, HudFont.X800, 40, ink, TextAnchor.MiddleCenter);
                string nm = GameData.Said(t.name); p.Text(new Rect(tx, r.y + 62, cw, 22), nm, HudFont.B700, Mathf.Min(15, 15 * (cw - 10) / Mathf.Max(1, p.Width(nm, HudFont.B700, 15))), ink, TextAnchor.MiddleCenter);
                if (hov || on) p.Border(new Rect(tx - 3, r.y - 3, cw + 6, r.height + 6), hov ? Color.white : new Color(1, 1, 1, 0.75f), 0, hov ? 3 : 2);
                if (p.Hit(new Rect(tx, ty, cw, ch)) && !on) { RaceSettings.Team = t.name; changed = true; }
                tx += cw + gap;
            }
            if (changed) { PlayerPrefs.Save(); if (garage != null) garage.Build(RaceSettings.Era, RaceSettings.Team); RLStudio.Paint(GameData.Team(RaceSettings.Team)); }
            // what it can do
            var era = GameData.Era(RaceSettings.Era); var team = GameData.Team(RaceSettings.Team); float sw = 286, sx = W - X - sw, sy = y; p.Fill(new Rect(sx, sy, sw, 380), MenuUi.Panel, 0); sx += 18; sw -= 36;
            p.Text(new Rect(sx, sy + 10, sw, 34), GameData.Said(team.name), HudFont.X800, 24, MenuUi.Text, TextAnchor.MiddleLeft); p.Text(new Rect(sx, sy + 46, sw, 110), team.about + " " + era.about, HudFont.B500, 14, MenuUi.Soft, TextAnchor.UpperLeft); sy += 158;
            float hp = (era.power + era.ers) / 745.7f; MenuUi.Measure(p, sx, sy, sw, "Power", Mathf.RoundToInt(hp) + " hp", (hp - 600) / 450); sy += 40; MenuUi.Measure(p, sx, sy, sw, "Top speed", era.top, (Num_(era.top) - 300) / 65); sy += 40;
            MenuUi.Measure(p, sx, sy, sw, "0 to 100 km/h", era.zeroTo100, (3.2f - Num_(era.zeroTo100)) / 0.9f); sy += 40; MenuUi.Measure(p, sx, sy, sw, "Lightness", Mathf.RoundToInt(era.mass) + " kg", (860 - era.mass) / 270);
            if (MenuUi.Button(p, new Rect(W - X - 286, y + 392, 286, 56), carsBack == Screen_.Weekend ? "Use this car" : "Done", true)) { PlayerPrefs.Save(); Go(carsBack); }
        }
        static float Num_(string s) { float v = 0, d = 0; foreach (char ch in s ?? "") { if (ch >= '0' && ch <= '9') { if (d > 0) { v += (ch - '0') * d; d *= 0.1f; } else v = v * 10 + (ch - '0'); } else if (ch == '.') d = 0.1f; else if (v > 0) break; } return v; }

        // ---- settings ----
        int twoDrivers = -1; string[] names; // (whether there's a second driver's voice; what the engineer can call you)
        readonly HudState demo = new HudState { gear = "6", throttle = 0.8f, soc = 0.64f, battPct = "64%", barCls = 1 };
        static readonly string[] Tabs = { "Driving", "Cameras", "Graphics", "Sound", "Radio", "Controls" };
        void Settings(float W, float H)
        {
            Backdrop(W, H, "cockpit", 0.62f); float y = Header(W, H, "Settings", tab < 5), x = X, w = Mathf.Min(760, W * 0.56f), rh = MenuUi.RowH = 46; int c; float tx = X;
            for (int i = 0; i < Tabs.Length; i++) { float tw = MenuUi.OptionWidth(p, Tabs[i]) + 30; if (MenuUi.Option(p, new Rect(tx, y, tw, 38), Tabs[i], tab == i)) { tab = i; bindAction = -1; } tx += tw + 6; } y += 54;
            if (tab < 5) { p.Fill(new Rect(X, y, w, (tab == 0 ? 8 : tab == 1 ? 4 : tab == 2 ? 10 : tab == 3 ? 3 : twoDrivers == 1 ? 9 : 8) * rh), MenuUi.Panel, 0); }
            float ny = y;
            if (tab == 0)
            {
                c = MenuUi.Row(p, x, y, w, "Assists", new[] { "Lots", "Some", "None" }, RaceSettings.Assists); if (c >= 0) RaceSettings.Assists = c; y += rh;
                Note(x, ref y, w, RaceSettings.Assists == 0 ? "ABS, traction control and help keeping the car straight." : RaceSettings.Assists == 1 ? "ABS and traction control." : "Nothing: too much throttle spins the rear wheels.");
                c = MenuUi.Row(p, x, y, w, "Brakes can lock up", OffOn, RaceSettings.LockUps ? 1 : 0); if (c >= 0) RaceSettings.LockUps = c == 1; y += rh;
                Note(x, ref y, w, "With assists on None: braking too hard locks the front wheels, and a locked wheel can't steer.");
                c = MenuUi.Row(p, x, y, w, "Tyre temperatures", TyreSet.Names, RaceSettings.TyreHeat); if (c >= 0) RaceSettings.TyreHeat = c; y += rh;
                Note(x, ref y, w, RaceSettings.TyreHeat == 0 ? "The tyres always grip the same, warm or not." : RaceSettings.TyreHeat == 1 ? "Cold tyres slide a little, overheated ones fade a little, and a flat spot shakes the car." : "As in real life: take it easy out of the pits, weave behind the safety car, and don't slide the car about.");
                c = MenuUi.Row(p, x, y, w, "Gears", new[] { "Automatic", "Manual" }, RaceSettings.AutoGears ? 0 : 1); if (c >= 0) RaceSettings.AutoGears = c == 0; y += rh;
                Note(x, ref y, w, "Manual: " + RLKeys.Names(RLAction.GearUp) + " up, " + RLKeys.Names(RLAction.GearDown) + " down.");
                c = MenuUi.Row(p, x, y, w, "Mirrors", RaceSettings.MirrorNames, RaceSettings.Mirrors); if (c >= 0) RaceSettings.Mirrors = c; y += rh;
                Note(x, ref y, w, "Car and screen adds a rear view at the top of the screen, in every camera." + (RaceSettings.Graphics == 0 ? " Off while graphics are on Low." : ""));
                c = MenuUi.Row(p, x, y, w, "Speedometer", HudLayout.DialNames, RaceSettings.Dial); if (c >= 0) RaceSettings.Dial = c; y += rh;
                Note(x, ref y, w, HudLayout.DialAbout[Mathf.Clamp(RaceSettings.Dial, 0, 3)]);
                c = MenuUi.Row(p, x, y, w, "Display size", new[] { "Normal", "Large", "Extra large" }, RaceSettings.HudSize); if (c >= 0) RaceSettings.HudSize = c; y += rh;
                c = MenuUi.Row(p, x, y, w, "Display", new[] { "Full", "Simple" }, RaceSettings.FullHud ? 0 : 1); if (c >= 0) RaceSettings.FullHud = c == 0; y += rh;
                Note(x, ref y, w, RLKeys.Names(RLAction.Info) + " switches between full and simple while you drive.");
            }
            else if (tab == 1)
            {
                c = MenuUi.Row(p, x, y, w, "After looking around", new[] { "Swings back", "Stays there" }, RaceSettings.LookStays ? 1 : 0); if (c >= 0) RaceSettings.LookStays = c == 1; y += rh;
                Note(x, ref y, w, "Drag with the mouse, or use the controller's right stick, to look around while you drive. In the free look camera the view always stays.");
                c = MenuUi.Row(p, x, y, w, "Look speed", new[] { "Slow", "Normal", "Fast" }, RaceSettings.LookSpeed); if (c >= 0) RaceSettings.LookSpeed = c; y += rh;
                Note(x, ref y, w, "How far the view turns for the same drag.");
                c = MenuUi.Row(p, x, y, w, "View", new[] { "Narrow", "Normal", "Wide" }, RaceSettings.CameraAngle); if (c >= 0) RaceSettings.CameraAngle = c; y += rh;
                Note(x, ref y, w, "Wide shows more at the sides and feels faster. The mouse wheel moves the outside cameras nearer or further while you drive.");
                c = MenuUi.Row(p, x, y, w, RLKeys.Names(RLAction.Camera) + " key goes through", new[] { "Main five", "All eleven" }, RaceSettings.CameraKey); if (c >= 0) RaceSettings.CameraKey = c; y += rh;
                Note(x, ref y, w, "Main five: chase, far chase, free look, TV pod, cockpit. The number keys 1 to 9, 0 and - go straight to any of the eleven.");
            }
            else if (tab == 2)
            {
                c = MenuUi.Row(p, x, y, w, "Quality", RaceSettings.GraphicsNames, RaceSettings.Graphics); if (c >= 0) { RaceSettings.Graphics = c; RLCore.Get().ApplyGraphics(); } y += rh;
                Note(x, ref y, w, RaceSettings.GraphicsAbout[Mathf.Clamp(RaceSettings.Graphics, 0, 3)]);
                c = MenuUi.Row(p, x, y, w, "Drawn at", RaceSettings.RenderScaleNames, RaceSettings.RenderScale); if (c >= 0) { RaceSettings.RenderScale = c; RLCore.Get().ApplyGraphics(); } y += rh;
                Note(x, ref y, w, "A share of your screen's resolution: lower is smoother, higher is sharper.");
                c = MenuUi.Row(p, x, y, w, "Frame rate", new[] { "Match the screen", "As fast as it can" }, RaceSettings.VSync ? 0 : 1); if (c >= 0) { RaceSettings.VSync = c == 0; RLCore.Get().ApplyGraphics(); } y += rh;
                c = MenuUi.Row(p, x, y, w, "Clouds on dry days", new[] { "Photo", "Moving" }, RaceSettings.MovingClouds ? 1 : 0); if (c >= 0) RaceSettings.MovingClouds = c == 1; y += rh;
                Note(x, ref y, w, "From the next race. A day with rain always has moving clouds, and a dry night always the photographed sky.");
                c = MenuUi.Row(p, x, y, w, "Motion blur", OffOn, RaceSettings.MotionBlur ? 1 : 0); if (c >= 0) { RaceSettings.MotionBlur = c == 1; RLCore.Get().ApplyGraphics(); } y += rh;
                Note(x, ref y, w, "Only with quality on High or Ultra.");
                c = MenuUi.Row(p, x, y, w, "Light effects", RaceSettings.LightFxNames, RaceSettings.LightFx); if (c >= 0) RaceSettings.LightFx = c; y += rh;
                Note(x, ref y, w, RaceSettings.LightFx == 0 ? "No glow, rays or flare round the lamps and the sun." : RaceSettings.LightFx == 1 ? "A soft glow, as your eyes would see it, in every camera." : "Glow, star rays, beams and lens flare as a TV camera shows them; softer from the cockpit.");
                c = MenuUi.Row(p, x, y, w, "Smoke, dust and sparks", RaceSettings.ParticleNames, RaceSettings.Particles); if (c >= 0) RaceSettings.Particles = c; y += rh;
                Note(x, ref y, w, "Tyre smoke, stones and grass off the road, sparks from the floor, and bits of broken car.");
                c = MenuUi.Row(p, x, y, w, "Flashing lights", new[] { "Steady", "Flashing" }, RaceSettings.SafetyCarFlash ? 1 : 0); if (c >= 0) RaceSettings.SafetyCarFlash = c == 1; y += rh;
                Note(x, ref y, w, "The safety and medical cars and the marshals' light panels. Flashing is how the real ones do it, about twice a second.");
                c = MenuUi.Row(p, x, y, w, "Show frames per second", OffOn, RaceSettings.ShowFps ? 1 : 0); if (c >= 0) RaceSettings.ShowFps = c == 1; y += rh;
                c = MenuUi.Row(p, x, y, w, "Debug info", RaceSettings.DebugNames, RaceSettings.DebugPage); if (c >= 0) RaceSettings.DebugPage = c; y += rh;
                Note(x, ref y, w, "A panel of numbers for finding out what the game is doing. While you drive: F3 next page, F4 lines round the car, F5 slow motion, F6 save a report.");
            }
            else if (tab == 3)
            {
                var core = RLCore.Get();
                int v = MenuUi.Level(p, x, y, w, "Everything", RaceSettings.SoundVolume); if (v != RaceSettings.SoundVolume) { RaceSettings.SoundVolume = v; core.ApplySound(); } y += rh;
                v = MenuUi.Level(p, x, y, w, "Music", RaceSettings.MusicVolume); if (v != RaceSettings.MusicVolume) RaceSettings.MusicVolume = v; y += rh;
                v = MenuUi.Level(p, x, y, w, "Team radio", RaceSettings.RadioVolume); if (v != RaceSettings.RadioVolume) RaceSettings.RadioVolume = v; y += rh;
                Note(x, ref y, w, "There's no music while you drive. Rain and thunder: recordings from Moodist and by Luftrum (CC BY).");
                p.Text(new Rect(x, y + 16, w, 130), core.HasMusic ? core.MusicCount + " music files found."
                    : "No music files yet. Export the pieces from MuseScore (File > Export > MP3 or OGG) into the project's Assets/RaceLimit/Resources/RL_Music folder. The game finds each one by its name: Main Theme, Full Throttle, Dusk, Garage, Loading, Formation, Pause, Replay, Podium, Win Sting, Pole Position, Race Finish, Retired.",
                    HudFont.B500, 14, MenuUi.Soft, TextAnchor.UpperLeft);
            }
            else if (tab == 4)
            {
                c = MenuUi.Row(p, x, y, w, "Team radio", RaceSettings.RadioNames, RaceSettings.Radio); if (c >= 0) RaceSettings.Radio = c; y += rh;
                Note(x, ref y, w, "Your race engineer talks to you in races. " + RLKeys.Names(RLAction.Radio) + " opens the list of things you can say, " + RLKeys.Names(RLAction.Yes) + " and " + RLKeys.Names(RLAction.No) + " answer yes and no. On a controller: the D-pad, left to open, right to choose.");
                var en = new string[Engineer.All.Length + 2]; var tn = GameData.TeamIndex(RaceSettings.Team); for (int i = 0; i < en.Length; i++) { var e = i < 2 ? Engineer.For(tn, i) : Engineer.All[i - 2]; en[i] = e.name; }
                c = MenuUi.Row(p, x, y, w, "Your engineer", en, RaceSettings.Engineer); if (c >= 0) RaceSettings.Engineer = c; y += rh; { int k = RaceSettings.Engineer; var e = k < 2 ? Engineer.For(tn, k) : Engineer.All[k - 2]; Note(x, ref y, w, e.Kind + ", " + GameData.Said(GameData.Teams[e.team].name) + (k < 2 ? " (your team). " : ". ") + e.about); }
                c = MenuUi.Row(p, x, y, w, "How much they talk", RaceSettings.RadioTalkNames, RaceSettings.RadioTalk); if (c >= 0) RaceSettings.RadioTalk = c; y += rh;
                Note(x, ref y, w, "Flags, rain, penalties and pit stops are always said. In a race you can also tell them to leave you alone.");
                if (names == null) { var ta = Resources.Load<TextAsset>("RL_Radio/names"); var l = new System.Collections.Generic.List<string> { "Nothing" }; if (ta != null) l.AddRange(ta.text.Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries)); names = l.ToArray(); }
                c = MenuUi.Row(p, x, y, w, "They call you", names, Mathf.Max(0, System.Array.IndexOf(names, RaceSettings.DriverName))); if (c >= 0) RaceSettings.DriverName = c == 0 ? "" : names[c]; y += rh;
                if (MenuUi.OnIt && Event.current != null && Event.current.type == EventType.KeyDown && char.IsLetter(Event.current.character)) { string ch = char.ToUpperInvariant(Event.current.character).ToString(); int at = Mathf.Max(0, System.Array.IndexOf(names, RaceSettings.DriverName)); for (int i = 1; i <= names.Length; i++) { int q = (at + i) % names.Length; if (q > 0 && names[q].StartsWith(ch)) { RaceSettings.DriverName = names[q]; break; } } Event.current.Use(); }
                Note(x, ref y, w, "Your first name, now and then: common ones, and some famous ones. Type a letter to jump to it.");
                c = MenuUi.Row(p, x, y, w, "Your driver talks", RaceSettings.LanguageNames, RaceSettings.RadioLanguage); if (c >= 0) RaceSettings.RadioLanguage = c; y += rh;
                Note(x, ref y, w, RaceSettings.RadioLanguage == 0 ? "Polite, even when it's going wrong." : RaceSettings.RadioLanguage == 1 ? "Angry and sarcastic, but nothing you can't say on television." : "Like the real ones on a bad day. The worst words are beeped out.");
                c = MenuUi.Row(p, x, y, w, "Hear your driver", new[] { "Words only", "Voice" }, RaceSettings.DriverVoice ? 1 : 0); if (c >= 0) RaceSettings.DriverVoice = c == 1; y += rh;
                if (twoDrivers < 0) twoDrivers = Resources.Load<TextAsset>("RL_Radio/driverb_list") != null ? 1 : 0;
                if (twoDrivers == 1) { c = MenuUi.Row(p, x, y, w, "Your driver's voice", new[] { "Man", "Woman" }, RaceSettings.DriverVoiceKind); if (c >= 0) RaceSettings.DriverVoiceKind = c; y += rh; }
                c = MenuUi.Row(p, x, y, w, "Talk with a microphone", OffOn, RaceSettings.RadioMic ? 1 : 0); if (c >= 0) RaceSettings.RadioMic = c == 1; y += rh;
                Note(x, ref y, w, RLMic.Possible ? "Say it instead of pressing it: " + RLMic.Count + " set phrases, such as \"box this lap\", \"gap behind\" or \"leave me alone\". Windows listens on your own computer; nothing is sent anywhere." : "Only on Windows.");
                int vv = MenuUi.Level(p, x, y, w, "Loudness", RaceSettings.RadioVolume); if (vv != RaceSettings.RadioVolume) RaceSettings.RadioVolume = vv; y += rh;
            }
            else { p.Fill(new Rect(X, y, W - 2 * X, H - MenuUi.HintH - 20 - y), MenuUi.Panel, 0); Controls(new Rect(X + 20, y + 16, W - 2 * X - 40, H - MenuUi.HintH - 40 - y)); }
            // what the setting you're on does, beside the list
            float qx = X + w + 32, qw = Mathf.Min(420, W - X - qx); if (tab < 5 && qw > 160) { p.Fill(new Rect(qx, ny, qw, 132), MenuUi.Panel, 0); p.Text(new Rect(qx + 18, ny + 14, qw - 36, 108), note != "" ? note : tab == 1 ? "1 chase, 2 far chase, 3 free look, 4 TV pod, 5 TV pod offset, 6 cockpit, 7 nose, 8 front wheel, 9 rear wing, 0 helicopter, - trackside" : "Move to a setting to see what it does.", HudFont.B500, 16, note != "" ? MenuUi.Text : MenuUi.Soft, TextAnchor.UpperLeft); }
            // ...and the speedometer you've chosen, on a lap
            if (tab == 0 && qw >= 400 && H - ny > 520) { demo.rpm = 9000 + 1900 * Mathf.Sin(Time.unscaledTime * 0.8f); demo.speed = Mathf.RoundToInt(236 + 40 * Mathf.Sin(Time.unscaledTime * 0.8f)).ToString(); HudLayout.Speedometer(p, demo, qx + qw, ny + 132 + 20 + 240, Mathf.Clamp(RaceSettings.Dial, 0, 3)); }
        }
        void Note(float x, ref float y, float w, string s) { if (MenuUi.OnIt) note = s; }

        void Controls(Rect a)
        {
            float x = a.x, sy = a.y, kw = 122, colL = Mathf.Min(600, a.width * 0.6f);
            MenuUi.Label(p, x, sy, 260, "Click a key to change it"); MenuUi.Label(p, x + colL - 2 * kw, sy, kw, "Key"); MenuUi.Label(p, x + colL - kw, sy, kw, "Second key"); sy += 24;
            float rh = Mathf.Clamp((a.yMax - sy) / RLKeys.Count, 24, 36);
            for (int i = 0; i < RLKeys.Count; i++)
            {
                p.Text(new Rect(x, sy, colL - 2 * kw - 16, rh), RLKeys.Labels[i], HudFont.B600, 15, MenuUi.Text, TextAnchor.MiddleLeft); p.Fill(new Rect(x, sy + rh - 1, colL, 1), MenuUi.Line, 0);
                for (int s = 0; s < 2; s++)
                {
                    var r = new Rect(x + colL - (2 - s) * kw, sy + 2, kw - 6, rh - 5); bool waiting = bindAction == i && bindSlot == s;
                    if (MenuUi.Option(p, r, waiting ? "Press a key" : RLKeys.Name(RLKeys.Get((RLAction)i, s)), waiting)) { bindAction = i; bindSlot = s; }
                }
                sy += rh;
            }
            float rx = x + colL + 48, rw = a.xMax - rx; sy = a.y; if (rw < 180) return;
            p.Text(new Rect(rx, sy, rw, 100), "Esc cancels, Backspace clears. A key does one thing: giving it to a new action takes it off the old one.", HudFont.B500, 14, MenuUi.Soft, TextAnchor.UpperLeft); sy += 92;
            if (MenuUi.Button(p, new Rect(rx, sy, Mathf.Min(rw, 210), 40), "Usual keys", false)) { RLKeys.ResetAll(); bindAction = -1; }
            sy += 66; MenuUi.Label(p, rx, sy, rw, "With a controller"); sy += 24;
            string[,] pad = { { "Right trigger", "Throttle" }, { "Left trigger", "Brake, reverse" }, { "Left stick", "Steer" }, { "Right stick", "Look around" }, { "Bumpers", "Gears" }, { "A", "Overtake" }, { "X", "Clutch" }, { "Y", "Camera" }, { "D-pad", "Brake bias" }, { "Back", "Back on the track" }, { "Start", "Pause" } };
            for (int i = 0; i < pad.GetLength(0) && sy + 24 < a.yMax; i++)
            {
                p.Text(new Rect(rx, sy, 110, 24), pad[i, 0], HudFont.B600, 14, MenuUi.Text, TextAnchor.MiddleLeft); p.Text(new Rect(rx + 112, sy, rw - 112, 24), pad[i, 1], HudFont.B500, 14, MenuUi.Soft, TextAnchor.MiddleLeft); sy += 26;
            }
        }

        // the next key pressed goes to the action that's waiting for one
        void CatchKey()
        {
            if (bindAction < 0) return;
            var e = Event.current; if (e == null || e.type != EventType.KeyDown || e.keyCode == KeyCode.None) return;
            if (e.keyCode == KeyCode.Backspace || e.keyCode == KeyCode.Delete) RLKeys.Set((RLAction)bindAction, bindSlot, KeyCode.None);
            else if (e.keyCode != KeyCode.Escape) RLKeys.Set((RLAction)bindAction, bindSlot, e.keyCode);
            bindAction = -1; PlayerPrefs.Save(); e.Use();
        }

        // ---- start: the loading screen while the circuit loads ----
        void StartWeekend()
        {
            var e = Picked; if (e == null) return;
            if (!Application.CanStreamedLevelBeLoaded(e.scene)) { Debug.LogError("RaceLimit: the scene " + e.scene + " isn't in the build settings; build it again from the RaceLimit menu"); return; }
            RaceSettings.LastTrack = e.scene; PlayerPrefs.Save();
            RaceSettings.FromMenu = true;
            loadingTrack = e; loadingMap = maps[Mathf.Clamp(pick, 0, maps.Length - 1)];
            tip = GameData.Tips[Random.Range(0, GameData.Tips.Length)];
            screen = Screen_.Loading; loadStart = Time.unscaledTime;
            RLCore.Get().Music(MusicMood.Loading);
            loading = SceneManager.LoadSceneAsync(e.scene);
            if (loading != null) loading.allowSceneActivation = false; else SceneManager.LoadScene(e.scene);
        }

        void Loading(float W, float H)
        {
            var e = loadingTrack ?? Picked; if (e == null) return; var f = Fact(e);
            var map = loadingMap ?? maps[Mathf.Clamp(pick, 0, maps.Length - 1)]; Backdrop(W, H, Photo(e), 0.1f); p.Shade(new Rect(0, H * 0.3f, W, H * 0.7f), new Color(0, 0, 0, 0.92f), 3);
            float ms = Mathf.Min(H * 0.5f, W * 0.32f); p.Map(new Rect(W - X - ms, H - 60 - ms, ms, ms), map);
            float lw = W - 2 * X - ms - 40, y = H - 330, ns = Mathf.Min(84, 84 * lw / Mathf.Max(1, p.Width(ShortName(e), HudFont.X800, 84)));
            p.Text(new Rect(X, y - 40, lw, 26), RaceSettings.SessionName(RaceSettings.Session) + (RLDayNight.IsNight(Slug(e), RaceSettings.TimeOfDay) ? ", at night" : ""), HudFont.B700, 18, HudLayout.Accent, TextAnchor.MiddleLeft);
            p.Text(new Rect(X, y - 12, lw, 100), ShortName(e), HudFont.X800, ns, MenuUi.Text, TextAnchor.MiddleLeft); y += 88; p.Text(new Rect(X, y, lw, 24), e.name + ", " + Place(e), HudFont.B500, 17, MenuUi.Soft, TextAnchor.MiddleLeft); y += 40;
            float q = Mathf.Min(170, lw / 5); MenuUi.Fact(p, X, y, q, "Lap", e.km.ToString("0.000") + " km", 26); MenuUi.Fact(p, X + q, y, q, "Corners", e.corners.ToString(), 26); MenuUi.Fact(p, X + 2 * q, y, q, "Lap record", f != null && f.record != "" ? f.record : "None yet", 26); MenuUi.Fact(p, X + 3 * q, y, q, "Your best", Time_(RaceSettings.Best(Slug(e), RaceSettings.Era, RaceSettings.Session == 2)), 26); MenuUi.Fact(p, X + 4 * q, y, q, "Car", CarName(), 26); y += 76;
            p.Text(new Rect(X, y, Mathf.Min(lw, 720), 60), tip, HudFont.B500, 17, MenuUi.Text, TextAnchor.UpperLeft);
            float prog = loading != null ? Mathf.Clamp01(loading.progress / 0.9f) : 0.3f;
            p.Fill(new Rect(0, H - 6, W, 6), new Color(1, 1, 1, 0.2f), 0); p.Fill(new Rect(0, H - 6, W * prog, 6), HudLayout.Accent, 0);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
