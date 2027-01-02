using UnityEngine;
using System.Collections.Generic;

namespace RaceLimit
{
    // The rules and the other drivers of a race, with nothing Unity draws or simulates: RaceDirector feeds it where the
    // player is and puts the other cars where it says. Kept apart so it can be run outside Unity
    // (scripts/unity/racelogic runs whole races of it on the real circuits and checks them).
    //
    //  - the grid, the formation lap (single file, weaving to warm the tyres, back into the grid slots), five lights
    //  - the other cars: the racing line at the speed a quick driver carries, passing, the tow, room side by side,
    //    letting a lapping car by; tyres that wear (soft, medium, hard) and pit stops for new ones; mistakes (running
    //    wide, spins, the odd crash) and damage from contact
    //  - race control: yellow flags by marshal sector (double where a car is stopped on the track), the virtual safety
    //    car, the safety car (the field queues behind it, it comes in, the leader restarts the race), no overtaking
    //    under any of them, blue flags, the chequered flag
    //  - the red flag (a blocked road, or too much rain): everyone slowly into the pit lane and in line at its exit; the wait, with
    //    its signals; a lap behind the safety car; then a standing start from the grid, or a rolling one when it's too wet for that
    //  - penalties for the player: jump start, track limits, causing a collision, overtaking under yellow or the
    //    safety car without giving the place back, going faster than the virtual safety car allows
    public class RaceLogic
    {
        // ---------------- the circuit ----------------
        public float L, half; public int N;
        public float[] line, vline, wallL, wallR;
        public float[] cornerS = new float[0];           // where each corner's apex is (m from the line)
        public bool hasPit; public float pitEntryS, pitExitS, pitSpan, pitLen, limFrom, limTo; public float[] boxPd = new float[0]; public int pitSide = 1;
        // ---------------- the cars' performance (this era against the 2026 car the line's speeds are for) ----------------
        public float cf = 1f, accP = 662500f, accMass = 800f, accGrip = 1f, dragK = 0.000966f;
        // ---------------- the settings ----------------
        public int laps = 5, level = 1; public bool formation = true, safetyCars = true, damage = true, damageFull = false;
        public System.Random rnd = new System.Random(1);
        public RLWeather wx;                                                // the weather (null: a dry day)
        public float WaterUnder(Car c) { return wx == null || !wx.on ? 0 : wx.WaterAt(c.s, c.lat - LineAt(c.s)); }
        public System.Action<string, float> say = (t, s) => { };
        public System.Action onLightsOut = () => { }, onGridReady = () => { }, onPlayerFinished = () => { };

        public static readonly float[] CompGrip = { 1.035f, 1f, 0.97f, 1f, 1f }, WearPerKm = { 0.013f, 0.0085f, 0.006f, 0.0075f, 0.0065f }; // soft, medium, hard, intermediate, wet
        static readonly float[] LevelPace = { 0.84f, 0.90f, 0.95f, 0.995f }; // (the racing line got 6% quicker; the easier levels give half of it back)
        static readonly float[] LevelMistake = { 0.0055f, 0.0032f, 0.0018f, 0.0009f }; // per corner, per car
        public static float LevelSkill(int lv) { return LevelPace[Mathf.Clamp(lv, 0, 3)]; }

        public class Car
        {
            public string code, team; public int teamIdx, startPos; public bool isPlayer, isSafetyCar;
            public float s, lat, v, acc, skill = 0.93f, launchDelay, bump;
            public int passSide; public float passHold, tryWait; public Car passCar; public bool lunge; public int lungeAt = -1, defend, defendAt = -1; // racing: which side it's going for, and whom
            public float aggr = -1, launch = 1f, form, slipT, offWant, offRate, pair;                                    // the driver: how bold, how good a start, how the lap's going
            public bool finished, retired, recovered; public float finishTime = -1, bestLap = -1, lapStartT; public int lapsDone; public float outT = -999, stuckT;
            public float penalty; public float nerve, read = 1f, lastStopS = -99999, thinkT; // (what its pit wall is like when it rains: how much a stop must be worth to it, in seconds, and how wet it thinks it will get)
            public int compound = 1, stops; public float wear, damage, pitAt = 0.68f;
            public bool wantPit, inPit, inBox, served, noseChange, inLine, passedExit; public float pd, boxT, boxDur, pitBase, boxBlend; public int nextCompound = 1;
            public int trouble; public float troubleT, yaw, spinRate; public int wideSide = 1; // trouble: 1 wide, 2 spun, 3 crashed
            public float slotS, slotLat; public bool lined; public int gridPos; // (its place on the grid, for the start that's next)
            public int nextCorner; public float lastTrackS; public float latRate;
            public bool passedRestart; public float prevGapToPlayer = float.NaN; public bool stoppedOnTrack;
            public bool active = true; // (the safety car: out on the track)
        }

        public enum Phase { Grid, Formation, Lights, Racing, Finished }
        public enum Control { Green, SafetyCar, ScIn, Restart, Vsc, VscEnding, Red, Waiting } // (Red: slowly to the pit lane; Waiting: in line there)
        public enum Flag { None, Formation, Green, Blue, Yellow, DoubleYellow, SafetyCar, ScIn, Vsc, VscEnding, Chequered, Red, Waiting, StandingStart, RollingStart }

        public Phase phase = Phase.Grid; public Control control = Control.Green;
        public float phaseT, raceT, goDelay = 1.2f, controlT; public int lightsOn;
        public bool gridReady { get { return phase == Phase.Formation && linedT > 0; } } // (every other car is back in its slot)
        public readonly List<Car> cars = new List<Car>();    // everyone in the race, the player too
        public Car player; public Car sc, mc;                 // the safety car and the medical car (not in `cars`)
        public enum Rc { Info, Amber, Red, Green } public System.Action<string, Rc> rc = (t, k) => { }; // (race control's messages, for the bar at the top of the screen)
        public bool raceOver; public float playerPenalty { get { return player.penalty; } }
        public int limitStrikes; public float vscDelta; float vscFast; public bool playerDnf;
        float flagUntil; Flag shortFlag = Flag.None; float formT, linedT, lastBlue = -99, lastContact = -99, lastNoPassMsg = -99;
        float scClearAt, scLeaderBehindT, playerSlowT, comingT; Car giveBackTo; float giveBackUntil; string giveBackWhy;
        float playerStillT; bool playerIncident;

        // ---- yellow flags: an incident somewhere, and the marshal sectors (about 400 m each) ----
        class Inc { public float s; public bool dbl; public Car car; public float until; }
        readonly List<Inc> incidents = new List<Inc>();
        public int sectors = 16;

        // ======================================================================================== setup
        public void SlotPose(int k, out float s, out float lat) { s = -(8f + 8f * k); lat = (k % 2 == 0 ? 1f : -1f) * Mathf.Min(2.9f, half - 2.2f); }
        public int IndexAt(float s) { float m = s % L; if (m < 0) m += L; return Mathf.Clamp((int)(m / L * N), 0, N - 1); }
        // the air the cars ahead leave for this one: the tow (0–1, by time behind, as the other cars get it) and how dirty the
        // air is (0–1, only right behind). Both fade to the side: a car length to the side there's little left of either.
        public void Wake(Car c, out float tow, out float dirty)
        {
            tow = dirty = 0; if (phase != Phase.Racing && phase != Phase.Formation || c.inPit || c.v < 22f) return;
            foreach (var o in road)
            {
                if (o == c || o.inPit || o.retired || o.v < 22f) continue;
                float gap = Wrapped(o.s - c.s) - LEN; if (gap < -1f || gap > 170f) continue; gap = Mathf.Max(0, gap);
                float secs = gap / Mathf.Max(10f, c.v), ad = Mathf.Abs(o.lat - c.lat), side = Mathf.Clamp01(1f - (ad - 0.8f) / (1.4f + 0.02f * gap));
                tow = Mathf.Max(tow, Mathf.Clamp01((1.9f - secs) / 1.0f) * side); dirty = Mathf.Max(dirty, Mathf.Clamp01(1f - secs / 0.8f) * side);
            }
        }
        public float Wrapped(float gap) { gap %= L; if (gap > L / 2) gap -= L; else if (gap < -L / 2) gap += L; return gap; }
        float Pos(float s) { float m = s % L; return m < 0 ? m + L : m; }
        float R() { return (float)rnd.NextDouble(); }

        public void Begin()
        {
            sectors = Mathf.Clamp(Mathf.RoundToInt(L / 420f), 8, 24); Zones();
            for (int k = 0; k < cars.Count; k++)
            {
                var c = cars[k]; c.startPos = c.gridPos = k; SlotPose(k, out c.slotS, out c.slotLat);
                if (!c.isPlayer) { c.s = c.slotS; c.lat = c.slotLat; c.v = 0; }
                c.lastTrackS = c.s; c.nextCorner = NextCornerAfter(Pos(c.s));
                c.pitAt = 0.6f + R() * 0.16f; c.launch = 0.95f + R() * 0.07f; c.nerve = -6f + 20f * R(); c.read = 0.72f + 0.5f * R(); c.thinkT = 3f * R(); if (c.aggr < 0) c.aggr = R(); c.offWant = c.lat - LineAt(c.s);
            }
            grid.Clear(); grid.AddRange(cars);
            sc = new Car { code = "SC", team = "Safety car", isSafetyCar = true, active = false, skill = 1f };
            MedicalSetup();
            phase = Phase.Grid; phaseT = 0; if (wx != null && wx.on) rc("Risk of rain for this race is " + (wx.plan == RLWeather.CHANGEABLE ? 60 : 100) + "%", Rc.Info);
        }
        int NextCornerAfter(float pos) { for (int k = 0; k < cornerS.Length; k++) if (cornerS[k] > pos) return k; return 0; }

        // the tyres to start on: softs for a short race, otherwise most on mediums
        public int StartCompound(Car c)
        {
            if (wx != null && wx.on) { float w = 0; for (int k = 0; k < 7; k++) w += wx.ahead[k] / 7f; int b = RLWeather.Best(Mathf.Max(w, wx.meanLine)); if (b > 2) return b; }
            float km = laps * L / 1000f;
            if (km < 45f) return 0;
            return R() < 0.3f ? 0 : R() < 0.85f ? 1 : 2;
        }
        public static float TyreGrip(int compound, float wear) { return CompGrip[Mathf.Clamp(compound, 0, 4)] * (1f - 0.11f * wear * wear); }

        // ======================================================================================== the step
        readonly List<Car> grid = new List<Car>(); float gridBase, goAt, goS; public bool restarting; // (who lines up for the start that's next, which lap's line they line up at, and when the last one was; restarting: it's one after a red flag)
        float Gone { get { return raceT - goAt; } } // (s since the lights went out)
        public bool botPlayer;  // (tests: the player's car is driven like the others)
        public void Step(float dt, float now)
        {
            tNow = now; phaseT += dt;
            if (phase == Phase.Grid)
            {
                if (delayed) { Delay(dt, now); return; } if (phaseT > 1.5f && !restarting && !delayDone && TooWet) { delayed = delayDone = true; delayT = 0; rc("Delayed start", Rc.Amber); onDelayed(); return; }
                if (phaseT > 3.5f)
                {
                    phaseT = 0;
                    if (formation) { phase = Phase.Formation; gridBase = L; formT = 0; linedT = 0; comingT = 0; playerSlowT = 0; ShowFlag(Flag.Formation, 3f, now); say(player.startPos == 0 ? "You lead the formation lap: a steady pace, then stop in your grid slot" : "Formation lap: follow " + cars[player.startPos - 1].code + " · no overtaking, then stop in your grid slot", 5f); }
                    else { phase = Phase.Lights; lightsOn = 0; }
                }
                return;
            }
            if (phase == Phase.Formation) { Formation(dt, now); return; }
            if (phase == Phase.Lights)
            {
                lightsOn = Mathf.Min(5, 1 + (int)phaseT);
                if (restarting) raceT += dt;
                if (phaseT > 5f + goDelay)
                {
                    phase = Phase.Racing; phaseT = 0; lightsOn = 0; if (!restarting) raceT = 0; goAt = raceT; goS = restarting ? gridBase : 0; if (restarting) { control = Control.Green; controlT = 0; foreach (var c in cars) { c.passSide = 0; c.passCar = null; c.tryWait = 0; c.offWant = c.lat - LineAt(c.s); c.launchDelay = 0.16f + R() * 0.35f; c.inLine = false; } } ShowFlag(Flag.Green, 2.5f, now);
                    foreach (var c in cars) { if (!restarting) c.lapStartT = 0; c.lastTrackS = c.s; c.nextCorner = NextCornerAfter(Pos(c.s)); c.prevGapToPlayer = float.NaN; }
                    onLightsOut(); restarting = false;
                }
                return;
            }
            raceT += dt; controlT += dt; road.Clear(); road.AddRange(cars); if (mc.active && !mc.inPit) road.Add(mc);
            RaceControl(dt, now);
            for (int a = 0; a < cars.Count; a++) { var c = cars[a]; if (!c.isPlayer || botPlayer) Drive(c, dt, now); Laps(c); }
            if (sc.active) DriveSafetyCar(dt);
            if (mc.active) DriveMedicalCar(dt);
            PlayerRules(dt, now);
        }

