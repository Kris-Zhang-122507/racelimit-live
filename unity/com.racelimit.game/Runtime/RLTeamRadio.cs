using UnityEngine;
using System.Collections.Generic;

namespace RaceLimit
{
    // The team radio in the game: tells TeamRadio what's happening to your car, plays what's said from the recorded
    // voices, listens for your keys (or your voice) and shows it all on the screen.
    //
    // The voices are in Resources/RL_Radio: one sound file for each, with everything that person can say in it, and a list
    // of where each piece is. They were made beforehand (scripts/unity/radio); nothing is made up or sent anywhere while you play.
    public class RLTeamRadio : MonoBehaviour
    {
        public static RLTeamRadio Current; public static bool Open { get { return Current != null && Current.menu != null; } } // (the list is on screen: the number keys belong to it)
        public TeamRadio radio; public float hit;
        RaceSession session; RaceDirector director; RaceHud hud; ImguiPainter painter; TeamInfo team; AudioSource voice, bed; AudioClip click;

        class Voice { public AudioClip clip; public readonly Dictionary<string, Vector2> at = new Dictionary<string, Vector2>(); }
        readonly Dictionary<string, Voice> voices = new Dictionary<string, Voice>();
        Voice Load(string name)
        {
            Voice v; if (voices.TryGetValue(name, out v)) return v; v = new Voice { clip = Resources.Load<AudioClip>("RL_Radio/" + name) }; var list = Resources.Load<TextAsset>("RL_Radio/" + name + "_list"); var ci = System.Globalization.CultureInfo.InvariantCulture;
            if (v.clip != null && list != null) foreach (var raw in list.text.Split('\n')) { var q = raw.Trim().Split(new[] { ' ' }, 3); if (q.Length == 3) v.at[q[2]] = new Vector2(float.Parse(q[0], ci), float.Parse(q[1], ci)); }
            if (v.at.Count == 0) v.clip = null; voices[name] = v; return v;
        }

        public static RLTeamRadio Build(RaceDirector d, RaceSession s)
        {
            if (RaceSettings.Radio == 0) return null; var script = Resources.Load<TextAsset>("RL_Radio/lines"); if (script == null) { Debug.LogWarning("RaceLimit: the radio's words (RL_Radio/lines) are missing"); return null; }
            var r = d.gameObject.AddComponent<RLTeamRadio>(); Current = r; r.session = s; r.director = d; r.team = GameData.Team(RaceSettings.Team); int k = RaceSettings.Engineer;
            var eng = k < 2 ? Engineer.For(GameData.TeamIndex(RaceSettings.Team), k) : Engineer.All[Mathf.Clamp(k - 2, 0, Engineer.All.Length - 1)];
            r.radio = new TeamRadio(d.logic, eng, new RadioScript(script.text), new System.Random(System.Environment.TickCount)) { driver = RaceSettings.DriverName, talk = RaceSettings.RadioTalk, language = RaceSettings.RadioLanguage }; r.radio.play = r.Play; r.radio.cut = r.Cut;
            r.voice = r.Source(1f); r.bed = r.Source(0f); r.bed.loop = true; r.bed.clip = Hiss(); r.bed.Play(); r.click = Click(); if (RaceSettings.RadioMic) RLMic.Listen(r); return r;
        }
        AudioSource Source(float v) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; a.priority = 1; a.volume = v; return a; }
        // the hiss under a voice, and the blip as the button is pressed
        static AudioClip Hiss() { const int n = 24000; var d = new float[n]; var g = new System.Random(3); float a = 0, b = 0; for (int i = 0; i < n; i++) { float w = (float)g.NextDouble() * 2 - 1; a += (w - a) * 0.5f; b += (a - b) * 0.07f; d[i] = (a - b) * 0.5f; } for (int i = 0; i < 1200; i++) { float k = i / 1200f; d[n - 1200 + i] = d[n - 1200 + i] * (1 - k) + d[i] * 0f; d[i] *= k; } var c = AudioClip.Create("Radio hiss", n, 1, 24000, false); c.SetData(d, 0); return c; }
        static AudioClip Click() { const int n = 1400; var d = new float[n]; for (int i = 0; i < n; i++) { float t = i / 24000f; d[i] = Mathf.Sin(2 * Mathf.PI * 1250f * t) * Mathf.Exp(-t * 75f) * 0.35f; } var c = AudioClip.Create("Radio click", n, 1, 24000, false); c.SetData(d, 0); return c; }
        void OnDestroy() { if (Current == this) Current = null; RLMic.Stop(); RLEngineSound.Duck = 1f; }

