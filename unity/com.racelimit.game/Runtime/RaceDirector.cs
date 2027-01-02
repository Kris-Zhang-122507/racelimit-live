using UnityEngine;
using System.Collections.Generic;

namespace RaceLimit
{
    // A race, as you see it: puts everyone on the grid, runs RaceLogic (the rules, race control and the other drivers)
    // each physics step with where the player is, moves the other cars and the safety car to where it says, and draws
    // the lights, the flags, the running order and the results. RaceSession adds one of these when the session is a race.
    //
    // Settings → race rules: formation lap, flags and safety car, damage, clutch start (all saved).
    // Flags on the screen are solid colours. The safety car's, the medical car's and the marshals' lights flash, as in real life (Settings can make them steady).
    public class RaceDirector : MonoBehaviour
    {
        public static RaceDirector Active;
        public enum Phase { Grid, Formation, Lights, Racing, Finished }
        public Phase phase { get { return logic == null ? Phase.Grid : (Phase)(int)logic.phase; } }
        public int laps { get { return logic != null ? logic.laps : 0; } }
        public int playerPos = 1, fieldSize = 1;
        [System.NonSerialized] public RaceLogic logic; [System.NonSerialized] public RLTeamRadio radio;

        RaceSession session; TrackInfo track; RaceCar player; RaceHud hud; ImguiPainter painter;
        readonly List<AiCar> cars = new List<AiCar>(); AiCar sc, mc;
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
            g.LEN = CarShape.Length(era) + 0.15f; g.WIDE = CarShape.Width(era) + 0.4f;
            BuildLine(g); g.wx = session.weather;
            g.wallL = d.wallL != null && d.wallL.Length == N ? d.wallL : Fill(N, d.half + 8f); g.wallR = d.wallR != null && d.wallR.Length == N ? d.wallR : Fill(N, d.half + 8f);
            // how this era's car compares with the 2026 one the line's speeds were worked out for
            g.cf = Mathf.Sqrt(e.grip * (0.4f + 0.6f * e.downforce * 800f / e.mass));
            g.accP = e.power + e.ers * 0.75f; g.accMass = e.mass; g.accGrip = e.grip; g.dragK = 0.000966f * e.drag * 800f / e.mass * (e.activeAero ? 1f : 1.12f);
            Corners(g);
            PitLane(g);
            g.say = (t, secs) => session.Say(t, secs);
            g.rc = Message; g.onDelayed = () => { player.holdForLaunch = true; RLBroadcast.Begin(track); RLCore.Get().Music(MusicMood.None); }; g.onRolledOff = RolledOff;
            g.onGridReady = GridReady; g.onLightsOut = LightsOut; g.onPlayerFinished = PlayerFinished; g.onSuspended = Suspended; g.onResumed = Resumed; g.onPlayerUnlapped = n => { session.Say(n == 1 ? "You get your lap back" : "You get your laps back", 3f); };
            RLPitLine.Build(transform, g, pd => { Vector3 p, f; PitPose(pd, out p, out f); return new Pose(p, Quaternion.LookRotation(f, Vector3.up)); }, c => { var at = SlotPose(c); at.position -= Vector3.up * 0.45f; return at; });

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
            // the medical car: behind the last row, before the race and at its start
            var mcGo = new GameObject("Medical car"); mc = mcGo.AddComponent<AiCar>(); mc.SetupSafetyCar(Resources.Load<GameObject>("RL_MedicalCar"), player.gameObject.layer, true); mc.rc = g.mc; mc.Sound(loop, loopRpm * 0.7f, player.gearTops, player.rpmShown * 0.5f); mcGo.SetActive(g.mc.active); if (g.mc.active) mc.Place(track, 0);
            session.Say(g.laps + " laps. You start P" + (playerSlot + 1) + " of " + total + " on " + RaceCar.CompoundNames[player.compound].ToLower() + "s" + (g.wx != null && g.wx.on ? ". " + g.wx.Forecast() : ""), 4f);
            radio = RLTeamRadio.Build(this, session); RLPitWall.Build(this, session);
            if (RaceSettings.ClutchStart) clutchMsgT = 0;
        }

        static float[] Fill(int n, float v) { var a = new float[n]; for (int i = 0; i < n; i++) a[i] = v; return a; }
        Pose SlotPose(RaceLogic.Car c) { float L = track.length; return track.PoseAt(Mathf.RoundToInt(c.slotS / L * track.N), c.slotLat, 0.45f); }
        void OnDestroy() { if (Active == this) Active = null; RLBroadcast.End(); }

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
            me.inPit = session.onPit || session.inStop; me.pd = session.pitAt; me.inLine = me.inPit && (g.control == RaceLogic.Control.Red || g.control == RaceLogic.Control.Waiting); me.compound = player.compound; me.wear = player.wear; me.damage = player.damage;
            // (the hole in the air behind the cars ahead: eased in and out, as you move across it)
            { float tw, da; g.Wake(me, out tw, out da); float ke = 1f - Mathf.Exp(-dt * 6f); player.tow = Mathf.Lerp(player.tow, tw, ke); player.dirtyAir = Mathf.Lerp(player.dirtyAir, da, ke); }
            Clutch();
            // too much damage: out of the race (only with Damage: Full, and it says why)
            if (g.damageFull && player.damage >= 1f && !me.retired && g.phase == RaceLogic.Phase.Racing)
            {
                g.PlayerRetired(); bool big = player.worstHit > 26f; finishedAt = Time.time;
                outWhy = big ? "a " + Mathf.RoundToInt(player.worstHit * 3.6f) + " km/h crash" : "too many heavy hits";
                session.Say("Out of the race: " + outWhy + ". (Damage: Light never puts you out)", 6f);
            }

