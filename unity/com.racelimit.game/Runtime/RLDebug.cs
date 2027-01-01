using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Unity.Profiling;

namespace RaceLimit
{
    // The debug display, for finding out what the game is doing while you drive. Off until you ask for it: F3, or Debug info in the
    // settings or the pause menu. F3 goes through the pages (the car, collisions, the race, the frame rate, off), F4 through the lines
    // drawn round the car (forces, solid shapes, both, none), F5 slows time down, F6 saves a report: the last minute of driving as
    // numbers, everything on the pages, and a picture. It also saves one by itself when a hit throws the car into the air.
    // DebugLayout draws the panel and DebugDraw the lines; RaceCar writes down what they show only while this is on.
    [DefaultExecutionOrder(500)]
    public class RLDebug : MonoBehaviour
    {
        RaceSession session; RaceCar car; TrackInfo track; readonly DebugState st = new DebugState(); ImguiPainter painter;
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        static readonly float[] Speeds = { 1f, 0.5f, 0.25f, 0.1f }; int speed; float fillAt, height, upSpeed, savedUntil; string saved = ""; bool on;

        public void Setup(RaceSession s) { session = s; car = s.car; track = s.track; painter = new ImguiPainter((f) => RLFonts.For(f, null)); }

        void Update()
        {
            if (session == null || car == null || car.body == null || track == null || track.data == null) return;
            if (!session.paused)
            {
                if (RLKeys.KeyDown(KeyCode.F3)) { RaceSettings.DebugPage = (RaceSettings.DebugPage + 1) % 5; fillAt = 0; }
                if (RaceSettings.DebugPage > 0)
                {
                    if (RLKeys.KeyDown(KeyCode.F4)) { RaceSettings.DebugLines = (RaceSettings.DebugLines + 1) % 4; fillAt = 0; }
                    if (RLKeys.KeyDown(KeyCode.F5)) { speed = (speed + 1) % Speeds.Length; Time.timeScale = Speeds[speed]; fillAt = 0; }
                    if (RLKeys.KeyDown(KeyCode.F6)) Save("F6");
                }
            }
            bool was = on; on = RaceSettings.DebugPage > 0; car.record = on;
            if (on && !was) Open(); else if (!on && was) Close();
            if (!on) return;
            if (!session.paused && speed > 0 && Mathf.Abs(Time.timeScale - Speeds[speed]) > 0.001f) Time.timeScale = Speeds[speed]; // (the pause menu puts time back to normal)
            Frames();
            if (Time.unscaledTime >= fillAt) { fillAt = Time.unscaledTime + 0.1f; Fill(); }
        }
        void OnDisable() { Close(); on = false; if (car != null) car.record = false; }

        // ---- frame rate ----
        ProfilerRecorder draws, tris, memory; readonly float[] times = new float[600]; int timeN, timeAt; readonly FrameTiming[] timing = new FrameTiming[1]; float cpuMs, gpuMs, lowMs, worstMs, avgMs; readonly List<float> sorted = new List<float>();
        void Open()
        {
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            timeN = timeAt = 0; System.Array.Clear(st.frames, 0, st.frames.Length); rowN = rowAt = 0; cpuMs = gpuMs = 0; MakeMesh();
        }
        void Close() { if (speed > 0) { speed = 0; if (session != null && !session.paused) Time.timeScale = 1; } if (draws.Valid) draws.Dispose(); if (tris.Valid) tris.Dispose(); if (memory.Valid) memory.Dispose(); if (shown != null) shown.enabled = false; }
        void Frames()
        {
            float ms = Time.unscaledDeltaTime * 1000f; st.newest = (st.newest + 1) % st.frames.Length; st.frames[st.newest] = ms; times[timeAt] = ms; timeAt = (timeAt + 1) % times.Length; timeN = Mathf.Min(timeN + 1, times.Length);
            FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { cpuMs = Mathf.Lerp(cpuMs, (float)timing[0].cpuMainThreadFrameTime, 0.1f); gpuMs = Mathf.Lerp(gpuMs, (float)timing[0].gpuFrameTime, 0.1f); }
        }
        void Measure()
        {
            sorted.Clear(); float sum = 0; for (int i = 0; i < timeN; i++) { sorted.Add(times[i]); sum += times[i]; } if (timeN == 0) return; sorted.Sort();
            avgMs = sum / timeN; lowMs = sorted[Mathf.Clamp((int)(timeN * 0.99f), 0, timeN - 1)]; worstMs = sorted[timeN - 1];
        }
        static string Fps(float ms) { return ms > 0.01f ? Mathf.RoundToInt(1000f / ms).ToString() : "–"; }
        static int FpsCls(float ms) { return ms <= 0 ? 0 : ms < 18.5f ? 1 : ms < 35f ? 2 : 3; }
        // what the frame rate is waiting for
        string Limit()
        {
            float screen = 1000f / Mathf.Max(30f, (float)Screen.currentResolution.refreshRateRatio.value); if (RaceSettings.VSync && avgMs < screen * 1.08f) return "Your screen";
            if (gpuMs < 0.05f || cpuMs < 0.05f) return "Not known"; return gpuMs > cpuMs ? "Graphics card" : "Processor";
        }