        // ======================================================================================== formation lap
        void Formation(float dt, float now)
        {
            formT += dt; if (restarting) raceT += dt; bool allLined = true; if (mc.active && !restarting) { MedicalFormation(dt); allLined = mc.lined; }
            // (taking far too long — someone stopped in the wrong place: everyone into their slots)
            if (formT > L / 14f + 70f) foreach (var c in grid) if (!c.isPlayer || botPlayer) { c.lined = true; c.s = c.slotS + gridBase; c.lat = c.slotLat; c.v = 0; }
            if (formT > L / 14f + 70f && !mc.lined && !restarting) { mc.lined = true; mc.s = mc.slotS + L; mc.lat = 0; mc.v = 0; }
            // The field in grid order: everyone at the same brisk pace, each keeping its gap to the car that starts in front of
            // it (a bigger gap the faster they go, closing up for the grid), quicker for a while if it has dropped back.
            // A player who is out of place (ahead of cars that start in front, or crawling) is driven round, not queued behind.
            bool crawling = player.v < 9f && formT > 14f && player.slotS + gridBase - player.s > 60f; playerSlowT = crawling ? playerSlowT + dt : 0;
            for (int k = 0; k < grid.Count; k++)
            {
                var c = grid[k];
                if (c.isPlayer && !botPlayer) continue;
                if (c.lined) { c.v = 0; c.acc = 0; continue; }
                allLined = false;
                float target = c.slotS + gridBase, rem = target - c.s; int i = IndexAt(c.s);
                float pace = Mathf.Min(vline[i] * cf * 0.72f, 54f), vt = pace;
                if (k == 0 && grid.Count > 1) { var tail = grid[grid.Count - 1]; if (tail.isPlayer && grid.Count > 2) tail = grid[grid.Count - 2]; float spread = c.s - tail.s; vt *= Mathf.Clamp(1.15f - (spread / grid.Count - 24f) * 0.012f, 0.72f, 1f); } // (the leader waits for a strung-out field)
                // the car to follow: the one that starts ahead (not the player while they're out of place)
                Car lead = null; for (int q = k - 1; q >= 0 && lead == null; q--) { var o = grid[q]; if (o.isPlayer && !botPlayer && (playerSlowT > 3f || o.s < c.s - 2f || o.s > c.s + 220f)) continue; lead = o; }
                if (!restarting && formT < 0.35f * k) vt = 0;                              // (pulling away one after another)
                else if (lead != null)
                {
                    float gap = lead.s - c.s, keepGap = rem < 160f || lead.lined ? 7.2f : 8.5f + 0.32f * c.v;
                    if (gap > keepGap + 14f) vt = Mathf.Min(vline[i] * cf * 0.88f, pace * 1.3f);   // (catching up)
                    vt = Mathf.Min(vt, Mathf.Max(0, lead.v + (gap - keepGap) * 0.7f));
                }
                // the player where they shouldn't be, right in front: round them, on the side with more room
                float round = 0; bool beside = false;
                if (!botPlayer && player != lead)
                {
                    float gp = Wrapped(player.s - c.s), dl = player.lat - c.lat;
                    if (gp > -6f && gp < 45f)
                    {
                        round = player.lat > 0 ? -1 : 1; beside = true;
                        if (Mathf.Abs(dl) < 2.3f && gp > 0 && gp < 26f) vt = Mathf.Min(vt, Mathf.Max(gp > 7f ? 4f : 0f, Mathf.Max(0, player.v) + (gp - 7f) * 0.9f));
                    }
                }
                vt = Mathf.Min(vt, Mathf.Sqrt(2f * 4.5f * Mathf.Max(0, rem - 0.25f)));
                if (rem < 0.4f && c.v < 2.5f) { c.lined = true; c.v = 0; c.s = target; c.lat = c.slotLat; continue; }
                float before = c.v;
                c.v = c.v < vt ? Mathf.Min(vt, c.v + 9f * dt) : Mathf.Max(vt, c.v - 22f * dt);
                if (lead != null && lead.s - c.s < 5.4f && !beside) c.v = Mathf.Min(c.v, lead.v * 0.8f); // (never into the car ahead; and never shoved backwards by it)
                c.acc = (c.v - before) / dt;
                // weaving on the straights to warm the tyres; into the grid slot's side for the last 250 m
                float want = rem < 250f ? c.slotLat : vline[i] > 60f && c.v > 15f ? Mathf.Sin(formT * 1.25f + c.gridPos * 1.7f) * Mathf.Min(2.4f, half - 2f) : Mathf.Clamp(line[i] * 0.6f, -(half - 1.5f), half - 1.5f);
                if (beside) want = Mathf.Clamp(player.lat + round * 2.9f, -(half - 0.9f), half - 0.9f);
                c.latRate = Mathf.Clamp((want - c.lat) * 1.8f, beside ? -3.4f : -2.2f, beside ? 3.4f : 2.2f) * Mathf.Clamp01(Mathf.Max(c.v, beside ? 4f : 0f) / 8f);
                c.lat += c.latRate * dt; c.s += c.v * dt;
            }
            // the player: no overtaking on the formation lap (slow down and they come back past)
            if (now - lastNoPassMsg > 5f && !botPlayer)
            {
                Car behind = null; foreach (var c in grid) if (!c.isPlayer && c.gridPos < player.gridPos && !c.lined && player.s - c.s > 4f && player.s - c.s < 120f) { behind = c; break; }
                if (behind != null && player.v > 3f) { lastNoPassMsg = now; say("You're ahead of " + behind.code + ": ease off, they'll come back past you", 3.5f); }
                else if (playerSlowT > 3f) { lastNoPassMsg = now; say("Too slow: the cars behind can go past. Get back to P" + (player.gridPos + 1) + " before the grid", 3.5f); }
                else if (player.gridPos > 0 && grid[player.gridPos - 1].s - player.s > 130f && formT > 12f) { lastNoPassMsg = now; say("Close up to " + grid[player.gridPos - 1].code + ", " + Mathf.RoundToInt(grid[player.gridPos - 1].s - player.s) + " m ahead", 3f); }
            }
            if (allLined)
            {
                linedT += dt;
                float ps = player.slotS + gridBase;
                bool inSlot = PlayerInSlot() || player.retired;
                bool coming = !botPlayer && player.v > 6f && Wrapped(ps - player.s) > 0; if (coming) comingT += dt;
                if ((inSlot && linedT > 1.2f) || linedT - comingT > 20f || linedT > 100f)
                {
                    foreach (var c in grid) if (!c.isPlayer || botPlayer) { if (!restarting) c.s -= L; c.lined = false; c.lastTrackS = c.s; }
                    if (mc.lined && !restarting) { mc.s -= L; mc.lined = false; }
                    if (botPlayer) player.lastTrackS = player.s;
                    phase = Phase.Lights; phaseT = 0; lightsOn = 0;
                    onGridReady();
                }
                else if (linedT > 2f && (int)(linedT * 2) % 8 == 0) say("Stop in your grid slot: P" + (player.gridPos + 1) + ", " + Mathf.Max(0, Mathf.RoundToInt(Wrapped(ps - player.s))) + " m", 1f);
            }
        }

        // ======================================================================================== the road ahead, as a driver sees it
        // Every braking zone of the lap: where it starts, where the corner is over, which side is the inside, how hard the
        // stop is. Worked out once from the racing line's speeds.
        public bool[] inCorner; public float[] toBrake; public int[] insideOf; public float[] stopOf;
        void Zones()
        {
            float ds = L / N; int w = Mathf.Max(2, (int)(18f / ds)), far = (int)(420f / ds);
            // (the line with its small wobbles taken out: the cars point where it goes)
            { int r = Mathf.Max(1, (int)(5f / ds)); for (int pass = 0; pass < 2; pass++) { var sm = new float[N]; float sum = 0; for (int k = -r; k <= r; k++) sum += line[(k + N) % N]; for (int i = 0; i < N; i++) { sm[i] = sum / (2 * r + 1); sum += line[(i + r + 1) % N] - line[(i - r + N) % N]; } line = sm; } }
            inCorner = new bool[N]; toBrake = new float[N]; insideOf = new int[N]; stopOf = new float[N];
            for (int i = 0; i < N; i++) toBrake[i] = -1;
            var starts = new List<int>(); var ins = new List<int>(); var stop = new List<float>();
            for (int i = 0; i < N; i++)
            {
                float v = vline[i]; if (v > 74f) continue;
                bool low = true; for (int k = 1; k <= w && low; k++) if (vline[(i + k) % N] < v || vline[(i - k + N) % N] <= v) low = false;
                if (!low) continue;
                // back up the road to the fastest point before it (it stops where the speed starts falling again)
                float top = v; int q = i; for (int k = 1; k < far; k++) { int j = (i - k + N * 2) % N; if (vline[j] < top - 1.5f) break; top = Mathf.Max(top, vline[j]); }
                if (top - v < 4f) continue;
                int back = 0; while (back < far && vline[(q - 1 + N) % N] < top * 0.985f) { q = (q - 1 + N) % N; back++; }
                int e = i, on = 0; while (on * ds < 30f || on * ds < 160f && vline[(e + 1) % N] < v * 1.15f) { e = (e + 1) % N; on++; }
                for (int k = 0; k <= back + on; k++) inCorner[(q + k) % N] = true;
                float bend = Mathf.Abs(line[i]) > 0.6f ? line[i] : line[i] - line[q];
                int had = starts.IndexOf(q); if (had >= 0) { if (top - v > stop[had]) stop[had] = top - v; continue; } // (one long stop with two apexes)
                starts.Add(q); ins.Add(bend >= 0 ? 1 : -1); stop.Add(top - v);
            }
            { var ord = new int[starts.Count]; for (int k = 0; k < ord.Length; k++) ord[k] = k; System.Array.Sort(ord, (x, y) => starts[x].CompareTo(starts[y])); var a = new List<int>(starts); var b = new List<int>(ins); var c = new List<float>(stop); for (int k = 0; k < ord.Length; k++) { starts[k] = a[ord[k]]; ins[k] = b[ord[k]]; stop[k] = c[ord[k]]; } }
            if (starts.Count == 0) { for (int i = 0; i < N; i++) { toBrake[i] = 9999; insideOf[i] = 1; } return; }
            for (int n = 0; n < starts.Count; n++)
            {
                int from = starts[(n + starts.Count - 1) % starts.Count], to = starts[n], len = (to - from + N) % N; if (len == 0) len = N;
                for (int k = 0; k < len; k++) { int j = (to - k + N) % N; toBrake[j] = k * ds; insideOf[j] = ins[n]; stopOf[j] = stop[n]; }
            }
            // (inside a corner: that corner's own side, not the next one's)
            for (int n = 0; n < starts.Count; n++) for (int k = 0, j = starts[n]; k < N && inCorner[j]; k++, j = (j + 1) % N) { if (k > 0 && starts.Contains(j)) break; insideOf[j] = ins[n]; stopOf[j] = stop[n]; }
        }
        float LineAt(float s) { float f = Pos(s) / L * N; int i = Mathf.Clamp((int)f, 0, N - 1), j = (i + 1) % N; return line[i] + (line[j] - line[i]) * (f - i); }
        // the path a car follows: the racing line — or, with someone alongside, the line kept far enough from the edges that two fit
        float Path(float s, float pair) { float l = LineAt(s); if (pair <= 0) return l; float m = half - 1.2f - WIDE / 2; return l + (Mathf.Clamp(l, -m, m) - l) * pair; }
        static float Brakes(float v) { return Mathf.Min(54f, 21f + 0.0052f * v * v); }      // what the brakes and the air can do at this speed (m/s²)
        // the fastest you can go and still never run into a car `gap` m ahead doing vA, if it stops as hard as it can
        static float Safe(float v, float vA, float gap, float room, float t = 0.1f)
        {
            float b = Brakes(Mathf.Min(v, vA + 12f)) * 0.8f;
            float q = vA * vA + 2f * b * (gap - room) + b * b * t * t;
            return q <= 0 ? Mathf.Max(0, vA - 6f) : Mathf.Max(0, Mathf.Sqrt(q) - b * t);
        }

