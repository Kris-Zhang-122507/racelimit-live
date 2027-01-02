using UnityEngine;

namespace RaceLimit
{
    // A practice session: start on the grid, laps timed from the line (three sectors, best lap kept between runs),
    // a lap deleted for running wide (all four wheels off), the pit limiter (80 km/h between the lines), R to go
    // back on track, Esc to pause, brake bias on [ ].
    public class RaceSession : MonoBehaviour
    {
        public TrackInfo track;
        public RaceCar car;
        public CarInput input;

        [Header("Timing (read only)")]
        public int lap = 0;
        public float lapTime, lastLap = -1, bestLap = -1;
        public float[] sectors = { -1, -1, -1 }, bestSectors = { -1, -1, -1 };
        public int[] sectorCls = new int[3];      // how each sector this lap went: 1 best yet (purple), 3 slower (yellow), 4 lap deleted
        public bool onPit;                        // in the pit lane
        public bool hasDelta; public float delta; // against the best lap this session, where it was at this point
        public bool lapInvalid, running, paused;
        public int idx;
        public string message; public float messageUntil;

        float lapStart, secStart, offT, lastAlong, airT, escDist, escSlow, escGone; // (esc…: how far along an escape road, the slowest on it, how long since it was left)
        float[] curTrace, bestTrace; // lap time at each metre of the lap: this lap, the best one
        int sector;
        [System.NonSerialized] public float bestTraceLap; // the lap the delta is against
        public bool timeTrial; public int era = 2026;
        [System.NonSerialized] public RLWeather weather; // (always there; weather.on is false on a dry day)
        void MakeWeather(string slug)
        {
            var d = track.data; var x = new float[track.N]; var z = new float[track.N]; for (int i = 0; i < track.N; i++) { x[i] = track.centre[i].x; z[i] = track.centre[i].z; }
            float lap = 0; if (d != null && d.vline != null && d.vline.Length == track.N) for (int i = 0; i < track.N; i++) lap += track.length / track.N / Mathf.Max(10f, d.vline[i]); else lap = track.length / 58f;
            bool race_ = RaceSettings.Session == 3 && RaceSettings.FromMenu; var f = GameData.Circuit(slug); float secs = race_ ? RaceSettings.LapsFor(RaceSettings.RaceLaps, f != null ? f.raceLaps : 20) * lap * 1.15f + (RaceSettings.FormationLap ? track.length / 38f + 40f : 15f) : 900f;
            weather = new RLWeather(x, z, track.length, timeTrial ? RLWeather.DRY : RaceSettings.Weather, GameData.RainChance(slug), secs, new System.Random(System.Environment.TickCount)); weather.Roofs(RLWetRoad.Roof(track));
        }
        void FixedUpdate()
        {
            if (weather == null || !weather.on || car == null || paused) return; weather.Step(Time.fixedDeltaTime * (race != null && race.logic != null ? race.logic.WaitSpeed : 1f), race != null ? RaceSettings.GridSize == 0 ? 10 : 20 : 4);
            var l = track.data.line; float off = track.Lateral(car.transform.position, idx); car.water = onPit ? weather.WaterAt(track.dist[idx], 9f) : weather.WaterAt(track.dist[idx], off - (l != null && l.Length == track.N ? l[idx] : 0)); if (!onPit && RLWeatherSky.Current != null) { car.standing = RLWeatherSky.Current.Pool(car.transform.position, track.dist[idx] / track.length, car.water); } else car.standing = 0;
        }
        string BestKey { get { return RaceSettings.BestKey(track && track.data != null ? track.data.slug : "track", era, timeTrial); } }
        bool moved; // (the grid music plays until the car first moves off)
        [System.NonSerialized] public RaceDirector race; // (a race: the grid, the other cars, the order and the penalties)
        bool offCounted;