        // ---- each step of the physics: where the car is against the road, and the last minute for the report ----
        struct Row { public float t, s, lat, h, kmh, vy, pitch, roll, yawRate, thr, brk, steer, rpm, gLat, gLong; public Vector3 pos; public int gear, hits, touching; public float t0, t1, t2, t3, l0, l1, l2, l3, g0, g1, g2, g3, a0, a1, a2, a3; }
        readonly Row[] log = new Row[3000]; int rowN, rowAt, step; float airT, thrownAt = -1, autoAt = -99; int lastHits;
        void FixedUpdate()
        {
            if (!on || car == null || car.body == null || session == null || session.idx < 0) return;
            Vector3 p = car.transform.position, vel = car.body.linearVelocity; upSpeed = vel.y; height = 0;
            if (car.wheelsDown == 0) { RaycastHit hit; height = Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out hit, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? Mathf.Max(0, hit.distance - 0.4f) : Mathf.Max(0, p.y - track.centre[session.idx].y); }
            airT = car.wheelsDown == 0 ? airT + Time.fixedDeltaTime : 0;
            // (how high each hit threw the car: what it did in the two seconds after)
            if (car.hits.Count > 0) { var h = car.hits[car.hits.Count - 1]; if (Time.time - h.t < 2f) { h.high = Mathf.Max(h.high, height); h.up = Mathf.Max(h.up, upSpeed); if (h.high > 0.8f && thrownAt < 0 && Time.time - autoAt > 20f) thrownAt = Time.time; } }
            if (airT > 0.7f && height > 1.2f && thrownAt < 0 && Time.time - autoAt > 20f) thrownAt = Time.time; // (or with no hit at all)
            if (thrownAt > 0 && Time.time - thrownAt > 1.5f) { thrownAt = -1; autoAt = Time.time; Save("the car was thrown into the air"); }
            if (++step % 4 != 0) return; // (50 a second)
            Vector3 av = car.transform.InverseTransformDirection(car.body.angularVelocity); var f = car.info; int i = session.idx;
            log[rowAt] = new Row { t = Time.time, s = track.Along(p, i), lat = track.Lateral(p, i), h = height, kmh = car.kmh, vy = upSpeed, pitch = Pitch(), roll = Roll(), yawRate = av.y * Mathf.Rad2Deg, thr = car.throttle, brk = car.brake, steer = car.steerAngle * Mathf.Rad2Deg, rpm = car.rpm, gLat = car.lateralG, gLong = car.longitudinalG, pos = track.Unmap(p), gear = car.reverse ? -1 : car.gear, hits = car.hits.Count, touching = Touching() ? 1 : 0,
                t0 = f[0].travel, t1 = f[1].travel, t2 = f[2].travel, t3 = f[3].travel, l0 = f[0].load, l1 = f[1].load, l2 = f[2].load, l3 = f[3].load, g0 = Used(0), g1 = Used(1), g2 = Used(2), g3 = Used(3), a0 = f[0].slip, a1 = f[1].slip, a2 = f[2].slip, a3 = f[3].slip };
            rowAt = (rowAt + 1) % log.Length; rowN = Mathf.Min(rowN + 1, log.Length);
        }
        float Used(int k) { var i = car.info[k]; return i.down ? Mathf.Sqrt(i.side * i.side + i.along * i.along) / Mathf.Max(1f, i.grip) : 0; }
        float Pitch() { return Mathf.Asin(Mathf.Clamp(car.transform.forward.y, -1, 1)) * Mathf.Rad2Deg; }
        float Roll() { return Mathf.Atan2(car.transform.right.y, car.transform.up.y) * Mathf.Rad2Deg; }
        bool Touching() { return car.touches.Count > 0 && Time.time - car.touches[car.touches.Count - 1].t < 0.03f; }

