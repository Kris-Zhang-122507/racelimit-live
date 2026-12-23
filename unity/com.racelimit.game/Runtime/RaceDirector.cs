using UnityEngine;
using System.Collections.Generic;

namespace RaceLimit
{
    // A race, as you see it: puts everyone on the grid, runs RaceLogic (the rules, race control and the other drivers)
    // each physics step with where the player is, moves the other cars and the safety car to where it says, and draws
    // the lights, the flags, the running order and the results. RaceSession adds one of these when the session is a race.
    //
    // Settings → race rules: formation lap, flags and safety car, damage, clutch start (all saved).
    // Flags are solid colours and nothing flashes, the safety car's light bar included.
    public class RaceDirector : MonoBehaviour
    {
        public static RaceDirector Active;
        public enum Phase { Grid, Formation, Lights, Racing, Finished }
        public Phase phase { get { return logic == null ? Phase.Grid : (Phase)(int)logic.phase; } }
        public int laps { get { return logic != null ? logic.laps : 0; } }
        public int playerPos = 1, fieldSize = 1;
        [System.NonSerialized] public RaceLogic logic;

        RaceSession session; TrackInfo track; RaceCar player; RaceHud hud; ImguiPainter painter;
        readonly List<AiCar> cars = new List<AiCar>(); AiCar sc; Renderer[] scLights; bool scLit;
        string outWhy = ""; bool jumpChecked, launched, clutchWas, clutchAtGo; float finishedAt = -1, clutchMsgT, lastHitMsg = -99;
        float[] boxPd; Vector3[] boxPos; float lastTowerSort;

        static readonly string[] Drivers = { "KAI", "ROS", "VEL", "MAR", "KES", "TRE", "NOV", "AST", "AXI", "OMR", "HAL", "CYO", "VOR", "TEX", "ORB", "ITA", "MER", "IDA", "BRA", "VOX" };