        // ======================================================================================== one of the other cars
        // How they race, in the order a driver thinks about it:
        //   1 the racing line, at their own pace (tyres, damage, a good or a scruffy lap)
        //   2 never into the car in front; in its tow on a straight, short of grip behind it in fast corners
        //   3 a car alongside gets a car's width, always
        //   4 a corner takes two cars side by side at the most: whoever isn't properly alongside by the braking point, or is
        //     the third one, lifts and slots in behind
        //   5 passing is planned: out of the tow on a straight, inside for the next corner, or a late lunge into a big stop
        //   6 defending: one move to the inside, before braking
        public float LEN = 5.6f, WIDE = 2.3f;                               // how long this year's cars are, and how far apart two run side by side (m)
        void Drive(Car c, float dt, float now)
        {
            if (c.retired) { c.v = 0; c.acc = 0; return; }
            if (c.inPit) { Pit(c, dt); return; }
            int i = IndexAt(c.s);
            float lim = half - 1.15f, pr = c.pair, l0 = Path(c.s, pr), lp = Mathf.Clamp(Path(c.s + c.v * 0.35f, pr), -lim, lim), off = c.lat - l0;
            float want = 0, vt = vline[i] * cf * c.skill * (1f + c.form);  // (want: how far off the line to be)
            bool corner = inCorner[i]; float toB = toBrake[i]; int inside = insideOf[i]; bool lap1 = c.s < goS + L * 0.9f && Gone < 100f;
            // tyres (worn or harder: slower through the corners) and damage
            float g = TyreGrip(c.compound, c.wear); vt *= 1f + (Mathf.Sqrt(g) - 1f) * (vline[i] < 75f ? 1f : 0.35f);
            float wet = WaterUnder(c), wg = wet > 0 || c.compound > 2 ? RLWeather.Grip(c.compound, wet) : 1f;
            if (wg < 1f) vt *= 1f + (Mathf.Sqrt(wg) - 1f) * Mathf.Lerp(1f, 0.4f, (vline[i] - 58f) / 32f); // (rain: slower everywhere, most of all where it's twisty)
            vt *= 1f - 0.06f * c.damage;
            if (c.finished) vt = Mathf.Min(vt, 50f);                       // the lap back to the pits
            if (c.bump > 0) { c.bump -= dt; vt *= 0.9f; }
            int yel = YellowAt(c.s); bool red = control == Control.Red || control == Control.Waiting, sc_ = control == Control.SafetyCar || control == Control.ScIn || red;
            bool noPass = yel > 0 || control != Control.Green && !(control == Control.Restart && c.passedRestart);
            // (the player owes this car the place, or is crawling along: it may go past them whatever the flags say)
            bool pastPlayer = c == giveBackTo || playerSlowT > 1.5f;
            if (yel == 1) vt *= 0.95f; else if (yel == 2) vt *= 0.8f;
            if (control == Control.Vsc || control == Control.VscEnding && controlT < 4f) vt *= 0.62f;
            if (!c.finished && !red && !resuming && !restarting) Mistakes(c, i, now);
            if (Trouble(c, i, dt)) return;
            if (Gone > c.launchDelay) Strategy(c);
            if (c.tryWait > 0) c.tryWait -= dt;

            // ---- who's where ----
            Car ahead = null, L1 = null, R1 = null, chaser = null, queue = null; float gapA = 260f, qGap = 9999, gapC = 999, oA = 0; bool lapping = false; float push = 0;
            Car over1 = null; int abreast = 0; float rearmost = 999;       // (cars alongside whose nose is in front of ours)
            float wF = LEN + 0.65f + 0.05f * c.v, near2 = WIDE - 0.35f;
            foreach (var o in road)
            {
                if (o == c || o.inPit || o.retired && o.recovered) continue;
                float gap = Wrapped(o.s - c.s); if (gap > 260f || gap < -60f) { if (gap > 0 && gap < qGap && o != mc && !o.retired && o.trouble == 0 && !(o.isPlayer && pastPlayer)) { qGap = gap; queue = o; } continue; }
                float ov = Mathf.Max(0, o.v), oOff = o.lat - Path(o.s, pr), dl = Mathf.Abs(gap) < 9f ? o.lat - c.lat : oOff - off; if (gap >= 9f && gap < 26f && Mathf.Abs(o.lat - c.lat) < Mathf.Abs(dl)) dl = o.lat - c.lat;
                float ad = Mathf.Abs(dl);
                if (gap > 0 && gap < qGap && o != mc && !o.retired && o.trouble == 0 && !(o.isPlayer && pastPlayer)) { qGap = gap; queue = o; }
                if (gap < 0 && o.s - c.s > L * 0.5f && gap > -30f && ov > c.v - 2) lapping = true;
                if (gap < 0 && -gap < gapC && ad < 3.2f && !o.finished) { gapC = -gap; chaser = o; }
                // in my way (the strip of road I'm on, or moving to)
                float lo = Mathf.Min(0, c.offWant - off) - near2, hi = Mathf.Max(0, c.offWant - off) + near2;
                bool alongside = Mathf.Abs(gap) < LEN && ad > 1.5f;
                if (gap > 0 && gap < gapA && !alongside && (ad < near2 || gap < 45f && dl > lo && dl < hi)) { gapA = gap; ahead = o; oA = oOff; }
                // beside me
                float wB = LEN + 0.65f + Mathf.Clamp((ov - c.v) * 0.6f, 0, 8f);
                if (gap < wF && gap > -wB && ad > 1.3f && ad < 5.4f)
                {
                    if (dl > 0) { if (L1 == null || oOff < L1.lat - Path(L1.s, pr)) L1 = o; } else if (R1 == null || oOff > R1.lat - Path(R1.s, pr)) R1 = o;
                    if (gap > 0 || gap == 0 && o.startPos < c.startPos) if (gap < LEN + 0.6f) { abreast++; if (gap < rearmost) { rearmost = gap; over1 = o; } }
                }
                if (Mathf.Abs(gap) < LEN + 0.3f && ad < WIDE - 0.1f) push += (dl > 0 || dl == 0 && c.startPos < o.startPos ? -1f : 1f) * (WIDE - 0.1f - ad);
            }
            if (sc.active) { float gsc = Wrapped(sc.s - c.s); if (gsc > 0 && gsc < qGap) { qGap = gsc; queue = sc; } if (gsc > 0 && gsc < 320f) vt = Mathf.Min(vt, Safe(c.v, sc.v, gsc, 16f)); }
            bool pressed = gapC < 5f + c.v * 0.5f;                          // someone right behind
            float vA = ahead != null ? Mathf.Max(0, ahead.v) : 0;
            bool slowOne = ahead != null && (vA < 10f && c.v > vA + 1f || ahead.trouble != 0 || ahead.retired || ahead.finished && !c.finished || ahead == mc || ahead.isPlayer && pastPlayer);

            // ---- the tow, and the dirty air ----
            float tow = 0;
            if (ahead != null && Gone > 5f)
            {
                float secs = gapA / Mathf.Max(10f, c.v);
                if (!corner && c.v > 45f) { tow = Mathf.Clamp01((1.9f - secs) / 1.0f) * (noPass ? 0.3f : 1f); vt *= 1f + 0.07f * tow; }
                else if (corner && vline[i] > 32f && c.passSide == 0) vt *= 1f - 0.016f * Mathf.Clamp01(1f - secs / 0.8f);
            }

            if (c.passSide != 0 && !corner && !noPass) { tow = Mathf.Max(tow, 0.6f); if (ahead == null) vt *= 1.03f; } // (alongside: the extra power is still on)

            // ---- going for a pass ----
            Car tgt = c.passSide != 0 ? c.passCar : null;
            if (tgt != null)
            {
                float gT = Wrapped(tgt.s - c.s); c.passHold -= dt; if (gT < 6f) c.passHold = Mathf.Max(c.passHold, 1.5f);
                bool done = gT < -LEN - 1.9f, off2 = c.passHold <= 0 || tgt.inPit || tgt.retired && tgt.recovered || gT > 45f || noPass && !(tgt == mc || tgt.trouble != 0 || tgt.retired || tgt.v < 8f || tgt.isPlayer && pastPlayer);
                // not properly alongside when it's time to brake: no
                if (!done && corner && !c.lunge && gT > (lap1 ? 4.2f : 3.2f) && tgt.v > 8f && tgt.trouble == 0) off2 = true;
                if (!done && c.lunge && !corner && toB > 60f) off2 = off2 || gT > 0; // (the lunge is over by the exit)
                if (done || off2) { c.passSide = 0; c.passCar = null; tgt = null; if (!done) c.tryWait = 0.8f + 1.4f * R(); c.lunge = false; }
            }
            if (tgt == null && ahead != null && c.tryWait <= 0 && Gone > c.launchDelay + 1.2f && (!noPass || slowOne) && !(c.wantPit && !slowOne))
            {
                float rel = c.v - vA, tB = toB / Mathf.Max(15f, c.v); bool go = false, lunge = false;
                if (slowOne) go = gapA < 12f + Mathf.Max(0, rel) * 2.2f;
                else if (!corner && gapA < 8f + c.v * 0.22f)
                {
                    // out of the tow, if that gets me alongside before the braking point
                    float gain = rel + 1.6f * tow; float left = gapA - gain * tB;
                    go = tB > (lap1 ? 1.4f : 0.8f) && rel > -0.8f && (left < 3f || lap1 && gapA < 10f && rel > 0.8f) && gapA < 9f + Mathf.Max(0, rel) * 1.3f;
                }
                else if (!corner && !lap1 && stopOf[i] > 24f && toB < 34f && toB > 6f && gapA < 9.5f + 3f * c.aggr && inside * (oA + lp) < lim - WIDE)
                { if (c.lungeAt != (int)((c.s + toB) / 40f)) { c.lungeAt = (int)((c.s + toB) / 40f); if (R() < 0.10f + 0.3f * c.aggr) go = lunge = true; } }
                if (go)
                {
                    int side = 0; for (int t = 0; t < 2 && side == 0; t++) { int way = ahead == mc && Mathf.Abs(mc.lat) > 0.8f ? (mc.lat > 0 ? -1 : 1) : inside, sd = t == 0 ? way : -way; if (lunge && t == 1) break; if (t == 1 && !slowOne && toB < 140f) break; if (Clear(c, ahead, sd, lim, gapA, toB)) side = sd; }
                    if (side != 0) { c.passSide = side; c.passCar = tgt = ahead; c.passHold = slowOne ? 5f : 9f; c.lunge = lunge; }
                    else c.tryWait = slowOne ? 0.1f : 0.5f;
                }
            }

            // ---- defending: one move, before the braking point, if someone's coming ----
            if (c.defend != 0 && (corner && toB > 60f || c.passSide != 0 || !corner && toB > 330f)) c.defend = 0;
            if (chaser != null && !noPass && !corner && toB > 40f && toB < 260f && c.passSide == 0 && L1 == null && R1 == null)
            {
                int key = (int)((c.s + toB) / 40f);
                if (c.defendAt != key && gapC < 7f + 0.14f * c.v && chaser.v > c.v + 0.6f && stopOf[i] > 14f) { c.defendAt = key; if (R() < 0.35f + 0.45f * c.aggr) c.defend = inside; }
            }

            // ---- where on the road ----
            if (c.passSide != 0 && tgt != null) { float oT = tgt.lat - Path(tgt.s, pr); want = oT + c.passSide * (WIDE + 0.15f); }
            else if (c.defend != 0) want = Mathf.Clamp(c.defend * (lim * 0.42f), -lim, lim) - lp;
            if (c.defend != 0 && corner) { vt *= 0.985f; want *= 0.6f; }    // (a tighter way in: slower through it)
            if (c.slipT > 0) { c.slipT -= dt; want -= inside * 1.5f; vt *= 0.94f; } // (a lock-up: deep, and slow out)
            // off the grid: straight ahead to begin with, then wherever there's room
            if (lap1 && Gone < 2.2f + c.launchDelay && c.passSide == 0) want = c.slotLat - lp;
            if (lapping && control == Control.Green && !corner) { want = (lp > 0 ? -1f : 1f) * 2.6f; vt *= 0.95f; }
            // side by side: the pair share the line between them, each with a car's width
            c.pair = Mathf.MoveTowards(pr, L1 != null || R1 != null || c.passSide != 0 && gapA < 14f ? 1f : 0f, dt * 2.2f);
            if (L1 != null && R1 != null)
            {
                float a = L1.lat - Path(L1.s, pr), b = R1.lat - Path(R1.s, pr); want = (a + b) / 2;
            }
            else if (L1 != null) { float a = L1.lat - Path(L1.s, pr); want = Mathf.Min(Mathf.Min(want, a - WIDE), Mathf.Max(-WIDE / 2, a - WIDE - 0.5f)); }
            else if (R1 != null) { float b = R1.lat - Path(R1.s, pr); want = Mathf.Max(Mathf.Max(want, b + WIDE), Mathf.Min(WIDE / 2, b + WIDE + 0.5f)); }
            if (push != 0) want = off + Mathf.Clamp(push * 5f, -2.4f, 2.4f);

            // ---- how fast: behind the car in front... ----
            if (ahead != null)
            {
                float room = LEN + 0.9f + 0.03f * c.v + (ahead.isPlayer ? 1.2f : 0);
                bool clearOfIt = Mathf.Abs(ahead.lat - c.lat) > near2 && c.passSide != 0;
                if (!clearOfIt) {
                    // (hunting: right up into the tow, ready to pull out)
                    bool hunt = !corner && !noPass && toB > c.v * 0.7f && c.tryWait <= 0 && !c.wantPit;
                    vt = Mathf.Min(vt, Safe(c.v, vA, gapA, c.passSide != 0 ? LEN + 0.6f : hunt ? LEN + 1.6f : room, c.passSide != 0 || hunt ? 0.03f : 0.1f));
                }
                // (a stopped car dead ahead and no way round: wait, don't nudge it)
                if (gapA < LEN + 0.4f && Mathf.Abs(ahead.lat - c.lat) < 1.9f) vt = Mathf.Min(vt, vA * 0.9f);
            }
            // ...and into a corner no more than two side by side: the one who isn't properly alongside gives way
            if (over1 != null && !noPass || over1 != null && corner)
            {
                bool near = corner || toB < 60f + c.v * 2f; bool third = abreast >= 2 || L1 != null && R1 != null;
                float must = lap1 ? 4.4f : 3.4f; if (c.passSide != 0 && c.lunge) must = 4.6f; if (over1.isPlayer) must -= 0.4f;
                if (near && over1.v > 6f && (third || rearmost > must && corner)) { vt = Mathf.Min(vt, Mathf.Max(third ? over1.v - 7f : over1.v - 3f, 8f)); if (c.passSide != 0) { c.passSide = 0; c.passCar = null; c.lunge = false; c.tryWait = 1f; } }
                else if (corner && rearmost > 0.8f) vt = Mathf.Min(vt, vline[i] * cf * c.skill * 0.985f); // (it sorts itself out by the exit)
            }
            if (c.lunge && corner && toB > 60f) vt *= 1.0f; else if (c.lunge) vt *= 1.035f;    // (later on the brakes)

            // no overtaking: stay behind whoever's ahead in the queue (slowed or stopped cars may still be passed)
            if (noPass && queue != null)
            {
                bool follow = sc_ || control == Control.Restart || queue.v > 8f;
                if (c == giveBackTo && ahead != null && ahead.isPlayer) follow = false;
                if (follow)
                {
                    if (resuming && !c.passedExit) { vt = Mathf.Min(vt, 32f); if (Wrapped(c.s - pitExitS) > 260f && Wrapped(c.s - pitExitS) < L * 0.5f) c.passedExit = true; } // (gently away from the pits, all in one line)
                    float keep = queue.isSafetyCar ? 28f : sc_ || control == Control.Restart ? 13f : 9f;
                    if (qGap < keep + 30f) { vt = Mathf.Min(vt, Mathf.Max(0, queue.v + (qGap - keep) * 0.9f)); if (resuming) vt = Mathf.Min(vt, Safe(c.v, queue.v, qGap, LEN + 3f)); if (c.passSide != 0 && qGap < keep + 10f) { c.passSide = 0; c.passCar = null; } }
                    if (sc_ && L1 == null && R1 == null) want = Mathf.Lerp(want, queue.lat - lp, 0.5f);
                }
            }
            // under the safety car: close up at a steady pace, no faster than the cars can safely go
            if (red) { vt = Mathf.Min(vt, Mathf.Min(vline[i] * cf * 0.72f, 58f)); if (!c.finished) c.wantPit = true; }
            else if (sc_) vt = Mathf.Min(vt, vline[i] * cf * 0.9f);
            if (control == Control.Restart && !c.passedRestart && Leader() == c && Pos(c.s) < L - 320f) vt = Mathf.Min(vt, ScPace(i));
            // to the pit lane: over to its side, and down to the entry speed
            if (c.wantPit && hasPit)
            {
                float toEntry = Pos(pitEntryS - Pos(c.s));
                if (toEntry < 220f) { want = pitSide * (half - 1.3f) - lp; vt = Mathf.Min(vt, Mathf.Sqrt(26f * 26f + 2f * 15f * toEntry)); }
            }
            // the medical car, over at one side: a car's width of road between us
            if (mc.active && !mc.inPit)
            {
                float gm = Wrapped(mc.s - c.s);
                if (gm > -9f && gm < 25f + Mathf.Max(0, c.v - mc.v) * 3.5f) { int away = mc.lat > 0 ? -1 : 1; float by = mc.lat + away * (WIDE + 0.6f); if ((lp + want - by) * away < 0) want = by - lp; }
            }
            // on the road
            want = Mathf.Clamp(want, -lim - lp, lim - lp); c.offWant = want;
            if (vline[i] < 70f) vt *= 1f - 0.045f * Mathf.Clamp01(Mathf.Abs(off) / 3f);
            if (Gone < c.launchDelay) vt = 0;

            // ---- the pedals ----
            float drag = dragK * c.v * c.v * (1f - 0.28f * tow), acc = Mathf.Min(12.5f * accGrip * wg, accP * (1f + (c.lapsDone > 0 ? 0.36f : 0.08f) * tow) / (accMass * Mathf.Max(c.v, 8f))) * (Gone < 6f ? c.launch : 1f) - drag, before = c.v;
            c.v = c.v < vt ? Mathf.Min(vt, c.v + acc * dt) : Mathf.Max(vt, c.v - Brakes(c.v) * dt);
            c.acc = (c.v - before) / dt;
            // ---- the wheel: along the line, easing on and off it (never a sideways jump) ----
            float most = Mathf.Min(push != 0 ? 4.2f : c.passSide != 0 ? 3.2f : 2.6f, 0.16f * c.v), k = corner ? 1.9f : 1.5f;
            float rate = Mathf.Clamp((want - off) * k, -most, most);
            c.offRate = Mathf.MoveTowards(c.offRate, rate, (push != 0 ? 22f : 7f) * dt);
            float pos0 = Pos(c.s), lat0 = c.lat;
            // (nose to tail with a car that isn't going anywhere: back up a little, if there's room, and go round)
            c.stuckT = ahead != null && slowOne && c.v < 0.3f && gapA < LEN + 1.4f && c.launchDelay < Gone ? c.stuckT + dt : c.v > 1f ? 0 : c.stuckT; if (c.stuckT > 5f && c.v < 0.3f) { bool room = gapA < LEN + 2.6f; foreach (var o in road) if (o != c && !o.inPit) { float gb = Wrapped(c.s - o.s); if (gb > 0 && gb < LEN + 1.2f && Mathf.Abs(o.lat - c.lat) < 2.1f) room = false; } if (room) c.s -= 1.3f * dt; }
            c.s += c.v * dt;
            c.lat = Path(c.s, pr) + off + c.offRate * dt;
            float edge = half - 0.85f; if (Mathf.Abs(c.lat) > edge && Mathf.Abs(c.lat) > Mathf.Abs(lat0)) c.lat = Mathf.MoveTowards(lat0, Mathf.Sign(c.lat) * edge, 5f * dt);
            c.latRate = Mathf.Lerp(c.latRate, (c.lat - lat0) / dt, 1f - Mathf.Exp(-dt * 14f));
            // tyre wear: by distance, a little more when pushing in the corners
            c.wear = Mathf.Min(1f, c.wear + c.v * dt / 1000f * WearPerKm[Mathf.Clamp(c.compound, 0, 4)] * (vline[i] < 70f ? 1.2f : 0.9f) * (wx != null && wx.on ? RLWeather.Wear(c.compound, wet) : 1f));
            // into the pit lane
            if (c.wantPit && hasPit && Crossed(pos0, Pos(c.s), pitEntryS)) { c.inPit = true; c.pd = 0; c.pitBase = c.s; c.wantPit = false; c.served = false; c.inLine = control == Control.Red; c.passSide = 0; c.passCar = null; }
        }
        // is there road, and nobody in it, on that side of the car ahead?
        bool Clear(Car c, Car a, int side, float lim, float gap, float toB)
        {
            float to = a.lat + side * (WIDE + 0.15f); if (Mathf.Abs(to) > lim + 0.25f) return false;
            foreach (var o in road)
            {
                if (o == c || o == a || o.inPit || o.retired && o.recovered) continue;
                float g = Wrapped(o.s - c.s); if (g < -9f - Mathf.Max(0, o.v - c.v) * 1.2f || g > gap + 9f) continue;
                if (Mathf.Abs(o.lat - to) < WIDE - 0.2f) return false;
                if (toB < 380f && Mathf.Abs(g - gap) < 6.5f) return false;  // (there are two of them side by side already, and a corner coming)
            }
            return true;
        }
        static bool Crossed(float a, float b, float x) { return a <= b ? a < x && b >= x : a < x || b >= x; } // (along the lap, past x, the line included)