        // ---- the pages ----
        static string F(float v, string f) { return v.ToString(f, CI).Replace('-', '−'); }
        void Fill() { Measure(); Fill(st, RaceSettings.DebugPage); }
        void Fill(DebugState s, int page)
        {
            s.page = page; s.Clear(); s.head = new string[0]; s.rows = 0; s.lit = -1; s.fps = Fps(avgMs) + " fps"; s.fpsCls = FpsCls(avgMs);
            bool note = Time.unscaledTime < savedUntil; int er = RLConsole.Errors; s.foot = er > 0 ? er + (er == 1 ? " console error" : " console errors") + ", in the F6 report" : "F3: next page"; s.footR = "F4 lines: " + RaceSettings.DebugLineNames[RaceSettings.DebugLines].ToLower(); s.foot2 = note ? saved : "F5 time: " + (speed == 0 ? "normal" : F(Speeds[speed] * 100, "0") + "% speed"); s.foot2R = note ? "" : "F6: save a report";
            if (page == 1) Car(s); else if (page == 2) Collisions(s); else if (page == 3) Race(s); else Speed(s);
        }
        void Car(DebugState s)
        {
            s.stop01 = car.bumpStop / RaceCar.MaxTravel;
            for (int k = 0; k < 4; k++)
            {
                var i = car.info[k]; float u = Used(k); s.down[k] = i.down; s.on[k] = !i.down ? "In the air" : i.locked ? "Locked" : i.on.ToString(); s.travel01[k] = i.travel / RaceCar.MaxTravel; s.travel[k] = F(i.travel * 1000, "0") + " mm"; s.grip01[k] = u; s.grip[k] = F(u * 100, "0") + "%"; s.load[k] = F(i.load / 9.81f, "0") + " kg"; s.slip[k] = F(Mathf.Abs(i.slip) * Mathf.Rad2Deg, "0.0") + "°";
            }
            s.Add("Speed", F(car.kmh, "0") + " km/h"); s.Add("Gear, revs", (car.reverse ? "R" : car.gear.ToString()) + ", " + F(car.rpm, "0"));
            s.Add("Sideways", F(Mathf.Abs(car.lateralG), "0.0") + " g"); s.Add("Speeding up", F(car.longitudinalG, "0.0") + " g");
            s.Add("Nose up", F(Pitch(), "0.0") + "°"); s.Add("Leaning", F(Mathf.Abs(Roll()), "0.0") + "°");
            s.Add("Steering", F(Mathf.Abs(car.steerAngle) * Mathf.Rad2Deg, "0.0") + "°"); s.Add("Turning", F(Mathf.Abs(car.transform.InverseTransformDirection(car.body.angularVelocity).y) * Mathf.Rad2Deg, "0") + "°/s");
            s.Add("Downforce", F(car.downforce / 9.81f, "0") + " kg"); s.Add("Drag", F(car.dragForce / 9.81f, "0") + " kg");
            s.Add("Engine", F(car.engineW / 1000, "0") + " kW"); s.Add("Electric", F(car.deployW > 1000 ? car.deployW / 1000 : -car.harvestW_now / 1000, "0") + " kW");
            s.Add("Brakes, front", F(car.brakeShare * 100, "0") + "%"); s.Add("Battery", F(car.ers / 1e6f, "0.00") + " MJ");
            s.Add("Slipstream", F(car.tow * 100, "0") + "%"); s.Add("Dirty air", F(car.dirtyAir * 100, "0") + "%");
            string help = (car.absActive ? "ABS " : "") + (car.tcActive ? "TC " : "") + (car.stabilityActive ? "Stability" : ""); s.Add("Helping now", help == "" ? "Nothing" : help.Trim(), help == "" ? 0 : 2); s.Add("Tyre wear", F(car.wear * 100, "0") + "%");
        }
        static string Thing(string n, bool other)
        {
            if (string.IsNullOrEmpty(n)) return "Something"; if (n.StartsWith("RL_Tecpro")) return "Tecpro"; if (n.StartsWith("RL_Wall")) return "Barrier"; if (n.StartsWith("RL_PitWall")) return "Pit wall"; if (n.StartsWith("RL_Open")) return "Escape road barrier"; if (n.StartsWith("RL_Gantry")) return "Start gantry";
            return other ? "Another car" : n.Replace("RL_", "").Replace('_', ' ');
        }
        void Collisions(DebugState s)
        {
            int i = session.idx; Vector3 p = car.transform.position; float lat = track.Lateral(p, i); bool air = car.wheelsDown == 0;
            s.Add("Touching", Touching() ? "Yes" : "Nothing", Touching() ? 2 : 0); s.Add("Wheels down", car.wheelsDown + " of 4", car.wheelsDown == 4 ? 0 : air ? 3 : 2);
            s.Add("Off the ground", F(height, "0.00") + " m", height > 0.8f ? 3 : height > 0.2f ? 2 : 0); s.Add("Going up", F(upSpeed, "0.0") + " m/s", Mathf.Abs(upSpeed) > 4 ? 2 : 0);
            s.Add("Barrier, left", F(Mathf.Max(0, track.data.wallL[i] - lat - 0.95f), "0.0") + " m"); s.Add("Barrier, right", F(Mathf.Max(0, track.data.wallR[i] + lat - 0.95f), "0.0") + " m");
            float near = 999; foreach (var o in AiCar.All) if (o != null) near = Mathf.Min(near, Vector3.Distance(o.transform.position, p)); s.Add("Nearest car", near > 900 ? "–" : F(near, "0.0") + " m"); s.Add("Damage rules", RaceSettings.DamageNames[RaceSettings.Damage]);
            if (session != null && session.weather != null && session.weather.on) { var wx = session.weather; s.Add("Road under you", F(car.water * 100, "0") + "% wet", car.water > 0.3f ? 1 : 0); s.Add("Tyre grip in it", F(RLWeather.Grip(car.compound, car.water) * 100, "0") + "%"); if (RLWeatherSky.Current != null) s.Add("Sky", RLWeatherSky.Current.Info()); }
            s.Add("Body damage", F(car.damage * 100, "0") + "%", car.damage > 0.3f ? 3 : 0); s.Add("Front wing", F(car.wingDamage * 100, "0") + "% broken", car.wingDamage > 0.3f ? 3 : 0);
            s.head = new[] { "When", "Hit", "How hard", "Where", "Flew" }; s.at = new[] { 0f, 66f, 200f, 292f, 372f }; s.none = "No hits yet."; s.rows = Mathf.Min(6, car.hits.Count);
            for (int r = 0; r < s.rows; r++) { var h = car.hits[car.hits.Count - 1 - r]; s.cell[r, 0] = F(Time.time - h.t, "0") + " s ago"; s.cell[r, 1] = Thing(h.what, h.other); s.cell[r, 2] = F(h.dv * 3.6f, "0") + " km/h"; s.cell[r, 3] = h.front ? "Nose" : "Side, rear"; s.cell[r, 4] = F(h.high, "0.00") + " m"; }
        }
        void Race(DebugState s)
        {
            int i = session.idx; Vector3 p = car.transform.position; var c0 = Next(i); var g = session.race != null ? session.race.logic : null;
            s.Add("Round the lap", F(track.Along(p, i), "0") + " m"); s.Add("From the middle", F(Mathf.Abs(track.Lateral(p, i)), "0.0") + " m " + (track.Lateral(p, i) >= 0 ? "left" : "right")); s.Add("Next corner", c0 != null ? c0.n.ToString() : "–"); s.Add("On the track", car.offTrack ? "No" : "Yes", car.offTrack ? 3 : 1);
            s.Add("In the pit lane", session.onPit ? "Yes" : "No"); s.Add("Escape road", track.OnEscape(p, i) ? "Yes" : "No", track.OnEscape(p, i) ? 2 : 0);
            s.head = new[] { "Place", "Driver", "Gap", "Speed", "Tyres", "Doing" }; s.at = new[] { 0f, 48f, 108f, 172f, 246f, 316f }; s.none = "Only in a race."; if (g == null || g.player == null) return;
            s.Add("Race", g.phase.ToString()); s.Add("Under", g.control == RaceLogic.Control.Green ? "Green flag" : g.control.ToString(), g.control == RaceLogic.Control.Green ? 1 : 2); s.Add("Time", F(g.raceT, "0") + " s"); s.Add("Track limits", g.limitStrikes + " of 3", g.limitStrikes > 2 ? 3 : 0);
            // the seven nearest, you among them
            int me = g.PositionOf(g.player) - 1, n = g.order.Count, a = Mathf.Clamp(me - 3, 0, Mathf.Max(0, n - 7)); s.rows = Mathf.Min(7, n);
            for (int r = 0; r < s.rows; r++)
            {
                var c = g.order[a + r]; if (c == g.player) s.lit = r; s.cell[r, 0] = (a + r + 1).ToString(); s.cell[r, 1] = c.isPlayer ? "You" : c.code; s.cell[r, 2] = c == g.player ? "" : F(c.s - g.player.s, "+0;-0;0") + " m"; s.cell[r, 3] = F((c.isPlayer ? car.kmh / 3.6f : c.v) * 3.6f, "0") + " km/h";
                s.cell[r, 4] = RaceCar.CompoundNames[Mathf.Clamp(c.compound, 0, 4)].Substring(0, 1) + ", " + F((c.isPlayer ? car.wear : c.wear) * 100, "0") + "%"; s.cell[r, 5] = Doing(c);
            }
        }
        static string Doing(RaceLogic.Car c) { return c.retired ? "Out" : c.finished ? "Finished" : c.inBox ? "In its box" : c.inPit ? "In the pit lane" : c.trouble == 1 ? "Ran wide" : c.trouble == 2 ? "Spinning" : c.trouble == 3 ? "Crashed" : c.isPlayer ? "Driving" : c.lunge ? "Braking late" : c.passSide != 0 ? "Passing" : c.defend != 0 ? "Defending" : c.wantPit ? "Pitting next" : "Racing"; }
        TrackInfo.Corner Next(int i) { TrackInfo.Corner best = null; int bd = int.MaxValue; if (track.data.corners != null) foreach (var c in track.data.corners) { int d = track.Wrap(c.i - i); if (d < bd) { bd = d; best = c; } } return best; }
        static string Count(ProfilerRecorder r, float per, string f, string unit) { return r.Valid && r.LastValue > 0 ? F(r.LastValue / per, f) + unit : "–"; }
        void Speed(DebugState s)
        {
            s.Add("Average", Fps(avgMs) + " fps", FpsCls(avgMs)); s.Add("Slowest 1%", Fps(lowMs) + " fps", FpsCls(lowMs)); s.Add("Worst frame", F(worstMs, "0") + " ms", worstMs > 50 ? 3 : 0); s.Add("Waiting for", Limit());
            s.Add("Processor", cpuMs > 0.05f ? F(cpuMs, "0.0") + " ms" : "–"); s.Add("Graphics card", gpuMs > 0.05f ? F(gpuMs, "0.0") + " ms" : "–");
            s.Add("Screen", Screen.width + " × " + Screen.height); s.Add("Drawn at", F(RaceSettings.RenderScaleFor(RaceSettings.Graphics) * 100, "0") + "%"); s.Add("Quality", RaceSettings.GraphicsNames[Mathf.Clamp(RaceSettings.Graphics, 0, 3)]); s.Add("Matches screen", RaceSettings.VSync ? "Yes" : "No");
            s.Add("Triangles", Count(tris, 1e6f, "0.0", " million")); s.Add("Things drawn", Count(draws, 1, "0", "")); s.Add("Memory", Count(memory, 1024f * 1024 * 1024, "0.0", " GB")); s.Add("Physics", F(1f / Time.fixedDeltaTime, "0") + " a second");
        }