        public void Setup(RaceSession s)
        {
            Active = this; session = s; track = s.track; player = s.car; hud = FindAnyObjectByType<RaceHud>();
            var d = track.data; int N = track.N; float L = track.length;
            var fact = GameData.Circuit(d.slug);
            var garage = player.GetComponent<CarGarage>(); int era = garage != null && garage.era != 0 ? garage.era : RaceSettings.Era;
            var e = GameData.Era(era);
            var g = logic = new RaceLogic
            {
                L = L, N = N, half = d.half, laps = RaceSettings.LapsFor(RaceSettings.RaceLaps, fact != null ? fact.raceLaps : 20), level = Mathf.Clamp(RaceSettings.AiLevel, 0, 3),
                formation = RaceSettings.FormationLap, safetyCars = RaceSettings.SafetyCar, damage = RaceSettings.Damage > 0, damageFull = RaceSettings.Damage == 2, rnd = new System.Random(System.Environment.TickCount),
            };
            BuildLine(g);
            g.wallL = d.wallL != null && d.wallL.Length == N ? d.wallL : Fill(N, d.half + 8f); g.wallR = d.wallR != null && d.wallR.Length == N ? d.wallR : Fill(N, d.half + 8f);
            // how this era's car compares with the 2026 one the line's speeds were worked out for
            g.cf = Mathf.Sqrt(e.grip * (0.4f + 0.6f * e.downforce * 800f / e.mass));
            g.accP = e.power + e.ers * 0.75f; g.accMass = e.mass; g.accGrip = e.grip; g.dragK = 0.000966f * e.drag * 800f / e.mass * (e.activeAero ? 1f : 1.12f);
            Corners(g);
            PitLane(g);
            g.say = (t, secs) => session.Say(t, secs);
            g.onGridReady = GridReady; g.onLightsOut = LightsOut; g.onPlayerFinished = PlayerFinished;

            // the field: two cars for each team (the player has one of their own team's), quicker teams towards the front, with some luck
            int want = RaceSettings.GridSize == 0 ? 10 : 20;
            int myTeam = GameData.TeamIndex(RaceSettings.Team);
            var seats = new List<int>();
            if (want == 20) { for (int t = 0; t < GameData.Teams.Length; t++) { seats.Add(t); if (t != myTeam) seats.Add(t); } }
            else { for (int t = 0; t < GameData.Teams.Length && seats.Count < want - 1; t++) if (t != myTeam) seats.Add(t); }
            var entries = new List<KeyValuePair<float, int>>();
            for (int k = 0; k < seats.Count; k++) entries.Add(new KeyValuePair<float, int>(seats[k] * 0.0028f + (float)g.rnd.NextDouble() * 0.012f, k));
            entries.Sort((a, b) => a.Key.CompareTo(b.Key));
            int total = seats.Count + 1;
            int playerSlot = RaceSettings.GridStart == 0 ? 0 : RaceSettings.GridStart == 1 ? total / 2 : total - 1;
            float level = RaceLogic.LevelSkill(g.level);
            GameObject[] models = garage != null ? garage.eraModels : new GameObject[0]; int[] years = garage != null ? garage.eraYears : new int[0];
            // the engine sound the other cars share
            var spec = RLEngine.For(era); float loopRpm = 10500f * player.rpmShown; AudioClip loop = null;
            try { loop = RLEngine.MakeLoop(spec, loopRpm, 0.9f, AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000); } catch (System.Exception ex) { Debug.LogWarning("RaceLimit: engine loop: " + ex.Message); }
            var used = new Dictionary<int, int>(); int slot = 0;
            var bySlot = new RaceLogic.Car[total];
            foreach (var en in entries)
            {
                if (slot == playerSlot) slot++;
                int t = seats[en.Value]; int nth; used.TryGetValue(t, out nth); used[t] = nth + 1;
                var go = new GameObject("AI " + GameData.Teams[t].name + " " + (nth + 1));
                var ai = go.AddComponent<AiCar>();
                string code = Drivers[(t * 2 + (t == myTeam ? 1 : nth)) % Drivers.Length];
                ai.Setup(models, years, garage != null && garage.eraMine != null ? garage.eraMine : new bool[0], era, GameData.Teams[t], code, player.gameObject.layer);
                var rc = new RaceLogic.Car { code = code, team = GameData.Teams[t].name, teamIdx = t };
                rc.skill = level * (1f - en.Key) * (0.997f + (float)g.rnd.NextDouble() * 0.006f);
                rc.launchDelay = 0.16f + (float)g.rnd.NextDouble() * (0.5f - g.level * 0.07f);
                ai.rc = rc; ai.Sound(loop, loopRpm, player.gearTops, player.rpmShown);
                if (RaceSettings.Graphics == 0) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cars.Add(ai); bySlot[slot] = rc; slot++;
            }
            g.player = new RaceLogic.Car { code = "YOU", team = RaceSettings.Team, teamIdx = myTeam, isPlayer = true };
            bySlot[playerSlot] = g.player;
            g.cars.AddRange(bySlot);
            foreach (var c in g.cars) if (!c.isPlayer) c.compound = g.StartCompound(c);
            g.Begin();
            foreach (var ai in cars) ai.Place(track, 0);
            g.goDelay = 0.7f + (float)g.rnd.NextDouble() * 1.8f;
            // the player: on the grid, with the same tyres as the cars around them; hits counted as damage
            player.Teleport(SlotPose(g.player));
            player.FitTyres(g.StartCompound(g.player)); player.damageMode = RaceSettings.Damage; player.Repair(); player.onHit = Hit;
            player.holdForLaunch = true;
            // the safety car (hidden until it's needed)
            var scGo = new GameObject("Safety car"); sc = scGo.AddComponent<AiCar>(); sc.SetupSafetyCar(Resources.Load<GameObject>("RL_SafetyCar"), player.gameObject.layer); sc.rc = g.sc; sc.Sound(loop, loopRpm * 0.7f, player.gearTops, player.rpmShown * 0.55f); scGo.SetActive(false);
            var lights = new List<Renderer>(); foreach (var r in scGo.GetComponentsInChildren<Renderer>(true)) if (r.name.Contains("LightBar") || (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("rl_sc_light") && !r.sharedMaterial.name.Contains("green"))) lights.Add(r); scLights = lights.ToArray();
            session.Say("Race · " + g.laps + " laps · you start P" + (playerSlot + 1) + " of " + total + " · on " + RaceCar.CompoundNames[player.compound].ToLower() + "s", 4f);
            if (RaceSettings.ClutchStart) clutchMsgT = 0;
        }

        static float[] Fill(int n, float v) { var a = new float[n]; for (int i = 0; i < n; i++) a[i] = v; return a; }
        Pose SlotPose(RaceLogic.Car c) { float L = track.length; return track.PoseAt(Mathf.RoundToInt(c.slotS / L * track.N), c.slotLat, 0.45f); }
        void OnDestroy() { if (Active == this) Active = null; }

