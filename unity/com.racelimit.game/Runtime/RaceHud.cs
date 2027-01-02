using UnityEngine;

namespace RaceLimit
{
    // The on-screen display: the web game's layout (HudLayout) with its fonts (Barlow, Barlow Condensed, JetBrains Mono),
    // drawn with Unity's immediate GUI. Fills a HudState from the car and the session each frame, keeps the per-lap
    // tallies (battery energy in and out, top speed), colours the map by where the battery deployed and harvested, and
    // finds the next corner. Tab: more / less. hudSize scales it (1 = as big as the web game's default).
    public class RaceHud : MonoBehaviour
    {
        public RaceSession session;
        public RaceCar car;
        public Font barlow500, barlow600, barlow700, barlowCondensed700, jetBrainsMono600;
        [Tooltip("1 = the web game's normal size (1.2 large, 1.4 extra large)")]
        [Range(0.6f, 1.6f)] public float hudSize = 1f;
        public bool full = true;

        [System.NonSerialized] public float TopInset; // (how much of the top centre the rear-view strip takes, for RaceDirector)
        readonly HudState st = new HudState();
        HudMap map; ImguiPainter painter;
        TrackInfo track;
        TrackInfo.Corner[] corners;
        float startT, cornerAt, lastErs = -1, lapDep, lapHarv, lapTop; int lapN = -1;
        int segAcc = -1, segN, segDep, segHarv;
        const int SEG = 24;

        void Start()
        {
            if (session == null) session = FindAnyObjectByType<RaceSession>();
            if (car == null) car = FindAnyObjectByType<RaceCar>();
            startT = Time.unscaledTime;
            hudSize = RaceSettings.HudScale; full = RaceSettings.FullHud;
            painter = new ImguiPainter((f) => FontFor(f)); MenuUi.Dress(GameData.Team(RaceSettings.Team));
            st.hint = RLKeys.Names(RLAction.Throttle) + " throttle, " + RLKeys.Names(RLAction.Brake) + " brake\n" + RLKeys.Names(RLAction.Left) + " " + RLKeys.Names(RLAction.Right) + " steer, " + RLKeys.Names(RLAction.GearUp) + " / " + RLKeys.Names(RLAction.GearDown) + " gears\n" + RLKeys.Names(RLAction.Boost) + " overtake, " + RLKeys.Names(RLAction.Camera) + " camera\n" + RLKeys.Names(RLAction.Reset) + " back on the track, " + RLKeys.Names(RLAction.Pause) + " pause";
        }

        bool Ready()
        {
            if (map != null) return true;
            if (session == null || car == null || session.track == null || session.track.data == null || session.track.centre == null) return false;
            track = session.track; var d = track.data; int n = d.n;
            // the map, in the web map's 200 × 200 box
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            mx = track.worldSpace ? -1 : 1; // (built circuits: x mirrored, so the map is drawn as the web game draws them)
            for (int i = 0; i < n; i += 10) { minX = Mathf.Min(minX, mx * d.x[i]); maxX = Mathf.Max(maxX, mx * d.x[i]); minZ = Mathf.Min(minZ, d.z[i]); maxZ = Mathf.Max(maxZ, d.z[i]); }
            sc = 180f / Mathf.Max(maxX - minX, maxZ - minZ); ox = 100 - (minX + maxX) / 2 * sc; oz = 100 - (minZ + maxZ) / 2 * sc;
            map = new HudMap();
            var lap = new System.Collections.Generic.List<Vector2>(); for (int i = 0; i < n; i += 12) lap.Add(M(d.x[i], d.z[i])); lap.Add(M(d.x[0], d.z[0])); map.lap = lap.ToArray();
            if (d.hasPit && d.pitX != null && d.pitX.Length > 1) { var pl = new System.Collections.Generic.List<Vector2>(); for (int i = 0; i < d.pitX.Length; i += 3) pl.Add(M(d.pitX[i], d.pitZ[i])); map.pit = pl.ToArray(); }
            int nSeg = (n + SEG - 1) / SEG; map.segs = new Vector2[nSeg][]; map.segState = new sbyte[nSeg];
            for (int s = 0; s < nSeg; s++) { var sp = new System.Collections.Generic.List<Vector2>(); for (int i = s * SEG; i <= Mathf.Min(n, (s + 1) * SEG); i += 6) { int j = i % n; sp.Add(M(d.x[j], d.z[j])); } map.segs[s] = sp.ToArray(); }
            map.start = M(d.x[0], d.z[0]); map.startAngle = Mathf.Atan2(mx * (d.x[1] - d.x[0]), -(d.z[1] - d.z[0])) * Mathf.Rad2Deg + 90;
            // corners in lap order
            var cl = new System.Collections.Generic.List<TrackInfo.Corner>(); if (d.corners != null) foreach (var c in d.corners) if (c.i >= 0 && c.i < n) cl.Add(c);
            cl.Sort((a, b) => a.i.CompareTo(b.i)); corners = cl.ToArray();
            st.session = RaceSettings.SessionName(RaceSettings.FromMenu ? RaceSettings.Session : 0) + " · " + d.name; st.circuit = d.name;
            return true;
        }
        float sc = 1, ox, oz, mx = 1;
        Vector2 M(float x, float z) { return new Vector2(ox + mx * x * sc, oz + z * sc); }