        void OnGUI()
        {
            if (!on || session.paused || painter == null || Event.current.type != EventType.Repaint || (session.race != null && session.race.ShowingResults)) return;
            // (as big as will fit between the lap times and the speedometer, whatever size the display is set to)
            float k = MenuUi.ScreenScale(), H = Screen.height / k, hud = RaceSettings.HudScale, top = 12 + 104 * hud, room = H - top - 26 - 236 * hud, fit = Mathf.Clamp(room / 470f, 0.7f, 1f);
            painter.scale = k * fit; painter.Opacity = 1; GUI.matrix = Matrix4x4.TRS(new Vector3(24 * k * (fit - 1), (top - DebugLayout.TOP * fit) * k, 0), Quaternion.identity, Vector3.one);
            DebugLayout.Draw(painter, st, Screen.width / painter.scale); GUI.matrix = Matrix4x4.identity;
        }

        // ---- the lines ----
        readonly DebugDraw draw = new DebugDraw(); Mesh mesh; MeshRenderer shown; readonly List<Collider> mine = new List<Collider>(); readonly List<BoxCollider> near = new List<BoxCollider>(); BoxCollider[] walls; float lookAt;
        void MakeMesh()
        {
            if (shown != null) return; var sh = Resources.Load<Shader>("RL_Fx/RL_Debug"); if (sh == null || !sh.isSupported) return;
            var go = new GameObject("RL_DebugLines"); go.layer = track.model != null ? track.model.gameObject.layer : 0; mesh = new Mesh { name = "RL_DebugLines" }; mesh.MarkDynamic(); mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; shown = go.AddComponent<MeshRenderer>(); shown.sharedMaterial = new Material(sh) { name = "RL_Debug" }; shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; shown.receiveShadows = false;
        }
        void LateUpdate()
        {
            int mode = on ? RaceSettings.DebugLines : 0; if (shown == null) return; shown.enabled = mode > 0; if (mode == 0) return;
            var cam = Camera.main; if (cam == null) return; Vector3 p = car.transform.position; draw.Clear(cam.transform.position);
            if (Time.unscaledTime > lookAt)
            {
                lookAt = Time.unscaledTime + 0.25f; mine.Clear(); car.GetComponentsInChildren<Collider>(false, mine);
                if (walls == null || walls.Length == 0) { var w = track.transform.Find("RL_Walls"); walls = w != null ? w.GetComponentsInChildren<BoxCollider>() : new BoxCollider[0]; }
                near.Clear(); foreach (var w in walls) if (w != null && (w.transform.position - p).sqrMagnitude < 40f * 40f) near.Add(w);
            }
            if ((mode & 2) != 0)
            {
                foreach (var w in near) if (w != null) draw.Shape(w, DebugDraw.Wall);
                foreach (var o in AiCar.All) if (o != null && (o.transform.position - p).sqrMagnitude < 45f * 45f) foreach (var q in o.GetComponentsInChildren<Collider>()) draw.Shape(q, DebugDraw.Other);
                bool hit = Touching(); foreach (var q in mine) if (q != null && q.enabled) draw.Shape(q, hit ? DebugDraw.Bad : DebugDraw.Solid);
            }
            if ((mode & 1) != 0) draw.Forces(car, car.transform, car.body.linearVelocity, car.transform.TransformPoint(car.body.centerOfMass));
            draw.Touches(car, Time.time, 4f);
            mesh.Clear(); mesh.SetVertices(draw.v); mesh.SetColors(draw.c); mesh.SetTriangles(draw.t, 0); mesh.bounds = new Bounds(p, Vector3.one * 2000f);
        }

