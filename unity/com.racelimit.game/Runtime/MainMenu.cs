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
            p = ip = new ImguiPainter((f) => f == HudFont.B500 ? barlow500 : f == HudFont.B600 ? barlow600 : f == HudFont.B700 ? barlow700 : f == HudFont.BC700 ? barlowCondensed700 : jetBrainsMono600);
            tracks = TrackRegistry.Load();
            // the calendar's order, then the circuits made with the Track Builder
            System.Array.Sort(tracks.tracks, (a, b) => { int c = GameData.CircuitOrder(a.kind == "Track Builder" ? "" : a.slug).CompareTo(GameData.CircuitOrder(b.kind == "Track Builder" ? "" : b.slug)); return c != 0 ? c : string.CompareOrdinal(a.name, b.name); });
            maps = new HudMap[tracks.tracks.Length];
            for (int i = 0; i < maps.Length; i++) maps[i] = TrackRegistry.MapOf(tracks.tracks[i]);
            string last = RaceSettings.LastTrack;
            for (int i = 0; i < tracks.tracks.Length; i++) if (tracks.tracks[i].scene == last) pick = i;
            if (studioCamera != null) { FitStudio(); }
            Time.timeScale = 1; AudioListener.pause = false;
            var core = RLCore.Get(); core.ApplyGraphics(); core.ApplySound(); core.Music(MusicMood.Menu);
            if (garage != null) garage.Build(RaceSettings.Era, RaceSettings.Team);
        }

        void OnDestroy() { if (studio != null) { if (studioCamera != null) studioCamera.targetTexture = null; studio.Release(); } }
        void OnDisable() { PlayerPrefs.Save(); }

        void Update()
        {
            if (turntable != null) turntable.Rotate(0, (screen == Screen_.Cars ? 12f : 5f) * Time.unscaledDeltaTime, 0, Space.World);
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
            CatchKey();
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

        // ---- the studio: the car, filling the screen behind the menus, to the right of the words (in the middle in the garage) ----
        float side = 1; bool sideSet;
        void FitStudio()
        {
            if (studioCamera == null) return;
            int w = Mathf.Clamp(Screen.width, 640, 2560), h = Mathf.Clamp(Screen.height, 360, 1440);
            if (studio == null || studio.width != w || studio.height != h) { var old = studio; studio = new RenderTexture(w, h, 24) { antiAliasing = RaceSettings.Graphics == 0 ? 2 : 4 }; studioCamera.targetTexture = studio; if (old != null) old.Release(); }
            float want = screen == Screen_.Cars ? 0 : 1; if (!sideSet) { side = want; sideSet = true; } side = Mathf.MoveTowards(side, want, Time.unscaledDeltaTime * 2.2f);
            float k = side * side * (3 - 2 * side), asp = (float)w / h; // (0 in the middle, 1 to the right)
            studioCamera.fieldOfView = 31f; studioCamera.transform.position = new Vector3(-2.1f * k * Mathf.Min(1, asp / 1.6f), 1.3f, -10.4f); studioCamera.transform.rotation = Quaternion.LookRotation(new Vector3(0, -0.075f, 1));
        }
        void Studio(float W, float H, float dim)
        {
            var r = new Rect(0, 0, W, H);
            if (studio != null && ip != null) { if (Event.current.type == EventType.Repaint) GUI.DrawTexture(ip.ToScreen(r), studio, ScaleMode.ScaleAndCrop, false, 0, new Color(dim, dim, dim), 0, 0); }
            else p.Fill(r, HudLayout.Hex(0x0C0E13), 0);
        }

        // ---- shared pieces ----
        const float X = 72; // (the left edge everything lines up on)

        // the name of the screen, and Back
        float Header(float W, string title)
        {
            p.Text(new Rect(X, 34, 700, 64), title, HudFont.BC700, 54, HudLayout.Text, TextAnchor.MiddleLeft);
            if (MenuUi.Button(p, new Rect(W - X - 92, 46, 92, 40), "Back", false)) Back();
            return 122;
        }

        TrackEntry Picked { get { var T = tracks.tracks; return T.Length == 0 ? null : T[Mathf.Clamp(pick, 0, T.Length - 1)]; } }
        static CircuitFact Fact(TrackEntry e) { return e == null || e.kind == "Track Builder" ? null : GameData.Circuit(e.slug); }
        static string Place(TrackEntry e) { var f = Fact(e); return f != null ? f.country : "Made with the Track Builder"; }
        static string Slug(TrackEntry e) { return string.IsNullOrEmpty(e.slug) ? e.scene : e.slug; }
        static string Time_(float t) { return t > 0 ? RaceSession.Fmt(t) : "None yet"; }
        static string CarName() { return GameData.Said(RaceSettings.Team) + ", " + GameData.Era(RaceSettings.Era).label; }
        static string ShortName(TrackEntry e) { var f = Fact(e); return f != null ? f.shortName : e.name; }

        // ---- main menu ----
        void Main(float W, float H)
        {
            Studio(W, H, 1); p.Shade(new Rect(0, 0, Mathf.Min(W, 980), H), new Color(0.02f, 0.02f, 0.025f, 0.94f), 0); p.Shade(new Rect(0, H - 220, W, 220), new Color(0.02f, 0.02f, 0.025f, 0.8f), 3);
            p.Text(new Rect(X, 40, 400, 50), "RaceLimit", HudFont.BC700, 40, HudLayout.Text, TextAnchor.MiddleLeft);
            var e = Picked; bool had = RaceSettings.LastTrack != "" && e != null; float step = 56, n = had ? 7 : 6, y = Mathf.Max(110, H / 2 - n * step / 2 - 10), w = 420;
            string about = "";
            if (had) { if (Pick(X, ref y, w, step, "Carry on", ShortName(e) + ", " + RaceSettings.SessionName(RaceSettings.Session).ToLower() + ", in the " + CarName() + " car.", ref about)) { StartWeekend(); return; } }
            if (Pick(X, ref y, w, step, "Race", "A grid of 10 or 20 cars, from the formation lap to the flag.", ref about)) { RaceSettings.Session = 3; Go(Screen_.Weekend); }
            if (Pick(X, ref y, w, step, "Practice", "The track to yourself, from the grid or on flying laps.", ref about)) { if (RaceSettings.Session > 1) RaceSettings.Session = 0; Go(Screen_.Weekend); }
            if (Pick(X, ref y, w, step, "Time trial", "A full battery every lap. Your best is kept for each circuit and each car.", ref about)) { RaceSettings.Session = 2; Go(Screen_.Weekend); }
            if (Pick(X, ref y, w, step, "Garage", "Six eras of car, from the 1998 V10s to 2026, in ten teams' colours.", ref about)) { carsBack = Screen_.Main; Go(Screen_.Cars); }
            if (Pick(X, ref y, w, step, "Settings", "Assists, mirrors, graphics, sound, and every key.", ref about)) Go(Screen_.Settings);
            if (Pick(X, ref y, w, step, "Quit", "", ref about)) Quit();
            if (about != "") p.Text(new Rect(X, y + 14, 400, 60), about, HudFont.B500, 16, HudLayout.Soft, TextAnchor.UpperLeft);
            // what you last chose, in the corner
            if (e != null)
            {
                float mx = W - X - 150; p.Map(new Rect(mx, H - 40 - 150, 150, 150), maps[Mathf.Clamp(pick, 0, maps.Length - 1)]);
                p.Text(new Rect(mx - 420, H - 112, 400, 34), ShortName(e), HudFont.BC700, 28, HudLayout.Text, TextAnchor.MiddleRight);
                p.Text(new Rect(mx - 420, H - 80, 400, 20), Place(e) + ", " + e.km.ToString("0.000") + " km", HudFont.B600, 14, HudLayout.Soft, TextAnchor.MiddleRight);
                p.Text(new Rect(mx - 420, H - 60, 400, 20), CarName(), HudFont.B600, 14, HudLayout.Soft, TextAnchor.MiddleRight);
            }
            p.Text(new Rect(X, H - 52, 620, 20), "Teams, sponsors and brands are made up. Map data © OpenStreetMap contributors.", HudFont.B500, 12, HudLayout.Muted, TextAnchor.MiddleLeft);
        }
        bool Pick(float x, ref float y, float w, float step, string label, string about, ref string shown)
        {
            bool hov = p.Hover(new Rect(x - 20, y, w + 20, 42 * 1.3f)); if (hov) shown = about;
            bool hit = MenuUi.Item(p, x, y, w, label, 42); y += step; return hit;
        }

        // ---- setting up a session ----
        void Weekend(float W, float H)
        {
            Studio(W, H, 0.8f); { float solid = X + Mathf.Min(620, W * 0.5f) - 40; p.Fill(new Rect(0, 0, solid, H), new Color(0.02f, 0.02f, 0.025f, 0.93f), 0); p.Shade(new Rect(solid, 0, 300, H), new Color(0.02f, 0.02f, 0.025f, 0.93f), 0); } p.Shade(new Rect(W - 520, 0, 520, 420), new Color(0.02f, 0.02f, 0.025f, 0.5f), 2);
            bool race = RaceSettings.Session == 3; var e = Picked; float y = Header(W, race ? "Race" : RaceSettings.Session == 2 ? "Time trial" : "Practice"), w = Mathf.Min(620, W * 0.5f); int c;
            if (e == null) p.Text(new Rect(X, y, w, 90), "No circuits yet. In the Unity editor, use RaceLimit > Build all circuits, or make one with RaceLimit > Track Builder and press Make it playable.", HudFont.B500, 16, HudLayout.Soft, TextAnchor.UpperLeft);
            float rh = MenuUi.RowH;
            if (e == null) y += 90; else { if (MenuUi.Link(p, X, y, w, "Circuit", e.name)) Go(Screen_.Tracks); y += rh; }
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
            c = MenuUi.Row(p, X, y, w, "Assists", new[] { "Lots", "Some", "None" }, RaceSettings.Assists); if (c >= 0) RaceSettings.Assists = c; y += rh;
            c = MenuUi.Row(p, X, y, w, "Gears", new[] { "Automatic", "Manual" }, RaceSettings.AutoGears ? 0 : 1); if (c >= 0) RaceSettings.AutoGears = c == 0; y += rh;
            // what that means, in a sentence or two
            if (H - y > 60) p.Text(new Rect(X, y + 14, w, H - y - 20), About(e), HudFont.B500, 14, HudLayout.Soft, TextAnchor.UpperLeft);
            // the circuit, on the right, over the car
            if (e != null)
            {
                float ms = Mathf.Min(250, H * 0.3f), mx = W - X - ms; p.Map(new Rect(mx, 122, ms, ms), maps[Mathf.Clamp(pick, 0, maps.Length - 1)]);
                float best = RaceSettings.Best(Slug(e), RaceSettings.Era, RaceSettings.Session == 2);
                p.Text(new Rect(mx - 320, 128, 300, 44), ShortName(e), HudFont.BC700, 36, HudLayout.Text, TextAnchor.MiddleRight);
                p.Text(new Rect(mx - 320, 172, 300, 20), e.km.ToString("0.000") + " km, " + e.corners + " corners", HudFont.B600, 15, HudLayout.Soft, TextAnchor.MiddleRight);
                p.Text(new Rect(mx - 320, 194, 300, 20), best > 0 ? "Your best with this car: " + RaceSession.Fmt(best) : "No lap with this car yet", HudFont.B600, 15, best > 0 ? HudLayout.Text : HudLayout.Soft, TextAnchor.MiddleRight);
            }
            if (MenuUi.Button(p, new Rect(W - X - 240, H - 40 - 60, 240, 60), "Start", true, e != null)) StartWeekend();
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
            float y = Header(W, "Circuits"), bottom = H - 40; pick = Mathf.Clamp(pick, 0, T.Length - 1);
            float dw = Mathf.Clamp(W * 0.36f, 380, 560), lw = W - 2 * X - dw - 56, rh = 30;
            int fit = Mathf.Max(4, Mathf.FloorToInt((bottom - y) / rh)), cols = T.Length <= fit ? 1 : lw > 560 ? 2 : 1;
            if (cols == 2) fit = Mathf.Min(fit, Mathf.Max(8, (T.Length + 1) / 2)); bool paged = fit * cols < T.Length; if (paged) fit -= 2;
            perPage = fit * cols; int pages = (T.Length + perPage - 1) / perPage; page = Mathf.Clamp(page, 0, pages - 1);
            if (cols == 2 && !paged) rh = Mathf.Min(44, (bottom - y) / fit);
            float cw = (lw - (cols - 1) * 36) / cols;
            for (int k = 0; k < perPage; k++)
            {
                int i = page * perPage + k; if (i >= T.Length) break; float x = X + (k / fit) * (cw + 36), ry = y + (k % fit) * rh; var r = new Rect(x, ry, cw, rh); var f = Fact(T[i]); bool on = i == pick, hov = p.Hover(r);
                if (on) p.Fill(r, MenuUi.On, 0); else if (hov) p.Fill(r, new Color(1, 1, 1, 0.1f), 0);
                if (!on) p.Fill(new Rect(x, ry + rh - 1, cw, 1), MenuUi.Line, 0);
                Color a = on ? MenuUi.Dark : HudLayout.Text, b = on ? HudLayout.Hex(0x4A4945) : HudLayout.Soft;
                HudLayout.Num(p, new Rect(x + 8, ry, 24, rh), (i + 1).ToString(), 16, b, TextAnchor.MiddleRight);
                p.Text(new Rect(x + 46, ry, cw * 0.5f, rh), f != null ? f.shortName : T[i].name, HudFont.BC700, 20, a, TextAnchor.MiddleLeft);
                p.Text(new Rect(x + cw * 0.52f, ry, cw * 0.32f, rh), f != null ? f.country + (f.night && cw > 340 ? ", night" : "") : "Track Builder", HudFont.B500, 14, b, TextAnchor.MiddleLeft);
                HudLayout.Num(p, new Rect(x, ry, cw - 10, rh), T[i].km.ToString("0.000"), 16, b, TextAnchor.MiddleRight);
                if (p.Hit(r)) { if (on) { Choose(); return; } pick = i; }
            }
            if (paged)
            {
                float py = y + fit * rh + 14;
                if (MenuUi.Option(p, new Rect(X, py, 90, 28), "Earlier", false, page > 0)) page--;
                p.Text(new Rect(X + 96, py, 120, 28), (page + 1) + " of " + pages, HudFont.B600, 14, HudLayout.Soft, TextAnchor.MiddleCenter);
                if (MenuUi.Option(p, new Rect(X + 222, py, 76, 28), "Later", false, page < pages - 1)) page++;
            }
            // the chosen one
            var e = T[pick]; var fe = Fact(e); float dx = W - X - dw, sy = y;
            p.Text(new Rect(dx, sy, dw, 44), e.name, HudFont.BC700, p.Width(e.name, HudFont.BC700, 36) > dw ? 27 : 36, HudLayout.Text, TextAnchor.MiddleLeft); sy += 44;
            p.Text(new Rect(dx, sy, dw, 22), Place(e) + (fe != null && fe.street ? ", street circuit" : ""), HudFont.B600, 15, HudLayout.Soft, TextAnchor.MiddleLeft); sy += 32;
            float facts = 3 * 62 + 52 + 74, ms = Mathf.Clamp(bottom - sy - facts, 120, dw); p.Map(new Rect(dx, sy, ms, ms), maps[pick]); sy = bottom - facts + 8;
            int bestEra; float best = RaceSettings.BestAny(Slug(e), out bestEra); float hw = dw / 2;
            MenuUi.Fact(p, dx, sy, hw, "Lap", e.km.ToString("0.000") + " km"); MenuUi.Fact(p, dx + hw, sy, hw, "Corners", e.corners.ToString()); sy += 62;
            MenuUi.Fact(p, dx, sy, hw, "Race", (fe != null ? fe.raceLaps : Mathf.CeilToInt(305f / Mathf.Max(1, e.km))) + " laps"); MenuUi.Fact(p, dx + hw, sy, hw, "Highest to lowest", Mathf.RoundToInt(e.climb) + " m"); sy += 62;
            MenuUi.Fact(p, dx, sy, hw, "Lap record" + (fe != null && fe.record != "" ? ", " + fe.recordYear : ""), fe != null && fe.record != "" ? fe.record : "None yet"); MenuUi.Fact(p, dx + hw, sy, hw, "Your best" + (best > 0 ? ", " + GameData.Era(bestEra).label : ""), Time_(best)); sy += 62;
            int c = MenuUi.Row(p, dx, sy, dw, "Time of day", new[] { "As it is", "Day", "Night" }, RaceSettings.TimeOfDay); if (c >= 0) RaceSettings.TimeOfDay = c;
            if (MenuUi.Button(p, new Rect(dx, bottom - 56, dw, 56), "Choose " + (fe != null ? fe.shortName : e.name), true)) Choose();
        }
        void Choose() { var e = Picked; if (e != null) RaceSettings.LastTrack = e.scene; PlayerPrefs.Save(); Go(Screen_.Weekend); }

        // ---- garage: the car's era and the team ----
        void Cars(float W, float H)
        {
            Studio(W, H, 1); p.Shade(new Rect(0, 0, 480, H), new Color(0.02f, 0.02f, 0.025f, 0.92f), 0); p.Shade(new Rect(W - 480, 0, 480, H), new Color(0.02f, 0.02f, 0.025f, 0.92f), 1); p.Shade(new Rect(0, H - 260, W, 260), new Color(0.02f, 0.02f, 0.025f, 0.9f), 3);
            float y = Header(W, "Garage"); int eraNow = RaceSettings.Era; string teamNow = RaceSettings.Team; bool changed = false;
            float iy = y + 10, rh = Mathf.Clamp((H - 220 - iy) / 6, 44, 60);
            foreach (var q in GameData.Eras)
            {
                bool on = q.year == eraNow; var r = new Rect(X - 12, iy, 262, rh); bool hov = p.Hover(r);
                if (on) p.Fill(r, MenuUi.On, 0); else if (hov) p.Fill(r, new Color(1, 1, 1, 0.1f), 0);
                p.Text(new Rect(X, iy + rh / 2 - 23, 240, 28), q.label, HudFont.BC700, 24, on ? MenuUi.Dark : HudLayout.Text, TextAnchor.MiddleLeft);
                p.Text(new Rect(X, iy + rh / 2 + 3, 246, 18), q.engine.Replace(", 350 kW battery", ""), HudFont.B500, 13, on ? HudLayout.Hex(0x4A4945) : HudLayout.Soft, TextAnchor.MiddleLeft);
                if (p.Hit(r) && !on) { RaceSettings.Era = q.year; changed = true; }
                iy += rh;
            }
            float th = Mathf.Clamp((H - 220 - y - 10) / GameData.Teams.Length, 30, 40), tw = 236, tx = W - X - tw; iy = y + 10;
            foreach (var t in GameData.Teams)
            {
                bool on = t.name == teamNow; var r = new Rect(tx, iy, tw, th); bool hov = p.Hover(r);
                if (on) p.Fill(r, MenuUi.On, 0); else if (hov) p.Fill(r, new Color(1, 1, 1, 0.1f), 0);
                p.Fill(new Rect(tx + 12, iy + 7, 22, th - 14), t.body, 0); p.Fill(new Rect(tx + 34, iy + 7, 9, th - 14), t.accent, 0); p.Fill(new Rect(tx + 43, iy + 7, 5, th - 14), t.stripe, 0);
                p.Text(new Rect(tx + 60, iy, 150, th), GameData.Said(t.name), HudFont.BC700, 21, on ? MenuUi.Dark : HudLayout.Text, TextAnchor.MiddleLeft);
                HudLayout.Num(p, new Rect(tx, iy, tw - 12, th), t.number, 17, on ? HudLayout.Hex(0x4A4945) : HudLayout.Soft, TextAnchor.MiddleRight);
                if (p.Hit(r) && !on) { RaceSettings.Team = t.name; changed = true; }
                iy += th;
            }
            if (changed) { PlayerPrefs.Save(); if (garage != null) garage.Build(RaceSettings.Era, RaceSettings.Team); }
            var era = GameData.Era(RaceSettings.Era); var team = GameData.Team(RaceSettings.Team); float by = H - 158;
            p.Text(new Rect(X, by, 380, 50), era.about, HudFont.B500, 14, HudLayout.Soft, TextAnchor.UpperLeft);
            p.Text(new Rect(X, by + 62, 380, 44), team.about, HudFont.B500, 14, HudLayout.Soft, TextAnchor.UpperLeft);
            string[,] fs = { { "Weight", Mathf.RoundToInt(era.mass) + " kg" }, { "Power", Mathf.RoundToInt((era.power + era.ers) / 745.7f) + " hp" }, { "Top speed", era.top }, { "0 to 100 km/h", era.zeroTo100 }, { "Battery", era.battery ? "Yes" : "None" } };
            float fx = X + 430, fw = Mathf.Max(118, (W - X - 250 - fx) / 5); for (int i = 0; i < 5; i++) if (fx + fw * (i + 1) < W - X - 230) MenuUi.Fact(p, fx + i * fw, by, fw, fs[i, 0], fs[i, 1], 28);
            if (MenuUi.Button(p, new Rect(W - X - 236, H - 40 - 56, 236, 56), carsBack == Screen_.Weekend ? "Use this car" : "Done", true)) { PlayerPrefs.Save(); Go(carsBack); }
        }

        // ---- settings ----
        static readonly string[] Tabs = { "Driving", "Graphics", "Sound", "Controls" };
        void Settings(float W, float H)
        {
            float y = Header(W, "Settings"), x = X + 230, w = Mathf.Min(760, W - x - X), rh = MenuUi.RowH; int c;
            for (int i = 0; i < Tabs.Length; i++) if (MenuUi.Item(p, X, y + i * 44, 170, Tabs[i], 28, tab == i)) { tab = i; bindAction = -1; }
            if (tab == 0)
            {
                c = MenuUi.Row(p, x, y, w, "Assists", new[] { "Lots", "Some", "None" }, RaceSettings.Assists); if (c >= 0) RaceSettings.Assists = c; y += rh;
                Note(x, ref y, w, RaceSettings.Assists == 0 ? "ABS, traction control and help keeping the car straight." : RaceSettings.Assists == 1 ? "ABS and traction control." : "Nothing: the wheels can lock and spin.");
                c = MenuUi.Row(p, x, y, w, "Gears", new[] { "Automatic", "Manual" }, RaceSettings.AutoGears ? 0 : 1); if (c >= 0) RaceSettings.AutoGears = c == 0; y += rh;
                Note(x, ref y, w, "Manual: " + RLKeys.Names(RLAction.GearUp) + " up, " + RLKeys.Names(RLAction.GearDown) + " down.");
                c = MenuUi.Row(p, x, y, w, "Mirrors", RaceSettings.MirrorNames, RaceSettings.Mirrors); if (c >= 0) RaceSettings.Mirrors = c; y += rh;
                Note(x, ref y, w, "Car and screen adds a rear view at the top of the screen, in every camera." + (RaceSettings.Graphics == 0 ? " Off while graphics are on Low." : ""));
                c = MenuUi.Row(p, x, y, w, "Display size", new[] { "Normal", "Large", "Extra large" }, RaceSettings.HudSize); if (c >= 0) RaceSettings.HudSize = c; y += rh;
                c = MenuUi.Row(p, x, y, w, "Display", new[] { "Full", "Simple" }, RaceSettings.FullHud ? 0 : 1); if (c >= 0) RaceSettings.FullHud = c == 0; y += rh;
                Note(x, ref y, w, RLKeys.Names(RLAction.Info) + " switches between full and simple while you drive.");
            }
            else if (tab == 1)
            {
                c = MenuUi.Row(p, x, y, w, "Quality", RaceSettings.GraphicsNames, RaceSettings.Graphics); if (c >= 0) { RaceSettings.Graphics = c; RLCore.Get().ApplyGraphics(); } y += rh;
                Note(x, ref y, w, RaceSettings.GraphicsAbout[Mathf.Clamp(RaceSettings.Graphics, 0, 2)]);
                c = MenuUi.Row(p, x, y, w, "Drawn at", RaceSettings.RenderScaleNames, RaceSettings.RenderScale); if (c >= 0) { RaceSettings.RenderScale = c; RLCore.Get().ApplyGraphics(); } y += rh;
                Note(x, ref y, w, "A share of your screen's resolution: lower is smoother, higher is sharper.");
                c = MenuUi.Row(p, x, y, w, "Frame rate", new[] { "Match the screen", "As fast as it can" }, RaceSettings.VSync ? 0 : 1); if (c >= 0) { RaceSettings.VSync = c == 0; RLCore.Get().ApplyGraphics(); } y += rh;
                c = MenuUi.Row(p, x, y, w, "Motion blur", OffOn, RaceSettings.MotionBlur ? 1 : 0); if (c >= 0) { RaceSettings.MotionBlur = c == 1; RLCore.Get().ApplyGraphics(); } y += rh;
                Note(x, ref y, w, "Only with quality on High.");
                c = MenuUi.Row(p, x, y, w, "Show frames per second", OffOn, RaceSettings.ShowFps ? 1 : 0); if (c >= 0) RaceSettings.ShowFps = c == 1; y += rh;
            }
            else if (tab == 2)
            {
                var core = RLCore.Get();
                int v = MenuUi.Level(p, x, y, w, "Everything", RaceSettings.SoundVolume); if (v != RaceSettings.SoundVolume) { RaceSettings.SoundVolume = v; core.ApplySound(); } y += rh;
                v = MenuUi.Level(p, x, y, w, "Music", RaceSettings.MusicVolume); if (v != RaceSettings.MusicVolume) RaceSettings.MusicVolume = v; y += rh;
                Note(x, ref y, w, "There's no music while you drive.");
                p.Text(new Rect(x, y + 10, w, 130), core.HasMusic ? core.MusicCount + " music files found."
                    : "No music files yet. Export the pieces from MuseScore (File > Export > MP3 or OGG) into the project's Assets/RaceLimit/Resources/RL_Music folder. The game finds each one by its name: Main Theme, Full Throttle, Dusk, Garage, Loading, Formation, Pause, Replay, Podium, Win Sting, Pole Position, Race Finish, Retired.",
                    HudFont.B500, 14, HudLayout.Soft, TextAnchor.UpperLeft);
            }
            else Controls(new Rect(x, y, W - X - x, H - y - 40));
        }
        void Note(float x, ref float y, float w, string s) { p.Text(new Rect(x, y + 4, w, 20), s, HudFont.B500, 14, HudLayout.Muted, TextAnchor.MiddleLeft); y += 36; }

        void Controls(Rect a)
        {
            float x = a.x, sy = a.y, kw = 122, colL = Mathf.Min(600, a.width * 0.6f);
            MenuUi.Label(p, x, sy, 260, "Click a key to change it"); MenuUi.Label(p, x + colL - 2 * kw, sy, kw, "Key"); MenuUi.Label(p, x + colL - kw, sy, kw, "Second key"); sy += 24;
            float rh = Mathf.Clamp((a.yMax - sy) / RLKeys.Count, 24, 36);
            for (int i = 0; i < RLKeys.Count; i++)
            {
                p.Text(new Rect(x, sy, colL - 2 * kw - 16, rh), RLKeys.Labels[i], HudFont.B600, 15, HudLayout.Text, TextAnchor.MiddleLeft); p.Fill(new Rect(x, sy + rh - 1, colL, 1), MenuUi.Line, 0);
                for (int s = 0; s < 2; s++)
                {
                    var r = new Rect(x + colL - (2 - s) * kw, sy + 2, kw - 6, rh - 5); bool waiting = bindAction == i && bindSlot == s;
                    if (MenuUi.Option(p, r, waiting ? "Press a key" : RLKeys.Name(RLKeys.Get((RLAction)i, s)), waiting)) { bindAction = i; bindSlot = s; }
                }
                sy += rh;
            }
            float rx = x + colL + 48, rw = a.xMax - rx; sy = a.y; if (rw < 180) return;
            p.Text(new Rect(rx, sy, rw, 100), "Esc cancels, Backspace clears. A key does one thing: giving it to a new action takes it off the old one.", HudFont.B500, 14, HudLayout.Soft, TextAnchor.UpperLeft); sy += 92;
            if (MenuUi.Button(p, new Rect(rx, sy, Mathf.Min(rw, 210), 40), "Usual keys", false)) { RLKeys.ResetAll(); bindAction = -1; }
            sy += 66; MenuUi.Label(p, rx, sy, rw, "With a controller"); sy += 24;
            string[,] pad = { { "Right trigger", "Throttle" }, { "Left trigger", "Brake, reverse" }, { "Left stick", "Steer" }, { "Bumpers", "Gears" }, { "A", "Overtake" }, { "X", "Clutch" }, { "Y", "Camera" }, { "D-pad", "Brake bias" }, { "Back", "Back on the track" }, { "Start", "Pause" } };
            for (int i = 0; i < pad.GetLength(0) && sy + 24 < a.yMax; i++)
            {
                p.Text(new Rect(rx, sy, 110, 24), pad[i, 0], HudFont.B600, 14, HudLayout.Text, TextAnchor.MiddleLeft); p.Text(new Rect(rx + 112, sy, rw - 112, 24), pad[i, 1], HudFont.B500, 14, HudLayout.Soft, TextAnchor.MiddleLeft); sy += 26;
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
            float ms = Mathf.Min(H - 200, W * 0.42f); p.Map(new Rect(W - X - ms, (H - ms) / 2 - 20, ms, ms), loadingMap ?? maps[Mathf.Clamp(pick, 0, maps.Length - 1)]);
            float lw = W - 3 * X - ms, y = Mathf.Max(60, H / 2 - 210);
            p.Text(new Rect(X, y, lw, 24), RaceSettings.SessionName(RaceSettings.Session) + (RLDayNight.IsNight(Slug(e), RaceSettings.TimeOfDay) ? ", at night" : ""), HudFont.B600, 17, HudLayout.Soft, TextAnchor.MiddleLeft); y += 24;
            p.Text(new Rect(X, y, lw, 100), ShortName(e), HudFont.BC700, 88, HudLayout.Text, TextAnchor.MiddleLeft); y += 100;
            p.Text(new Rect(X, y, lw, 24), e.name + ", " + Place(e), HudFont.B600, 17, HudLayout.Soft, TextAnchor.MiddleLeft); y += 52;
            float q = Mathf.Min(170, lw / 3);
            MenuUi.Fact(p, X, y, q, "Lap", e.km.ToString("0.000") + " km"); MenuUi.Fact(p, X + q, y, q, "Corners", e.corners.ToString()); MenuUi.Fact(p, X + 2 * q, y, q, "Lap record", f != null && f.record != "" ? f.record : "None yet"); y += 66;
            MenuUi.Fact(p, X, y, 2 * q, "Car", CarName()); MenuUi.Fact(p, X + 2 * q, y, q, "Your best", Time_(RaceSettings.Best(Slug(e), RaceSettings.Era, RaceSettings.Session == 2))); y += 84;
            p.Text(new Rect(X, y, Mathf.Min(lw, 560), 60), tip, HudFont.B500, 17, HudLayout.Text, TextAnchor.UpperLeft);
            float prog = loading != null ? Mathf.Clamp01(loading.progress / 0.9f) : 0.3f;
            p.Fill(new Rect(0, H - 8, W, 8), new Color(1, 1, 1, 0.12f), 0); p.Fill(new Rect(0, H - 8, W * prog, 8), HudLayout.Text, 0);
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