        void Update()
        {
            Update2Nav();
            if (car != null && car.input != null && car.input.info) { full = !full; RaceSettings.FullHud = full; }
            if (!Ready()) return;
            // ---- per-lap tallies ----
            if (lapN != session.lap) { lapN = session.lap; lapDep = lapHarv = 0; lapTop = 0; }
            if (lastErs >= 0) { float de = car.ers - lastErs; if (de < 0) lapDep -= de; else lapHarv += de; }
            lastErs = car.ers; lapTop = Mathf.Max(lapTop, car.kmh);
            // ---- the map: what the battery did in each piece of track, the last time through ----
            int sNow = (session.idx / SEG) % map.segs.Length;
            if (sNow != segAcc)
            {
                if (segAcc >= 0 && segN > 0 && !session.onPit) { sbyte v = (sbyte)(segDep > segN * 0.4f ? 1 : segHarv > segN * 0.4f ? 2 : 0); if (map.segState[segAcc] != v) { map.segState[segAcc] = v; map.version++; } }
                segAcc = sNow; segN = segDep = segHarv = 0;
            }
            segN++; if (car.deploying && car.deployW > 1000) segDep++; else if (car.harvesting) segHarv++;
            // ---- the next corner (a few times a second) ----
            if (corners.Length > 0 && Time.unscaledTime - cornerAt > 0.12f)
            {
                cornerAt = Time.unscaledTime; float d0 = track.dist[session.idx], bd = float.MaxValue; int best = 0;
                for (int j = 0; j < corners.Length; j++) { float dd = track.dist[corners[j].i] - d0; if (dd < -15) dd += track.length; if (dd < bd) { bd = dd; best = j; } }
                var k = corners[best];
                st.nextName = "T" + k.n + (k.name != null && !k.name.StartsWith("Turn ") && k.name.Length > 0 ? " " + k.name : "");
                st.nextDist = bd < 15 ? "now" : Mathf.RoundToInt(bd / 10f) * 10 + " m";
            }
        }

        public Font FontFor(HudFont f)
        {
            return RLFonts.For(f, f == HudFont.B500 ? barlow500 : f == HudFont.B600 ? barlow600 : f == HudFont.B700 || f == HudFont.X800 ? barlow700 : f == HudFont.BC700 ? barlowCondensed700 : jetBrainsMono600);
        }

        static string Signed(float d, int dp) { return (d >= 0 ? "+" : "−") + Mathf.Abs(d).ToString(dp == 3 ? "0.000" : dp == 2 ? "0.00" : "0.0"); }
        static string Abbrev(SurfaceKind k)
        {
            switch (k) { case SurfaceKind.Track: return "TRK"; case SurfaceKind.Line: return "LINE"; case SurfaceKind.Kerb: return "KERB"; case SurfaceKind.Apron: return "APR"; case SurfaceKind.Runoff: return "RUN"; case SurfaceKind.Escape: return "ESC"; case SurfaceKind.Street: return "ROAD"; case SurfaceKind.Grass: return "GRS"; case SurfaceKind.Gravel: return "GRV"; default: return "DIRT"; }
        }