        // ---- the report ----
        void Save(string why)
        {
            try
            {
                string docs = System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments); if (string.IsNullOrEmpty(docs) || !Directory.Exists(docs)) docs = Application.persistentDataPath;
                string dir = Path.Combine(Path.Combine(docs, "RaceLimit reports"), System.DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CI) + " " + track.data.slug); Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "report.txt"), Text(why), new UTF8Encoding(false)); File.WriteAllText(Path.Combine(dir, "last minute.csv"), Csv(), new UTF8Encoding(false)); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "picture.png"));
                saved = "Saved in Documents, RaceLimit reports"; if (!dir.StartsWith(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments))) saved = "Saved: " + dir; Debug.Log("RaceLimit: report saved in " + dir);
            }
            catch (System.Exception e) { saved = "Couldn't save the report: " + e.Message; Debug.LogWarning("RaceLimit: " + saved); }
            savedUntil = Time.unscaledTime + 6f; fillAt = 0;
        }
        string Text(string why)
        {
            var b = new StringBuilder(); Measure();
            b.Append("RaceLimit report\n" + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CI) + "\nSaved because: " + why + "\n\nCircuit: " + track.data.name + " (" + track.data.slug + ")\nSession: " + RaceSettings.SessionName(RaceSettings.FromMenu ? RaceSettings.Session : 0) + ", lap " + session.lap + "\nCar: " + session.era + ", " + RaceSettings.Team + "\nAssists: ABS " + YesNo(car.abs) + ", traction control " + YesNo(car.tractionControl) + ", stability " + YesNo(car.stabilityHelp) + "\nTime speed: " + F(Speeds[speed], "0.##") + "\n");
            b.Append("\nComputer: " + SystemInfo.operatingSystem + "\nProcessor: " + SystemInfo.processorType + " (" + SystemInfo.processorCount + " threads)\nGraphics: " + SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsMemorySize + " MB, " + SystemInfo.graphicsDeviceType + "\nMemory: " + SystemInfo.systemMemorySize + " MB\nUnity: " + Application.unityVersion + (Application.isEditor ? " (editor)" : "") + "\n");
            for (int pg = 1; pg < 5; pg++)
            {
                var s = new DebugState(); Fill(s, pg); b.Append("\n" + DebugLayout.Titles[pg].ToUpperInvariant() + "\n");
                if (pg == 1) for (int k = 0; k < 4; k++) b.Append(new[] { "Front left", "Front right", "Rear left", "Rear right" }[k] + ": " + s.on[k] + ", spring " + s.travel[k] + ", grip used " + s.grip[k] + ", weight " + s.load[k] + ", slip " + s.slip[k] + "\n");
                for (int i = 0; i < s.n; i++) b.Append(s.names[i] + ": " + s.vals[i] + "\n");
                if (s.head.Length > 0) { b.Append(string.Join(" | ", s.head) + "\n"); if (s.rows == 0) b.Append(s.none + "\n"); for (int r = 0; r < s.rows; r++) { for (int c = 0; c < s.head.Length; c++) b.Append((c > 0 ? " | " : "") + s.cell[r, c]); b.Append("\n"); } }
            }
            b.Append("\nALL HITS\n"); foreach (var h in car.hits) b.Append(F(h.t, "0.00") + " s: " + Thing(h.what, h.other) + " (" + h.what + "), speed changed by " + F(h.dv, "0.0") + " m/s, counted as " + F(h.counted, "0.0") + ", going " + F(h.speed * 3.6f, "0") + " km/h, " + (h.front ? "nose" : "side or rear") + ", went up at " + F(h.up, "0.0") + " m/s, " + F(h.high, "0.00") + " m high\n");
            return b.ToString().Replace('−', '-') + RLConsole.Text();
        }
        static string YesNo(bool v) { return v ? "on" : "off"; }
        string Csv()
        {
            var b = new StringBuilder("time s,round the lap m,from the middle m,off the ground m,speed km/h,up m/s,nose up deg,lean deg,turning deg/s,throttle,brake,steering deg,gear,revs,sideways g,along g,x,y,z,touching,hits,spring FL mm,spring FR mm,spring RL mm,spring RR mm,weight FL N,weight FR N,weight RL N,weight RR N,grip FL,grip FR,grip RL,grip RR,slip FL deg,slip FR deg,slip RL deg,slip RR deg\n");
            for (int n = 0; n < rowN; n++)
            {
                var r = log[(rowAt - rowN + n + log.Length * 2) % log.Length]; float d = Mathf.Rad2Deg;
                foreach (var q in new[] { r.t, r.s, r.lat, r.h, r.kmh, r.vy, r.pitch, r.roll, r.yawRate, r.thr, r.brk, r.steer, r.gear, r.rpm, r.gLat, r.gLong, r.pos.x, r.pos.y, r.pos.z, r.touching, r.hits, r.t0 * 1000, r.t1 * 1000, r.t2 * 1000, r.t3 * 1000, r.l0, r.l1, r.l2, r.l3, r.g0, r.g1, r.g2, r.g3, r.a0 * d, r.a1 * d, r.a2 * d }) b.Append(q.ToString("0.###", CI)).Append(',');
                b.Append((r.a3 * d).ToString("0.###", CI)).Append('\n');
            }
            return b.ToString();
        }
    }
}