        // ---- when to stop for tyres, and which ones ----
        void Strategy(Car c)
        {
            if (!hasPit || c.wantPit || c.inPit || c.finished || c.retired || c.trouble != 0 || control == Control.Red || control == Control.Waiting || resuming) return;
            float left = laps * L - c.s, leftKm = left / 1000f;
            if (left < L * 0.85f) return;                                   // (not on the last lap)
            bool slow = control == Control.SafetyCar || control == Control.Vsc;
            if (wx != null && wx.on && Rain(c, left, slow)) return;
            bool go = c.wear > c.pitAt || c.damage > 0.4f || slow && c.wear > 0.3f && left > laps * L * 0.15f;
            if (!go) return;
            // the softest tyre that lasts to the end, else the hardest (and another stop later)
            int pick = 2; for (int k = 0; k < 3; k++) if (leftKm * WearPerKm[k] < 0.74f) { pick = k; break; }
            if (wx != null && wx.on) { float w = 0; for (int k = 0; k < 8; k++) w += wx.ahead[k] / 8f; int b = RLWeather.Best(w); if (b > 2) pick = b; }
            c.nextCompound = pick; c.noseChange = c.damage > 0.25f; c.wantPit = true;
        }
        // rain coming, going or already here: is it worth stopping for other tyres? What the next few laps would cost on these
        // and on the others, against what a stop costs. Some teams jump early, some hang on (nerve).
        float lapSecs, stopSecs;
        float Cost(int tyre, float secs, float read) { float sum = 0; int n = Mathf.Clamp(Mathf.RoundToInt(secs / 20f), 1, wx.ahead.Length); for (int k = 0; k < n; k++) sum += 20f * (1f / (1f + (Mathf.Sqrt(RLWeather.Grip(tyre, k == 0 ? wx.ahead[0] : wx.ahead[k] * read)) - 1f) * 0.75f) - 1f); return sum; }
        bool Rain(Car c, float left, bool slow)
        {
            if (raceT < c.thinkT || c.s - c.lastStopS < L * 0.8f) return false; c.thinkT = raceT + 2f + R();
            if (lapSecs <= 0) { for (int i = 0; i < N; i++) lapSecs += L / N / Mathf.Max(10f, vline[i] * cf); stopSecs = 2.6f + Mathf.Max(6f, pitLen / 22f - pitSpan / 62f); }
            float secs = Mathf.Min(left / L * lapSecs * 1.1f, 420f), stay = Cost(c.compound, secs, c.read); int best = c.compound; float least = stay;
            for (int k = 0; k <= RLWeather.FULLWET; k++) { if (k == 0 || k == 2) continue; if ((k < 3) == (c.compound < 3) && k < 3) continue; float q = Cost(k, secs, c.read); if (q < least) { least = q; best = k; } }
            if (best == c.compound || stay - least < (slow ? stopSecs * 0.5f : stopSecs) + c.nerve) return false;
            if (best < 3) { best = 2; for (int k = 0; k < 3; k++) if (left / 1000f * WearPerKm[k] < 0.74f) { best = k; break; } }
            c.nextCompound = best; c.noseChange = c.damage > 0.25f; c.wantPit = true; return true;
        }