        bool airOn, airDirty; float airShow;
        void Fill()
        {
            var s = session; var c = car;
            st.simple = !full; st.dial = RaceSettings.Dial; st.paused = s.paused;
            // timing
            st.lapLabel = s.running ? "Lap " + s.lap : "Out lap"; st.race = s.race != null; st.invalid = s.lapInvalid;
            st.cur = RaceSession.Fmt(s.running ? s.lapTime : 0); st.last = RaceSession.Fmt(s.lastLap); st.best = RaceSession.Fmt(s.bestLap);
            bool hd = s.hasDelta && s.running;
            st.delta = hd ? Signed(s.delta, 2) : ""; st.deltaCls = hd ? (s.delta < 0 ? 1 : 2) : 0;
            st.delta2 = hd ? Signed(s.delta, Mathf.Abs(s.delta) < 10 ? 3 : 1) : "–"; st.delta2Cls = st.deltaCls;
            st.pred = hd && s.bestTraceLap > 0 ? RaceSession.Fmt(s.bestTraceLap + s.delta) : RaceSession.Fmt(-1);
            for (int i = 0; i < 3; i++) { st.secTimes[i] = s.sectors[i] < 0 ? "––.–––" : s.sectors[i].ToString("0.000"); st.secCls[i] = s.sectors[i] < 0 ? 0 : s.sectorCls[i]; }
            st.progress = track.length > 0 ? track.dist[s.idx] / track.length : 0;
            // map
            st.map = map; Vector3 q = track.Unmap(c.transform.position); map.car = M(q.x, q.z);
            map.others = s.race != null ? s.race.MapDots(map.otherPos, map.otherCol, (w) => { Vector3 u = track.Unmap(w); return M(u.x, u.z); }) : 0;
            // message
            st.message = Time.unscaledTime < s.messageUntil ? s.message : null;
            st.messageCls = st.message == null ? 0 : st.message.Contains("deleted") ? 2 : st.message.StartsWith("Best") ? 1 : 0;
            // battery
            float soc = c.batteryJ > 0 ? c.ers / c.batteryJ : 0; st.soc = soc; st.battPct = Mathf.RoundToInt(soc * 100) + "%";
            st.mode = c.overtake ? "Overtake" : c.clipping ? "Clipping" : c.deploying && c.deployW > 1000 ? "Deploy" : c.harvesting && c.harvestW_now > 1000 ? "Harvest" : "Hold";
            st.modeKw = st.mode == "Deploy" || st.mode == "Overtake" ? "+" + Mathf.RoundToInt(c.deployW / 1000) + " kW" : st.mode == "Harvest" || st.mode == "Clipping" ? "−" + Mathf.RoundToInt(c.harvestW_now / 1000) + " kW" : "";
            // (the tow, shown once it's worth something and until it's gone: it doesn't come and go at the edge of it)
            airOn = c.kmh > 100 && Mathf.Max(c.tow, c.dirtyAir) > (airOn ? 0.06f : 0.18f); airShow = Mathf.MoveTowards(airShow, airOn ? 1 : 0, Time.unscaledDeltaTime * 4f);
            bool turning = Mathf.Abs(c.lateralG) > (airDirty ? 1.0f : 1.7f); if (c.dirtyAir < 0.04f) airDirty = false; else if (turning) airDirty = true; else if (c.tow > 0.1f) airDirty = false;
            st.air = airShow; st.airDirty = airDirty; st.airLevel = airDirty ? c.dirtyAir : c.tow;
            st.barCls = c.overtake || c.deploying ? 1 : c.harvesting ? 2 : 0;
            st.lapEnergy = "This lap: " + (lapDep / 1e6f).ToString("0.0") + " out, " + (lapHarv / 1e6f).ToString("0.0") + " MJ in"; st.hasBattery = GameData.Era(s.era).battery;
            st.overtake = c.overtake ? "ON" : c.pitLimiter ? "–" : soc > 0.08f ? "Ready" : "Low battery"; st.overtakeCls = c.overtake ? 2 : soc > 0.08f && !c.pitLimiter ? 1 : 0;
            // tyres: what each one is on (FL FR / RL RR)
            int off = 0;
            for (int k = 0; k < 4; k++)
            {
                var sf = c.wheelSurface[k]; bool o = RLSurface.OffTrack(sf); if (o) off++;
                st.tyres[k] = c.wheelsDown == 0 ? "–" : Abbrev(sf); st.tyreCls[k] = c.wheelsDown == 0 ? 0 : o ? 2 : 1;
            }
            string cn = RaceCar.CompoundNames[Mathf.Clamp(c.compound, 0, 4)];
            st.compLetter = cn.Substring(0, 1); st.compName = c.compound == 3 ? "Inter" : cn; st.compound = c.compound; st.wear = c.wear;
            { var wx = s.weather; st.weather = wx != null && wx.on; if (st.weather) { st.wxRoad = RLWeather.Road(wx.meanLine); st.wxNext = wx.Forecast(); st.wxWater = wx.meanLine; st.wxRain = wx.meanRain; st.wxSoon = wx.rainIn > 0 && wx.rainIn < 300f; } }
            st.tyreSub = off == 4 ? "All four off the track" : off > 0 ? off + " off the track" : c.wear > 0.75f ? "Worn out: pit soon" : Mathf.RoundToInt(c.wear * 100) + "% worn";
            st.tyreHeat = c.tyres.mode > 0; if (st.tyreHeat) { for (int k = 0; k < 4; k++) st.tyreState[k] = c.tyres.State(k, c.compound); }
            // gear, speed, revs, pedals
            st.rpm = c.rpm; st.throttle = c.throttle; st.brake = c.brake;
            st.gear = c.reverse ? "R" : c.kmh < 1.8f && c.throttle < 0.05f && !s.running ? "N" : c.gear.ToString();
            st.speed = Mathf.RoundToInt(c.kmh).ToString(); st.rpmText = (Mathf.Round(c.rpm * c.rpmShown / 100) * 100).ToString("#,0");
            // aero, pit lane, aids
            st.straightMode = c.straightMode; st.onPit = s.onPit; st.pitLimiter = c.pitLimiter;
            st.abs = !c.abs ? 2 : c.absActive || c.lockFront || c.lockRear ? 1 : 0;
            st.tc = !c.tractionControl ? 2 : c.tcActive || c.wheelspin ? 1 : 0;
            st.sc = !c.stabilityHelp ? 2 : c.stabilityActive ? 1 : 0;
            st.gearMode = c.autoGears ? "AUTO" : "MANUAL";
            st.bias = (c.brakeBias * 100).ToString("0.0") + "%"; st.top = lapTop > 1 ? Mathf.RoundToInt(lapTop) + " km/h" : "–";
            // the keys, for the first 14 seconds
            float age = Time.unscaledTime - startT; st.hintAlpha = Mathf.Clamp01(15f - age);
        }

