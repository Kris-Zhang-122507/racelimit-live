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
        public System.Action<string, float> say = (t, s) => { };
        public System.Action onLightsOut = () => { }, onGridReady = () => { }, onPlayerFinished = () => { };

        public static readonly float[] CompGrip = { 1.035f, 1f, 0.97f }, WearPerKm = { 0.013f, 0.0085f, 0.006f };
        static readonly float[] LevelPace = { 0.88f, 0.93f, 0.965f, 0.995f };
        static readonly float[] LevelMistake = { 0.0055f, 0.0032f, 0.0018f, 0.0009f }; // per corner, per car
        public static float LevelSkill(int lv) { return LevelPace[Mathf.Clamp(lv, 0, 3)]; }

        public class Car
        {
            public string code, team; public int teamIdx, startPos; public bool isPlayer, isSafetyCar;
            public float s, lat, v, acc, skill = 0.93f, launchDelay, bump;
            public int passSide; public float passHold;
            public bool finished, retired, recovered; public float finishTime = -1, bestLap = -1, lapStartT; public int lapsDone;
            public float penalty;
            public int compound = 1, stops; public float wear, damage, pitAt = 0.68f;
            public bool wantPit, inPit, inBox, served, noseChange; public float pd, boxT, boxDur, pitBase, boxBlend; public int nextCompound = 1;
            public int trouble; public float troubleT, yaw, spinRate; public int wideSide = 1; // trouble: 1 wide, 2 spun, 3 crashed
            public float slotS, slotLat; public bool lined;
            public int nextCorner; public float lastTrackS; public float latRate;
            public bool passedRestart; public float prevGapToPlayer = float.NaN; public bool stoppedOnTrack;
            public bool active = true; // (the safety car: out on the track)
        }

        public enum Phase { Grid, Formation, Lights, Racing, Finished }
        public enum Control { Green, SafetyCar, ScIn, Restart, Vsc, VscEnding }
        public enum Flag { None, Formation, Green, Blue, Yellow, DoubleYellow, SafetyCar, ScIn, Vsc, VscEnding, Chequered }

        public Phase phase = Phase.Grid; public Control control = Control.Green;
        public float phaseT, raceT, goDelay = 1.2f, controlT; public int lightsOn;
        public readonly List<Car> cars = new List<Car>();    // everyone in the race, the player too
        public Car player; public Car sc;                     // the safety car (not in `cars`)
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
        public float Wrapped(float gap) { gap %= L; if (gap > L / 2) gap -= L; else if (gap < -L / 2) gap += L; return gap; }
        float Pos(float s) { float m = s % L; return m < 0 ? m + L : m; }
        float R() { return (float)rnd.NextDouble(); }

        public void Begin()
        {
            sectors = Mathf.Clamp(Mathf.RoundToInt(L / 420f), 8, 24);
            for (int k = 0; k < cars.Count; k++)
            {
                var c = cars[k]; c.startPos = k; SlotPose(k, out c.slotS, out c.slotLat);
                if (!c.isPlayer) { c.s = c.slotS; c.lat = c.slotLat; c.v = 0; }
                c.lastTrackS = c.s; c.nextCorner = NextCornerAfter(Pos(c.s));
                c.pitAt = 0.6f + R() * 0.16f;
            }
            sc = new Car { code = "SC", team = "Safety car", isSafetyCar = true, active = false, skill = 1f };
            phase = Phase.Grid; phaseT = 0;
        }
        int NextCornerAfter(float pos) { for (int k = 0; k < cornerS.Length; k++) if (cornerS[k] > pos) return k; return 0; }

        // the tyres to start on: softs for a short race, otherwise most on mediums
        public int StartCompound(Car c)
        {
            float km = laps * L / 1000f;
            if (km < 45f) return 0;
            return R() < 0.3f ? 0 : R() < 0.85f ? 1 : 2;
        }
        public static float TyreGrip(int compound, float wear) { return CompGrip[Mathf.Clamp(compound, 0, 2)] * (1f - 0.11f * wear * wear); }

        // ======================================================================================== the step
        public bool botPlayer;  // (tests: the player's car is driven like the others)
        public void Step(float dt, float now)
        {
            tNow = now; phaseT += dt;
            if (phase == Phase.Grid)
            {
                if (phaseT > 3.5f)
                {
                    phaseT = 0;
                    if (formation) { phase = Phase.Formation; formT = 0; linedT = 0; comingT = 0; playerSlowT = 0; ShowFlag(Flag.Formation, 3f, now); say(player.startPos == 0 ? "Formation lap · you lead: a steady pace, then stop in your grid slot" : "Formation lap · follow " + cars[player.startPos - 1].code + " · no overtaking, then stop in your grid slot", 5f); }
                    else { phase = Phase.Lights; lightsOn = 0; }
                }
                return;
            }
            if (phase == Phase.Formation) { Formation(dt, now); return; }
            if (phase == Phase.Lights)
            {
                lightsOn = Mathf.Min(5, 1 + (int)phaseT);
                if (phaseT > 5f + goDelay)
                {
                    phase = Phase.Racing; phaseT = 0; raceT = 0; lightsOn = 0; ShowFlag(Flag.Green, 2.5f, now);
                    foreach (var c in cars) { c.lapStartT = 0; c.lastTrackS = c.s; c.nextCorner = NextCornerAfter(Pos(c.s)); c.prevGapToPlayer = float.NaN; }
                    onLightsOut();
                }
                return;
            }
            raceT += dt; controlT += dt;
            RaceControl(dt, now);
            for (int a = 0; a < cars.Count; a++) { var c = cars[a]; if (!c.isPlayer || botPlayer) Drive(c, dt, now); Laps(c); }
            if (sc.active) DriveSafetyCar(dt);
            PlayerRules(dt, now);
        }

        // ======================================================================================== formation lap
        void Formation(float dt, float now)
        {
            formT += dt; bool allLined = true;
            // (taking far too long — someone stopped in the wrong place: everyone into their slots)
            if (formT > L / 14f + 70f) foreach (var c in cars) if (!c.isPlayer || botPlayer) { c.lined = true; c.s = c.slotS + L; c.lat = c.slotLat; c.v = 0; }
            // The field in grid order: everyone at the same brisk pace, each keeping its gap to the car that starts in front of
            // it (a bigger gap the faster they go, closing up for the grid), quicker for a while if it has dropped back.
            // A player who is out of place (ahead of cars that start in front, or crawling) is driven round, not queued behind.
            bool crawling = player.v < 9f && formT > 14f && player.slotS + L - player.s > 60f; playerSlowT = crawling ? playerSlowT + dt : 0;
            for (int k = 0; k < cars.Count; k++)
            {
                var c = cars[k];
                if (c.isPlayer && !botPlayer) continue;
                if (c.lined) { c.v = 0; c.acc = 0; continue; }
                allLined = false;
                float target = c.slotS + L, rem = target - c.s; int i = IndexAt(c.s);
                float pace = Mathf.Min(vline[i] * cf * 0.72f, 54f), vt = pace;
                if (k == 0 && cars.Count > 1) { var tail = cars[cars.Count - 1]; if (tail.isPlayer && cars.Count > 2) tail = cars[cars.Count - 2]; float spread = c.s - tail.s; vt *= Mathf.Clamp(1.15f - (spread / cars.Count - 24f) * 0.012f, 0.72f, 1f); } // (the leader waits for a strung-out field)
                // the car to follow: the one that starts ahead (not the player while they're out of place)
                Car lead = null; for (int q = k - 1; q >= 0 && lead == null; q--) { var o = cars[q]; if (o.isPlayer && !botPlayer && (playerSlowT > 3f || o.s < c.s - 2f || o.s > c.s + 220f)) continue; lead = o; }
                if (formT < 0.35f * k) vt = 0;                              // (pulling away one after another)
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
                float want = rem < 250f ? c.slotLat : vline[i] > 60f && c.v > 15f ? Mathf.Sin(formT * 1.25f + c.startPos * 1.7f) * Mathf.Min(2.4f, half - 2f) : Mathf.Clamp(line[i] * 0.6f, -(half - 1.5f), half - 1.5f);
                if (beside) want = Mathf.Clamp(player.lat + round * 2.9f, -(half - 0.9f), half - 0.9f);
                c.latRate = Mathf.Clamp((want - c.lat) * 1.8f, beside ? -3.4f : -2.2f, beside ? 3.4f : 2.2f) * Mathf.Clamp01(Mathf.Max(c.v, beside ? 4f : 0f) / 8f);
                c.lat += c.latRate * dt; c.s += c.v * dt;
            }
            // the player: no overtaking on the formation lap (slow down and they come back past)
            if (now - lastNoPassMsg > 5f && !botPlayer)
            {
                Car behind = null; foreach (var c in cars) if (!c.isPlayer && c.startPos < player.startPos && !c.lined && player.s - c.s > 4f && player.s - c.s < 120f) { behind = c; break; }
                if (behind != null && player.v > 3f) { lastNoPassMsg = now; say("You're ahead of " + behind.code + " · ease off, they'll come back past you", 3.5f); }
                else if (playerSlowT > 3f) { lastNoPassMsg = now; say("Too slow: the cars behind can go past. Get back to P" + (player.startPos + 1) + " before the grid", 3.5f); }
                else if (player.startPos > 0 && cars[player.startPos - 1].s - player.s > 130f && formT > 12f) { lastNoPassMsg = now; say("Close up to " + cars[player.startPos - 1].code + " · " + Mathf.RoundToInt(cars[player.startPos - 1].s - player.s) + " m ahead", 3f); }
            }
            if (allLined)
            {
                linedT += dt;
                float ps = player.slotS + L;
                bool inSlot = PlayerInSlot();
                bool coming = !botPlayer && player.v > 6f && Wrapped(ps - player.s) > 0; if (coming) comingT += dt;
                if ((inSlot && linedT > 1.2f) || linedT - comingT > 20f || linedT > 100f)
                {
                    foreach (var c in cars) if (!c.isPlayer || botPlayer) { c.s -= L; c.lined = false; }
                    if (botPlayer) player.lastTrackS = player.s;
                    phase = Phase.Lights; phaseT = 0; lightsOn = 0;
                    onGridReady();
                }
                else if (linedT > 2f && (int)(linedT * 2) % 8 == 0) say("Stop in your grid slot: P" + (player.startPos + 1) + " · " + Mathf.Max(0, Mathf.RoundToInt(Wrapped(ps - player.s))) + " m", 1f);
            }
        }

        // ======================================================================================== one of the other cars
        void Drive(Car c, float dt, float now)
        {
            if (c.retired) { c.v = 0; c.acc = 0; return; }
            if (c.inPit) { Pit(c, dt); return; }
            int i = IndexAt(c.s);
            float lim = half - 1.2f;
            float want = Mathf.Clamp(line[i], -lim, lim), vt = vline[i] * cf * c.skill;
            // tyres (worn or harder: slower through the corners) and damage
            float g = TyreGrip(c.compound, c.wear); vt *= 1f + (Mathf.Sqrt(g) - 1f) * (vline[i] < 75f ? 1f : 0.35f);
            vt *= 1f - 0.06f * c.damage;
            if (c.finished) vt = Mathf.Min(vt, 50f);                       // the lap back to the pits
            if (c.bump > 0) { c.bump -= dt; vt *= 0.9f; }
            int yel = YellowAt(c.s); bool sc_ = control == Control.SafetyCar || control == Control.ScIn;
            bool noPass = yel > 0 || control != Control.Green && !(control == Control.Restart && c.passedRestart);
            // (the player owes this car the place, or is crawling along: it may go past them whatever the flags say)
            bool pastPlayer = c == giveBackTo || playerSlowT > 1.5f;
            if (yel == 1) vt *= 0.95f; else if (yel == 2) vt *= 0.8f;
            if (control == Control.Vsc || control == Control.VscEnding && controlT < 4f) vt *= 0.62f;
            if (!c.finished) Mistakes(c, i, now);
            if (Trouble(c, i, dt)) return;
            if (raceT > c.launchDelay) Strategy(c);

            // who's just ahead, and who's alongside
            float gapA = 70f, latA = 0, vA = 0; bool aheadIsPlayer = false, any = false, lapping = false, leftBusy = false, rightBusy = false; float push = 0;
            Car queue = null; float qGap = 9999;                           // (under the safety car: the car to follow, in any lane)
            foreach (var o in cars)
            {
                if (o == c || o.inPit || o.retired && o.recovered) continue;
                float gap = Wrapped(o.s - c.s), dl = o.lat - c.lat, ov = o.isPlayer ? Mathf.Max(0, o.v) : o.v;
                if (gap > -7f && gap < 13f && Mathf.Abs(dl) < 4.6f && Mathf.Abs(dl) > 1.2f) { if (dl > 0) leftBusy = true; else rightBusy = true; }
                if (Mathf.Abs(gap) < 5.8f && Mathf.Abs(dl) < 2.2f) push += (dl > 0 ? -1f : 1f) * (2.2f - Mathf.Abs(dl));
                if (gap > 0 && gap < gapA && Mathf.Abs(dl) < 2.15f) { gapA = gap; latA = o.lat; vA = ov; aheadIsPlayer = o.isPlayer; any = true; }
                if (gap > 0 && gap < qGap && !o.retired && o.trouble == 0 && !(o.isPlayer && pastPlayer)) { qGap = gap; queue = o; }
                if (gap < 0 && gap > -28f && o.s - c.s > L * 0.5f && ov > c.v - 2) lapping = true;
            }
            if (sc.active) { float gsc = Wrapped(sc.s - c.s); if (gsc > 0 && gsc < qGap) { qGap = gsc; queue = sc; } }
            if (any)
            {
                float closing = c.v - vA, need = 6.3f + Mathf.Max(0, closing) * 0.85f + (aheadIsPlayer ? 2.5f : 0);
                if (gapA < 34f && !noPass) vt *= 1.012f;                    // the tow
                if (gapA < need + 8f && c.passSide == 0 && closing > -1.5f && (!noPass || vA < 8f || aheadIsPlayer && pastPlayer))
                {
                    float roomL = lim - (latA + 2.4f), roomR = (latA - 2.4f) + lim;
                    bool canL = roomL >= 0 && !leftBusy, canR = roomR >= 0 && !rightBusy;
                    if (canL || canR) { c.passSide = canL && (!canR || roomL > roomR) ? 1 : -1; c.passHold = 2.2f; }
                }
                if (Mathf.Abs(c.lat - latA) < 2.0f && gapA < need) vt = Mathf.Min(vt, Mathf.Max(0, vA + (gapA - 6.3f) * 1.4f));
                if (c.passSide != 0) want = Mathf.Clamp(latA + c.passSide * 2.5f, -lim, lim);
                if (Mathf.Abs(c.lat - latA) < 1.9f && gapA < 5.6f) { c.v = Mathf.Min(c.v, vA * (gapA < 5f ? 0.7f : 1f)); vt = Mathf.Min(vt, c.v); } // (held back, never pushed backwards)
            }
            else if (c.passSide != 0)
            {
                c.passHold -= dt;
                bool beside = c.passSide > 0 ? rightBusy : leftBusy;
                if (beside) { c.passHold = Mathf.Max(c.passHold, 0.6f); want = c.lat; }
                else if (c.passHold <= 0) c.passSide = 0;
                else want = c.lat;
            }
            // no overtaking: stay behind whoever's ahead in the queue (slowed or stopped cars may still be passed)
            if (noPass && queue != null)
            {
                bool follow = sc_ || control == Control.Restart || queue.v > 8f;
                if (c == giveBackTo && any && aheadIsPlayer) follow = false;
                if (follow)
                {
                    float keep = queue.isSafetyCar ? 28f : sc_ || control == Control.Restart ? 13f : 9f;
                    if (qGap < keep + 30f) { vt = Mathf.Min(vt, Mathf.Max(0, queue.v + (qGap - keep) * 0.9f)); if (c.passSide != 0 && qGap < keep + 10f) c.passSide = 0; }
                    if (sc_) want = Mathf.Lerp(want, queue.lat, 0.5f);
                }
            }
            // under the safety car: close up at a steady pace, no faster than the cars can safely go
            if (sc_) vt = Mathf.Min(vt, vline[i] * cf * 0.82f);
            if (control == Control.Restart && !c.passedRestart && Leader() == c && Pos(c.s) < L - 320f) vt = Mathf.Min(vt, ScPace(i));
            if (lapping && control == Control.Green) { want = Mathf.Clamp(want + (want > 0 ? -2.6f : 2.6f), -lim, lim); vt *= 0.94f; }
            if (push > 0) want = Mathf.Max(want, c.lat + Mathf.Min(1.5f, push * 2)); else if (push < 0) want = Mathf.Min(want, c.lat + Mathf.Max(-1.5f, push * 2));
            // to the pit lane: over to its side, and down to the entry speed
            if (c.wantPit && hasPit)
            {
                float toEntry = Pos(pitEntryS - Pos(c.s));
                if (toEntry < 220f) { want = pitSide * (half - 1.3f); vt = Mathf.Min(vt, Mathf.Sqrt(26f * 26f + 2f * 15f * toEntry)); }
            }
            want = Mathf.Clamp(want, -(half - 1.0f), half - 1.0f);
            if (vline[i] < 70f) vt *= 1f - 0.05f * Mathf.Clamp01(Mathf.Abs(c.lat - line[i]) / 3f);
            if (raceT < c.launchDelay) vt = 0;
            float acc = Mathf.Min(12.5f * accGrip, accP / (accMass * Mathf.Max(c.v, 8f))) - dragK * c.v * c.v, before = c.v;
            c.v = c.v < vt ? Mathf.Min(vt, c.v + acc * dt) : Mathf.Max(vt, c.v - 42f * dt);
            c.acc = (c.v - before) / dt;
            c.latRate = Mathf.Clamp((want - c.lat) * 2.4f, -3.4f, 3.4f) * Mathf.Clamp01(Mathf.Max(c.v, c.passSide != 0 || push != 0 ? 5f : 0f) / 14f);
            c.lat += c.latRate * dt;
            float pos0 = Pos(c.s);
            c.s += c.v * dt;
            // tyre wear: by distance, a little more when pushing in the corners
            c.wear = Mathf.Min(1f, c.wear + c.v * dt / 1000f * WearPerKm[Mathf.Clamp(c.compound, 0, 2)] * (vline[i] < 70f ? 1.2f : 0.9f));
            // into the pit lane
            if (c.wantPit && hasPit && Crossed(pos0, Pos(c.s), pitEntryS)) { c.inPit = true; c.pd = 0; c.pitBase = c.s; c.wantPit = false; c.served = false; c.passSide = 0; }
        }
        static bool Crossed(float a, float b, float x) { return a <= b ? a < x && b >= x : a < x || b >= x; } // (along the lap, past x, the line included)

        // ---- when to stop for tyres, and which ones ----
        void Strategy(Car c)
        {
            if (!hasPit || c.wantPit || c.inPit || c.finished || c.retired || c.trouble != 0) return;
            float left = laps * L - c.s, leftKm = left / 1000f;
            if (left < L * 0.85f) return;                                   // (not on the last lap)
            bool slow = control == Control.SafetyCar || control == Control.Vsc;
            bool go = c.wear > c.pitAt || c.damage > 0.4f || slow && c.wear > 0.3f && left > laps * L * 0.15f;
            if (!go) return;
            // the softest tyre that lasts to the end, else the hardest (and another stop later)
            int pick = 2; for (int k = 0; k < 3; k++) if (leftKm * WearPerKm[k] < 0.74f) { pick = k; break; }
            c.nextCompound = pick; c.noseChange = c.damage > 0.25f; c.wantPit = true;
        }

        // ---- the pit lane: the limiter, the box, the crew, back out ----
        void Pit(Car c, float dt)
        {
            float limV = 22.2f, boxAt = boxPd.Length > 0 ? boxPd[Mathf.Clamp(c.teamIdx, 0, boxPd.Length - 1)] : pitLen * 0.5f;
            float vt = c.pd < limFrom ? Mathf.Sqrt(limV * limV + 2f * 14f * (limFrom - c.pd)) : c.pd <= limTo ? limV : 60f;
            if (!c.served)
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
                if (c.boxT >= c.boxDur) { c.inBox = false; c.served = true; c.compound = c.nextCompound; c.wear = 0; if (c.noseChange) c.damage = 0; c.noseChange = false; c.stops++; }
                return;
            }
            foreach (var o in cars) if (o != c && o.inPit && !o.inBox) { float gp = o.pd - c.pd; if (gp > 0 && gp < 14f) vt = Mathf.Min(vt, Mathf.Max(0, o.v + (gp - 8f) * 0.8f)); }
            float before = c.v;
            c.v = c.v < vt ? Mathf.Min(vt, c.v + 9f * dt) : Mathf.Max(vt, c.v - 14f * dt);
            c.acc = (c.v - before) / dt;
            c.pd += c.v * dt;
            c.boxBlend = !c.served ? Smooth(boxAt - 24f, boxAt - 3f, c.pd) : 1f - Smooth(boxAt + 2f, boxAt + 20f, c.pd);
            c.s = c.pitBase + pitSpan * Mathf.Clamp01(c.pd / Mathf.Max(1f, pitLen));
            c.wear = Mathf.Min(1f, c.wear);
            if (c.pd >= pitLen) { c.inPit = false; c.served = false; c.boxBlend = 0; c.s = c.pitBase + pitSpan; c.lat = pitSide * (half - 1.4f); c.v = Mathf.Max(c.v, 20f); c.nextCorner = NextCornerAfter(Pos(c.s)); }
        }
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        // ---- mistakes: a chance at each corner, more on worn tyres, with damage, on the first lap ----
        void Mistakes(Car c, int i, float now)
        {
            if (cornerS.Length == 0 || c.trouble != 0) return;
            float pos = Pos(c.s), apex = cornerS[c.nextCorner];
            bool passed = c.nextCorner == 0 ? pos >= apex && pos < apex + 50f : pos >= apex;
            if (!passed) return;
            c.nextCorner = (c.nextCorner + 1) % cornerS.Length;
            float p = LevelMistake[Mathf.Clamp(level, 0, 3)] * (1f + 1.5f * c.wear * c.wear) * (1f + c.damage) * (c.lapsDone < 1 ? 1.6f : 1f) * (YellowAt(c.s) > 0 || control != Control.Green ? 0.4f : 1f);
            if (R() >= p) return;
            float r = R();
            c.wideSide = Mathf.Abs(line[i]) > 0.8f ? (line[i] > 0 ? -1 : 1) : R() < 0.5f ? -1 : 1;
            if (r < 0.68f) { c.trouble = 1; c.troubleT = 1.6f + R(); }
            else if (r < 0.95f || !damage) { c.trouble = 2; c.troubleT = 2.5f + R() * 2.5f; c.spinRate = (R() < 0.5f ? -1 : 1) * (4f + R() * 3f); Incident(c, true); }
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
                    say(c.code + " has crashed out", 3f);
                    if (safetyCars && control == Control.Green) { if (Mathf.Abs(c.lat) < half + 3f || R() < 0.6f) DeploySafetyCar(); else DeployVsc(); }
                }
                return true;
            }
        }

        // the player is stopped in their grid slot at the end of the formation lap
        public bool PlayerInSlot() { float ps = player.slotS + L; return Mathf.Abs(Wrapped(player.s - ps)) < 3.5f && Mathf.Abs(player.lat - player.slotLat) < 2.4f && player.v < 1f; }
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
            ClearIncidents(now);
            if (control == Control.SafetyCar)
            {
                var lead = Leader(); float g = lead != null ? Wrapped(sc.s - lead.s) : 999;
                if (g > 0 && g < 80f) scLeaderBehindT += dt;
                bool cleared = controlT > scClearAt && scLeaderBehindT > 25f;
                bool lastLap = lead != null && lead.lapsDone >= laps - 1;
                if (cleared || lastLap)
                {
                    control = Control.ScIn; controlT = 0; Recover();
                    ShowFlag(Flag.ScIn, 4f, now); say("Safety car in this lap", 3f);
                }
            }
            else if (control == Control.ScIn)
            {
                // it peels off into the pit lane (or after most of a lap if there isn't one)
                bool gone = hasPit ? Crossed(Pos(sc.lastTrackS), Pos(sc.s), pitEntryS) : controlT > L * 0.8f / Mathf.Max(20f, sc.v);
                if (gone) { sc.active = false; control = Control.Restart; controlT = 0; foreach (var c in cars) c.passedRestart = false; }
            }
            else if (control == Control.Restart)
            {
                var lead = Leader(); if (lead != null && lead.passedRestart) { control = Control.Green; controlT = 0; ShowFlag(Flag.Green, 3f, now); say("Green flag · racing", 2.5f); }
                if (controlT > 120f) control = Control.Green;
            }
            else if (control == Control.Vsc)
            {
                if (controlT > scClearAt) { control = Control.VscEnding; controlT = 0; Recover(); ShowFlag(Flag.VscEnding, 4f, now); say("Virtual safety car ending", 3f); }
            }
            else if (control == Control.VscEnding)
            {
                if (controlT > 4f) { control = Control.Green; controlT = 0; ShowFlag(Flag.Green, 3f, now); say("Green flag · racing", 2.5f); }
            }
        }
        void Recover() { foreach (var c in cars) if (c.retired && !c.isPlayer) c.recovered = true; }

        public void DeploySafetyCar()
        {
            if (phase != Phase.Racing || raceT < 4f || raceOver) return;
            control = Control.SafetyCar; controlT = 0; scLeaderBehindT = 0; scClearAt = L / 30f + 40f + R() * 30f; // (about a lap and a half: the crane, the marshals, the field bunched up)
            var lead = Leader(); float ls = lead != null ? lead.s : 0;
            // out of the pit lane if the leader isn't about to pass its exit, else just ahead of the leader
            float at = ls + 260f;
            if (hasPit) { float toExit = Pos(pitExitS - Pos(ls)); if (toExit > 120f && toExit < L * 0.6f) at = ls + toExit; }
            sc.s = at; sc.lat = 0; sc.v = 28f; sc.active = true; sc.lastTrackS = sc.s;
            ShowFlag(Flag.SafetyCar, 5f, 0); say("SAFETY CAR · no overtaking · close up behind the car ahead", 4f);
        }
        public void DeployVsc()
        {
            if (phase != Phase.Racing || raceT < 4f || raceOver) return;
            control = Control.Vsc; controlT = 0; scClearAt = 22f + R() * 18f; vscDelta = 0.5f; vscFast = 0;
            say("VIRTUAL SAFETY CAR · slow down: keep your delta positive", 4f);
        }
        float ScPace(int i) { return Mathf.Min(vline[i] * cf * 0.68f, 46f); }
        void DriveSafetyCar(float dt)
        {
            int i = IndexAt(sc.s); sc.lastTrackS = sc.s;
            float vt = ScPace(i), before = sc.v;
            sc.v = sc.v < vt ? Mathf.Min(vt, sc.v + 7f * dt) : Mathf.Max(vt, sc.v - 12f * dt); sc.acc = (sc.v - before) / dt;
            float want = Mathf.Clamp(line[i] * 0.4f, -(half - 1.5f), half - 1.5f);
            if (control == Control.ScIn && hasPit && Pos(pitEntryS - Pos(sc.s)) < 200f) want = pitSide * (half - 1.3f);
            sc.latRate = Mathf.Clamp((want - sc.lat) * 1.5f, -2.5f, 2.5f); sc.lat += sc.latRate * dt; sc.s += sc.v * dt;
        }
        public Car Leader() { Car best = null; foreach (var c in cars) if (!c.retired && (best == null || c.s > best.s)) best = c; return best; }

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
            bool noPass = yel > 0 || scOn || control == Control.Vsc || control == Control.VscEnding && controlT < 4f;
            // a stopped car on the track is an incident (yellow there); stopped for long, the virtual safety car
            { int ip = IndexAt(p.s); float clear = 999; foreach (var c in cars) if (c != p && !c.inPit) { float gc = Wrapped(c.s - p.s); if (gc > 0 && gc < clear) clear = gc; }
              if (sc.active) { float gc = Wrapped(sc.s - p.s); if (gc > 0) clear = Mathf.Min(clear, gc); }
              bool slowNow = !p.inPit && raceT > 8f && clear > 30f && p.v < Mathf.Min(14f, vline[ip] * cf * 0.45f); /* not when they're only queuing like everyone else */ playerSlowT = slowNow ? playerSlowT + dt : Mathf.Max(0, playerSlowT - dt * 2f); }
            bool still = p.v < 4f && !p.inPit && raceT > 6f;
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
                    giveBackTo = c; giveBackUntil = now + 15f; giveBackWhy = scOn ? "the safety car" : control == Control.Vsc ? "the virtual safety car" : "yellow flags";
                    say("You passed " + c.code + " under " + giveBackWhy + " · ease off, they'll come back past you", 4f);
                }
                c.prevGapToPlayer = gap;
            }
            if (giveBackTo != null)
            {
                float g = Wrapped(giveBackTo.s - p.s);
                if (p.v < giveBackTo.v + 1f || p.v < 0.7f * vline[IndexAt(p.s)] * cf) giveBackUntil += dt * 0.8f; // (you're slowing for them: the clock nearly stops)
                if (g > 0.5f || giveBackTo.retired || giveBackTo.inPit) { if (g > 0.5f) say("Place given back · thank you", 2f); giveBackTo = null; }
                else if (now > giveBackUntil) { p.penalty += 5; say("Overtaking under " + giveBackWhy + ": 5 second penalty", 3.5f); giveBackTo = null; }
            }
            // the virtual safety car: a minimum time through each part of the lap (the delta must stay positive)
            if (control == Control.Vsc || control == Control.VscEnding && controlT < 4f)
            {
                int i = IndexAt(p.s); float vref = Mathf.Max(8f, vline[i] * cf * 0.62f);
                vscDelta += dt * (1f - Mathf.Max(0, p.v) / vref);
                vscDelta = Mathf.Min(vscDelta, 6f);
                if (vscDelta < 0) { vscFast += dt; if (vscFast > 2.5f) { p.penalty += 5; vscFast = 0; vscDelta = 0.5f; say("Too fast under the virtual safety car: 5 second penalty", 3.5f); } }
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
            else { player.penalty += 5; say("Track limits: 5 second penalty", 3f); }
        }
        public void JumpStart() { player.penalty += 5; say("Jump start: 5 second penalty", 3.5f); }
        // the player's car touched one of the others
        public void Contact(Car ai, float speed, float now)
        {
            if (phase != Phase.Racing || player.finished) return;
            if (damage && speed > 4f) { ai.damage = Mathf.Min(1.2f, ai.damage + speed / 45f); ai.bump = 0.8f; }
            if (damageFull && ai.damage >= 1f && ai.trouble == 0) { ai.trouble = 3; ai.spinRate = 2f; ai.wideSide = ai.lat > player.lat ? 1 : -1; Incident(ai, true); }
            else ai.v *= 0.9f;
            float gap = Wrapped(ai.s - player.s);
            if (gap > 0 && speed > 7f && now - lastContact > 12f) { lastContact = now; player.penalty += 5; say("Causing a collision: 5 second penalty", 3.5f); }
        }
        public void PlayerRetired() { player.retired = true; playerDnf = true; Incident(player, true); if (safetyCars && control == Control.Green && Mathf.Abs(player.lat) < half + 2f) DeploySafetyCar(); }

        // ======================================================================================== what's shown
        void ShowFlag(Flag f, float secs, float now) { shortFlag = f; flagUntil = tNow + secs; }
        float tNow;
        public Flag FlagFor(Car c, float now)
        {
            if (phase == Phase.Formation) return Flag.Formation;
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