        // ---- the pit lane: the limiter, the box, the crew, back out ----
        void Pit(Car c, float dt)
        {
            float limV = 22.2f, boxAt = boxPd.Length > 0 ? boxPd[Mathf.Clamp(c.teamIdx, 0, boxPd.Length - 1)] : pitLen * 0.5f;
            float vt = c.pd < limFrom ? Mathf.Sqrt(limV * limV + 2f * 14f * (limFrom - c.pd)) : c.pd <= limTo ? limV : 60f;
            if (RedPit(c, ref vt)) { }
            else if (!c.served)
            {
                bool busy = false; foreach (var o in cars) if (o != c && o.teamIdx == c.teamIdx && o.inBox) busy = true;
                float stopAt = busy ? boxAt - 9f : boxAt;
                vt = Mathf.Min(vt, Mathf.Sqrt(2f * 9f * Mathf.Max(0, stopAt - c.pd)));
                if (!c.inBox && !busy && c.pd >= boxAt - 0.3f && c.v < 1.5f)
                { c.inBox = true; c.v = 0; c.boxT = 0; c.boxDur = 2.2f + R() * 0.9f + (c.noseChange ? 5f : 0f) + (R() < 0.05f ? 2f + R() * 4f : 0f); }
            }
            if (c.inBox)
            {
                c.v = 0; c.acc = 0; c.boxT += dt; c.boxBlend = 1;
                if (c.boxT >= c.boxDur) { c.inBox = false; c.served = true; if (control == Control.Red) c.inLine = true; c.compound = c.nextCompound; c.wear = 0; c.lastStopS = c.s; if (c.noseChange) c.damage = 0; c.noseChange = false; c.stops++; }
                return;
            }
            foreach (var o in cars) if (o != c && o.inPit && !o.inBox) { if (o.v < 0.3f && PastInLine(c, o)) continue; float gp = o.pd - c.pd, apart = resuming ? 15f : 8f; if (gp > 0 && gp < apart + 6f) vt = Mathf.Min(vt, Mathf.Max(0, o.v + (gp - apart) * 0.8f)); }
            if (resuming) foreach (var o in cars) if (o != c && !o.inPit && !o.retired) { float gp = Wrapped(o.s - c.pitBase - pitSpan) + pitLen - c.pd; if (gp > 0 && gp < 40f) vt = Mathf.Min(vt, Mathf.Max(0, o.v + (gp - 15f) * 0.8f)); } // (and behind whoever's just out of it)
            if (mc.inPit && mc.boxBlend < 0.6f) { float gp = mc.pd - c.pd; if (gp > 0 && gp < 16f) vt = Mathf.Min(vt, Mathf.Max(0, mc.v + (gp - 9f) * 0.8f)); }
            float before = c.v;
            c.v = c.v < vt ? Mathf.Min(vt, c.v + 9f * dt) : Mathf.Max(vt, c.v - 14f * dt);
            c.acc = (c.v - before) / dt;
            c.pd += c.v * dt;
            c.boxBlend = c.inLine ? Mathf.MoveTowards(c.boxBlend, Round(c) ? 0.62f : 0, dt * 0.45f) : !c.served ? Smooth(boxAt - 24f, boxAt - 3f, c.pd) : 1f - Smooth(boxAt + 2f, boxAt + 20f, c.pd);
            c.s = c.pitBase + pitSpan * Mathf.Clamp01(c.pd / Mathf.Max(1f, pitLen));
            c.wear = Mathf.Min(1f, c.wear);
            if (c.pd >= pitLen) { c.inPit = false; c.served = false; c.inLine = false; c.boxBlend = 0; c.s = c.pitBase + pitSpan; c.lat = pitSide * (half - 1.4f); c.v = Mathf.Max(c.v, 20f); c.nextCorner = NextCornerAfter(Pos(c.s)); }
        }
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        // (rain: more slips, and a lot more on the wrong tyres)
        float Slippery(Car c) { if (wx == null || !wx.on) return 1f; float w = WaterUnder(c); if (w < 0.02f) return 1f; return 1f + 0.9f * w + 9f * Mathf.Max(0, RLWeather.Grip(RLWeather.Best(w), w) - RLWeather.Grip(c.compound, w)); }
        // ---- mistakes: a chance at each corner, more on worn tyres, with damage, on the first lap ----
        void Mistakes(Car c, int i, float now)
        {
            if (cornerS.Length == 0 || c.trouble != 0) return;
            float pos = Pos(c.s), apex = cornerS[c.nextCorner];
            bool passed = c.nextCorner == 0 ? pos >= apex && pos < apex + 50f : pos >= apex;
            if (!passed) return;
            c.nextCorner = (c.nextCorner + 1) % cornerS.Length;
            c.form = Mathf.Clamp(c.form * 0.8f + (R() - 0.5f) * 0.007f, -0.008f, 0.008f); // (no two laps the same)
            // someone filling the mirrors: more slips
            bool pressed = false; foreach (var o in cars) if (o != c && !o.inPit && !o.retired) { float gp = Wrapped(c.s - o.s); if (gp > 0 && gp < 16f) pressed = true; }
            float p = LevelMistake[Mathf.Clamp(level, 0, 3)] * (1f + 1.5f * c.wear * c.wear) * (1f + c.damage) * (c.lapsDone < 1 ? 1.4f : 1f) * (pressed ? 1.5f : 1f) * Slippery(c) * (YellowAt(c.s) > 0 || control != Control.Green ? 0.4f : 1f);
            if (R() >= p * 1.6f) return;
            float r = R();
            c.wideSide = Mathf.Abs(line[i]) > 0.8f ? (line[i] > 0 ? -1 : 1) : R() < 0.5f ? -1 : 1;
            if (r < 0.62f) c.slipT = 0.9f + 0.7f * R();                    // a lock-up: a bit deep, a couple of tenths gone
            else if (r < 0.92f) { c.trouble = 1; c.troubleT = 1.4f + R(); c.passSide = 0; c.passCar = null; }
            else if (r < 0.985f || !damage) { c.trouble = 2; c.troubleT = 2.5f + R() * 2.5f; c.spinRate = (R() < 0.5f ? -1 : 1) * (4f + R() * 3f); Incident(c, true); }
            else { c.trouble = 3; c.spinRate = (R() < 0.5f ? -1 : 1) * (1.5f + R()); Incident(c, true); }
        }

        // a car in trouble; true when it does its own moving this step
        bool Trouble(Car c, int i, float dt)
        {
            if (c.trouble == 0) return false;
            float lim = half - 1.0f;
            if (c.trouble == 1)                                            // running wide: off the line, losing time, back on
            {
                c.troubleT -= dt; if (c.troubleT <= 0) { c.trouble = 0; return false; }
                float want = c.wideSide * (half + 2.2f), before = c.v;
                c.v = Mathf.Max(c.v - 9f * dt, vline[i] * cf * 0.55f);
                c.latRate = Mathf.Clamp((want - c.lat) * 2f, -4f, 4f); c.lat += c.latRate * dt; c.s += c.v * dt; c.acc = (c.v - before) / dt;
                return true;
            }
            if (c.trouble == 2)                                            // spun: round, stopped, turned back the right way, off again
            {
                float before = c.v; c.v = Mathf.Max(0, c.v - 16f * dt); c.acc = (c.v - before) / dt;
                c.spinRate *= Mathf.Exp(-1.6f * dt); c.yaw += c.spinRate * dt;
                c.latRate = c.v > 0 ? c.wideSide * Mathf.Min(4f, c.v * 0.15f) : 0; c.lat = Mathf.Clamp(c.lat + c.latRate * dt, -(half + 4f), half + 4f); c.s += c.v * dt;
                if (c.v <= 0.01f)
                {
                    c.troubleT -= dt;
                    float to = Mathf.Round(c.yaw / (2 * Mathf.PI)) * 2 * Mathf.PI; c.yaw = Mathf.MoveTowards(c.yaw, to, dt * 1.6f);
                    if (c.troubleT <= 0 && Mathf.Abs(c.yaw - to) < 0.01f) { c.trouble = 0; c.yaw = 0; c.v = 3f; }
                }
                return true;
            }
            // crashed: into the barrier on the outside, and out of the race
            {
                float wall = c.wideSide > 0 ? wallL[i] : wallR[i]; wall = Mathf.Clamp(wall - 1.4f, half + 0.5f, 30f);
                float before = c.v; c.v = Mathf.Max(0, c.v - 24f * dt); c.acc = (c.v - before) / dt;
                c.spinRate *= Mathf.Exp(-2f * dt); c.yaw += c.spinRate * dt;
                c.latRate = c.v > 0 ? Mathf.Clamp((c.wideSide * wall - c.lat) * 3f, -12f, 12f) : 0; c.lat += c.latRate * dt; c.s += c.v * dt;
                if (c.v <= 0.01f && !c.retired)
                {
                    c.retired = true; c.v = 0;
                    rc("Incident involving " + c.code + ", " + Place(c.s), Rc.Info);
                    bool block = Mathf.Abs(c.lat) < half + 0.5f; int down = 0; foreach (var o in cars) if (o != c && o.retired && !o.recovered && raceT - o.outT < 40f) down++; c.outT = raceT;
                    if (redCalled == c) { redCalled = null; DeployRed("The barrier is broken"); }
                    if (scCalled == c) { scCalled = null; if (control == Control.Green) DeploySafetyCar(); }
                    if (safetyCars && CanRed() && (down > 0 && R() < 0.5f || R() < (block ? 0.22f : 0.08f))) DeployRed(block ? "The road is blocked" : "The barrier is broken");
                    if (safetyCars && control == Control.Green) { if (Mathf.Abs(c.lat) < half + 3f || R() < 0.6f) DeploySafetyCar(); else DeployVsc(); }
                }
                return true;
            }
        }

        // the player is stopped in their grid slot at the end of the formation lap
        public bool PlayerInSlot() { float ps = player.slotS + gridBase; return Mathf.Abs(Wrapped(player.s - ps)) < 3.5f && Mathf.Abs(player.lat - player.slotLat) < 2.4f && player.v < 1f; }
        void Incident(Car c, bool dbl) { incidents.Add(new Inc { s = Pos(c.s), dbl = dbl, car = c, until = -1 }); }

        // 0 green, 1 yellow (the sector before an incident, or after it's cleared), 2 double yellow (a car stopped or spinning on the track there)
        public int YellowAt(float s)
        {
            int sec = SectorOf(s), best = 0;
            foreach (var inc in incidents)
            {
                int isec = SectorOf(inc.s);
                bool here = isec == sec, before = (sec + 1) % sectors == isec;
                if (!here && !before) continue;
                bool onTrack = inc.car != null && Mathf.Abs(inc.car.lat) < half + 1.5f && (inc.car.trouble >= 2 || inc.car.retired || inc.car.stoppedOnTrack);
                best = Mathf.Max(best, here && inc.dbl && onTrack ? 2 : 1);
            }
            return best;
        }
        // a yellow flag up ahead, within `far` metres: and where what it's for is
        public bool YellowAhead(float s, float far, out float at) { at = 0; float best = far; bool any = false; foreach (var inc in incidents) { float d = Wrapped(inc.s - s); if (d > 0 && d < best) { best = d; at = inc.s; any = true; } } return any; }
        public int SectorOf(float s) { return Mathf.Clamp((int)(Pos(s) / L * sectors), 0, sectors - 1); }
        void ClearIncidents(float now)
        {
            for (int k = incidents.Count - 1; k >= 0; k--)
            {
                var inc = incidents[k];
                bool live = inc.car != null && (inc.car.trouble != 0 || inc.car.retired && !inc.car.recovered || inc.car.stoppedOnTrack);
                if (live) { inc.until = now + 4f; continue; }                // (yellow for a few seconds after it's gone)
                if (inc.until < 0) inc.until = now + 4f;
                if (now > inc.until) incidents.RemoveAt(k);
            }
        }

        // ======================================================================================== race control
        void RaceControl(float dt, float now)
        {
            ClearIncidents(now); if (control == Control.Red || control == Control.Waiting) { Red(dt, now); return; }
            if (safetyCars && wx != null && wx.on && CanRed()) { soakedT = wx.meanWater > 0.94f && wx.meanRain > 0.86f ? soakedT + dt : 0; if (soakedT > 25f) { soakedT = -240f; DeployRed("Too much water on the road"); return; } }
            if (control == Control.SafetyCar && resuming) Resuming(now);
            else if (control == Control.SafetyCar)
            {
                var lead = Leader(); float g = lead != null ? Wrapped(sc.s - lead.s) : 999;
                if (g > 0 && g < 80f) scLeaderBehindT += dt;
                bool cleared = controlT > scClearAt && scLeaderBehindT > 25f;
                bool lastLap = lead != null && lead.lapsDone >= laps - 1;
                if (cleared || lastLap)
                {
                    control = Control.ScIn; controlT = 0; Recover();
                    ShowFlag(Flag.ScIn, 4f, now); rc("Safety car in this lap", Rc.Amber);
                }
            }
            else if (control == Control.ScIn)
            {
                // it peels off into the pit lane (or after most of a lap if there isn't one)
                bool gone = hasPit ? Crossed(Pos(sc.lastTrackS), Pos(sc.s), pitEntryS) : controlT > L * 0.8f / Mathf.Max(20f, sc.v);
                if (gone) { sc.active = false; if (resuming && standing) { ToTheGrid(now); return; } resuming = false; control = Control.Restart; controlT = 0; foreach (var c in cars) c.passedRestart = false; }
            }
            else if (control == Control.Restart)
            {
                var lead = Leader(); if (lead != null && lead.passedRestart) { control = Control.Green; controlT = 0; ShowFlag(Flag.Green, 3f, now); rc("Track clear", Rc.Green); }
                if (controlT > 120f) control = Control.Green;
            }
            else if (control == Control.Vsc)
            {
                if (controlT > scClearAt) { control = Control.VscEnding; controlT = 0; Recover(); ShowFlag(Flag.VscEnding, 4f, now); rc("VSC ending", Rc.Amber); }
            }
            else if (control == Control.VscEnding)
            {
                if (controlT > 4f) { control = Control.Green; controlT = 0; ShowFlag(Flag.Green, 3f, now); rc("Track clear", Rc.Green); }
            }
        }
        void Recover() { foreach (var c in cars) if (c.retired && !c.isPlayer) c.recovered = true; }