        void OnGUI()
        {
            if (!Ready()) return; if (RLBroadcast.On && !session.paused) { st.topInset = TopInset = 0; return; } // (television pictures: no dials)
            float scale = hudSize * MenuUi.ScreenScale(); painter.scale = scale;
            float W = Screen.width / scale, H = Screen.height / scale;
            if (Event.current.type == EventType.Repaint)
            {
                Fill(); st.paused = false; painter.Opacity = 1;
                // the rear-view strip (Settings → Mirrors: Car and screen)
                var rear = RLMirrors.Current != null ? RLMirrors.Current.Strip : null; st.topInset = 0;
                if (rear != null && !session.paused && !(session.race != null && session.race.ShowingResults))
                {
                    float mw = Mathf.Min(480, W - 580), mh = mw * rear.height / rear.width; st.topInset = mh + 10; var mr = new Rect(W / 2 - mw / 2, 18, mw, mh);
                    painter.Fill(new Rect(mr.x - 3, mr.y - 3, mw + 6, mh + 6), HudLayout.Ink, 0);
                    GUI.DrawTextureWithTexCoords(painter.ToScreen(mr), rear, new Rect(1, 0, -1, 1), false); // (left for right, as in a mirror)
                }
                TopInset = st.topInset;
                if (!session.paused && !(session.race != null && session.race.ShowingResults)) HudLayout.Draw(painter, st, W, H);
            }
            if (session.paused) PauseMenu(W, H);
        }