        // ---- playing a message: its pieces one after another ----
        TeamRadio.Msg shown; float openedAt = -99, closeAt = -99; readonly List<Vector2> parts = new List<Vector2>(); int part = -1; readonly float[] wave = new float[16]; float waveAt, loud; readonly float[] buf = new float[256]; bool speaking;
        float Play(TeamRadio.Msg m)
        {
            Cut(); bool words = RaceSettings.Radio == 1 || m.driver && !RaceSettings.DriverVoice, tv = m.by != radio.eng; string name = m.driver ? (RaceSettings.DriverVoiceKind == 1) != tv ? "driverb" : "drivera" : m.by.voice; var v = words ? null : Load(name);
            if (v != null && v.clip == null && name.EndsWith("b")) v = Load(name.Substring(0, name.Length - 1) + "a"); parts.Clear(); float secs = 0; voice.pitch = m.driver ? 1f : m.by.pitch;
            if (v != null && v.clip != null) foreach (var p in m.pieces) { Vector2 at; if (!v.at.TryGetValue(p.mood + "|" + p.say, out at) && !v.at.TryGetValue("calm|" + p.say, out at)) continue; parts.Add(at); secs += at.y / voice.pitch + 0.05f; }
            if (shown == null || Time.time > closeAt) openedAt = Time.time; shown = m; for (int i = 0; i < wave.Length; i++) wave[i] = 0;
            if (parts.Count == 0) { secs = 1.1f + m.show.Length * 0.045f; closeAt = Time.time + secs + 1.2f; return secs; }
            voice.clip = v.clip; voice.volume = Mathf.Clamp01(RaceSettings.RadioVolume / 10f); part = -1; NextPart(); voice.PlayOneShot(click, 0.5f); speaking = true; closeAt = Time.time + secs + 1.6f; return secs + 0.15f;
        }
        void NextPart() { part++; if (part >= parts.Count) { Cut(); return; } voice.Stop(); voice.time = Mathf.Clamp(parts[part].x, 0, voice.clip.length - 0.05f); voice.Play(); }
        void Cut() { if (speaking) { voice.Stop(); voice.PlayOneShot(click, 0.35f); } speaking = false; part = -1; parts.Clear(); }

        void Update()
        {
            if (radio == null || session == null || session.paused || Time.timeScale <= 0) return; var car = session.car; var g = director.logic; float dt = Time.deltaTime;
            if (speaking && part >= 0 && part < parts.Count && (!voice.isPlaying || voice.time >= parts[part].x + parts[part].y)) NextPart();
            // how loud it is, for the bars; the engine a little quieter under a voice
            if (speaking) { voice.GetOutputData(buf, 0); float s = 0; foreach (var b in buf) s += b * b; loud = Mathf.Max(loud, Mathf.Sqrt(s / buf.Length) * 5f / Mathf.Max(0.2f, voice.volume)); }
            else if (shown != null && radio.now == shown) loud = Mathf.Max(loud, 0.25f + 0.55f * Mathf.PerlinNoise(Time.time * 9f, 3f)); // (words only)
            if (Time.time > waveAt) { waveAt = Time.time + 0.045f; for (int i = 1; i < wave.Length; i++) wave[i - 1] = wave[i]; wave[wave.Length - 1] = Mathf.Clamp01(loud); loud = 0; }
            bed.volume = Mathf.MoveTowards(bed.volume, speaking ? 0.05f * RaceSettings.RadioVolume / 10f : 0, dt * 0.6f); RLEngineSound.Duck = Mathf.MoveTowards(RLEngineSound.Duck, speaking ? 0.62f : 1f, dt * 3f);
            if (RLBroadcast.On) { Others(); return; }
            // your car, as they see it on their screens
            Vector3 v = car.body.linearVelocity; v.y = 0; Vector3 f = car.transform.forward; f.y = 0; float slip = v.magnitude > 6f ? Vector3.SignedAngle(f, v, Vector3.up) : 0;
            radio.Step(dt, new TeamRadio.Car
            {
                wear = car.wear, wing = car.wingDamage, damage = car.damage, water = car.water, batt = car.batteryJ > 0 ? car.ers / car.batteryJ : 1, compound = car.compound, laps = session.lap, kmh = car.kmh, slip = slip, hit = hit, offTrack = car.offTrack, onPit = session.onPit, inStop = session.inStop,
                lastLap = session.lastLap, bestLap = session.bestLap, stopTime = stopAt > 0 && Time.time - stopAt < 60f ? session.stopTime : 0, tyre = car.TyreHeat, flat = car.worstFlat, tyresMatter = RaceSettings.TyreHeat > 0
            }); hit = 0; if (session.inStop) stopAt = Time.time; else if (stopAt > 0 && session.onPit == false && Time.time - stopAt > 8f) stopAt = -1;
            Keys();
        }
        float stopAt = -1;
        public int NextTyre { get { return radio != null ? radio.nextTyre : -1; } }