        // from the pause menu, to see it work: the last car on the road crashes, and that brings the safety car out for certain
        Car scCalled;
        public bool CanCallSafetyCar() { var lead = Leader(); return phase == Phase.Racing && raceT > 4f && !raceOver && control == Control.Green && scCalled == null && lead != null && lead.lapsDone < laps - 1; }
        public void CallSafetyCar()
        {
            if (!CanCallSafetyCar()) return;
            Car last = null; foreach (var c in cars) if (!c.isPlayer && !c.inPit && !c.retired && !c.finished && c.trouble == 0 && c.v > 12f && (last == null || c.s < last.s)) last = c;
            if (last == null) { DeploySafetyCar(); return; }
            scCalled = last; last.trouble = 3; last.wideSide = R() < 0.5f ? -1 : 1; last.spinRate = last.wideSide * 2f; Incident(last, true);
        }
        public void DeploySafetyCar()
        {
            if (phase != Phase.Racing || raceT < 4f || raceOver) return;
            control = Control.SafetyCar; controlT = 0; scLeaderBehindT = 0; scClearAt = L / 30f + 40f + R() * 30f; // (about a lap and a half: the crane, the marshals, the field bunched up)
            var lead = Leader(); float ls = lead != null ? lead.s : 0;
            // out of the pit lane if the leader isn't about to pass its exit, else just ahead of the leader
            float at = ls + 260f;
            if (hasPit) { float toExit = Pos(pitExitS - Pos(ls)); if (toExit > 120f && toExit < L * 0.6f) at = ls + toExit; }
            sc.s = at; sc.lat = 0; sc.v = 28f; sc.active = true; sc.lastTrackS = sc.s;
            MedicalCall(); ShowFlag(Flag.SafetyCar, 5f, 0); rc("Safety car deployed", Rc.Amber); say("No overtaking: close up behind the car ahead", 4f);
        }
        public void DeployVsc()
        {
            if (phase != Phase.Racing || raceT < 4f || raceOver) return;
            control = Control.Vsc; controlT = 0; scClearAt = 22f + R() * 18f; vscDelta = 0.5f; vscFast = 0;
            rc("VSC deployed", Rc.Amber); say("Slow down and keep your delta positive", 4f);
        }
        // (a fast road car driven hard: RoadPace below. It used to do 68% of a Formula 1 car's speed everywhere, and crawled through the slow
        // corners, where a Formula 1 car has hardly any downforce and isn't much quicker)
        float ScPace(int i) { return Mathf.Min((scV != null ? scV[i] : vline[i] * 0.72f) * Mathf.Min(1f, cf), 52f); }
        void DriveSafetyCar(float dt)
        {
            int i = IndexAt(sc.s); sc.lastTrackS = sc.s;
            float vt = ScPace(i), before = sc.v; if (resuming && scWaits) { var ld = Leader(); if (ld != null && !ld.inPit && Wrapped(sc.s - ld.s) < 230f || controlT > 60f) scWaits = false; else vt = 0; }
            if (resuming && Leader() != null && Wrapped(sc.s - Leader().s) > 150f) vt = Mathf.Min(vt, 24f);
            sc.v = sc.v < vt ? Mathf.Min(vt, sc.v + Mathf.Min(7f, 250f / Mathf.Max(8f, sc.v)) * dt) : Mathf.Max(vt, sc.v - 12f * dt); sc.acc = (sc.v - before) / dt;
            float want = Mathf.Clamp(line[i] * 0.4f, -(half - 1.5f), half - 1.5f);
            if ((control == Control.ScIn || control == Control.Red) && hasPit && Pos(pitEntryS - Pos(sc.s)) < 200f) want = pitSide * (half - 1.3f);
            sc.latRate = Mathf.Clamp((want - sc.lat) * 1.5f, -2.5f, 2.5f); sc.lat += sc.latRate * dt; sc.s += sc.v * dt;
        }
        // ======================================================================================== a delayed start
        // Pouring at the start: it waits (the weather runs fast), marshals sweep the water off the grid, and when the worst is over they go
        // round behind the safety car instead of a formation lap. Those laps count; then a standing or a rolling start, as after a red flag.
        public bool delayed, rolledOff; bool delayDone; public float clearing = -1; public const float CLEAR = 10f; /* (s until they go, once it's settled: the crews pack up and leave the grid) */ public float delayT; public System.Action onDelayed = () => { }, onRolledOff = () => { }; public const float POURING = 0.7f;
        bool TooWet { get { return safetyCars && hasPit && laps > 2 && wx != null && wx.on && wx.meanRain > POURING; } }
        void Delay(float dt, float now)
        {
            delayT += dt; wx.Ease(dt * 13f, 0.5f); if (clearing < 0) { if (delayT < 24f || wx.meanRain > 0.6f && delayT < 75f) return; clearing = CLEAR; rc("Grid will clear now", Rc.Info); } clearing -= dt; if (clearing <= 0) BehindTheSafetyCar(now);
        }
        public void SkipDelay() { if (!delayed) return; if (clearing >= 0) { if (clearing < CLEAR - 1f) clearing = 0; return; } wx.Ease(900f, 0.5f); clearing = CLEAR; } // (once: they clear the grid; again: straight off)
        void BehindTheSafetyCar(float now)
        {
            delayed = false; rolledOff = true; phase = Phase.Racing; phaseT = 0; raceT = 0; goAt = 0; goS = 0; line_.Clear(); line_.AddRange(cars); float lead = -1e9f; int k = 0;
            foreach (var c in cars) { lead = Mathf.Max(lead, c.s); c.lapStartT = 0; c.lastTrackS = c.s; c.nextCorner = NextCornerAfter(Pos(c.s)); c.prevGapToPlayer = float.NaN; c.passSide = 0; c.passCar = null; c.tryWait = 0; c.launchDelay = 0.8f + 0.45f * k++; if (!c.isPlayer) c.compound = NextTyre(c); }
            control = Control.SafetyCar; controlT = 0; resuming = true; announced = false; scWaits = false; scLaps = laps > 5 ? 2 : 1; restartWet = Mathf.Max(wx.meanLine, wx.ahead[5]);
            sc.s = lead + 42f; sc.lat = Mathf.Clamp(LineAt(sc.s) * 0.4f, -(half - 1.5f), half - 1.5f); sc.v = 0; sc.active = true; sc.lastTrackS = sc.s; scFrom = sc.s;
            ShowFlag(Flag.SafetyCar, 5f, now); rc("Race will start behind the safety car", Rc.Amber); say("Follow the safety car. No overtaking", 4f); onLightsOut(); onRolledOff();
        }
        // ======================================================================================== the red flag
        // As the FIA's rules have it, with the waiting shortened: the clock on the wall runs fast, and the weather with it.
        //   red flags at every post: slow down, no overtaking, into the pit lane. Its exit is shut; the cars line up there, in the order they were in
        //   the teams may work on the cars where they stand: other tyres, a new nose. Signals at 10, 5, 3 and 1 minutes and 15 seconds
        //   lapped cars get their lap back; the exit opens, and they follow the safety car round. Those laps count
        //   then race control says which: a standing start (all go to their places on the grid) or a rolling one, if it's too wet for that
        public const float SIGNAL = 600f; // (s on the clock when it starts)
        public string redWhy = ""; public float waitClock = SIGNAL, held; public bool resuming, standing, announced; public int nextPlayerTyre = -1;
        float soakedT, redT; bool scWaits; Car redCalled; readonly List<Car> line_ = new List<Car>(); int said;
        public System.Action<int> onPlayerUnlapped = n => { }; public System.Action onSuspended = () => { }, onResumed = () => { };
        // how many times faster than real time the wait goes
        public float WaitSpeed { get { return delayed ? 4f : control != Control.Waiting ? 1f : waitClock > 60f ? 13.5f : waitClock > 15f ? 3f : 1f; } }
        bool CanRed() { var lead = Leader(); return hasPit && phase == Phase.Racing && raceT > 4f && !raceOver && (control == Control.Green || control == Control.SafetyCar || control == Control.Vsc) && !resuming && lead != null && lead.lapsDone < laps - 2; }
        public bool CanCallRed() { return CanRed() && redCalled == null && scCalled == null; }
        // from the pause menu, to see it work: someone crashes, hard
        public void CallRed()
        {
            if (!CanCallRed()) return; Car last = null; foreach (var c in cars) if (!c.isPlayer && !c.inPit && !c.retired && !c.finished && c.trouble == 0 && c.v > 12f && (last == null || c.s < last.s)) last = c;
            if (last == null) { DeployRed("Called by race control"); return; } redCalled = last; last.trouble = 3; last.wideSide = R() < 0.5f ? -1 : 1; last.spinRate = last.wideSide * 2f; Incident(last, true);
        }
        public void DeployRed(string why)
        {
            if (!CanRed()) return; control = Control.Red; controlT = redT = 0; redWhy = why; resuming = announced = false; giveBackTo = null; held = 0; said = 0; waitClock = SIGNAL;
            line_.Clear(); foreach (var c in cars) if (!c.retired && !c.finished && c.trouble != 3) line_.Add(c); line_.Sort((a, b) => b.s.CompareTo(a.s)); // (the order they're in now is the order they'll start again in)
            foreach (var c in cars) { c.passSide = 0; c.passCar = null; c.lunge = false; c.defend = 0; if (c.inPit && !c.inBox && !c.isPlayer) c.inLine = true; }
            ShowFlag(Flag.Red, 6f, 0); rc("Red flag: " + why.ToLower(), Rc.Red); say("Slow down, no overtaking, into the pit lane", 6f);
        }
        // its place in the line: how far along the pit lane (the first at the exit, 8.4 m from nose to nose)
        public int LineIndex(Car c) { int k = 0; foreach (var o in line_) { if (o == c) return k; if (!o.retired) k++; } return k; }
        public float LinePd(Car c) { return limTo - 8f - 8.4f * LineIndex(c); }
        public int LineCount { get { int k = 0; foreach (var o in line_) if (!o.retired) k++; return k; } }
        public Car LineAhead(Car c) { Car was = null; foreach (var o in line_) { if (o == c) return was; if (!o.retired) was = o; } return null; }
        bool PastInLine(Car c, Car o) { if (resuming && o.isPlayer && !botPlayer && c.inLine && controlT > 14f) return true; /* (the exit is open and you're not going) */ return c.inLine && o.inLine && (control == Control.Red || control == Control.Waiting) && LineIndex(o) > LineIndex(c); } // (one that stops further back in the line than this one: round it)
        bool Round(Car c) { if (control != Control.Red && control != Control.Waiting && !resuming) return false; foreach (var o in line_) if (o != c && o.inPit && !o.retired && o.v < 3f && PastInLine(c, o)) { float g = o.pd - c.pd; if (g > -7.5f && g < 26f) return true; } return false; }
        // a car in the pit lane under a red flag, or leaving the line after it. True if the usual stop doesn't apply
        bool RedPit(Car c, ref float vt)
        {
            if (control == Control.Red || control == Control.Waiting)
            {
                if (!c.inLine && !c.served && !c.inBox) c.inLine = true; float stop = LinePd(c); vt = Mathf.Min(vt, Mathf.Sqrt(2f * 6f * Mathf.Max(0, stop - c.pd))); if (c.pd > stop - 0.25f) vt = 0; return true;
            }
            if (c.inLine && resuming) { vt = Mathf.Min(vt, 24f); c.passedExit = false; }
            return c.inLine;
        }
        bool Parked(Car c) { return c.inPit && Mathf.Abs(c.pd - LinePd(c)) < (c.isPlayer && !botPlayer ? 4f : 1.2f) && c.v < 0.6f; }
        public bool PlayerParked { get { return Parked(player); } }
        // put everyone who isn't there yet in the line (it has taken too long, or you've asked to skip it)
        public void AllInLine() { foreach (var c in line_) { if (c.retired || c.isPlayer && !botPlayer) continue; if (!c.inPit) c.pitBase = c.s + Pos(pitEntryS - Pos(c.s)); c.inPit = c.inLine = true; c.inBox = false; c.trouble = 0; c.yaw = 0; c.v = 0; c.pd = LinePd(c); c.boxBlend = 0; c.s = c.pitBase + pitSpan * Mathf.Clamp01(c.pd / Mathf.Max(1f, pitLen)); c.lastTrackS = c.s; c.lapsDone = Mathf.Max(c.lapsDone, Mathf.FloorToInt(c.s / L)); } }
        public void SkipWait() { if (control == Control.Red) { if (PlayerParked || player.retired || redT > 20f) AllInLine(); } else if (control == Control.Waiting && waitClock > 62f) waitClock = 62f; }
        void Red(float dt, float now)
        {
            redT += dt;
            if (control == Control.Red)
            {
                if (sc.active && hasPit && Crossed(Pos(sc.lastTrackS), Pos(sc.s), pitEntryS)) sc.active = false;
                bool all = true, others = true; foreach (var c in line_) if (!c.retired && !Parked(c)) { all = false; if (!c.isPlayer || botPlayer) others = false; } if (player.retired && others) all = true;
                if (redT > L / 30f + 90f) AllInLine();
                if (!all && !(others && redT > 45f && (waitedFor += dt) > 25f)) return;
                // everyone's there (you're put in your place if you aren't): the wait begins
                waitedFor = 0; control = Control.Waiting; controlT = 0; waitClock = SIGNAL; said = 0; sc.active = false; Recover(); incidents.Clear(); playerIncident = false; playerStillT = playerSlowT = 0;
                if (mc.active && medical != Medical.Parked) { medical = Medical.Parked; mc.inPit = true; mc.pd = medPark; mc.boxBlend = 1; mc.v = 0; medFor = null; mc.pitBase = mc.s; }
                // (lapped cars have gone round and joined the back of the line: a lap back for each they'd lost)
                var lead = line_.Find(c => !c.retired); if (lead != null) foreach (var c in line_) { if (c.retired || c == lead) continue; int n = Mathf.RoundToInt((lead.s - c.s) / L); if (n <= 0) continue; c.s += n * L; c.pitBase += n * L; c.lastTrackS += n * L; c.lapsDone += n; if (c.isPlayer) onPlayerUnlapped(n); }
                foreach (var c in line_) if (!c.retired && (!c.isPlayer || botPlayer)) { c.noseChange = false; c.damage = 0; c.nextCompound = NextTyre(c); } nextPlayerTyre = NextTyre(player); onSuspended(); rc("Race suspended", Rc.Red); return;
            }
            float was = waitClock; if (wx != null && wx.on && waitClock > SIGNAL - 1f && wx.meanRain > 0.74f && held < 50f) { held += dt; return; } // (still pouring: it waits)
            waitClock -= dt * WaitSpeed; System.Func<float, bool> at = t => was > t && waitClock <= t;
            if (at(300f)) foreach (var c in line_) if (!c.retired && (!c.isPlayer || botPlayer)) { c.nextCompound = NextTyre(c); c.compound = c.nextCompound; c.wear = 0; c.lastStopS = c.s; }
            if (at(570f)) rc("Race will resume in 10 minutes", Rc.Info);
            if (waitClock > 0) return;
            // the exit opens. The safety car stands a little way on, and leads them round
            control = Control.SafetyCar; controlT = 0; resuming = true; announced = false; scWaits = true; scLaps = wx != null && wx.on && wx.meanLine > 0.45f ? 2 : 1;
            var first = line_.Find(c => !c.retired); float baseS = first != null ? first.s : 0; sc.s = baseS + Pos(pitExitS - Pos(baseS)) + 380f; sc.lat = Mathf.Clamp(LineAt(sc.s) * 0.4f, -(half - 1.5f), half - 1.5f); sc.v = 0; sc.active = true; sc.lastTrackS = sc.s; scFrom = sc.s; restartWet = wx != null && wx.on ? Mathf.Max(wx.meanLine, wx.ahead[5]) : 0;
            foreach (var c in line_) { c.served = true; c.wantPit = false; } ShowFlag(Flag.SafetyCar, 5f, now); rc("Pit exit open", Rc.Green); say("Follow the safety car. No overtaking", 4f); onResumed();
        }
        float waitedFor, scFrom, restartWet; int scLaps = 1;
        int NextTyre(Car c)
        {
            if (wx != null && wx.on) { float w = 0; for (int k = 0; k < 8; k++) w += wx.ahead[k] / 8f; int b = RLWeather.Best(w); if (b > 2) return b; }
            float leftKm = (laps * L - c.s) / 1000f; for (int k = 0; k < 3; k++) if (leftKm * WearPerKm[k] < 0.74f) return k; return 2;
        }
        // behind the safety car: part of the way round its last lap race control says how they'll start
        void Resuming(float now)
        {
            if (announced || sc.s - scFrom < L * (scLaps - 1) + L * 0.3f) return; foreach (var c in line_) if (!c.retired && c.inPit) return;
            announced = true; standing = R() > (restartWet > 0.35f ? 0.8f : restartWet > 0.12f ? 0.35f : 0.1f); // (a standing start as a rule; when it's wet mostly a rolling one)
            control = Control.ScIn; controlT = 0; rc("Safety car in this lap", Rc.Amber); rc(standing ? "Standing start" : "Rolling start", Rc.Amber); say(standing ? "To your place on the grid when the safety car goes in" : "No overtaking until the line", 5f);
        }
        void ToTheGrid(float now)
        {
            grid.Clear(); foreach (var c in cars) if (!c.retired && !c.finished) grid.Add(c); grid.Sort((a, b) => b.s.CompareTo(a.s)); var lead = Leader(); gridBase = (Mathf.Floor(lead.s / L) + 1) * L;
            for (int k = 0; k < grid.Count; k++) { var c = grid[k]; c.gridPos = k; c.lined = false; c.inLine = false; SlotPose(k, out c.slotS, out c.slotLat); }
            restarting = true; resuming = false; phase = Phase.Formation; phaseT = 13f; formT = 0; linedT = comingT = playerSlowT = 0; goDelay = 0.7f + R() * 1.8f; onToGrid(); say("To the grid: you start P" + (player.gridPos + 1), 4f);
        }
        public System.Action onToGrid = () => { };
        public Car Leader() { Car best = null; foreach (var c in cars) if (!c.retired && (best == null || c.s > best.s)) best = c; return best; }