        // the racing line and its speeds: from the circuit's data, or (circuits from the Track Builder) worked out from its bends
        void BuildLine(RaceLogic g)
        {
            var d = track.data; int N = track.N; float L = track.length;
            if (d.line != null && d.vline != null && d.line.Length == N && d.vline.Length == N) { g.line = d.line; g.vline = d.vline; return; }
            var line = new float[N]; var vline = new float[N]; float ds = L / N;
            for (int i = 0; i < N; i++)
            {
                Vector3 a = track.forward[track.Wrap(i - 6)], b = track.forward[track.Wrap(i + 6)];
                float k = Mathf.Deg2Rad * Vector3.Angle(a, b) / (12f * ds);
                vline[i] = Mathf.Min(92f, Mathf.Sqrt(30f / Mathf.Max(k, 0.0035f)));
            }
            for (int pass = 0; pass < 2; pass++)
            {
                for (int n = 2 * N; n >= 0; n--) { int i = n % N, j = (i + 1) % N; vline[i] = Mathf.Min(vline[i], Mathf.Sqrt(vline[j] * vline[j] + 2 * 36f * ds)); }
                for (int n = 0; n < 2 * N; n++) { int i = n % N, j = (i + 1) % N; vline[j] = Mathf.Min(vline[j], Mathf.Sqrt(vline[i] * vline[i] + 2 * 9f * ds)); }
            }
            g.line = line; g.vline = vline;
        }
        // the corners (where mistakes happen): the circuit's own list, or the slow points of the line
        void Corners(RaceLogic g)
        {
            var list = new List<float>(); var d = track.data;
            if (d.corners != null) foreach (var c in d.corners) if (c.i >= 0 && c.i < track.N) list.Add(track.dist[c.i]);
            if (list.Count == 0) for (int i = 0; i < track.N; i += 5) { float v = g.vline[i]; if (v < 60f && v <= g.vline[track.Wrap(i - 25)] && v <= g.vline[track.Wrap(i + 25)]) { list.Add(track.dist[i]); i += 60; } }
            list.Sort(); g.cornerS = list.ToArray();
        }
        // the pit lane in the logic's terms: where it leaves and rejoins the track, its length, the limiter, each team's box
        void PitLane(RaceLogic g)
        {
            var d = track.data;
            if (!d.hasPit || track.pit == null || track.pit.Length < 4 || d.pitDist == null || d.pitDist.Length != track.pit.Length) return;
            int m = track.pit.Length, ie = track.Nearest(track.pit[0]), ix = track.Nearest(track.pit[m - 1]);
            g.hasPit = true; g.pitEntryS = track.dist[ie]; g.pitExitS = track.dist[ix]; g.pitLen = d.pitDist[m - 1];
            g.pitSpan = ((g.pitExitS - g.pitEntryS) % g.L + g.L) % g.L;
            g.limFrom = d.pitLimitFrom; g.limTo = d.pitLimitTo;
            int k = m / 8, j = track.Nearest(track.pit[k]); g.pitSide = track.Lateral(track.pit[k], j) > 0 ? 1 : -1;
            if (track.boxes != null && track.boxes.Length > 0)
            {
                boxPos = track.boxes; boxPd = new float[boxPos.Length];
                for (int b = 0; b < boxPos.Length; b++) { int best = 0; float bd = float.MaxValue; for (int q = 0; q < m; q++) { float dd = (track.pit[q] - boxPos[b]).sqrMagnitude; if (dd < bd) { bd = dd; best = q; } } boxPd[b] = d.pitDist[best]; }
                g.boxPd = boxPd;
            }
        }
        // a point along the pit lane, and the way it runs there
        float pitSlope;
        void PitPose(float pd, out Vector3 p, out Vector3 fwd)
        {
            var dist = track.data.pitDist; int m = track.pit.Length;
            int lo = 0, hi = m - 1; while (hi - lo > 1) { int mid = (lo + hi) / 2; if (dist[mid] <= pd) lo = mid; else hi = mid; }
            float f = Mathf.Clamp01((pd - dist[lo]) / Mathf.Max(0.01f, dist[hi] - dist[lo]));
            p = Vector3.Lerp(track.pit[lo], track.pit[hi], f); fwd = track.pit[hi] - track.pit[lo]; pitSlope = fwd.y / Mathf.Max(0.2f, new Vector2(fwd.x, fwd.z).magnitude); fwd.y = 0; fwd = fwd.sqrMagnitude > 1e-6f ? fwd.normalized : Vector3.forward;
        }