        // ---- while you watch television (a delayed start): other teams' radios, as the broadcast plays them ----
        float otherAt; TeamRadio.Msg otherNext; public TeamInfo shownTeam; string shownCode = "";
        void Others()
        {
            if (otherAt <= 0) otherAt = Time.time + 9f; if (Time.time < otherAt || speaking) return;
            if (otherNext != null) { var q = otherNext; otherNext = null; otherAt = Time.time + Play(q) + 13f + 10f * Random.value; return; }
            RaceLogic.Car c = null; for (int i = 0; i < 12 && c == null; i++) { var o = director.logic.cars[Random.Range(0, director.logic.cars.Count)]; if (!o.isPlayer && TeamRadio.Surname(o.code) != null) c = o; } if (c == null) { otherAt = Time.time + 20f; return; }
            var e = Engineer.For(c.teamIdx, Random.value < 0.5f ? 0 : 1); var say = new TeamRadio(director.logic, e, radio.lines, new System.Random(Random.Range(1, 99999))) { language = radio.language }; string[] d = { "d_wx", "d_joke", "d_joke", "d_check" }, a = { "wx_wet", "joke_reply", "chat", "car_ok" }; int k = Random.Range(0, 4);
            var m = say.Make(d[k], true); otherNext = say.Make(a[k], false); if (m == null) return; m.by = e; if (otherNext != null) otherNext.by = e; shownTeam = GameData.Team(c.team); shownCode = TeamRadio.Surname(c.code); otherAt = Time.time + Play(m) + 0.35f;
        }

        // ---- your side: the button, the list, yes and no ----
        RadioBox.Entry[] menu; string title = ""; int on; float menuAt; readonly Stack<RadioBox.Entry[]> back = new Stack<RadioBox.Entry[]>();
        void Close() { menu = null; back.Clear(); }
        void Keys()
        {
            var n = RLKeys.Now; var w = RLKeys.Before; bool pad = n.there, left = pad && n.left && !w.left, right = pad && n.right && !w.right, up = pad && n.up && !w.up, down = pad && n.down && !w.down; bool ask = radio.Asking != "";
            if (session.inStop || director.ShowingResults || director.logic.control == RaceLogic.Control.Waiting || director.logic.delayed) { Close(); return; }
            if (menu == null)
            {
                if (ask && (RLKeys.Down(RLAction.Yes) || right)) { radio.Do(TeamRadio.Wish.Yes); return; } if (ask && (RLKeys.Down(RLAction.No) || left)) { radio.Do(TeamRadio.Wish.No); return; }
                if (RLKeys.Down(RLAction.Radio) || left && !ask) { menu = RadioBox.Menu(radio.quiet, false); title = "Radio"; on = 0; menuAt = Time.time; }
                return;
            }
            if (RLKeys.Down(RLAction.Radio) || Time.time - menuAt > 9f) { Close(); return; } if (left) { if (back.Count > 0) { menu = back.Pop(); on = 0; menuAt = Time.time; title = "Radio"; } else Close(); return; }
            if (up) { on = (on + menu.Length - 1) % menu.Length; menuAt = Time.time; } if (down) { on = (on + 1) % menu.Length; menuAt = Time.time; }
            int pick = right ? on : -1; for (int k = 0; k < menu.Length && k < 9; k++) if (RLKeys.KeyDown(KeyCode.Alpha1 + k) || RLKeys.KeyDown(KeyCode.Keypad1 + k)) pick = k;
            if (pick < 0) return; var e = menu[pick]; if (e.sub != null) { back.Push(menu); menu = e.sub; title = e.label; on = 0; menuAt = Time.time; } else { Close(); radio.Do(e.wish); }
        }
        // said into the microphone
        public void Heard(TeamRadio.Wish w) { if (radio == null || session.paused || RLBroadcast.On) return; if ((w == TeamRadio.Wish.Yes || w == TeamRadio.Wish.No) && radio.Asking == "") return; Close(); radio.Do(w, true); }