        void Start()
        {
            if (track == null) track = FindAnyObjectByType<TrackInfo>();
            if (car == null) car = FindAnyObjectByType<RaceCar>();
            if (input == null) input = FindAnyObjectByType<CarInput>();
            if (!track.Load()) { enabled = false; return; }
            curTrace = new float[track.N]; for (int i = 0; i < curTrace.Length; i++) curTrace[i] = -1;
            RaceSettings.Apply(car);
            var garage = car.GetComponent<CarGarage>(); era = garage != null && garage.era != 0 ? garage.era : 2026;
            // the engine, heard live (made from the revs and the throttle as it plays)
            { var snd = car.GetComponent<RLEngineSound>(); if (snd == null) snd = car.gameObject.AddComponent<RLEngineSound>(); snd.Setup(car, era); }
            timeTrial = RaceSettings.Session == 2; hotLap = RaceSettings.Session == 1 || timeTrial;
            bestLap = PlayerPrefs.GetFloat(BestKey, -1);
            var core = RLCore.Get(); core.ApplyGraphics();
            RLDayNight.Apply(track.data != null ? track.data.slug : "", RaceSettings.TimeOfDay);
            // the look: high-detail ground, sky and haze, and the picture (Settings → Graphics)
            { string slug = track.data != null ? track.data.slug : ""; bool night = RLDayNight.IsNight(slug, RaceSettings.TimeOfDay);
              int up = RLLook.UpgradeGround(track.model, slug, night); RLLook.Facades(track.model, night); RLLook.Water(track.model, night); RLLook.Atmosphere(slug, night); RLLook.Picture(Camera.main); RLLook.Gloss(car.transform); RLLook.CarDetail(car.transform, car, null);
              // the mirrors, showing what's behind (Settings → Mirrors)
              if (car.GetComponent<RLMirrors>() == null) car.gameObject.AddComponent<RLMirrors>().Setup(FindAnyObjectByType<ChaseCamera>());
              // the trees (grown here, from the circuit's list) and, on Medium and High, grass by the track
              RLTrees.Build(track, RLLook.IsSandy(slug)); RLGrass.Build(track, RLLook.IsSandy(slug)); RLSkids.Build(track); RLFx.Build(this, track, RLLook.IsSandy(slug), night); RLFoam.Build(track); MakeWeather(slug); RLWeatherSky.Build(weather, track, car, slug, night); gameObject.AddComponent<RLDebug>().Setup(this); RLStart.Build(track, night); RLPanels.Build(this, track, night); RLMarshals.Build(this, track, night); { var sky = RLSky.For(slug, night); RLLights.Build(track, night, weather.on ? 1.7f : sky != null ? sky.sun : 0); }
              if (up > 0) Debug.Log("RaceLimit: " + up + " ground pieces in the high-detail look"); }
            if (RaceSettings.Session == 3 && RaceSettings.FromMenu)
            {
                // a race: the director puts everyone on the grid and runs the lights
                race = gameObject.AddComponent<RaceDirector>(); race.Setup(this);
                core.Music(MusicMood.Grid);
            }
            else if (hotLap)
            {
                // hot laps and time trials: rolling, 350 m before the line at 200 km/h
                car.Teleport(track.PoseAt(-350, 0, 0.45f));
                car.body.linearVelocity = car.transform.forward * (200f / 3.6f); car.gear = 5;
                Say(timeTrial ? "Time trial — full battery every lap, your best is saved for this car" : "Hot lap — the clock starts at the line", 3.5f);
                core.Music(MusicMood.None); moved = true; car.tyres.New(94f); // (warm already: it's a flying lap)
            }
            else
            {
                // on the grid: 40 m behind the line, left of the middle
                car.Teleport(track.PoseAt(-40, track.data.half * 0.4f, 0.45f));
                Say("The clock starts at the line", 3);
                core.Music(MusicMood.Grid);
            }
            if (race == null && weather.on) { int best = RLWeather.Best(weather.meanLine); if (best > 2) car.FitTyres(best); }
            idx = track.Nearest(car.transform.position);
            lastAlong = track.Along(car.transform.position, idx);
            var cam = FindAnyObjectByType<ChaseCamera>(); if (cam != null) cam.eyeZ = track.data.carEyeZ;
        }

        public void Say(string text, float secs) { message = text; messageUntil = Time.unscaledTime + secs; }
        // back to the start of the race's timing (after the formation lap, which crossed the line once): no laps yet
        public void ResetForRace()
        {
            lap = 0; running = false; lapInvalid = false; hasDelta = false; sector = 0; sectors = new float[] { -1, -1, -1 }; sectorCls = new int[3];
            for (int i = 0; i < curTrace.Length; i++) curTrace[i] = -1;
            idx = track.Nearest(car.transform.position); lastAlong = track.Along(car.transform.position, idx);
        }
        // the car has been put somewhere else: carry on from there, on the same lap
        public void MovedCar() { idx = track.Nearest(car.transform.position); lastAlong = track.Along(car.transform.position, idx); }
        // put on a lap, so that the car is as far into the race as those round it (a red flag: put in the line, or a lap given back)
        public void OnLap(float raceS) { lap = Mathf.Max(1, Mathf.RoundToInt((raceS - lastAlong) / track.length) + 1); running = true; lapInvalid = true; lapStart = secStart = Time.time; sector = 2; }
        [System.NonSerialized] public float pitAt; // (how far along the pit lane, m)
        bool hotLap;