        // ======================================================================================== the medical car
        // As at a real grand prix: it does the formation lap behind the field and waits behind the last row; when the race
        // starts it chases everyone round the first lap, where most of the trouble happens, stopping beside anyone who has
        // crashed; then it goes down the pit lane and stands ready past the last garage. If a crash brings out the safety
        // car later on, it's sent to it. A fast road car: a good deal slower than the field, and it keeps out of its way.
        public enum Medical { Grid, Chasing, Pits, Parked, Leaving }
        public Medical medical = Medical.Grid; public bool medicalCar = true, medicalStopped;
        float[] medV, scV; float medStopT, medFrom, medPark, medSideT; int medSide; Car medFor; readonly List<Car> medSeen = new List<Car>(), road = new List<Car>();
        void MedicalSetup()
        {
            mc = new Car { code = "MC", team = "Medical car", isSafetyCar = true, finished = true, active = medicalCar, skill = 1f };
            mc.slotS = -(8f + 8f * Mathf.Max(0, cars.Count - 1)) - 22f; mc.s = mc.lastTrackS = mc.slotS; mc.lat = mc.slotLat = 0; medical = Medical.Grid; medSeen.Clear(); medFor = null;
            for (int b = 0; b < boxPd.Length; b++) if (boxPd[b] > boxPd[mc.teamIdx]) mc.teamIdx = b;
            medPark = boxPd.Length > 0 ? Mathf.Min(limTo - 6f, boxPd[mc.teamIdx] + 28f) : limTo - 12f;
            medV = RoadPace(0.78f, 0.56f, 67f, 9f); // about 1.3 g in the corners, a tenth harder on the brakes, 240 km/h at the most
            scV = RoadPace(0.9f, 0.63f, 60f, 10f);  // (the safety car: 1.6 g, on racing tyres)
        }
        // How fast a road car can go all round: `slow` of a Formula 1 car's speed in its slowest corners (65 km/h and less), `quick` in
        // the fastest, where downforce makes all the difference, and braking in time for each of them.
        float[] RoadPace(float slow, float quick, float most, float brake)
        {
            float ds = L / N; int w = Mathf.Max(1, (int)(40f / ds)); var V = new float[N];
            for (int i = 0; i < N; i++)
            {
                float v = vline[i], low = v; for (int k = 1; k <= w; k++) low = Mathf.Min(low, Mathf.Min(vline[(i + k) % N], vline[(i - k + N * 2) % N]));
                V[i] = inCorner[i] && v < low * 1.06f ? v * Mathf.Lerp(slow, quick, (v - 18f) / 60f) : most;
            }
            for (int n = 2 * N; n >= 0; n--) { int i = n % N, j = (i + 1) % N; V[i] = Mathf.Min(V[i], Mathf.Sqrt(V[j] * V[j] + 2f * brake * ds)); }
            return V;
        }
        // along and across the road from here, towards a speed and a place on it
        void MedicalMove(float vt, float want, float dt)
        {
            float before = mc.v, acc = Mathf.Min(6.5f, 205f / Mathf.Max(8f, mc.v)) - 0.0003f * mc.v * mc.v, most = Mathf.Min(2.8f, Mathf.Max(0.2f * mc.v, vt > 0.5f ? 0.9f : 0));
            mc.v = mc.v < vt ? Mathf.Min(vt, mc.v + acc * dt) : Mathf.Max(vt, mc.v - 11f * dt); mc.acc = (mc.v - before) / dt;
            want = Mathf.Clamp(want, -(half - 1.2f), half - 1.2f); mc.latRate = Mathf.MoveTowards(mc.latRate, mc.v < 0.05f ? 0 : Mathf.Clamp((want - mc.lat) * 1.3f, -most, most), 9f * dt);
            mc.lastTrackS = mc.s; mc.lat += mc.latRate * dt; mc.s += mc.v * dt;
        }
        // whoever's in front: well behind those who are moving, round those who aren't
        void MedicalRoad(float reach, ref float vt, ref float want)
        {
            float keep = 16f + 0.55f * mc.v;
            foreach (var c in cars)
            {
                if (c.inPit || c.retired && c.recovered || c == medFor) continue; float gap = Wrapped(c.s - mc.s); if (gap < -5f || gap > reach) continue;
                if (c.v > 6f) { if (gap > 0) vt = Mathf.Min(vt, Mathf.Max(0, c.v + (gap - keep) * 0.6f)); continue; }
                if (gap > 90f) continue;
                if (Mathf.Abs(c.lat - want) < 3f) want = c.lat + (c.lat > 0 ? -3.2f : 3.2f);
                if (gap > 0 && Mathf.Abs(c.lat - mc.lat) < 2.5f) vt = Mathf.Min(vt, Mathf.Max(gap > 6.2f ? 2f : 0.6f, Mathf.Sqrt(2f * 7f * Mathf.Max(0, gap - 12f))));
            }
        }
        void MedicalFormation(float dt)
        {
            if (mc.lined) { mc.v = 0; mc.acc = 0; mc.latRate = 0; return; }
            float target = mc.slotS + L, rem = target - mc.s; int i = IndexAt(mc.s); float vt = Mathf.Min(medV[i], 52f), want = rem < 220f ? 0 : line[i] * 0.5f;
            bool waiting = formT < 0.35f * cars.Count + 1.5f; foreach (var c in cars) if (c.v < 3f && Mathf.Abs(c.s - c.slotS) < 12f && formT < 14f) waiting = true;
            if (waiting) vt = 0; else MedicalRoad(Mathf.Min(160f, rem - 2f), ref vt, ref want);
            vt = Mathf.Min(vt, Mathf.Sqrt(2f * 4f * Mathf.Max(0, rem - 0.2f)));
            if (rem < 0.5f && mc.v < 2.2f) { mc.lined = true; mc.v = 0; mc.s = target; return; }
            MedicalMove(vt, want, dt);
        }
        // a crash brought out the safety car: off it goes from the pit lane, unless it has seen to it already
        void MedicalCall() { if (medical != Medical.Parked) return; foreach (var c in cars) if (c.retired && !c.recovered && !medSeen.Contains(c)) { medical = Medical.Leaving; break; } }
        static bool Down(Car c) { return !c.inPit && !c.recovered && (c.retired || c.trouble >= 2 && c.v < 1f); }
        void DriveMedicalCar(float dt)
        {
            medicalStopped = false;
            if (medical == Medical.Parked) { mc.v = 0; mc.acc = 0; mc.latRate = 0; return; }
            if (medical == Medical.Pits || medical == Medical.Leaving)
            {
                float vp = mc.pd < limFrom ? Mathf.Sqrt(22f * 22f + 2f * 9f * (limFrom - mc.pd)) : mc.pd <= limTo ? 22f : 45f, was = mc.v;
                if (medical == Medical.Pits)
                {
                    vp = Mathf.Min(vp, Mathf.Sqrt(2f * 4f * Mathf.Max(0, medPark - mc.pd))); mc.boxBlend = Mathf.Max(Smooth(medPark - 34f, medPark - 5f, mc.pd), control == Control.Red ? 0.62f * Smooth(5f, 45f, mc.pd) : 0); // (a red flag: past the line of cars, on the garages' side)
                    if (mc.pd > medPark - 0.4f && mc.v < 1.9f) { medical = Medical.Parked; mc.v = 0; mc.boxBlend = 1; return; }
                }
                else
                {
                    if (mc.v < 1f) foreach (var c in cars) if (c.inPit && !c.inBox && c.pd > medPark - 45f && c.pd < medPark + 12f) vp = 0;  // (someone coming past: after them)
                    mc.boxBlend = 1f - Smooth(medPark + 2f, medPark + 26f, mc.pd);
                }
                foreach (var c in cars) if (c.inPit && !c.inBox && !(control == Control.Red && c.inLine && c.boxBlend < 0.3f)) { float gp = c.pd - mc.pd; if (gp > 0 && gp < 16f) vp = Mathf.Min(vp, Mathf.Max(0, c.v + (gp - 9f) * 0.8f)); }
                mc.v = mc.v < vp ? Mathf.Min(vp, mc.v + 5.5f * dt) : Mathf.Max(vp, mc.v - 10f * dt); mc.acc = (mc.v - was) / dt; mc.pd += mc.v * dt; mc.latRate = 0;
                mc.s = mc.pitBase + pitSpan * Mathf.Clamp01(mc.pd / Mathf.Max(1f, pitLen));
                if (mc.pd >= pitLen) { mc.inPit = false; mc.boxBlend = 0; mc.s = mc.pitBase + pitSpan; mc.lat = pitSide * (half - 1.4f); medFrom = mc.s; medical = Medical.Chasing; }
                return;
            }
            if (medical == Medical.Grid) { if (raceT < 1.8f) { mc.v = 0; return; } medical = Medical.Chasing; medFrom = 0; }
            int i = IndexAt(mc.s); float vt = medV[i], want = line[i] * 0.75f;
            if (control == Control.SafetyCar || control == Control.ScIn || control == Control.Vsc) vt *= 0.92f;
            // someone who has crashed or can't get going, just ahead: stop behind them, off the line, for as long as it takes to look
            if (medFor == null) foreach (var c in cars) { float g = Wrapped(c.s - mc.s); if (g > 8f && g < 260f && Down(c) && !medSeen.Contains(c)) { medFor = c; medStopT = 0; break; } }
            if (medFor != null)
            {
                float g = Wrapped(medFor.s - mc.s) - 11f;
                if (!Down(medFor) || g < -20f) medFor = null;
                else
                {
                    if (g < 140f) want = Mathf.Clamp(medFor.lat, -(half - 1.2f), half - 1.2f); vt = Mathf.Min(vt, Mathf.Sqrt(2f * 7f * Mathf.Max(0, g)));
                    if (mc.v < 0.6f && g < 1.5f) { mc.v = 0; mc.acc = 0; mc.latRate = 0; medicalStopped = true; medStopT += dt; if (medStopT > 12f) { medSeen.Add(medFor); medFor = null; } return; }
                }
            }
            // back to the pit lane after its lap
            bool home = mc.s - medFrom > 0.45f * L; float toEntry = hasPit ? Pos(pitEntryS - Pos(mc.s)) : 9999f;
            if (home && medFor == null && toEntry < 220f) { want = pitSide * (half - 1.3f); vt = Mathf.Min(vt, Mathf.Sqrt(24f * 24f + 2f * 8f * toEntry)); }
            // a racing car coming up behind: over to one side, off the line, and off the throttle until it's gone past
            else if (medFor == null)
            {
                medSideT -= dt; foreach (var c in cars) { float g = Wrapped(mc.s - c.s); if (g > -9f && g < 150f && c.v > mc.v + 1f && !c.inPit) { if (medSide == 0 || medSideT <= 0) medSide = LineAt(mc.s + 60f) > 0 ? -1 : 1; medSideT = 1.5f; break; } }
                if (medSideT > 0) { want = medSide * (half - 1.3f); vt *= 0.92f; } else medSide = 0;
            }
            if (medFrom > 0 && mc.s - medFrom < 220f) { want = pitSide * (half - 1.3f); medSide = pitSide; medSideT = 1.5f; }  // (just out of the pits: along the edge to begin with)
            MedicalRoad(160f, ref vt, ref want);
            foreach (var c in cars) { float g = Wrapped(c.s - mc.s), dl = c.lat - mc.lat; if (c.inPit || c.retired && c.recovered || Mathf.Abs(g) > 9f || Mathf.Abs(dl) > 3.6f) continue; float edge = half - 1.2f; want = c.lat + (dl > 0 ? -3.4f : 3.4f); if (Mathf.Abs(want) > edge) { want = Mathf.Sign(want) * edge; vt *= 0.85f; } } // (room for a car alongside)
            float was0 = Pos(mc.s); MedicalMove(vt, want, dt);
            if (home && hasPit && Crossed(was0, Pos(mc.s), pitEntryS)) { mc.inPit = true; mc.pd = 0; mc.pitBase = mc.s; medical = Medical.Pits; medFor = null; }
            if (!hasPit && mc.s - medFrom > 0.95f * L) mc.active = false;
        }