        // ---- on the screen ----
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || session == null || session.paused || radio == null || director.ShowingResults) return; if (hud == null) { hud = FindAnyObjectByType<RaceHud>(); if (hud == null) return; }
            if (painter == null) painter = new ImguiPainter(f => hud.FontFor(f)); float scale = hud.hudSize * MenuUi.ScreenScale(); painter.scale = scale; painter.Opacity = 1; float W = Screen.width / scale, H = Screen.height / scale, x, y; RadioBox.Place(W, H, RLBroadcast.On, out x, out y);
            bool ask = radio.Asking != "" && !RLBroadcast.On; if (shown != null && (Time.time < closeAt || ask))
            {
                bool tv = shown.by != radio.eng; var tm = tv ? shownTeam ?? team : team; string who = shown.driver ? tv ? shownCode : "You" : shown.by.First, role = shown.driver ? tv ? "driver" : "" : "race engineer"; if (tv && !shown.driver) role = "to " + shownCode;
                painter.Opacity = ask ? 1 : Mathf.Clamp01((closeAt - Time.time) * 4f); y += RadioBox.Talk(painter, x, y, tm, who, role, shown.show, wave, Mathf.Clamp01((Time.time - openedAt) / 0.22f), ask ? RLKeys.Names(RLAction.Yes) : null, RLKeys.Names(RLAction.No), radio.AskLeft / 14f) + 10; painter.Opacity = 1;
            }
            if (menu != null) RadioBox.List(painter, x, y, team, title, menu, on, RLKeys.Names(RLAction.Radio));
        }
    }

    // Talking to them: Windows listens for a list of set phrases, on your computer, with nothing sent anywhere. Only on
    // Windows, and only with Settings → Radio → Microphone on.
    public static class RLMic
    {
        // (every way of saying each thing; short ones, as they're said at 300 km/h)
        public static readonly Dictionary<TeamRadio.Wish, string[]> Phrases = new Dictionary<TeamRadio.Wish, string[]>
        {
            { TeamRadio.Wish.Yes, new[] { "yes", "yeah", "yep", "okay", "copy", "copy that", "affirmative", "sounds good", "do it", "let's do it", "okay boxing" } },
            { TeamRadio.Wish.No, new[] { "no", "nope", "negative", "no way", "not yet", "I don't want to", "no I'm staying out" } },
            { TeamRadio.Wish.Gaps, new[] { "where is everyone", "what are the gaps", "gaps", "what's the gap", "gap ahead", "gap behind", "gap to the car ahead", "gap to the car behind", "who is ahead", "who is behind", "who is behind me", "who is in front" } },
            { TeamRadio.Wish.Where, new[] { "what position am I", "what position", "where am I", "what place am I in" } },
            { TeamRadio.Wish.LapsToGo, new[] { "how many laps", "how many laps left", "how many laps to go", "laps to go" } },
            { TeamRadio.Wish.Plan, new[] { "what's the plan", "what's the strategy", "when do we stop", "when are we stopping", "when do I pit", "pit plan", "strategy" } },
            { TeamRadio.Wish.Box, new[] { "box this lap", "box box", "I want to box", "I'm coming in", "coming in", "pit this lap", "I want to pit", "I need new tyres", "I need tyres" } },
            { TeamRadio.Wish.Stay, new[] { "stay out", "staying out", "I'm staying out", "I want to stay out", "don't box", "extend", "go longer" } },
            { TeamRadio.Wish.Soft, new[] { "I want softs", "give me softs", "softs next", "soft tyres" } }, { TeamRadio.Wish.Medium, new[] { "I want mediums", "give me mediums", "mediums next", "medium tyres" } }, { TeamRadio.Wish.Hard, new[] { "I want hards", "give me hards", "hards next", "hard tyres" } },
            { TeamRadio.Wish.Inter, new[] { "I want inters", "give me inters", "inters next", "intermediates" } }, { TeamRadio.Wish.Wet, new[] { "I want wets", "give me wets", "full wets", "wet tyres" } },
            { TeamRadio.Wish.Weather, new[] { "what's the weather", "how's the weather", "is it going to rain", "when is the rain coming", "is that rain", "any rain", "weather" } },
            { TeamRadio.Wish.Check, new[] { "check the car", "check my car", "check the wing", "check my wing", "check the front wing", "is the wing okay", "is the car okay", "any damage", "do I have damage" } },
            { TeamRadio.Wish.Tyres, new[] { "how are the tyres", "how are my tyres", "check the tyres", "tyre check", "tyres okay" } },
            { TeamRadio.Wish.BadCar, new[] { "the car is terrible", "this car is terrible", "this car is rubbish", "I have no grip", "no grip", "I have no power", "no power", "the car won't turn", "I can't drive this", "the brakes are bad", "this is undriveable" } },
            { TeamRadio.Wish.BadTyres, new[] { "the tyres are gone", "my tyres are gone", "the tyres are dead", "my tyres are dead", "these tyres are terrible", "these tyres are rubbish", "I have no tyres" } },
            { TeamRadio.Wish.BadDriver, new[] { "he pushed me off", "he hit me", "what is he doing", "did you see that", "what an idiot", "he's an idiot", "blue flags", "that's a penalty", "he has to give it back", "he cut the corner", "he's blocking me" } },
            { TeamRadio.Wish.Joke, new[] { "I'm bored", "this is boring", "I'm hungry", "I'm thirsty", "I need a drink", "where is my drink", "what's for dinner", "I need the toilet", "wake me up", "hello mum", "are we there yet", "is this thing on" } },
            { TeamRadio.Wish.TellJoke, new[] { "tell me a joke", "say something funny", "make me laugh", "talk to me", "tell me something", "entertain me" } },
            { TeamRadio.Wish.Thanks, new[] { "thank you", "thanks", "thanks guys", "thank you guys", "good job", "good job guys", "nice stop", "great stop", "great job", "love you guys", "you're the best" } },
            { TeamRadio.Wish.Sorry, new[] { "sorry", "I'm sorry", "sorry guys", "my bad", "my mistake", "that was my fault", "I made a mistake" } },
            { TeamRadio.Wish.Quiet, new[] { "leave me alone", "be quiet", "shut up", "stop talking", "no more radio", "I know what I'm doing", "let me drive" } },
            { TeamRadio.Wish.Talk, new[] { "you can talk", "you can talk again", "are you there", "talk to me again" } },
            { TeamRadio.Wish.Check1, new[] { "radio check", "can you hear me" } },
        };
        public static int Count { get { int n = 0; foreach (var p in Phrases) n += p.Value.Length; return n; } }
        public static string Problem = "";
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        static UnityEngine.Windows.Speech.KeywordRecognizer ear;
        public static bool Possible { get { return true; } }
        public static void Listen(RLTeamRadio to)
        {
            Stop(); Problem = ""; var words = new Dictionary<string, TeamRadio.Wish>(); foreach (var p in Phrases) foreach (var s in p.Value) words[s] = p.Key; var list = new string[words.Count]; words.Keys.CopyTo(list, 0);
            try
            {
                if (!UnityEngine.Windows.Speech.PhraseRecognitionSystem.isSupported) { Problem = "Speech recognition isn't available on this computer"; return; }
                ear = new UnityEngine.Windows.Speech.KeywordRecognizer(list, UnityEngine.Windows.Speech.ConfidenceLevel.Medium); ear.OnPhraseRecognized += a => { TeamRadio.Wish w; if (words.TryGetValue(a.text, out w)) to.Heard(w); }; ear.Start();
            }
            catch (System.Exception e) { Problem = e.Message; Debug.LogWarning("RaceLimit: the microphone isn't listening: " + e.Message); ear = null; }
        }
        public static void Stop() { if (ear == null) return; try { if (ear.IsRunning) ear.Stop(); ear.Dispose(); } catch { } ear = null; }
#else
        public static bool Possible { get { return false; } }
        public static void Listen(RLTeamRadio to) { Problem = "Only on Windows"; }
        public static void Stop() { }
#endif
    }
}