        void FixedUpdate()
        {
            if (track == null || player == null || logic == null) return;
            float dt = Time.fixedDeltaTime, L = track.length; var g = logic; var me = g.player;
            // where the player is
            Vector3 pp = player.transform.position; int pi = session.idx;
            float along = track.Along(pp, pi);
            int lapsDone = Mathf.Max(0, session.lap - 1);
            me.s = session.lap <= 0 ? (along > L / 2 ? along - L : along) : lapsDone * L + along;
            me.lat = track.Lateral(pp, pi); me.v = Vector3.Dot(player.body.linearVelocity, track.forward[pi]);
            me.inPit = session.onPit || session.inStop; me.compound = player.compound; me.wear = player.wear; me.damage = player.damage;
            Clutch();
            // too much damage: out of the race (only with Damage: Full, and it says why)
            if (g.damageFull && player.damage >= 1f && !me.retired && g.phase == RaceLogic.Phase.Racing)
            {
                g.PlayerRetired(); bool big = player.worstHit > 26f; finishedAt = Time.time;
                outWhy = big ? "a " + Mathf.RoundToInt(player.worstHit * 3.6f) + " km/h crash" : "too many heavy hits";
                session.Say("Out of the race: " + outWhy + ". (Damage: Light never puts you out)", 6f);
            }

            g.Step(dt, Time.time);

            // the other cars and the safety car where the logic says
            foreach (var ai in cars)
            {
                var c = ai.rc;
                if (c.retired && c.recovered) { if (ai.gameObject.activeSelf) ai.gameObject.SetActive(false); continue; }
                if (c.inPit) { Vector3 p, f; PitPose(c.pd, out p, out f); float slope = pitSlope; if (boxPos != null && c.boxBlend > 0) { var bp = boxPos[Mathf.Clamp(c.teamIdx, 0, boxPos.Length - 1)]; Vector3 q, qf; PitPose(boxPd[Mathf.Clamp(c.teamIdx, 0, boxPd.Length - 1)], out q, out qf); p += (bp - q) * c.boxBlend; } ai.PlaceAt(p, f, slope, dt); }
                else ai.Place(track, dt);
            }
            if (g.sc.active != sc.gameObject.activeSelf) { sc.gameObject.SetActive(g.sc.active); if (g.sc.active) sc.Place(track, 0); }
            if (g.sc.active) sc.Place(track, dt);
            bool lit = g.control == RaceLogic.Control.SafetyCar;
            if (lit != scLit) { scLit = lit; foreach (var r in scLights) if (r != null) { var m = r.material; Color col = lit ? new Color(1f, 0.69f, 0.13f) : new Color(0.29f, 0.23f, 0.1f); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col); if (m.HasProperty("_Color")) m.SetColor("_Color", col); if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", col); if (lit) { m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * 2f); if (m.HasProperty("emissiveFactor")) m.SetColor("emissiveFactor", col); } else if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black); } }

            if (Time.time - lastTowerSort > 0.2f) { lastTowerSort = Time.time; g.Order(); playerPos = g.PositionOf(me); fieldSize = g.order.Count; }
            if ((g.phase == RaceLogic.Phase.Finished || me.retired) && finishedAt > 0 && Time.time - finishedAt > 3f && session.input != null) session.input.locked = true;
        }

        // ---- the start ----
        // On the grid the car is held and the engine revs freely with the throttle. When the lights go out:
        //  - normally it just goes, if you're on the throttle: the revs decide how well (with lots of help on, always cleanly);
        //  - with Clutch start on, it goes when you let go of the clutch: before the lights go out is a jump start.
        void Clutch()
        {
            var g = logic; if (session.input == null) return;
            bool waiting = g.phase == RaceLogic.Phase.Lights || g.phase == RaceLogic.Phase.Grid, clutchMode = RaceSettings.ClutchStart;
            bool held = session.input.clutch;
            if (g.phase == RaceLogic.Phase.Formation) { player.holdForLaunch = false; clutchWas = held; return; }
            if (g.phase == RaceLogic.Phase.Grid) { player.holdForLaunch = true; clutchWas = held; return; }
            if (launched) { clutchWas = held; return; }
            int q = RaceCar.LaunchQuality(player.rpm); string zone = q < 2 ? "more revs" : q == 3 ? "too many revs" : "revs good";
            if (waiting)
            {
                player.holdForLaunch = true;
                if (clutchMode)
                {
                    if (held && !clutchWas) clutchAtGo = true;
                    if (!held && clutchWas && clutchAtGo) { player.Launch(2); launched = true; if (!jumpChecked) { jumpChecked = true; g.JumpStart(); } } // (let go before the lights went out)
                }
                if (!launched && Time.time - clutchMsgT > 0.25f)
                {
                    clutchMsgT = Time.time; bool revving = session.input.throttle > 0.05f;
                    session.Say(clutchMode ? held ? "Clutch in · " + zone + " · let go when the lights go out" : "Hold " + RLKeys.Names(RLAction.Clutch) + " (clutch) and rev to 9,500–11,500"
                                           : revving ? zone + " · the car goes when the lights go out" : "Hold " + RLKeys.Names(RLAction.Throttle) + " to rev · the car goes when the lights go out", 0.4f);
                }
            }
            else if (g.phase == RaceLogic.Phase.Racing)
            {
                if (clutchMode && (clutchWas || held))
                {
                    if (clutchWas && !held) { player.Launch(q); launched = true; session.Say(q == 2 ? "Good start!" : q == 3 ? "Too many revs: wheelspin" : q == 1 ? "A bit slow away" : "Bogged down", 1.8f); }
                }
                else if (session.input.throttle > 0.2f)
                {
                    if (clutchMode) { player.Launch(0); session.Say("No clutch: bogged down", 1.8f); }
                    else { if (RaceSettings.Assists == 0 || player.rpm < 5500f && g.raceT > 0.6f) q = 2; player.Launch(q); session.Say(q == 2 ? "Good start!" : q == 3 ? "Too many revs: wheelspin" : "Not enough revs: slow away", 1.6f); }
                    launched = true;
                }
            }
            clutchWas = held;
        }

        void GridReady()
        {
            // the formation lap is over: anyone not in their slot is put there; the race's timing starts again from here
            if (!logic.PlayerInSlot()) { player.Teleport(SlotPose(logic.player)); session.Say("Put in your grid slot", 2f); }
            session.ResetForRace(); jumpChecked = false;
            player.holdForLaunch = true; launched = false; clutchAtGo = false;
            RLCore.Get().Music(MusicMood.None);
        }
        void LightsOut() { RLCore.Get().Music(MusicMood.None); }
        void PlayerFinished()
        {
            finishedAt = Time.time; logic.Order(); playerPos = logic.PositionOf(logic.player);
            var core = RLCore.Get(); if (playerPos == 1) core.Sting("win sting"); else core.Sting("race finish");
            session.Say(playerPos == 1 ? "You win!" : "Finished P" + playerPos, 4f);
        }
        void Hit(float dv, bool other)
        {
            if (!logic.damage || logic.phase != RaceLogic.Phase.Racing || Time.time - lastHitMsg < 1.5f) return;
            if (player.wingDamage > 0.15f || player.damage > 0.15f) { lastHitMsg = Time.time; session.Say("Damage · front wing " + Mathf.RoundToInt(player.wingDamage * 100) + "%, car " + Mathf.RoundToInt(Mathf.Min(1f, player.damage) * 100) + "% · a pit stop repairs it", 2.5f); }
        }

        // ---- calls from the rest of the game ----
        public void TrackLimits() { if (logic != null) logic.TrackLimits(); }
        public static void Contact(AiCar ai, float speed) { var d = Active; if (d == null || d.logic == null || ai.rc == null) return; d.logic.Contact(ai.rc, speed, Time.time); }
        public string FlagText(out Color bg, out Color fg) { return FlagText(logic.FlagFor(logic.player, Time.time), out bg, out fg); }

        // ======================================================================================== what's on screen
        static string Gap(float t) { return t < 0 ? "" : "+" + (t < 60 ? t.ToString("0.0") : RaceSession.Fmt(t)); }
        static readonly Color Red = HudLayout.Hex(0xE5252A), Off = HudLayout.Hex(0x23262E), Blue = HudLayout.Hex(0x2F7BFF), Green = HudLayout.Hex(0x2FD27A), Yellow = HudLayout.Hex(0xFFC21A), Amber = HudLayout.Hex(0xFFA51F), Dark = HudLayout.Hex(0x0B0D12);
        static readonly Color[] CompCol = { HudLayout.Hex(0xE5252A), HudLayout.Hex(0xFFC21A), HudLayout.Hex(0xE8EAF0) };
        public static string FlagText(RaceLogic.Flag f, out Color bg, out Color fg)
        {
            fg = Dark; bg = Yellow;
            switch (f)
            {
                case RaceLogic.Flag.Formation: bg = HudLayout.Hex(0xE8EAF0); return "FORMATION LAP · no overtaking";
                case RaceLogic.Flag.Green: bg = Green; return "GREEN · GO";
                case RaceLogic.Flag.Blue: bg = Blue; fg = Color.white; return "BLUE FLAG · let the faster car by";
                case RaceLogic.Flag.Yellow: return "YELLOW · slow down, no overtaking";
                case RaceLogic.Flag.DoubleYellow: return "DOUBLE YELLOW · car on the track, be ready to stop";
                case RaceLogic.Flag.SafetyCar: bg = Amber; return "SAFETY CAR · no overtaking, close up";
                case RaceLogic.Flag.ScIn: bg = Amber; return "SAFETY CAR IN THIS LAP · no overtaking until the line";
                case RaceLogic.Flag.Vsc: bg = Amber; return "VIRTUAL SAFETY CAR · keep your delta positive";
                case RaceLogic.Flag.VscEnding: bg = Amber; return "VSC ENDING · get ready";
                case RaceLogic.Flag.Chequered: bg = HudLayout.Hex(0xE8EAF0); return "CHEQUERED FLAG";
            }
            return null;
        }

        void Update()
        {
            if (finishedAt > 0 && Time.time - finishedAt > 3f && painter != null)
            {
                int dx, dy; bool submit, back; RLKeys.Nav(out dx, out dy, out submit, out back);
                painter.Navigate(dx, dy, submit);
            }
        }

        void OnGUI()
        {
            if (hud == null || track == null || logic == null || session.paused) return;
            if (painter == null) painter = new ImguiPainter((f) => hud.FontFor(f));
            float scale = hud.hudSize * MenuUi.ScreenScale(); painter.scale = scale; painter.Opacity = 1;
            float W = Screen.width / scale, H = Screen.height / scale;
            var p = painter; var g = logic; bool paint = Event.current.type == EventType.Repaint;
            if (paint)
            {
                // the start lights: five, coming on one at a time, all going out together
                if (g.phase == RaceLogic.Phase.Lights || (g.phase == RaceLogic.Phase.Grid && !g.formation && g.phaseT > 1.5f))
                {
                    float lw = 5 * 46 + 22, lx = W / 2 - lw / 2, ly = H * 0.18f + 58;
                    p.Fill(new Rect(lx, ly, lw, 62), new Color(0.04f, 0.05f, 0.07f, 0.92f), 12); p.Border(new Rect(lx, ly, lw, 62), MenuUi.Line, 12, 1);
                    for (int k = 0; k < 5; k++) p.Fill(new Rect(lx + 16 + k * 46, ly + 12, 38, 38), k < g.lightsOn ? Red : Off, 19);
                }
                // position and lap
                {
                    bool racing = g.phase == RaceLogic.Phase.Racing || g.phase == RaceLogic.Phase.Finished;
                    string a = "P" + playerPos, b = " / " + fieldSize, lapTxt = g.player.retired ? "OUT" : racing ? "LAP " + Mathf.Clamp(g.player.lapsDone + 1, 1, g.laps) + " / " + g.laps : g.phase == RaceLogic.Phase.Formation ? "FORMATION LAP" : g.laps + " LAPS";
                    float wa = p.Width(a, HudFont.BC700, 26), wb = p.Width(b, HudFont.B600, 13), wl = p.Width(lapTxt, HudFont.JB600, 13), pw = wa + wb + wl + 54, px = W / 2 - pw / 2, py = 74;
                    p.Fill(new Rect(px, py, pw, 36), new Color(0.07f, 0.085f, 0.115f, 0.9f), 10);
                    p.Text(new Rect(px + 14, py, wa + 2, 36), a, HudFont.BC700, 26, HudLayout.Accent, TextAnchor.MiddleLeft);
                    p.Text(new Rect(px + 16 + wa, py + 3, wb + 2, 33), b, HudFont.B600, 13, HudLayout.Muted, TextAnchor.MiddleLeft);
                    p.Text(new Rect(px + 30 + wa + wb, py, wl + 10, 36), lapTxt, HudFont.JB600, 13, HudLayout.Text, TextAnchor.MiddleLeft);
                    float ty = py + 42;
                    if (g.player.penalty > 0) { string pt = "+" + g.player.penalty.ToString("0") + " s penalty"; float wp = p.Width(pt, HudFont.B600, 12) + 20; p.Fill(new Rect(W / 2 - wp / 2, ty, wp, 22), HudLayout.Hex(0x3A1518, 0.92f), 8); p.Text(new Rect(W / 2 - wp / 2, ty, wp, 22), pt, HudFont.B600, 12, HudLayout.Bad, TextAnchor.MiddleCenter); ty += 26; }
                    if (g.control == RaceLogic.Control.Vsc || g.control == RaceLogic.Control.VscEnding)
                    {
                        string vt = "VSC delta " + (g.vscDelta >= 0 ? "+" : "−") + Mathf.Abs(g.vscDelta).ToString("0.0"); float wv = p.Width(vt, HudFont.JB600, 13) + 22;
                        p.Fill(new Rect(W / 2 - wv / 2, ty, wv, 24), g.vscDelta >= 0 ? HudLayout.Hex(0x14301F, 0.92f) : HudLayout.Hex(0x3A1518, 0.92f), 8); p.Text(new Rect(W / 2 - wv / 2, ty, wv, 24), vt, HudFont.JB600, 13, g.vscDelta >= 0 ? Green : HudLayout.Bad, TextAnchor.MiddleCenter);
                    }
                }
                // the flag: a solid coloured tag
                {
                    Color bg, fg; string t = FlagText(g.FlagFor(g.player, Time.time), out bg, out fg);
                    if (t != null)
                    {
                        float fw = p.Width(t, HudFont.B700, 14) + 34, fy = H * 0.18f + (g.phase == RaceLogic.Phase.Lights ? 130 : 58);
                        p.Fill(new Rect(W / 2 - fw / 2, fy, fw, 30), bg, 8); p.Text(new Rect(W / 2 - fw / 2, fy, fw, 30), t, HudFont.B700, 14, fg, TextAnchor.MiddleCenter);
                    }
                }
                Tower(p, H);
            }
            if (finishedAt > 0 && Time.time - finishedAt > 3f) Results(p, W, H);
        }

        // the running order down the left, under the timing box: position, team colour, driver, tyre, gap (PIT, OUT)
        void Tower(IHudPainter p, float H)
        {
            var g = logic; var order = g.order;
            if (order.Count == 0 || finishedAt > 0 && Time.time - finishedAt > 3f) return;
            float x = 14, y = 250, w = 226, rh = 21, L = track.length;
            int rows = Mathf.Clamp((int)((H - y - 150) / rh), 3, order.Count);
            if (!hud.full) rows = Mathf.Min(rows, 5);
            int first = Mathf.Clamp(playerPos - 1 - rows / 2, 0, Mathf.Max(0, order.Count - rows));
            p.Fill(new Rect(x, y, w, rows * rh + 10), new Color(0.07f, 0.085f, 0.115f, 0.86f), 12);
            bool racing = g.phase == RaceLogic.Phase.Racing || g.phase == RaceLogic.Phase.Finished;
            for (int k = 0; k < rows; k++)
            {
                var r = order[first + k]; float ry = y + 5 + k * rh; bool you = r.isPlayer;
                if (you) p.Fill(new Rect(x + 4, ry, w - 8, rh), new Color(1f, 0.71f, 0.28f, 0.16f), 6);
                p.Text(new Rect(x + 8, ry, 22, rh), (first + k + 1).ToString(), HudFont.JB600, 12, you ? HudLayout.Accent : HudLayout.Muted, TextAnchor.MiddleRight);
                p.Fill(new Rect(x + 36, ry + 4, 4, rh - 8), you ? GameData.Team(RaceSettings.Team).body : GameData.Team(r.team).body, 2);
                p.Text(new Rect(x + 46, ry, 50, rh), r.code, HudFont.B700, 13, you ? HudLayout.Accent : r.retired ? HudLayout.Muted : HudLayout.Text, TextAnchor.MiddleLeft);
                // tyre: a coloured ring with the letter
                p.Fill(new Rect(x + 96, ry + 3, rh - 6, rh - 6), CompCol[Mathf.Clamp(r.compound, 0, 2)], (rh - 6) / 2); p.Fill(new Rect(x + 98, ry + 5, rh - 10, rh - 10), HudLayout.Hex(0x12151C), (rh - 10) / 2);
                p.Text(new Rect(x + 96, ry, rh - 6, rh), "SMH".Substring(Mathf.Clamp(r.compound, 0, 2), 1), HudFont.B700, 9, CompCol[Mathf.Clamp(r.compound, 0, 2)], TextAnchor.MiddleCenter);
                string gtx;
                if (r.retired) gtx = "OUT";
                else if (r.inPit) gtx = "PIT";
                else if (first + k == 0) gtx = racing ? "Leader" : "";
                else
                {
                    var ahead = order[first + k - 1];
                    if ((r.finished || g.player.finished) && ahead.finished) gtx = Gap(g.EstimatedTime(r) - g.EstimatedTime(ahead));
                    else { float dm = ahead.s - r.s, v = Mathf.Max(r.v, 20f); gtx = dm > L ? "+" + (int)(dm / L) + " lap" : racing ? Gap(dm / v) : ""; }
                }
                p.Text(new Rect(x + w - 96, ry, 86, rh), gtx, HudFont.JB600, 11, gtx == "PIT" ? Yellow : HudLayout.Soft, TextAnchor.MiddleRight);
            }
        }

        void Results(ImguiPainter p, float W, float H)
        {
            var g = logic; var order = g.order;
            bool paint = Event.current.type == EventType.Repaint;
            int n = order.Count; float rh = n > 12 ? 24 : 30, pw = Mathf.Min(800, W - 40), ph = 128 + n * rh + 86, x = W / 2 - pw / 2, y = Mathf.Max(10, H / 2 - ph / 2);
            if (paint)
            {
                p.Fill(new Rect(0, 0, W, H), new Color(0.02f, 0.03f, 0.05f, 0.66f), 0);
                MenuUi.Panel(p, new Rect(x, y, pw, ph));
                string head = g.player.retired ? "Out of the race · " + outWhy : playerPos == 1 ? "You win" : "Race result · P" + playerPos + " of " + n;
                p.Text(new Rect(x + 26, y + 18, pw - 52, 40), head, HudFont.BC700, 32, playerPos == 1 && !g.player.retired ? HudLayout.Accent : HudLayout.Text, TextAnchor.MiddleLeft);
                p.Text(new Rect(x + 26, y + 58, pw - 52, 22), track.data.name + " · " + g.laps + " laps" + (g.player.penalty > 0 ? " · your penalties: " + g.player.penalty.ToString("0") + " s" : ""), HudFont.B500, 14, HudLayout.Soft, TextAnchor.MiddleLeft);
                float ty = y + 96; string[] heads = { "Pos", "Driver", "Team", "Time / gap", "Best lap", "Stops", "Pen." }; float[] cx = { 26, 80, 170, pw - 380, pw - 240, pw - 130, pw - 70 };
                for (int h = 0; h < heads.Length; h++) MenuUi.Label(p, x + cx[h], ty, 140, heads[h]);
                ty += 22;
                float t0 = n > 0 ? g.EstimatedTime(order[0]) : 0;
                for (int k = 0; k < n; k++)
                {
                    var r = order[k]; float ry = ty + k * rh; bool you = r.isPlayer;
                    if (you) p.Fill(new Rect(x + 14, ry, pw - 28, rh - 2), new Color(1f, 0.71f, 0.28f, 0.14f), 6);
                    Color tc = you ? HudLayout.Accent : HudLayout.Text;
                    p.Text(new Rect(x + cx[0], ry, 40, rh), r.retired ? "–" : (k + 1).ToString(), HudFont.JB600, 14, tc, TextAnchor.MiddleLeft);
                    p.Fill(new Rect(x + cx[1] - 12, ry + 6, 4, rh - 14), you ? GameData.Team(RaceSettings.Team).body : GameData.Team(r.team).body, 2);
                    p.Text(new Rect(x + cx[1], ry, 80, rh), r.code, HudFont.B700, 14, tc, TextAnchor.MiddleLeft);
                    p.Text(new Rect(x + cx[2], ry, 200, rh), r.team, HudFont.B500, 13, HudLayout.Soft, TextAnchor.MiddleLeft);
                    string tt = r.retired ? "DNF" : k == 0 ? RaceSession.Fmt(g.EstimatedTime(r)) : (order[0].s - r.s > track.length ? "+" + (int)((order[0].s - r.s) / track.length) + " lap" : Gap(g.EstimatedTime(r) - t0));
                    p.Text(new Rect(x + cx[3], ry, 130, rh), tt, HudFont.JB600, 13, r.retired ? HudLayout.Bad : tc, TextAnchor.MiddleLeft);
                    float best = you ? (session.bestTraceLap > 0 ? session.bestTraceLap : -1) : r.bestLap;
                    p.Text(new Rect(x + cx[4], ry, 110, rh), best > 0 ? RaceSession.Fmt(best) : "–", HudFont.JB600, 13, HudLayout.Soft, TextAnchor.MiddleLeft);
                    p.Text(new Rect(x + cx[5], ry, 50, rh), r.stops.ToString(), HudFont.JB600, 13, HudLayout.Soft, TextAnchor.MiddleLeft);
                    p.Text(new Rect(x + cx[6], ry, 60, rh), r.penalty > 0 ? "+" + r.penalty.ToString("0") + " s" : "", HudFont.JB600, 12, HudLayout.Bad, TextAnchor.MiddleLeft);
                }
            }
            float by = y + ph - 68, bw = (pw - 52 - 12) / 2;
            if (MenuUi.Button(p, new Rect(x + 26, by, bw, 48), "Race again", true)) session.Restart();
            if (MenuUi.Button(p, new Rect(x + 26 + bw + 12, by, bw, 48), RaceSettings.MenuAvailable ? "Back to the menu" : "Keep driving", false))
            {
                if (RaceSettings.MenuAvailable) session.ToMenu(); else { finishedAt = -1; if (session.input != null) session.input.locked = false; }
            }
            p.EndNav();
        }

        // the other cars, for the map: where each is and its team colour
        public int MapDots(Vector2[] pos, Color[] col, System.Func<Vector3, Vector2> toMap)
        {
            int n = 0;
            foreach (var ai in cars) { if (n >= pos.Length) break; if (!ai.gameObject.activeInHierarchy) continue; pos[n] = toMap(ai.transform.position); col[n] = ai.colour; n++; }
            if (sc != null && sc.gameObject.activeInHierarchy && n < pos.Length) { pos[n] = toMap(sc.transform.position); col[n] = Amber; n++; }
            return n;
        }
    }
}