        public void TogglePause()
        {
            paused = !paused; Time.timeScale = paused ? 0 : 1; AudioListener.pause = paused;
            if (input != null) input.locked = paused;
            RLCore.Get().Music(paused ? MusicMood.Pause : moved ? MusicMood.None : MusicMood.Grid);
        }
        public void Restart() { Time.timeScale = 1; AudioListener.pause = false; UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex >= 0 ? UnityEngine.SceneManagement.SceneManager.GetActiveScene().name : gameObject.scene.name); }
        public void ToMenu() { Time.timeScale = 1; AudioListener.pause = false; RLCore.Get().Music(MusicMood.None); if (RaceSettings.MenuAvailable) UnityEngine.SceneManagement.SceneManager.LoadScene(RaceSettings.MenuScene); }

        void Update()
        {
            if (input == null || car == null) return;
            if (input.pause) TogglePause();
            if (paused) return;
            if (!moved && car.kmh > 8) { moved = true; RLCore.Get().Music(MusicMood.None); }
            if (input.reset) { int i = track.Nearest(car.transform.position, idx); car.Teleport(track.PoseAt(i, 0, 0.45f)); Say("Back on track", 1.2f); lapInvalid = running; }
            if ((input.biasUp || input.biasDown) && !RLTeamRadio.Open) { car.brakeBias = Mathf.Round(Mathf.Clamp(car.brakeBias + (input.biasUp ? 0.005f : -0.005f), 0.5f, 0.7f) * 1000f) / 1000f; Say("Brake bias " + (car.brakeBias * 100).ToString("0.0") + "% front", 1.1f); }

            Vector3 p = car.transform.position;
            idx = track.Nearest(p, idx);
            // fallen through or off the world, or stuck with no wheels on anything: back on track
            float below = track.centre[idx].y - p.y;
            if (below > 4f || (car.wheelsDown == 0 && car.kmh < 5 && (airT += Time.deltaTime) > 2f)) { airT = 0; int i = idx; car.Teleport(track.PoseAt(i, 0, 0.45f)); Say("Back on track", 1.2f); lapInvalid = running; return; }
            if (car.wheelsDown > 0) airT = 0;
            float along = track.Along(p, idx), L = track.length;
            // crossing the line forwards: a lap done (or the first one starting)
            if (lastAlong > L * 0.9f && along < L * 0.1f)
            {
                float now = Time.time;
                if (running)
                {
                    float t = now - lapStart; sectors[2] = now - secStart;
                    lastLap = t;
                    // (the delta is against the best lap driven in this session)
                    bool sessionBest = !lapInvalid && (bestTrace == null || t < bestTraceLap);
                    if (sessionBest) { bestTraceLap = t; bestTrace = (float[])curTrace.Clone(); float lastT = 0; for (int i = 0; i < bestTrace.Length; i++) { if (bestTrace[i] < 0) bestTrace[i] = lastT; else lastT = bestTrace[i]; } }
                    if (!lapInvalid && (bestLap < 0 || t < bestLap)) { bool first = bestLap < 0; bestLap = t; PlayerPrefs.SetFloat(BestKey, t); PlayerPrefs.Save(); Say((timeTrial ? "New time trial best " : "Best lap ") + Fmt(t), 3); if (!first) RLCore.Get().Sting("pole position"); }
                    else if (race == null) Say(lapInvalid ? "Lap deleted: track limits" : "Lap " + Fmt(t), 2.5f);
                    for (int s = 0; s < 3; s++) if (!lapInvalid && sectors[s] > 0 && (bestSectors[s] < 0 || sectors[s] < bestSectors[s])) bestSectors[s] = sectors[s];
                }
                else if (race == null) Say("Timed lap", 1.4f);
                if (timeTrial) car.ers = car.batteryJ; // (every time-trial lap starts with a full battery)
                running = true; lap++; lapStart = secStart = now; sector = 0; lapInvalid = false; sectors = new float[] { -1, -1, -1 }; sectorCls = new int[3];
                for (int i = 0; i < curTrace.Length; i++) curTrace[i] = -1;
            }
            if (running)
            {
                lapTime = Time.time - lapStart;
                int sNow = Mathf.Clamp((int)(along / (L / 3f)), 0, 2);
                if (sNow == sector + 1) { float st = Time.time - secStart; sectors[sector] = st; sectorCls[sector] = lapInvalid ? 4 : bestSectors[sector] < 0 || st < bestSectors[sector] ? 1 : 3; secStart = Time.time; sector = sNow; }
                if (curTrace[idx] < 0) curTrace[idx] = lapTime;
                hasDelta = bestTrace != null; if (hasDelta) delta = lapTime - bestTrace[idx];
            }
            if (!running) hasDelta = false;
            lastAlong = along;
            // the pit limiter, between the lines
            // (in the pit lane: between its walls, measured from the lane's own middle — the working lane by the garages too)
            float pd; bool inLane = track.InPitLane(p, out pd); pitAt = pd;
            if (inLane && Mathf.Abs(track.Lateral(p, idx)) < track.data.half - 0.3f) inLane = false; // (still on the track where the lane leaves or joins it)
            if (inLane && !onPit && !car.pitLimiter) Say("Pit lane", 1.2f);
            onPit = inLane;
            // track limits: all four wheels on grass or gravel for a moment
            // (not in the pit lane: its apron and the garages' forecourt aren't the track, but they aren't off it either)
            // (an escape road counts as well; and going through one flat out, instead of slowing down and going round the blocks, costs 5 seconds)
            bool esc = !inLane && track.OnEscape(p, idx);
            if (esc) { if (escDist <= 0) escSlow = 999f; escDist += car.kmh / 3.6f * Time.deltaTime; escSlow = Mathf.Min(escSlow, car.kmh); escGone = 0; }
            else if (escDist > 0 && (escGone += Time.deltaTime) > 0.4f) { if (race != null && escDist > 45f && escSlow > 110f) race.CutChicane(); escDist = 0; }
            if ((car.offTrack || esc) && car.kmh > 30 && !inLane && !NearPit(p)) { offT += Time.deltaTime; if (offT > 0.25f && race != null && !offCounted) { offCounted = true; race.TrackLimits(); if (running) lapInvalid = true; } else if (offT > 0.25f && race == null && running && !lapInvalid) { lapInvalid = true; Say("Track limits: lap deleted", 2.2f); } } else { offT = 0; offCounted = false; }
            bool lim = inLane && pd >= track.data.pitLimitFrom && pd <= track.data.pitLimitTo;
            if (lim != car.pitLimiter)
            {
                car.pitLimiter = lim;
                if (lim) Say(car.kmh > 82 ? "Pit limiter on. You came in at " + Mathf.RoundToInt(car.kmh) + " km/h!" : "Pit limiter on: 80 km/h", 2.2f);
                else Say("Limiter off", 1.4f);
            }
            PitStop(p);
            if (weather != null && weather.on && Time.time > adviseAt) { adviseAt = Time.time + 1f; Advise(); }
        }
        // the pit wall on the weather: rain coming, and when other tyres would be quicker (said once each time)
        float adviseAt = 12f, wrongFor; bool saidRain; int saidBest = -1;
        void Advise()
        {
            if (race != null && race.radio != null) return; // (your engineer tells you)
            if (inStop || race != null && race.logic != null && (race.logic.control == RaceLogic.Control.Waiting || race.logic.control == RaceLogic.Control.Red) || race != null && race.phase != RaceDirector.Phase.Racing || Time.unscaledTime < messageUntil) return; var w = weather;
            if (w.rainIn > 30f && w.rainIn < 270f) { if (!saidRain) { saidRain = true; Say("Rain on its way: about " + Mathf.Max(1, Mathf.RoundToInt(w.rainIn / 60f)) + " min", 4f); return; } } else if (w.rainIn < 0) saidRain = false;
            float now = (w.ahead[0] + w.ahead[2] + w.ahead[4]) / 3f; int best = RLWeather.Best(now); bool wrong = (best > 2 || car.compound > 2) && best != car.compound && !(best < 3 && car.compound < 3) && RLWeather.Grip(best, now) - RLWeather.Grip(car.compound, now) > 0.045f;
            wrongFor = wrong ? wrongFor + 1f : 0; if (!wrong) { if (best == car.compound) saidBest = -1; return; }
            if (wrongFor > 4f && saidBest != best) { saidBest = best; Say(best == 3 ? "It's an intermediate road now: pit for them when you can" : best == 4 ? "Too wet for these: pit for full wets" : "Dry enough for slicks: pit when you can", 4.5f); }
        }