            g.Step(dt, Time.time); Hold();

            // the other cars and the safety car where the logic says
            foreach (var ai in cars)
            {
                var c = ai.rc;
                if (c.retired && c.recovered) { if (ai.gameObject.activeSelf) ai.gameObject.SetActive(false); continue; }
                if (c.inPit) PlaceInPit(ai, dt);
                else ai.Place(track, dt);
            }
            if (g.sc.active != sc.gameObject.activeSelf) { sc.gameObject.SetActive(g.sc.active); if (g.sc.active) sc.Place(track, 0); }
            if (g.sc.active) sc.Place(track, dt);
            if (g.sc.active) sc.signals.show = g.control == RaceLogic.Control.SafetyCar ? SignalLights.Show.Leading : SignalLights.Show.ComingIn;
            if (g.mc.active != mc.gameObject.activeSelf) mc.gameObject.SetActive(g.mc.active);
            if (g.mc.active)
            {
                if (g.mc.inPit) PlaceInPit(mc, dt); else mc.Place(track, dt);
                mc.signals.show = g.medical == RaceLogic.Medical.Parked ? SignalLights.Show.Off : g.medical == RaceLogic.Medical.Grid && g.mc.v < 1f ? SignalLights.Show.Steady : SignalLights.Show.Leading;
            }