        // ======================================================================================== laps and the finish
        void Laps(Car c)
        {
            float before = c.lastTrackS; c.lastTrackS = c.s;
            if (phase != Phase.Racing && phase != Phase.Finished) return;
            int lb = Mathf.FloorToInt(before / L), la = Mathf.FloorToInt(c.s / L);
            if (la > lb && c.s > 0)
            {
                if (control == Control.Restart) c.passedRestart = true;
                if (c.isPlayer) { PlayerLap(la); return; }
                float tCross = raceT - (c.s - la * L) / Mathf.Max(c.v, 1f);
                if (la >= 1 && lb >= 0) { float lt = tCross - c.lapStartT; if (c.bestLap < 0 || lt < c.bestLap) c.bestLap = lt; }
                c.lapStartT = tCross; c.lapsDone = la;
                if (!c.finished && !c.retired && (la >= laps || raceOver)) { c.finished = true; c.finishTime = tCross; raceOver = true; }
            }
        }
        void PlayerLap(int la)
        {
            var p = player; p.lapsDone = la;
            if (p.finished || p.retired) return;
            if (la >= laps || raceOver) { p.finished = true; p.finishTime = raceT; raceOver = true; phase = Phase.Finished; ShowFlag(Flag.Chequered, 6f, 0); onPlayerFinished(); }
            else if (la == laps - 1 && laps > 1) say("Last lap", 2.5f);
        }

        // ======================================================================================== the player's rules
        void PlayerRules(float dt, float now)
        {
            var p = player; if (p.finished || p.retired) return;
            int yel = YellowAt(p.s); bool scOn = control == Control.SafetyCar || control == Control.ScIn || control == Control.Restart && !p.passedRestart;
            bool redOn = control == Control.Red || control == Control.Waiting; scOn |= redOn;
            bool noPass = yel > 0 || scOn || control == Control.Vsc || control == Control.VscEnding && controlT < 4f;
            // a stopped car on the track is an incident (yellow there); stopped for long, the virtual safety car
            { int ip = IndexAt(p.s); float clear = 999; foreach (var c in cars) if (c != p && !c.inPit) { float gc = Wrapped(c.s - p.s); if (gc > 0 && gc < clear) clear = gc; }
              if (sc.active) { float gc = Wrapped(sc.s - p.s); if (gc > 0) clear = Mathf.Min(clear, gc); }
              bool slowNow = !p.inPit && raceT > 8f && clear > 30f && p.v < Mathf.Min(14f, vline[ip] * cf * 0.45f); /* not when they're only queuing like everyone else */ playerSlowT = slowNow ? playerSlowT + dt : Mathf.Max(0, playerSlowT - dt * 2f); }
            bool still = p.v < 4f && !p.inPit && raceT > 6f && !redOn && !(resuming && p.v > 0);
            playerStillT = still ? playerStillT + dt : 0;
            p.stoppedOnTrack = playerStillT > 1.5f;
            if (p.stoppedOnTrack && !playerIncident) { playerIncident = true; Incident(p, true); }
            if (!p.stoppedOnTrack && p.v > 10f) playerIncident = false;
            if (playerStillT > 10f && safetyCars && control == Control.Green && Mathf.Abs(p.lat) < half + 1f) DeployVsc();
            // overtaking where it isn't allowed: give the place back within 12 s or take 5 s
            foreach (var c in cars)
            {
                if (c == p) continue;
                float gap = Wrapped(c.s - p.s);
                bool fair = c.trouble != 0 || c.retired || c.inPit || c.v < 12f || p.inPit || Mathf.Abs(c.lat) > half + 0.5f;
                if (!float.IsNaN(c.prevGapToPlayer) && c.prevGapToPlayer > 0 && gap <= 0 && gap > -40f && noPass && !fair && giveBackTo == null)
                {
                    giveBackTo = c; giveBackUntil = now + 15f; giveBackWhy = redOn ? "the red flag" : scOn ? "the safety car" : control == Control.Vsc ? "the virtual safety car" : "yellow flags";
                    say("You passed " + c.code + " under " + giveBackWhy + ": ease off, they'll come back past you", 4f);
                }
                c.prevGapToPlayer = gap;
            }
            if (giveBackTo != null)
            {
                float g = Wrapped(giveBackTo.s - p.s);
                if (p.v < giveBackTo.v + 1f || p.v < 0.7f * vline[IndexAt(p.s)] * cf) giveBackUntil += dt * 0.8f; // (you're slowing for them: the clock nearly stops)
                if (g > 0.5f || giveBackTo.retired || giveBackTo.inPit) { if (g > 0.5f) say("Place given back. Thank you", 2f); giveBackTo = null; }
                else if (now > giveBackUntil) { p.penalty += 5; Fine("overtaking under " + giveBackWhy); giveBackTo = null; }
            }
            // the virtual safety car: a minimum time through each part of the lap (the delta must stay positive)
            if (control == Control.Vsc || control == Control.VscEnding && controlT < 4f)
            {
                int i = IndexAt(p.s); float vref = Mathf.Max(8f, vline[i] * cf * 0.62f);
                vscDelta += dt * (1f - Mathf.Max(0, p.v) / vref);
                vscDelta = Mathf.Min(vscDelta, 6f);
                if (vscDelta < 0) { vscFast += dt; if (vscFast > 2.5f) { p.penalty += 5; vscFast = 0; vscDelta = 0.5f; Fine("too fast under the VSC"); } }
            }
            // the blue flag: a car a lap ahead right behind
            if (control == Control.Green && now - lastBlue > 1f)
            {
                lastBlue = now;
                foreach (var c in cars) { if (c == p) continue; float gap = Wrapped(c.s - p.s); if (gap < 0 && gap > -45f && c.s - p.s > L * 0.5f) { ShowFlag(Flag.Blue, 2.2f, now); break; } }
            }
        }

        public void TrackLimits()
        {
            if (phase != Phase.Racing || player.finished) return;
            limitStrikes++;
            if (limitStrikes <= 3) say("Track limits: warning " + limitStrikes + " of 3", 2.4f);
            else { player.penalty += 5; Fine("track limits"); }
        }
        // straight through an escape road without slowing down for it (RaceSession)
        public void CutChicane() { if (phase != Phase.Racing || player.finished || control != Control.Green) return; player.penalty += 5; Fine("cutting the chicane"); }
        void Fine(string why) { rc("5 second penalty for " + player.code + ", " + why, Rc.Info); }
        public string Place(float s) { s = Pos(s); int k = 0; float best = 1e9f; for (int i = 0; i < cornerS.Length; i++) { float d = Mathf.Abs(Wrapped(cornerS[i] - s)); if (d < best) { best = d; k = i; } } return best < 220f ? "turn " + (k + 1) : "sector " + (1 + Mathf.FloorToInt(s / L * sectors)); } // (the nearest corner, or which marshals' sector)
        public void JumpStart() { player.penalty += 5; Fine("jump start"); }
        // the player's car touched one of the others
        public void Contact(Car ai, float speed, float now)
        {
            if (phase != Phase.Racing || player.finished) return;
            if (damage && speed > 4f) { ai.damage = Mathf.Min(1.2f, ai.damage + speed / 45f); ai.bump = 0.8f; }
            if (damageFull && ai.damage >= 1f && ai.trouble == 0) { ai.trouble = 3; ai.spinRate = 2f; ai.wideSide = ai.lat > player.lat ? 1 : -1; Incident(ai, true); }
            else ai.v *= 0.9f;
            float gap = Wrapped(ai.s - player.s);
            if (gap > 0 && speed > 7f && now - lastContact > 12f) { lastContact = now; player.penalty += 5; Fine("causing a collision"); }
        }
        public void PlayerRetired() { player.retired = true; playerDnf = true; Incident(player, true); if (safetyCars && control == Control.Green && Mathf.Abs(player.lat) < half + 2f) DeploySafetyCar(); }

        // ======================================================================================== what's shown
        void ShowFlag(Flag f, float secs, float now) { shortFlag = f; flagUntil = tNow + secs; }
        float tNow; public float Now { get { return tNow; } }
        public Flag FlagFor(Car c, float now)
        {
            if (phase == Phase.Formation) return restarting ? Flag.StandingStart : Flag.Formation;
            if (control == Control.Red) return Flag.Red; if (control == Control.Waiting) return Flag.Waiting;
            if (control == Control.ScIn && resuming) return standing ? Flag.StandingStart : Flag.RollingStart;
            if (control == Control.SafetyCar) return Flag.SafetyCar;
            if (control == Control.ScIn) return Flag.ScIn;
            if (control == Control.Restart && !c.passedRestart) return Flag.ScIn;
            if (control == Control.Vsc) return Flag.Vsc;
            if (control == Control.VscEnding) return Flag.VscEnding;
            int y = YellowAt(c.s); if (y == 2) return Flag.DoubleYellow; if (y == 1) return Flag.Yellow;
            if (shortFlag != Flag.None && now < flagUntil) return shortFlag;
            return Flag.None;
        }

        // the running order: finished cars by time (penalties added), then the rest by how far they've got, then those out
        public readonly List<Car> order = new List<Car>();
        public float EstimatedTime(Car c) { if (c.finished) return c.finishTime + c.penalty; float left = Mathf.Max(0, (Mathf.Floor(c.s / L) + 1) * L - c.s); return raceT + left / Mathf.Max(c.v, 30f) + c.penalty; }
        public void Order()
        {
            order.Clear(); order.AddRange(cars);
            bool closed = player.finished || player.retired;
            order.Sort((a, b) =>
            {
                int ra = a.retired ? 2 : a.finished || closed ? 0 : 1, rb = b.retired ? 2 : b.finished || closed ? 0 : 1;
                if (ra != rb) return ra.CompareTo(rb);
                if (ra == 0) return EstimatedTime(a).CompareTo(EstimatedTime(b));
                return b.s.CompareTo(a.s);
            });
        }
        public int PositionOf(Car c) { return order.IndexOf(c) + 1; }
    }
}