        // ---- the pit stop: stop in your team's box (the painted rectangle in front of your garage) and the crew fit a
        // new set of tyres. While they work: 1 to 5 (or left / right) picks soft, medium, hard, intermediate or wet. ----
        [System.NonSerialized] public bool inStop; [System.NonSerialized] public float stopTime;
        float stopT, stopDur; int nextCompound; bool stopDone; bool boxHinted, newNose;
        public Vector3 MyBox(out bool has)
        {
            has = track.boxes != null && track.boxes.Length > 0;
            if (!has) return Vector3.zero;
            int t = Mathf.Clamp(GameData.TeamIndex(RaceSettings.Team), 0, track.boxes.Length - 1);
            return track.boxes[t];
        }
        string Pick(int k, string n) { return (nextCompound == k ? "[" + n.ToUpper() + "]" : n) + "  "; }
        void PitStop(Vector3 p)
        {
            bool has; Vector3 box = MyBox(out has); if (!has) return; if (!inStop && race != null && race.logic != null && (race.logic.control == RaceLogic.Control.Red || race.logic.control == RaceLogic.Control.Waiting || race.logic.resuming)) return; // (a red flag: in the line, not at the garage)
            Vector3 d = p - box; d.y = 0; float dist = d.magnitude;
            if ((onPit || dist < 25f) && !inStop && !stopDone && dist < 40f && !boxHinted) { boxHinted = true; Say("Your box: on the " + (Vector3.Dot(box - p, car.transform.right) > 0 ? "right" : "left") + ", in front of your garage", 2.5f); }
            if (!inStop && !stopDone && dist < 3.4f && car.kmh < 6f && Mathf.Abs(p.y - box.y) < 2f) // (the box is in the working lane, beside the fast lane)
            {
                inStop = true; stopT = 0; stopDur = 2.1f + Random.value * 0.9f; nextCompound = car.compound; if (weather != null && weather.on) { float soon = 0; for (int i = 0; i < 6; i++) soon += weather.ahead[i] / 6f; int b = RLWeather.Best(soon); nextCompound = b > 2 ? b : nextCompound > 2 ? 1 : nextCompound; } // (what the team would fit, until you choose)
                if (race != null && race.radio != null && race.radio.NextTyre >= 0) nextCompound = race.radio.NextTyre; // (what you told them, or what they told you)
                newNose = car.wingDamage > 0.05f || car.damage > 0.15f; if (newNose) stopDur += 5f; // (a new nose and the bodywork patched up)
                car.body.linearVelocity = Vector3.zero; car.body.angularVelocity = Vector3.zero; car.body.isKinematic = true;
                if (input != null) input.locked = true;
            }
            if (inStop)
            {
                stopT += Time.deltaTime;
                int dx, dy; bool sub, back; RLKeys.Nav(out dx, out dy, out sub, out back);
                if (RLKeys.KeyDown(KeyCode.Alpha1)) nextCompound = 0; else if (RLKeys.KeyDown(KeyCode.Alpha2)) nextCompound = 1; else if (RLKeys.KeyDown(KeyCode.Alpha3)) nextCompound = 2; else if (RLKeys.KeyDown(KeyCode.Alpha4)) nextCompound = 3; else if (RLKeys.KeyDown(KeyCode.Alpha5)) nextCompound = 4;
                else if (dx != 0) nextCompound = Mathf.Clamp(nextCompound + dx, 0, 4);
                Say("Pit stop, " + (stopDur - stopT).ToString("0.0") + " s" + (newNose ? ", new nose" : "") + ". Tyres: " + Pick(0, "soft") + Pick(1, "medium") + Pick(2, "hard") + Pick(3, "inter") + Pick(4, "wet") + " (1 to 5)", 0.3f);
                if (stopT >= stopDur)
                {
                    inStop = false; stopDone = true; stopTime = stopDur;
                    car.FitTyres(nextCompound); if (newNose) car.Repair(); car.body.isKinematic = false;
                    if (input != null && (race == null || race.phase == RaceDirector.Phase.Racing)) input.locked = false;
                    Say("Stop " + stopDur.ToString("0.0") + " s, new " + RaceCar.CompoundNames[nextCompound].ToLower() + "s: go!", 2.4f);
                }
            }
            if (stopDone && dist > 12f) stopDone = false;
            if (dist > 60f) boxHinted = false;
        }

        // beside the pit lane (within 14 m of its middle), anywhere along it
        bool NearPit(Vector3 p)
        {
            var d = track.data; if (d == null || !d.hasPit || track.pit == null) return false;
            float best = float.MaxValue;
            for (int i = 0; i < track.pit.Length; i += 4) { float q = (track.pit[i] - p).sqrMagnitude; if (q < best) best = q; }
            return best < 14f * 14f;
        }

        public static string Fmt(float t)
        {
            if (t < 0) return "–:––.–––";
            int m = (int)(t / 60); float s = t - m * 60;
            return m + ":" + s.ToString("00.000");
        }
    }
}