            if (Time.time - lastTowerSort > 0.2f) { lastTowerSort = Time.time; g.Order(); playerPos = g.PositionOf(me); fieldSize = g.order.Count; }
            if ((g.phase == RaceLogic.Phase.Finished || me.retired) && finishedAt > 0 && Time.time - finishedAt > 3f && session.input != null) session.input.locked = true;
        }

        // a car in the pit lane: along it, and over to its box as it stops there (the medical car: over to where the last box is, further on)
        void PlaceInPit(AiCar ai, float dt)
        {
            var c = ai.rc; Vector3 p, f; PitPose(c.pd, out p, out f); float slope = pitSlope;
            if (boxPos != null && c.boxBlend > 0) { int b = Mathf.Clamp(c.teamIdx, 0, boxPos.Length - 1); Vector3 q, qf; PitPose(boxPd[b], out q, out qf); p += (boxPos[b] - q) * c.boxBlend; }
            ai.PlaceAt(p, f, slope, dt);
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
                    session.Say(clutchMode ? held ? "Clutch in. " + zone + ": let go when the lights go out" : "Hold " + RLKeys.Names(RLAction.Clutch) + " (clutch) and rev to 9,500–11,500"
                                           : revving ? zone + ". The car goes when the lights go out" : "Hold " + RLKeys.Names(RLAction.Throttle) + " to rev. The car goes when the lights go out", 0.4f);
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

        // the start was delayed, and they go off behind the safety car: no launch, just drive
        void RolledOff() { RLBroadcast.End(); session.ResetForRace(); player.holdForLaunch = false; launched = true; jumpChecked = true; }
        void GridReady()
        {
            // the formation lap is over: anyone not in their slot is put there; the race's timing starts again from here
            if (logic.restarting) { if (!logic.PlayerInSlot()) { player.Teleport(SlotPose(logic.player)); session.Say("Put in your grid slot", 2f); } session.MovedCar(); jumpChecked = false; player.holdForLaunch = true; launched = false; clutchAtGo = false; return; }
            if (!logic.PlayerInSlot()) { player.Teleport(SlotPose(logic.player)); session.Say("Put in your grid slot", 2f); }
            session.ResetForRace(); jumpChecked = false;
            player.holdForLaunch = true; launched = false; clutchAtGo = false;
            RLCore.Get().Music(MusicMood.None);
        }
        // ---- the red flag: your car in the line, and off again ----
        void Suspended()
        {
            var me = logic.player; if (me.retired) return; Vector3 p, f; PitPose(logic.LinePd(me), out p, out f); player.Teleport(new Pose(p + Vector3.up * 0.45f, Quaternion.LookRotation(f, Vector3.up))); session.MovedCar(); settle = 0.8f;
            foreach (var c in logic.cars) if (c != me && !c.retired && !c.finished && c.inPit) { session.OnLap(c.s + (logic.LinePd(me) - c.pd) * logic.pitSpan / Mathf.Max(1f, logic.pitLen)); break; } // (as far into the race as the cars round it)
            if (session.input != null) session.input.locked = true;
        }
        float settle; bool stuck;
        void Hold() // (let it settle on its wheels, then hold it there while they work on it)
        {
            if (logic.control != RaceLogic.Control.Waiting || logic.player.retired) return; if (settle > 0) { settle -= Time.fixedDeltaTime; if (settle <= 0) { player.body.linearVelocity = Vector3.zero; player.body.angularVelocity = Vector3.zero; player.body.isKinematic = true; stuck = true; } }
        }
        void Resumed()
        {
            if (stuck) { stuck = false; player.body.isKinematic = false; } var me = logic.player; if (me.retired) return; player.FitTyres(Mathf.Clamp(logic.nextPlayerTyre, 0, 4)); player.Repair(); if (session.input != null) session.input.locked = false;
        }
        void WaitKeys()
        {
            var g = logic; if (g != null && !session.paused && g.delayed && g.delayT > 1f) { int ax, ay; bool ok, no; RLKeys.Nav(out ax, out ay, out ok, out no); if (ok) g.SkipDelay(); return; }
            if (g == null || session.paused || g.control != RaceLogic.Control.Red && g.control != RaceLogic.Control.Waiting) return; bool waiting = g.control == RaceLogic.Control.Waiting; if (!waiting && !g.PlayerParked && !g.player.retired) return;
            int dx, dy; bool submit, back; RLKeys.Nav(out dx, out dy, out submit, out back); if (submit) g.SkipWait(); if (!waiting || g.waitClock < 15f) return;
            if (RLKeys.KeyDown(KeyCode.Alpha1)) g.nextPlayerTyre = 0; else if (RLKeys.KeyDown(KeyCode.Alpha2)) g.nextPlayerTyre = 1; else if (RLKeys.KeyDown(KeyCode.Alpha3)) g.nextPlayerTyre = 2; else if (RLKeys.KeyDown(KeyCode.Alpha4)) g.nextPlayerTyre = 3; else if (RLKeys.KeyDown(KeyCode.Alpha5)) g.nextPlayerTyre = 4; else if (dx != 0) g.nextPlayerTyre = Mathf.Clamp(g.nextPlayerTyre + dx, 0, 4);
        }
        // what's on the screen while the race is stopped: why, the clock with its signals, what's happening, and your tyres
        void RedPanel(ImguiPainter p, float W, float H, float top)
        {
            var g = logic; var me = g.player; if (me.retired) return; string t;
            if (g.control == RaceLogic.Control.Red)
            {
                if (g.PlayerParked) t = "In line, P" + (g.LineIndex(me) + 1) + ". Waiting for the others: " + "Enter (or A)" + " to skip";
                else if (me.inPit) { float to = g.LinePd(me) - me.pd; var a = g.LineAhead(me); t = to > 2f ? (a != null ? "Stop behind " + a.code : "Stop at the pit exit") + ", " + Mathf.RoundToInt(to) + " m" : "Stop here"; } else return;
                float w = p.Width(t, HudFont.B600, 16) + 36; p.Fill(new Rect(W / 2 - w / 2, top, w, 34), HudLayout.Strip, 0); p.Text(new Rect(W / 2 - w / 2, top, w, 34), t, HudFont.B600, 16, HudLayout.Text, TextAnchor.MiddleCenter); return;
            }
            if (g.control != RaceLogic.Control.Waiting) return; float pw = 520, x = W / 2 - pw / 2, y = top + 6, c = g.waitClock;
            p.Fill(new Rect(x, y, pw, 226), HudLayout.Strip, 0); p.Fill(new Rect(x, y, 6, 226), Red, 0);
            p.Text(new Rect(x + 24, y + 12, 300, 26), "Race suspended", HudFont.B700, 20, HudLayout.Text, TextAnchor.MiddleLeft); p.Text(new Rect(x + 24, y + 38, 320, 22), g.redWhy, HudFont.B500, 15, HudLayout.Soft, TextAnchor.MiddleLeft);
            HudLayout.Num(p, new Rect(x + pw - 200, y + 8, 180, 52), (int)(c / 60) + ":" + Mathf.FloorToInt(c % 60).ToString("00"), 46, HudLayout.Text, TextAnchor.MiddleRight);
            // the signals
            float sw = (pw - 48) / 5f; string[] sn = { "10 min", "5 min", "3 min", "1 min", "15 s" }; float[] sa = { 600, 300, 180, 60, 15 }; for (int k = 0; k < 5; k++) { bool past = c <= sa[k] && g.held <= 0 || c < 599f && c <= sa[k]; p.Fill(new Rect(x + 24 + k * sw, y + 72, sw - 5, 5), past ? Amber : Off, 0); p.Text(new Rect(x + 24 + k * sw, y + 80, sw, 20), sn[k], HudFont.B600, 13, past ? HudLayout.Text : HudLayout.Muted, TextAnchor.MiddleLeft); }
            t = c > 599f && g.held > 0 ? "Too much rain to go on. Waiting for it to ease" : c > 300f ? "The crews may work on the cars: new tyres, a new nose" : c > 180f ? "Wheels on. The tyre blankets are off" : c > 60f ? "Get ready" : c > 15f ? "Engines on. The safety car is on its way out" : "Crews off the lane";
            p.Text(new Rect(x + 24, y + 106, pw - 48, 24), t, HudFont.B500, 16, HudLayout.Text, TextAnchor.MiddleLeft);
            p.Text(new Rect(x + 24, y + 140, 120, 28), "Your tyres", HudFont.B600, 15, HudLayout.Soft, TextAnchor.MiddleLeft); for (int k = 0; k < 5; k++) { float tx = x + 130 + k * 44; if (k == g.nextPlayerTyre) p.Fill(new Rect(tx - 5, y + 135, 38, 38), HudLayout.Text, 0); HudLayout.Ring(p, tx, y + 140, 28, HudLayout.CompCol[k], "SMHIW".Substring(k, 1)); }
            p.Text(new Rect(x + 356, y + 140, pw - 370, 28), RaceCar.CompoundNames[Mathf.Clamp(g.nextPlayerTyre, 0, 4)] + (c > 15f ? " (1 to 5)" : ""), HudFont.B600, 15, HudLayout.Text, TextAnchor.MiddleLeft);
            t = (g.wx != null && g.wx.on ? g.wx.Forecast() + ". " : "") + "You restart P" + (g.LineIndex(me) + 1) + " behind the safety car"; p.Text(new Rect(x + 24, y + 184, pw - 48, 24), t + (c > 62f ? ". " + "Enter (or A)" + ": skip to 1 minute" : ""), HudFont.B500, 14, HudLayout.Soft, TextAnchor.MiddleLeft);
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
            if (radio != null) radio.hit = Mathf.Max(radio.hit, dv);
            if (!logic.damage || logic.phase != RaceLogic.Phase.Racing || Time.time - lastHitMsg < 1.5f) return;
            if (player.wingDamage > 0.15f || player.damage > 0.15f) { lastHitMsg = Time.time; session.Say("Damage: front wing " + Mathf.RoundToInt(player.wingDamage * 100) + "%, car " + Mathf.RoundToInt(Mathf.Min(1f, player.damage) * 100) + "%. A pit stop repairs it", 2.5f); }
        }

        // ---- calls from the rest of the game ----
        public void TrackLimits() { if (logic != null) logic.TrackLimits(); }
        public void CutChicane() { if (logic != null) logic.CutChicane(); }
        public static void Contact(AiCar ai, float speed) { var d = Active; if (d == null || d.logic == null || ai.rc == null) return; d.logic.Contact(ai.rc, speed, Time.time); }
        public string FlagText(out Color bg, out Color fg) { return FlagText(logic.FlagFor(logic.player, Time.time), out bg, out fg); }

        // ======================================================================================== what's on screen
        static string Gap(float t) { return t < 0 ? "" : "+" + (t < 60 ? t.ToString("0.0") : RaceSession.Fmt(t)); }
        static readonly Color Red = HudLayout.Hex(0xF0281E), Off = HudLayout.Hex(0x2A2B2E), Blue = HudLayout.Hex(0x2468E8), Green = HudLayout.Good, Yellow = HudLayout.Yellow, Amber = HudLayout.Hex(0xFFA01F), Dark = HudLayout.Ink, White = HudLayout.Text;
        public static string FlagText(RaceLogic.Flag f, out Color bg, out Color fg)
        {
            fg = Dark; bg = Yellow;
            switch (f)
            {
                case RaceLogic.Flag.Formation: bg = White; return "Formation lap: stay in order";
                case RaceLogic.Flag.Green: bg = Green; return "Green flag: go";
                case RaceLogic.Flag.Blue: bg = Blue; fg = Color.white; return "Blue flag: let the faster car by";
                case RaceLogic.Flag.Yellow: return "Yellow flag: slow down, no overtaking";
                case RaceLogic.Flag.DoubleYellow: return "Double yellow: car on the track, be ready to stop";
                case RaceLogic.Flag.SafetyCar: bg = Amber; return "Safety car: close up, no overtaking";
                case RaceLogic.Flag.ScIn: bg = Amber; return "Safety car in this lap: no overtaking until the line";
                case RaceLogic.Flag.Vsc: bg = Amber; return "Virtual safety car: keep your delta positive";
                case RaceLogic.Flag.VscEnding: bg = Amber; return "Virtual safety car ending";
                case RaceLogic.Flag.Red: bg = Red; fg = Color.white; return "Red flag: slowly to the pit lane, no overtaking";
                case RaceLogic.Flag.Waiting: bg = Red; fg = Color.white; return "Red flag: pit exit closed";
                case RaceLogic.Flag.StandingStart: bg = Amber; return "Standing start: line up on the grid";
                case RaceLogic.Flag.RollingStart: bg = Amber; return "Rolling start: no overtaking until the line";
                case RaceLogic.Flag.Chequered: bg = White; return "Chequered flag";
            }
            return null;
        }

        void Update()
        {
            WaitKeys();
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
                float top = 22 + hud.TopInset;
                // race control's message; the flag for where you are, a solid strip in its colour; then what you owe, and your delta under the virtual safety car
                Color bg, fg; if (RaceControl(p, W, top)) top += 46; var at = g.FlagFor(g.player, Time.time); string t = FlagText(at, out bg, out fg); if (Said(at) != null) t = null; // (that's in the bar)
                if (t != null) { float fw = p.Width(t, HudFont.B700, 17) + 44; p.Fill(new Rect(W / 2 - fw / 2, top, fw, 36), bg, 0); p.Text(new Rect(W / 2 - fw / 2, top, fw, 36), t, HudFont.B700, 17, fg, TextAnchor.MiddleCenter); top += 42; }
                if (g.control == RaceLogic.Control.Vsc || g.control == RaceLogic.Control.VscEnding)
                {
                    string vt = (g.vscDelta >= 0 ? "+" : "−") + Mathf.Abs(g.vscDelta).ToString("0.0"); bool ok = g.vscDelta >= 0; p.Fill(new Rect(W / 2 - 60, top, 120, 36), ok ? Green : HudLayout.Bad, 0); HudLayout.Num(p, new Rect(W / 2 - 60, top, 120, 36), vt, 26, Dark, TextAnchor.MiddleCenter); top += 42;
                }
                if (g.control == RaceLogic.Control.Red || g.control == RaceLogic.Control.Waiting) RedPanel(p, W, H, top);
                else if (g.player.penalty > 0) { string pt = g.player.penalty.ToString("0") + " second penalty"; float wp = p.Width(pt, HudFont.B600, 15) + 28; p.Fill(new Rect(W / 2 - wp / 2, top, wp, 28), HudLayout.Strip, 0); p.Fill(new Rect(W / 2 - wp / 2, top, 5, 28), HudLayout.Bad, 0); p.Text(new Rect(W / 2 - wp / 2 + 5, top, wp - 5, 28), pt, HudFont.B600, 15, HudLayout.Text, TextAnchor.MiddleCenter); }
                // the start lights: five, coming on one at a time, all going out together
                if (g.phase == RaceLogic.Phase.Lights || (g.phase == RaceLogic.Phase.Grid && !g.formation && g.phaseT > 1.5f))
                {
                    float cw = 58, lx = W / 2 - (5 * cw + 4 * 6) / 2, ly = H * 0.17f + 56 + hud.TopInset * 0.5f;
                    for (int k = 0; k < 5; k++) { float x = lx + k * (cw + 6); p.Fill(new Rect(x, ly, cw, 104), HudLayout.Hex(0x111214), 3); for (int q = 0; q < 2; q++) p.Fill(new Rect(x + 9, ly + 8 + q * 48, 40, 40), k < g.lightsOn ? Red : Off, 20); }
                }
                if (g.delayed) Keys(p, W, H);
                Tower(p, H);
            }
            if (finishedAt > 0 && Time.time - finishedAt > 3f) Results(p, W, H);
        }

        // ---- race control, at the top of the screen as on television: our mark on the flag's colour, and what they say ----
        // What goes on for a while stays there (Said); anything else is shown for a few seconds, one after another
        class Note { public string text; public RaceLogic.Rc kind; } readonly List<Note> notes = new List<Note>(); string barText = ""; RaceLogic.Rc barKind; float barSince = -99, noteUntil = -1;
        void Message(string text, RaceLogic.Rc kind) { if (notes.Count > 0 && notes[notes.Count - 1].text == text) return; if (notes.Count > 4) notes.RemoveAt(1); notes.Add(new Note { text = text, kind = kind }); if (notes.Count == 1) noteUntil = -1; }
        static string Said(RaceLogic.Flag f)
        {
            switch (f)
            {
                case RaceLogic.Flag.SafetyCar: return "Safety car"; case RaceLogic.Flag.ScIn: return "Safety car in this lap"; case RaceLogic.Flag.Vsc: return "Virtual safety car"; case RaceLogic.Flag.VscEnding: return "VSC ending";
                case RaceLogic.Flag.Red: return "Red flag"; case RaceLogic.Flag.Waiting: return "Race suspended"; case RaceLogic.Flag.StandingStart: return "Standing start"; case RaceLogic.Flag.RollingStart: return "Rolling start";
            }
            return null;
        }
        public static void Bar(IHudPainter p, float mid, float top, string text, RaceLogic.Rc kind, float since)
        {
            Color c = kind == RaceLogic.Rc.Amber ? Amber : kind == RaceLogic.Rc.Red ? Red : kind == RaceLogic.Rc.Green ? Green : White, ink = kind == RaceLogic.Rc.Red ? Color.white : Dark; text = text.ToUpperInvariant();
            float a = p.Width("RACE CONTROL:", HudFont.B700, 16), b = p.Width(text, HudFont.X800, 18), full = 52 + 16 + a + 9 + b + 20, k = Mathf.Clamp01(since / 0.24f); k = 1f - (1f - k) * (1f - k); float w = Mathf.Lerp(52, full, k), x = mid - w / 2;
            p.Fill(new Rect(x, top, w, 38), HudLayout.Strip, 0); p.Fill(new Rect(x, top, 52, 38), c, 0); p.Text(new Rect(x, top, 52, 38), "RL", HudFont.X800, 24, ink, TextAnchor.MiddleCenter);
            if (k < 1f) return; p.Text(new Rect(x + 68, top, a + 8, 38), "RACE CONTROL:", HudFont.B700, 16, HudLayout.Soft, TextAnchor.MiddleLeft); p.Text(new Rect(x + 68 + a + 9, top, b + 12, 38), text, HudFont.X800, 18, HudLayout.Text, TextAnchor.MiddleLeft);
        }
        bool RaceControl(IHudPainter p, float W, float top)
        {
            float now = Time.time; if (notes.Count > 0 && noteUntil < 0) noteUntil = now + (notes.Count > 1 ? 3.2f : 5f); if (notes.Count > 0 && now > noteUntil) { notes.RemoveAt(0); noteUntil = notes.Count > 0 ? now + (notes.Count > 1 ? 3.2f : 5f) : -1; }
            string t; RaceLogic.Rc k; var f = logic.FlagFor(logic.player, now); if (notes.Count > 0) { t = notes[0].text; k = notes[0].kind; } else { t = logic.delayed ? "Delayed start" : Said(f); k = f == RaceLogic.Flag.Red || f == RaceLogic.Flag.Waiting ? RaceLogic.Rc.Red : RaceLogic.Rc.Amber; }
            if (t == null) { barText = ""; return false; } if (t != barText) { bool was = barText != ""; barText = t; barSince = was ? now - 0.09f : now; barKind = k; } Bar(p, W / 2, top, t, k, now - barSince); return true;
        }
        // which keys do what while the start is delayed
        void Keys(IHudPainter p, float W, float H)
        {
            string a = RLKeys.Names(RLAction.Camera), b = RLBroadcast.On ? "your car" : "television", c = "Enter", d = logic.clearing >= 0 ? "go now" : "start"; float y = H - 64, x = W / 2, wa = p.Width(a, HudFont.B700, 15) + 20, wb = p.Width(b, HudFont.B600, 15), wc = p.Width(c, HudFont.B700, 15) + 20, wd = p.Width(d, HudFont.B600, 15), all = wa + wb + wc + wd + 66; x -= all / 2;
            p.Fill(new Rect(x, y, all, 40), HudLayout.Strip, 0); p.Fill(new Rect(x + 10, y + 8, wa, 24), HudLayout.Text, 0); p.Text(new Rect(x + 10, y + 8, wa, 24), a, HudFont.B700, 15, Dark, TextAnchor.MiddleCenter); p.Text(new Rect(x + 20 + wa, y, wb + 8, 40), b, HudFont.B600, 15, HudLayout.Text, TextAnchor.MiddleLeft);
            x += 20 + wa + wb + 24; p.Fill(new Rect(x, y + 8, wc, 24), HudLayout.Text, 0); p.Text(new Rect(x, y + 8, wc, 24), c, HudFont.B700, 15, Dark, TextAnchor.MiddleCenter); p.Text(new Rect(x + wc + 10, y, wd + 8, 40), d, HudFont.B600, 15, HudLayout.Text, TextAnchor.MiddleLeft);
        }

        // top left: your place and the lap, then the running order: place, team colour, driver, tyre, gap to the car ahead
        void Tower(IHudPainter p, float H)
        {
            var g = logic; var order = g.order;
            if (order.Count == 0 || finishedAt > 0 && Time.time - finishedAt > 3f) return;
            float x = 24, y = 22, w = 240, rh = 25, L = track.length;
            bool racing = g.phase == RaceLogic.Phase.Racing || g.phase == RaceLogic.Phase.Finished;
            // the heading
            string lapTxt = g.player.retired ? "Out" : racing ? "Lap " + Mathf.Clamp(g.player.lapsDone + 1, 1, g.laps) : g.phase == RaceLogic.Phase.Formation ? g.restarting ? "To the grid" : "Formation lap" : g.restarting ? "Restart" : "Race", of = racing && !g.player.retired ? "of " + g.laps : g.phase == RaceLogic.Phase.Formation ? "" : g.laps + " laps";
            p.Fill(new Rect(x, y, w, 46), HudLayout.Strip, 0); p.Fill(new Rect(x, y + 44, w, 2), HudLayout.Accent, 0);
            p.Text(new Rect(x + 12, y, 100, 44), "P" + playerPos, HudFont.X800, 30, HudLayout.Text, TextAnchor.MiddleLeft);
            p.Text(new Rect(x, y, w - 12, 44), lapTxt + (of != "" ? (of.StartsWith("of") ? " " : ", ") + of : ""), HudFont.B700, 16, HudLayout.Text, TextAnchor.MiddleRight);
            y += 46;
            int rows = Mathf.Clamp((int)((H - y - (H < 760 ? 40 : 240)) / rh), 3, order.Count);
            if (!hud.full) rows = Mathf.Min(rows, 5);
            int first = Mathf.Clamp(playerPos - 1 - rows / 2, 0, Mathf.Max(0, order.Count - rows));
            for (int k = 0; k < rows; k++)
            {
                var r = order[first + k]; float ry = y + k * rh; bool you = r.isPlayer; Color ink = you ? MenuUi.Ink : r.retired ? HudLayout.Muted : HudLayout.Text, sub = you ? MenuUi.InkSoft : HudLayout.Soft;
                p.Fill(new Rect(x, ry, w, rh), you ? Color.white : HudLayout.Strip, 0); if (!you && k > 0) p.Fill(new Rect(x, ry, w, 1), new Color(1, 1, 1, 0.09f), 0);
                HudLayout.Num(p, new Rect(x, ry, 28, rh - 1), (first + k + 1).ToString(), 17, sub, TextAnchor.MiddleRight);
                p.Fill(new Rect(x + 37, ry + 4, 5, rh - 9), you ? GameData.Team(RaceSettings.Team).body : GameData.Team(r.team).body, 0);
                p.Text(new Rect(x + 51, ry, 60, rh - 1), r.code, HudFont.BC700, 19, ink, TextAnchor.MiddleLeft);
                int cp = Mathf.Clamp(r.compound, 0, 4); HudLayout.Ring(p, x + 112, ry + 4, rh - 8, HudLayout.CompCol[cp], "SMHIW".Substring(cp, 1));
                string gtx;
                if (r.retired) gtx = "Out";
                else if (r.inPit && (g.control == RaceLogic.Control.Waiting || g.control == RaceLogic.Control.Red)) gtx = g.control == RaceLogic.Control.Waiting ? "" : "Pit"; else if (r.inPit) gtx = "Pit";
                else if (first + k == 0) gtx = racing ? "Leader" : "";
                else
                {
                    var ahead = order[first + k - 1];
                    if ((r.finished || g.player.finished) && ahead.finished) gtx = Gap(g.EstimatedTime(r) - g.EstimatedTime(ahead));
                    else { float dm = ahead.s - r.s, v = Mathf.Max(r.v, 20f); gtx = dm > L ? "+" + (int)(dm / L) + " lap" : racing ? Gap(dm / v) : ""; }
                }
                bool word = gtx.Length > 0 && char.IsLetter(gtx[0]) || gtx.EndsWith("lap");
                if (word) p.Text(new Rect(x, ry, w - 10, rh - 1), gtx, HudFont.B600, 13, gtx == "Pit" && !you ? Yellow : sub, TextAnchor.MiddleRight); else HudLayout.Num(p, new Rect(x, ry, w - 10, rh - 1), gtx, 17, sub, TextAnchor.MiddleRight);
            }
        }

        public bool ShowingResults { get { return finishedAt > 0 && Time.time - finishedAt > 3f; } } // (the rest of the display goes away then)
        void Results(ImguiPainter p, float W, float H)
        {
            var g = logic; var order = g.order;
            bool paint = Event.current.type == EventType.Repaint;
            int n = order.Count; float x = 64, w = Mathf.Min(900, W - 128), rh = Mathf.Clamp((H - 146 - 100) / Mathf.Max(1, n), 20, 36);
            if (paint)
            {
                p.Fill(new Rect(0, 0, W, H), MenuUi.Bg, 0); if (!p.Picture(new Rect(0, 0, W, H), "c_" + track.data.slug, 1)) p.Picture(new Rect(0, 0, W, H), "race", 1); p.Fill(new Rect(0, 0, W, H), new Color(0.02f, 0.025f, 0.04f, 0.45f), 0);
                string head = g.player.retired ? "Out of the race" : playerPos == 1 ? "You win" : "You finished " + Nth(playerPos);
                MenuUi.Bar(p, W, x - 16, head, GameData.Team(RaceSettings.Team), GameData.Era(RaceSettings.Era).label);
                p.Text(new Rect(x - 16, 64, w, 24), track.data.name + ", " + g.laps + " laps" + (g.player.retired ? ". " + Sentence(outWhy) : "") + (g.player.penalty > 0 ? ". " + g.player.penalty.ToString("0") + " seconds of penalties are in your time" : ""), HudFont.B600, 16, MenuUi.Soft, TextAnchor.MiddleLeft);
                float ty = 104; p.Fill(new Rect(x - 16, ty - 4, w + 32, n * rh + 32), MenuUi.Panel, 0); string[] heads = { "", "Driver", "Team", "Time", "Best lap", "Stops", "Penalty" }; float[] cx = { 0, 56, 150, w - 470, w - 300, w - 150, w - 70 };
                for (int h = 0; h < heads.Length; h++) MenuUi.Label(p, x + cx[h], ty, 140, heads[h]);
                ty += 22; float fs = Mathf.Min(21, rh * 0.62f);
                float t0 = n > 0 ? g.EstimatedTime(order[0]) : 0;
                for (int k = 0; k < n; k++)
                {
                    var r = order[k]; float ry = ty + k * rh; bool you = r.isPlayer; Color tc = you ? MenuUi.Ink : MenuUi.Text, sc = you ? MenuUi.InkSoft : MenuUi.Soft;
                    if (you) p.Fill(new Rect(x - 16, ry, w + 32, rh - 1), Color.white, 0); else p.Fill(new Rect(x, ry + rh - 1, w, 1), MenuUi.Line, 0);
                    HudLayout.Num(p, new Rect(x, ry, 28, rh), r.retired ? "–" : (k + 1).ToString(), fs, sc, TextAnchor.MiddleRight);
                    p.Fill(new Rect(x + cx[1] - 14, ry + 5, 5, rh - 11), GameData.Team(you ? RaceSettings.Team : r.team).body, 0);
                    p.Text(new Rect(x + cx[1], ry, 90, rh), r.code, HudFont.BC700, fs, tc, TextAnchor.MiddleLeft);
                    p.Text(new Rect(x + cx[2], ry, 220, rh), GameData.Said(r.team), HudFont.B500, 15, sc, TextAnchor.MiddleLeft);
                    if (r.retired) p.Text(new Rect(x + cx[3], ry, 130, rh), "Did not finish", HudFont.B600, 14, you ? HudLayout.Hex(0xC22A20) : HudLayout.Bad, TextAnchor.MiddleLeft);
                    else HudLayout.Num(p, new Rect(x + cx[3], ry, 150, rh), k == 0 ? RaceSession.Fmt(g.EstimatedTime(r)) : (order[0].s - r.s > track.length ? "+" + (int)((order[0].s - r.s) / track.length) + " lap" : Gap(g.EstimatedTime(r) - t0)), fs, tc, TextAnchor.MiddleLeft);
                    float best = you ? (session.bestTraceLap > 0 ? session.bestTraceLap : -1) : r.bestLap;
                    if (best > 0) HudLayout.Num(p, new Rect(x + cx[4], ry, 120, rh), RaceSession.Fmt(best), fs, sc, TextAnchor.MiddleLeft);
                    HudLayout.Num(p, new Rect(x + cx[5], ry, 40, rh), r.stops.ToString(), fs, sc, TextAnchor.MiddleLeft);
                    if (r.penalty > 0) p.Text(new Rect(x + cx[6], ry, 80, rh), r.penalty.ToString("0") + " s", HudFont.B600, 15, you ? HudLayout.Hex(0xC22A20) : HudLayout.Bad, TextAnchor.MiddleLeft);
                }
            }
            // the first three, on cards in their teams' paint
            float qx = x + w + 48, qw = Mathf.Min(420, W - 48 - qx); if (paint && qw > 220) for (int k = 0; k < Mathf.Min(3, n); k++)
            {
                var r = order[k]; var t = GameData.Team(r.isPlayer ? RaceSettings.Team : r.team); float qy = 100 + k * 112; Color ink = MenuUi.On_(t.body); p.Fill(new Rect(qx, qy, qw, 100), t.body, 0); p.Fill(new Rect(qx, qy + 91, qw, 6), t.accent, 0); p.Fill(new Rect(qx, qy + 97, qw, 3), t.stripe, 0);
                p.Text(new Rect(qx + 16, qy, 90, 92), (k + 1).ToString(), HudFont.X800, 64, ink, TextAnchor.MiddleLeft); p.Text(new Rect(qx + 96, qy + 16, qw - 110, 34), r.isPlayer ? "You" : r.code, HudFont.X800, 28, ink, TextAnchor.MiddleLeft); p.Text(new Rect(qx + 96, qy + 50, qw - 110, 24), GameData.Said(t.name), HudFont.B600, 16, ink, TextAnchor.MiddleLeft);
            }
            x -= 16; float by = H - 28 - 56;
            if (MenuUi.Button(p, new Rect(x, by, 230, 56), "Race again", true)) session.Restart();
            if (MenuUi.Button(p, new Rect(x + 246, by, 230, 56), RaceSettings.MenuAvailable ? "Main menu" : "Keep driving", false))
            {
                if (RaceSettings.MenuAvailable) session.ToMenu(); else { finishedAt = -1; if (session.input != null) session.input.locked = false; }
            }
            p.EndNav();
        }
        static string Nth(int n) { int t = n % 100; return n + (t >= 11 && t <= 13 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th"); }
        static string Sentence(string s) { return string.IsNullOrEmpty(s) ? "" : s.Substring(0, 1).ToUpperInvariant() + s.Substring(1); }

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