        // Esc: carry on, start again, change a few settings, or back to the main menu. Arrows / d-pad move, Enter / A chooses.
        void PauseMenu(float W, float H)
        {
            painter.Opacity = 1; var p = painter;
            const float x = 48, w = 440; MenuUi.RowH = 44; float y = 128;
            if (Event.current.type == EventType.Repaint)
            {
                p.Fill(new Rect(0, 0, W, H), new Color(0.02f, 0.025f, 0.04f, 0.35f), 0); p.Shade(new Rect(0, 0, W * 0.6f, H), new Color(0, 0, 0, 0.75f), 0);
                MenuUi.Bar(p, W, x, "Paused", GameData.Team(RaceSettings.Team), GameData.Era(RaceSettings.Era).label);
                p.Text(new Rect(x, 64, w, 24), session.track != null && session.track.data != null ? session.track.data.name + ", " + RaceSettings.SessionName(session.timeTrial ? 2 : RaceSettings.FromMenu ? RaceSettings.Session : 0).ToLower() : "", HudFont.B500, 15, MenuUi.Soft, TextAnchor.MiddleLeft);
            }
            if (MenuUi.Item(p, x, y, w, 48, "Carry on")) session.TogglePause(); y += 54;
            if (MenuUi.Item(p, x, y, w, 48, "Start again")) session.Restart(); y += 54;
            if (RaceSettings.MenuAvailable) { if (MenuUi.Item(p, x, y, w, 48, "Main menu")) session.ToMenu(); y += 54; }
            // (brings it out now: a crash at the back. Only while it can: racing, no flags out, not on the last lap)
            if (session.race != null && session.race.logic != null && session.race.logic.CanCallSafetyCar()) { if (MenuUi.Item(p, x, y, w, 48, "Bring out the safety car")) { session.race.logic.CallSafetyCar(); session.TogglePause(); } y += 54; }
            if (session.race != null && session.race.logic != null && session.race.logic.CanCallRed()) { if (MenuUi.Item(p, x, y, w, 48, "Show the red flag")) { session.race.logic.CallRed(); session.TogglePause(); } y += 54; }
            y += 18; p.Fill(new Rect(x, y, w, (RaceSettings.DebugPage > 0 ? 6 : 5) * MenuUi.RowH), MenuUi.Panel, 0);
            int c = MenuUi.Row(p, x, y, w, "Assists", new[] { "Lots", "Some", "None" }, RaceSettings.Assists); if (c >= 0) { RaceSettings.Assists = c; RaceSettings.Apply(car); } y += MenuUi.RowH;
            c = MenuUi.Row(p, x, y, w, "Speedometer", HudLayout.DialNames, RaceSettings.Dial); if (c >= 0) RaceSettings.Dial = c; y += MenuUi.RowH;
            c = MenuUi.Row(p, x, y, w, "Mirrors", RaceSettings.MirrorShort, RaceSettings.Mirrors); if (c >= 0) RaceSettings.Mirrors = c; y += MenuUi.RowH;
            c = MenuUi.Row(p, x, y, w, "Music", new[] { "Off", "Quiet", "Medium", "Loud" }, RaceSettings.MusicVolume == 0 ? 0 : RaceSettings.MusicVolume <= 4 ? 1 : RaceSettings.MusicVolume <= 7 ? 2 : 3); if (c >= 0) RaceSettings.MusicVolume = c == 0 ? 0 : c == 1 ? 4 : c == 2 ? 7 : 10; y += MenuUi.RowH;
            c = MenuUi.Row(p, x, y, w, "Debug info", RaceSettings.DebugNames, RaceSettings.DebugPage); if (c >= 0) RaceSettings.DebugPage = c; y += MenuUi.RowH;
            if (RaceSettings.DebugPage > 0) { c = MenuUi.Row(p, x, y, w, "Debug lines", RaceSettings.DebugLineNames, RaceSettings.DebugLines); if (c >= 0) RaceSettings.DebugLines = c; y += MenuUi.RowH; }
            // (the speedometer as it will look)
            if (Event.current.type == EventType.Repaint) HudLayout.Speedometer(p, st, W - 24, H - 24, Mathf.Clamp(RaceSettings.Dial, 0, 3));
            MenuUi.Hints(p, W, H, x, "", true);
            painter.EndNav();
        }

        void Update2Nav()
        {
            if (session == null || !session.paused || painter == null) return;
            int dx, dy; bool submit, back; RLKeys.Nav(out dx, out dy, out submit, out back);
            painter.Navigate(dx, dy, submit);
        }
    }
}
