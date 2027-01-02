using UnityEngine;
using System.Collections.Generic;
using System.Text;

namespace RaceLimit
{
    // The people on the pit wall: two engineers for each team, one for each of its cars. All made up. (Five recorded voices so far,
    // one for each character and the driver; the same one is a little higher or lower for each person. More: scripts/unity/radio/README.md)
    public class Engineer
    {
        public string name, voice, about; public char kind; public float pitch, slip; public int team; // (slip: how often they get something wrong)
        public Engineer(int team, string name, char kind, string voice, float pitch, float slip, string about) { this.team = team; this.name = name; this.kind = kind; this.voice = voice; this.pitch = pitch; this.slip = slip; this.about = about; }
        public string First { get { int i = name.IndexOf(' '); return i < 0 ? name : name.Substring(0, i); } }
        public string Kind { get { return kind == 'c' ? "Calm" : kind == 'f' ? "Friendly" : kind == 's' ? "Strict" : "Joker"; } }

        public static readonly Engineer[] All =
        {
            new Engineer(0, "Graham Pell", 'c', "calma", 1f, 0.03f, "Twenty years on the wall. Few words, nearly always right."), new Engineer(0, "Nell Farrow", 'f', "frienda", 1f, 0.06f, "Happy for you whatever happens."),
            new Engineer(1, "Dario Conti", 's', "stricta", 1f, 0.04f, "Expects a perfect lap, every lap."), new Engineer(1, "Ben Lorenz", 'c', "calma", 1.05f, 0.03f, "Quiet, careful, good in the rain."),
            new Engineer(2, "Rob Tasker", 'j', "jokera", 1.03f, 0.09f, "A joke for everything. Sometimes forgets to look at the screen."), new Engineer(2, "Piers Holt", 'c', "calma", 0.955f, 0.03f, "Numbers first, and last."),
            new Engineer(3, "Ivo Aldo", 's', "stricta", 1.04f, 0.03f, "Plans everything, and expects you to follow it."), new Engineer(3, "Orla Birch", 'f', "frienda", 0.97f, 0.06f, "Was a mechanic for years. On your side."),
            new Engineer(4, "Conrad Vale", 's', "stricta", 0.95f, 0.02f, "Won titles with other drivers, and will tell you so."), new Engineer(4, "Hugo Brill", 'c', "calma", 0.98f, 0.02f, "The calmest voice in the pit lane."),
            new Engineer(5, "Tess Oakley", 'f', "frienda", 1.05f, 0.07f, "New to the job, and loving it."), new Engineer(5, "Milo Grant", 'j', "jokera", 1f, 0.08f, "Dry as toast."),
            new Engineer(6, "Jack Dorsett", 'j', "jokera", 0.95f, 0.07f, "Runs the fastest crew, and never stops going on about it."), new Engineer(6, "Rolf Sandell", 's', "stricta", 0.97f, 0.03f, "Short temper, sharp eyes."),
            new Engineer(7, "Pip Lowen", 'j', "jokera", 1.065f, 0.11f, "The youngest on the wall. Gets excited, gets things wrong."), new Engineer(7, "Clara Finch", 'f', "frienda", 0.955f, 0.05f, "Remembers everybody's birthday."),
            new Engineer(8, "Miles Arden", 'c', "calma", 1.025f, 0.04f, "Says it once."), new Engineer(8, "Gwen Stroud", 'f', "frienda", 0.94f, 0.05f, "Like an aunt with a headset."),
            new Engineer(9, "Ned Cobb", 'j', "jokera", 0.975f, 0.1f, "Somebody has to laugh at the back of the grid."), new Engineer(9, "Viktor Kolt", 's', "stricta", 1.02f, 0.05f, "Will drag this team up the order on his own if he has to."),
        };
        public static Engineer For(int team, int car) { int n = 0; foreach (var e in All) if (e.team == team && n++ == car) return e; return All[0]; }
    }

    // Everything they can say (Resources/RL_Radio/lines.txt: the voices were made from the same file)
    public class RadioScript
    {
        public class Line { public char who; public int level; public string mood, text; }
        readonly Dictionary<string, List<Line>> all = new Dictionary<string, List<Line>>();
        public RadioScript(string text)
        {
            List<Line> at = null;
            foreach (var raw in (text ?? "").Split('\n'))
            {
                string l = raw.Trim(); if (l.Length == 0 || l[0] == ';') continue;
                if (l[0] == '#') { at = new List<Line>(); all[l.Substring(1)] = at; continue; }
                int sp = l.IndexOf(' '), dot = l.IndexOf('.'); if (at == null || sp < 0 || dot < 1 || dot > sp) continue;
                at.Add(new Line { who = l[0], level = l[0] == 'd' && dot > 1 ? l[1] - '0' : 0, mood = l.Substring(dot + 1, sp - dot - 1), text = l.Substring(sp + 1).Trim() });
            }
        }
        public bool Has(string id) { return all.ContainsKey(id); }
        public int Count { get { return all.Count; } }
        public List<Line> Options(string id, char kind, int level) { var o = new List<Line>(); List<Line> l; if (all.TryGetValue(id, out l)) foreach (var q in l) if (q.who == kind || q.who == '*' && kind != 'd') if (q.level <= level) o.Add(q); return o; }
    }

    // What's said on your team's radio, and when: your engineer watches the race as the real ones do and talks on the
    // straights; you answer, ask, complain or joke. Nothing here draws or plays: RLTeamRadio does that, and
    // scripts/unity/racelogic/RadioTest.cs runs whole races of it and reads what was said.
    //
    //  - what matters is said at once (flags, rain, crashes, the call to box); the rest waits for a straight and for a quiet moment
    //  - they plan your stop, ask you, and live with your answer: if you were right to stay out they say so, if not you'll hear about it
    //  - they have moods: ignored calls, hits and insults make them short with you; good laps and a thank you bring them round
    //  - they can be wrong about a gap or the rain, some more often than others, and they correct themselves
    public class TeamRadio
    {
        // ---- what's said ----
        public struct Piece { public string mood, say, show; }
        public class Msg
        {
            public string id, show = ""; public bool driver, asks; public int prio; public float until; public Engineer by; public List<Piece> pieces = new List<Piece>(); public System.Action then; public float gap = 0.28f;
        }
        // what the game tells it, each step
        public struct Car
        {
            public float wear, wing, damage, water, batt, tyre, flat, slip, kmh, hit; public int compound, laps; public bool offTrack, inStop, onPit, tyresMatter; public float lastLap, bestLap, stopTime; // (tyre: how hot the tyres are against where they work best, -1 cold … 1 too hot; slip: degrees sideways; hit: how hard, since the last step)
        }
        public readonly RaceLogic g; public readonly Engineer eng; public readonly RadioScript lines; public readonly System.Random rnd; public string driver = "";
        public int talk = 1, language = 1;                       // (0 only what matters, 1 normal, 2 a lot; 0 mild, 1 angry, 2 with the words beeped out)
        public bool quiet; public float mood;                    // (told to be quiet; -1 fed up … 1 delighted)
        public int nextTyre = -1, stops; public bool boxing;     // (what you asked for at the next stop; coming in this lap)
        readonly List<Msg> queue = new List<Msg>(); public Msg now; public float t; public System.Func<Msg, float> play; // (plays it, and says how long it takes)
        float ends = -99, lastEnd = -99, infoAt = 25f, chatAt = 70f; string lastId = ""; readonly Dictionary<string, float> said = new Dictionary<string, float>(); readonly Dictionary<string, string> lastText = new Dictionary<string, string>();

        public TeamRadio(RaceLogic g, Engineer eng, RadioScript lines, System.Random rnd) { this.g = g; this.eng = eng; this.lines = lines; this.rnd = rnd; play = m => { float s = 0.5f; foreach (var p in m.pieces) s += 0.35f + p.say.Length * 0.062f; return s; }; }
        float R() { return (float)rnd.NextDouble(); }
        bool Since(string id, float secs) { float a; return !said.TryGetValue(id, out a) || t - a > secs; }

        // ---- the words for numbers (the clips were made for exactly these: scripts/unity/radio/script.py) ----
        static readonly string[] N = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen", "twenty" };
        static string Num(int n) { return n <= 20 ? N[Mathf.Max(0, n)] : n < 30 ? "twenty " + N[n - 20] : n < 40 ? "thirty" : n < 50 ? "forty" : n < 60 ? "fifty" : "sixty"; }
        static string Cap(string s) { return s.Substring(0, 1).ToUpperInvariant() + s.Substring(1); }
        public static readonly string[] Who = { "Kaine", "Roswell", "Velasco", "Marlowe", "Kessler", "Trevik", "Novak", "Astor", "Axinov", "Omran", "Halden", "Cyon", "Voronin", "Texier", "Orbach", "Itani", "Mercer", "Idara", "Brandt", "Voxley" };
        public static readonly string[] Codes = { "KAI", "ROS", "VEL", "MAR", "KES", "TRE", "NOV", "AST", "AXI", "OMR", "HAL", "CYO", "VOR", "TEX", "ORB", "ITA", "MER", "IDA", "BRA", "VOX" };
        public static string Surname(string code) { int i = System.Array.IndexOf(Codes, code); return i < 0 ? null : Who[i]; }
        static readonly string[] TyreSay = { "Softs", "Mediums", "Hards", "Inters", "Full wets" };
        static int Near(int n, int[] of) { int b = of[0]; foreach (int k in of) if (Mathf.Abs(k - n) < Mathf.Abs(b - n)) b = k; return b; }
        static Piece P(string say, string show = null, string mood = "calm") { return new Piece { mood = mood, say = say, show = show ?? say }; }
        public static Piece Gap(float s)
        {
            s = Mathf.Max(0.1f, s); if (s > 45f) return P("A long way.");
            if (s >= 3.95f) { int n = Near(Mathf.RoundToInt(s), new[] { 4, 5, 6, 7, 8, 9, 10, 11, 12, 15, 20, 30 }); return P(Cap(Num(n)) + " seconds.", n + " seconds."); }
            int k = Mathf.Clamp(Mathf.RoundToInt(s * 10f), 1, 39), a = k / 10, b = k % 10; string show = a + "." + b + " seconds.";
            return a == 0 ? P(b == 1 ? "One tenth." : Cap(N[b]) + " tenths.", show) : k == 10 ? P("One second.", show) : P(Cap(N[a]) + (b == 0 ? " seconds." : " point " + N[b] + "."), show);
        }
        public static Piece Pos(int p) { p = Mathf.Clamp(p, 1, 20); return P("P " + N[p] + ".", "P" + p + "."); }
        public static Piece Laps(int n) { n = Near(Mathf.Max(1, n), new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 15, 20, 25, 30, 40, 50 }); return P(n == 1 ? "One lap." : Cap(Num(n)) + " laps.", n == 1 ? "1 lap." : n + " laps."); }
        public static Piece Min(float secs) { int n = Near(Mathf.Max(1, Mathf.RoundToInt(secs / 60f)), new[] { 1, 2, 3, 5, 10 }); return P(n == 1 ? "One minute." : Cap(Num(n)) + " minutes.", n == 1 ? "1 minute." : n + " minutes."); }
        public static Piece Turn(int n) { n = Mathf.Clamp(n, 1, 24); return P("Turn " + Num(n) + "!", "Turn " + n + ".", "urgent"); }
        public static Piece Name(string code) { string s = Surname(code); return P((s ?? "Kaine") + "."); }
        public static Piece Tyre(int c) { return P(TyreSay[Mathf.Clamp(c, 0, 4)] + "."); }

        // ---- putting a message together ----
        public Msg Make(string id, bool byDriver, params Piece[] v)
        {
            var o = lines.Options(id, byDriver ? 'd' : eng.kind, byDriver ? language : 0); if (o.Count == 0) return null;
            if (byDriver && language > 0 && R() < 0.65f) { int top = 0; foreach (var l in o) top = Mathf.Max(top, l.level); var q = o.FindAll(l => l.level == top); if (q.Count > 0) o = q; } // (as strong as you allow, more often than not)
            string was; if (o.Count > 1 && lastText.TryGetValue(id, out was)) o = o.FindAll(l => l.text != was); // (not the same words twice running)
            var line = o[rnd.Next(o.Count)]; lastText[id] = line.text; var m = new Msg { id = id, driver = byDriver, by = eng };
            // your name, now and then, in front of something that isn't shouted
            if (!byDriver && driver != "" && line.mood == "calm" && R() < 0.11f) m.pieces.Add(P(driver + ".", driver + "."));
            var sb = new StringBuilder(); int vi = 0; string s = line.text;
            while (s.Length > 0)
            {
                int a = s.IndexOf('{'); string head = (a < 0 ? s : s.Substring(0, a)).Trim(); if (head != "") m.pieces.Add(new Piece { mood = line.mood, say = head, show = Shown(head) });
                if (a < 0) break; int b = s.IndexOf('}', a); if (vi < v.Length) m.pieces.Add(v[vi++]); s = s.Substring(b + 1);
            }
            foreach (var p in m.pieces) { if (sb.Length > 0) sb.Append(' '); sb.Append(p.show); } m.show = sb.ToString(); return m;
        }
        static string Shown(string s) { int a; while ((a = s.IndexOf('[')) >= 0) { int b = s.IndexOf(']', a); if (b < 0) break; s = s.Substring(0, a) + "****" + s.Substring(b + 1); } return s; }
        // 3: now, over anything that isn't; 2: next, wherever you are; 1: on the next straight; 0: when there's nothing else to say
        public Msg Say(string id, int prio, params Piece[] v) { var m = Make(id, false, v); if (m == null) return null; Put(m, prio); return m; }
        void Put(Msg m, int prio)
        {
            m.prio = prio; m.until = t + (prio >= 3 ? 7f : prio == 2 ? 10f : prio == 1 ? 14f : 8f); said[m.id] = t;
            if (quiet && prio < 2) return; int i = queue.Count; while (i > 0 && queue[i - 1].prio < prio && !queue[i - 1].driver) i--; queue.Insert(i, m);
        }
        public Msg Driver(string id, params Piece[] v) { var m = Make(id, true, v); if (m == null) return null; m.prio = 3; m.until = t + 8f; said[id] = t; for (int i = queue.Count - 1; i >= 0; i--) if (queue[i].prio < 2) queue.RemoveAt(i); queue.Insert(0, m); return m; }
        Msg Reply(string id, params Piece[] v) { var m = Make(id, false, v); if (m == null) return null; m.prio = 2; m.until = t + 12f; said[id] = t; int i = 0; while (i < queue.Count && queue[i].driver) i++; while (i < queue.Count && queue[i].gap < 0.2f) i++; m.gap = 0.1f; queue.Insert(i, m); return m; }

        // two things said in one go
        void Join(Msg m, string id, params Piece[] v) { string was = driver; driver = ""; var q = Make(id, false, v); driver = was; if (m == null || q == null) return; m.pieces.AddRange(q.pieces); m.show += " " + q.show; }

        // ---- the engineer's memory of the race ----
        int pos = -1, posShown, limits, lapsDone = -1, hits, hitN, sinceHitLap, minorN; RaceLogic.Control was; RaceLogic.Phase wasPhase = RaceLogic.Phase.Grid; float posT, penalty, offT, offN, offAgo = -99, lastMinor = -99, slipT, slipMax, spunT, hitAt = -99, wingWas, compoundWas = -1, rainSaid = -999, wearLap, perLap, askUntil = -1, refusedAt = -1, refusedWear, wrongAt = -1, heardAt = 60f, bestLap = -1, fieldBest = 9999f, airAt, lastWear; bool started, over, lastSaid, halfSaid, entryPassed, askedThisLap, wasPit, rainingWas, blueWas, yellowWas, crashed, wornSaid, goneSaid, hotSaid, coldSaid, flatSaid; string ask = ""; int askTyre = -1, refusedN; Msg wrongFix; int gridPos;
        public string Asking { get { return now != null && now.asks || t < askUntil ? ask : ""; } }
        public float AskLeft { get { return Mathf.Max(0, askUntil - t); } }

        float Pos01(float s) { float m = s % g.L; return m < 0 ? m + g.L : m; }
        float ToEntry { get { float d = g.pitEntryS - Pos01(g.player.s); return d < 0 ? d + g.L : d; } }
        bool Straight { get { int i = g.IndexAt(g.player.s); return g.toBrake == null || !g.inCorner[i] && g.toBrake[i] > 110f || g.player.v < 28f; } }
        RaceLogic.Car Next(int d) { int p = g.order.IndexOf(g.player) + d; return p >= 0 && p < g.order.Count && !g.order[p].retired ? g.order[p] : null; }
        float GapTo(RaceLogic.Car c) { return Mathf.Abs(c.s - g.player.s) / Mathf.Max(20f, Mathf.Max(c.v, g.player.v)); }
        public int LapsLeft { get { return Mathf.Max(0, g.laps - g.player.lapsDone); } } // (this one too)
        void Mood(float d) { mood = Mathf.Clamp(mood + d, -1f, 1f); }

        public void Step(float dt, Car c)
        {
            t += dt; mood = Mathf.MoveTowards(mood, 0, dt * 0.004f); var me = g.player;
            if (!over) { if (g.phase == RaceLogic.Phase.Racing || g.phase == RaceLogic.Phase.Finished || started) Watch(dt, c); else Grid(); }
            Speak();
        }
        // ---- before the start ----
        bool checkedRadio, wordSaid;
        void Grid()
        {
            if (!checkedRadio && t > 2.2f) { checkedRadio = true; Say("radio_check", 2); var m = Make("d_loud", true); if (m != null) { m.prio = 2; m.until = t + 20f; queue.Add(m); } }
            if (!wordSaid && (g.phase == RaceLogic.Phase.Formation && g.phaseT > 20f || g.phase == RaceLogic.Phase.Grid && !g.formation && t > 7f)) { wordSaid = true; Say("grid_word", 1); }
        }
        // ---- the race ----
        void Watch(float dt, Car c)
        {
            var me = g.player; bool racing = g.phase == RaceLogic.Phase.Racing && !me.finished && !me.retired;
            if (!started) { started = true; gridPos = me.startPos + 1; pos = gridPos; posShown = pos; was = g.control; compoundWas = c.compound; lastWear = c.wear; infoAt = t + 30f; chatAt = t + 80f; if (me.penalty > 0) { penalty = me.penalty; Say("jump_start", 2); Mood(-0.2f); } }
            int p = g.order.Count > 0 ? g.PositionOf(me) : pos; if (p <= 0) p = pos;
            // the end of it
            if (me.retired) { over = true; queue.Clear(); Say("retire", 3); return; }
            if (me.finished) { over = true; queue.Clear(); Finish(g.PositionOf(me)); return; }
            if (!racing) return;
            Control(c); Trouble(dt, c);
            bool green = g.control == RaceLogic.Control.Green || g.control == RaceLogic.Control.Restart;
            // places won and lost (once it has settled; not because of a stop)
            if (c.onPit || c.inStop || !green) { posShown = p; posT = 0; }
            else if (p != posShown && g.raceT > 45f) { posT += dt; if (p != pos) posT = 0; if (posT > 2.2f) { bool up = p < posShown; var o = Next(up ? 1 : -1); bool real = o != null && !o.inPit && GapTo(o) < 2.5f; if (up && p == 1) Say("lead", 1); else if (up) Say(real ? "pos_up" : "pos_gain", real ? 1 : 0, Pos(p)); else if (real) Say("pos_lost", 1, Pos(p)); Mood(up ? 0.06f : -0.03f); posShown = p; posT = 0; } } else posT = 0;
            pos = p;
            // a lap done
            if (c.laps != lapsDone) { bool first = lapsDone < 0; lapsDone = c.laps; if (!first || c.laps > 1) NewLap(c, p); }
            Pit(dt, c); Weather(c);
            if (c.tyresMatter && green && !c.onPit)
            {
                if (c.flat > 0.35f && !flatSaid) { flatSaid = true; Say("flat_spot", 1); } if (c.flat < 0.05f) flatSaid = false;
                if (c.tyre > 0.75f && !hotSaid && Since("tyres_hot", 100f)) { hotSaid = true; Say("tyres_hot", 1); } if (c.tyre < 0.35f) hotSaid = false;
            }
            // the rest, in quiet moments
            float every = talk == 0 ? 9999f : talk == 1 ? 50f : 24f; if (eng.kind == 'j') every *= 0.9f; if (mood < -0.35f) every *= 1.35f;
            if (green && !c.onPit && t > infoAt && t - lastEnd > 7f && queue.Count == 0 && Straight) { infoAt = t + every * (0.8f + 0.5f * R()); Info(c, p); }
        }
        void Info(Car c, int p)
        {
            var a = Next(-1); var b = Next(1); float ga = a != null && !a.inPit ? GapTo(a) : 99f, gb = b != null && !b.inPit ? GapTo(b) : 99f;
            if (gb < 0.6f && Since("defend", 130f)) { Say("defend", 1); return; } if (ga < 0.9f && Since("attack", 130f)) { Say("attack", 1); return; }
            if (t > chatAt && mood > -0.35f && (ga > 1.2f && gb > 1f || t > chatAt + 60f)) { chatAt = t + (talk == 2 ? 75f : 150f) * (eng.kind == 'j' ? 0.6f : 1f) * (0.8f + 0.5f * R()); if (R() < (eng.kind == 'j' ? 0.5f : 0.18f)) Say("joke", 0); else Say("chat", 0); return; }
            if (t > heardAt && Heard(p)) { heardAt = t + 95f + 70f * R(); return; }
            float r = R();
            if (gb < 3f && Since("gap_behind", 40f) && (r < 0.5f || ga > 20f)) { SayGap(false, gb); return; }
            if (ga < 20f && Since("gap_ahead", 40f)) { SayGap(true, ga); return; }
            if (gb < 20f && Since("gap_behind", 60f)) { SayGap(false, gb); return; }
            if (c.batt < 0.08f && Since("battery", 120f)) { Say("battery", 1); return; }
            if (mood > 0.25f && Since("praise", 110f)) { Say("praise", 0); return; }
            if (c.wear < 0.45f && Since("tyres_fine", 200f) && r < 0.5f) { Say("tyres_fine", 0); return; }
            if (Since("push", 160f) && LapsLeft < 3) Say("push", 0);
        }
        // a gap, now and then the wrong one: then they notice, and say it again
        void SayGap(bool ahead, float s)
        {
            string id = ahead ? "gap_ahead" : "gap_behind"; bool slip = R() < eng.slip && wrongFix == null; float say = slip ? s + (R() < 0.5f ? 1.1f + 2f * R() : -0.6f * s) : s; Say(id, 1, Gap(say));
            if (slip) { wrongAt = t + 9f; wrongFix = Make("wrong", false); if (wrongFix != null) { wrongFix.pieces.Add(Gap(s)); wrongFix.show += " " + Gap(s).show; wrongFix.show = wrongFix.show.Trim(); } }
        }
        bool Heard(int p)
        {
            for (int k = 0; k < 6; k++)
            {
                var o = g.order[Mathf.Clamp(p - 4 + rnd.Next(9), 0, g.order.Count - 1)]; if (o.isPlayer || o.retired || o.inPit || Surname(o.code) == null || !Since("heard " + o.code, 500f)) continue;
                string id = o.wantPit ? "heard_pit" : o.wear > 0.55f && o.compound < 3 ? "heard_tyres" : o.trouble != 0 || o.damage > 0.2f || R() < 0.12f ? "heard_angry" : null; if (id == null) continue;
                said["heard " + o.code] = t; Join(Say("heard", 1, Name(o.code)), id); return true;
            }
            return false;
        }
        void NewLap(Car c, int p)
        {
            askedThisLap = false; entryPassed = false; int left = LapsLeft; perLap = c.wear > wearLap ? Mathf.Lerp(perLap > 0 ? perLap : c.wear - wearLap, c.wear - wearLap, 0.6f) : perLap; wearLap = c.wear; bool green = g.control == RaceLogic.Control.Green;
            if (c.laps == 2) { int d = gridPos - p; posShown = p; if (green) Say(d >= 2 ? "start_gain" : d <= -2 ? "start_lost" : "start_same", 1); Mood(d * 0.05f); }
            if (left == 1 && g.laps > 1) { if (!lastSaid) { lastSaid = true; Say("last_lap", 2); } return; }
            if (!halfSaid && g.laps >= 6 && g.player.lapsDone * 2 >= g.laps) { halfSaid = true; Say("half", 1); return; }
            if (c.laps <= 2 || !green) return;
            if (c.lastLap > 0) { foreach (var o in g.cars) if (!o.isPlayer && o.bestLap > 0) fieldBest = Mathf.Min(fieldBest, o.bestLap); }
            bool clean = c.lastLap > 0 && c.stopTime <= 0;
            if (clean && (bestLap < 0 || c.lastLap < bestLap - 0.02f)) { bool was = bestLap > 0; bestLap = c.lastLap; if (c.lastLap < fieldBest && c.laps > 3) { Say("fastest", 1); Mood(0.2f); } else if (was && talk > 0) { Say("fast_lap", 1); Mood(0.08f); } return; }
            if (clean && c.lastLap > bestLap * 1.035f && Since("slow_lap", 300f) && c.water < 0.02f && yellowLap < c.laps - 1) { Say("slow_lap", 1); Mood(-0.05f); return; }
            if (left <= 5 && left > 1 || left % 5 == 0) Say("laps_left", 1, Laps(left));
        }

        // ---- flags, penalties ----
        void Control(Car c)
        {
            var me = g.player;
            if (g.control != was)
            {
                var n = g.control; bool start = g.raceT < 3f;
                if (n == RaceLogic.Control.SafetyCar && !start) Say("sc", 3); else if (n == RaceLogic.Control.Vsc) Say("vsc", 3); else if (n == RaceLogic.Control.ScIn) Say("sc_in", 2); else if (n == RaceLogic.Control.Red) Say("red", 3);
                else if ((n == RaceLogic.Control.Green || n == RaceLogic.Control.Restart) && was != RaceLogic.Control.Restart && !start) Say("green", 3);
                was = n; if (n == RaceLogic.Control.Red) { askUntil = -1; boxing = false; }
            }
            bool blue = g.FlagFor(me, g.Now) == RaceLogic.Flag.Blue; if (blue && !blueWas && Since("blue", 20f)) Say("blue", 2); blueWas = blue;
            float ys; bool y = g.YellowAhead(me.s, 500f, out ys) && g.control == RaceLogic.Control.Green;
            if (y) yellowLap = lapsDone; if (y && !yellowWas && Since("yellow", 15f) && !Told(ys)) { toldAt.Add(ys); toldT.Add(t); int turn = TurnAt(ys); if (turn > 0 && R() < 0.6f) { Say("yellow_at", 3, Turn(turn)); said["yellow"] = t; } else Say("yellow", 3); } yellowWas = y;
            if (g.limitStrikes > limits) { limits = g.limitStrikes; if (limits <= 3) Say("limits" + limits, 2); Mood(-0.06f * limits); }
            if (me.penalty > penalty + 0.5f) { Say("penalty", 2); Mood(-0.2f); } penalty = me.penalty;
        }
        // (each one once: a car that stays where it stopped is there every lap)
        readonly List<float> toldAt = new List<float>(), toldT = new List<float>(); int yellowLap = -9; bool Told(float s) { for (int k = toldAt.Count - 1; k >= 0; k--) if (t - toldT[k] > 240f) { toldAt.RemoveAt(k); toldT.RemoveAt(k); } else if (Mathf.Abs(g.Wrapped(toldAt[k] - s)) < 120f) { toldT[k] = t; return true; } return false; }
        int TurnAt(float s) { float at = Pos01(s), bd = 260f; int best = 0; for (int k = 0; k < g.cornerS.Length; k++) { float d = Mathf.Abs(g.Wrapped(g.cornerS[k] - at)); if (d < bd) { bd = d; best = k + 1; } } return best > 24 ? 0 : best; }

        // ---- hits, spins, moments ----
        void Trouble(float dt, Car c)
        {
            bool calm = c.kmh > 60f && !c.onPit;
            if (c.hit > 14f && !crashed) { crashed = true; hitAt = t; queue.Clear(); Say("crash", 3); var m = Make("d_ok", true); if (m != null) { m.prio = 3; m.until = t + 12f; m.gap = 1.2f; queue.Add(m); } hitN++; }
            else if (c.hit > 2.5f && t - hitAt > 6f) { hitAt = t; hitN++; Say(hitN >= 3 && Since("contact_again", 40f) ? "contact_again" : "contact", 2); Mood(-0.1f); if (hitN == 1 || c.wing <= 0.15f) { var m = c.wing > 0.15f ? null : Make("wing_ok", false); if (m != null && R() < 0.6f) { m.gap = 2.2f; Put(m, 1); m.until = t + 20f; } } }
            if (t - hitAt > 14f) crashed = false;
            if (c.wing > 0.3f && wingWas <= 0.3f) { Say("wing_bad", 2); } wingWas = c.wing;
            // sideways: caught, or not
            float a = Mathf.Abs(c.slip); if (a > 20f && c.kmh > 55f) { slipT += dt; slipMax = Mathf.Max(slipMax, a); }
            else if (slipT > 0) { if (a < 9f) { if (slipMax > 24f && slipMax < 75f && slipT > 0.25f && !c.offTrack && calm && Since("nice_save", 45f) && t - hitAt > 3f) { Say("nice_save", 1); Mood(0.06f); } slipT = slipMax = 0; } else if (c.kmh < 30f && slipMax > 75f) { Minor("spin"); slipT = slipMax = 0; } else if (slipMax > 100f) { Minor("spin"); slipT = slipMax = 0; } }
            offT = c.offTrack && !c.onPit ? offT + dt : 0; if (offT > 1.1f && t - offAgo > 12f) { offAgo = t; Minor("off"); }
        }
        void Minor(string id) { if (t - lastMinor < 5f) return; minorN = t - lastMinor < 80f ? minorN + 1 : 1; lastMinor = t; Mood(-0.06f); if (minorN >= 3) { minorN = 0; Say("mistakes", 1); } else if (Since(id, 12f)) Say(id, id == "spin" ? 2 : 1); }

        // ---- the stop: planned, asked about, argued about ----
        public float PerLap { get { return perLap > 0.002f ? perLap : g.L / 1000f * RaceLogic.WearPerKm[Mathf.Clamp(g.player.compound, 0, 4)] * 1.3f; } }
        // laps from now to the best moment for a stop (0: this lap), or -1: these go to the end
        public int StopIn(float wear) { if (!g.hasPit || LapsLeft < 2) return -1; float need = wear + PerLap * LapsLeft; if (need < 0.86f) return -1; int n = Mathf.Max(0, Mathf.FloorToInt((0.64f - wear) / PerLap)); return Mathf.Min(n, Mathf.Max(0, LapsLeft - 2)); }
        public int BestTyre()
        {
            float km = LapsLeft * g.L / 1000f; int pick = 2; for (int k = 0; k < 3; k++) if (km * RaceLogic.WearPerKm[k] * 1.25f < 0.8f) { pick = k; break; }
            if (g.wx != null && g.wx.on) { float w = 0; for (int k = 0; k < 6; k++) w += g.wx.ahead[k] / 6f; int b = RLWeather.Best(w); if (b > 2) pick = b; } return pick;
        }
        void Ask(string id, int prio, int tyre, string why) { var m = Say(id, prio); if (m == null) return; m.asks = true; ask = why; askTyre = tyre; askUntil = t + 20f; askedThisLap = true; if (why == "pit") Join(m, "pit_tyre", Tyre(nextTyre >= 0 ? nextTyre : tyre)); said["ask"] = t; }
        void Pit(float dt, Car c)
        {
            var me = g.player; bool stopNow = c.inStop || c.onPit;
            if (c.compound != compoundWas || wasPit && !c.onPit && c.wear < lastWear - 0.1f) { compoundWas = c.compound; }
            if (c.onPit && !wasPit) { boxing = false; askUntil = -1; refusedAt = -1; }
            if (!c.onPit && wasPit && g.control != RaceLogic.Control.Red && g.control != RaceLogic.Control.Waiting && c.stopTime > 0) { stops++; nextTyre = -1; wornSaid = goneSaid = false; refusedN = 0; wearLap = c.wear; Say(c.stopTime > 2.85f && c.stopTime < 4.5f ? "pit_slow" : "pit_out", 1); if (c.tyresMatter && c.tyre < -0.45f) { var m = Make("tyres_cold", false); if (m != null) { m.gap = 0.8f; Put(m, 1); } } }
            wasPit = c.onPit; lastWear = c.wear; if (stopNow || !g.hasPit || g.control == RaceLogic.Control.Red || g.control == RaceLogic.Control.Waiting) return;
            float entry = ToEntry, L = g.L; int left = LapsLeft;
            // your answer didn't come: they take it as a yes
            if (askUntil > 0 && t > askUntil) { askUntil = -1; if (ask == "pit" || ask == "tyre") { boxing = true; if (askTyre >= 0 && nextTyre < 0) nextTyre = askTyre; } ask = ""; }
            // the call, just before the pit entry
            if (boxing && entry < Mathf.Max(260f, me.v * 7f) && entry > 60f && !entryPassed && Since("box", 25f)) { Say("box", 3); }
            if (entry > L * 0.9f && Pos01(me.s) > 1f && !entryPassed) { entryPassed = true; if (boxing && left > 1) { Say("pit_missed", 2); Mood(-0.22f); } else boxing = false; } else if (entry < L * 0.85f) entryPassed = false;
            // is it time? (asked in the first half of the lap, so that there's time to talk about it)
            if (boxing || askedThisLap || left < 2 || entry < L * 0.25f || entry > L * 0.8f) { Worn(c); return; }
            bool slow = g.control == RaceLogic.Control.SafetyCar || g.control == RaceLogic.Control.Vsc; int n = StopIn(c.wear); if (n == 0 && c.wear < 0.85f && c.compound < 3 && g.wx != null && g.wx.on && g.wx.rainIn > 0 && g.wx.rainIn < 260f) n = 1; // (rain's coming: no point in new slicks now)
            if (refusedAt >= 0 && g.player.lapsDone < refusedAt) { Worn(c); return; }
            if (n == 0 || slow && n > 0 && c.wear > 0.3f || c.wing > 0.4f && left > 2) { if (g.control == RaceLogic.Control.Green || slow) Ask(refusedN > 0 && c.wear > 0.8f ? "told_you" : "pit_ask", 2, BestTyre(), "pit"); }
            else Worn(c);
        }
        void Worn(Car c)
        {
            if (c.compound > 2 && c.water > 0.05f) return; if (c.wear > 0.9f && !goneSaid && LapsLeft > 1) { goneSaid = true; Say("tyres_gone", 2); if (refusedN > 0) Mood(-0.2f); } else if (c.wear > 0.6f && !wornSaid) { wornSaid = true; if (refusedN == 0) Say("tyres_worn", 1); }
            if (refusedN > 0 && c.wear < 0.86f && LapsLeft == 1 && g.player.lapsDone > refusedAt - 1 && Since("you_were_right", 999f)) { refusedN = 0; Say("you_were_right", 1); Mood(0.3f); }
        }

        // ---- the weather ----
        void Weather(Car c)
        {
            var w = g.wx; if (w == null || !w.on || g.control == RaceLogic.Control.Red || g.control == RaceLogic.Control.Waiting) return;
            if (w.rainIn > 25f && w.rainIn < 320f && t - rainSaid > 400f) { rainSaid = t; float s = w.rainIn; if (R() < eng.slip * 1.5f) s *= R() < 0.5f ? 0.5f : 2.2f; Say("rain_soon", 1, Min(s)); }
            bool raining = w.meanRain > 0.06f; if (raining && !rainingWas && t > 20f) { if (Since("rain_now", 120f)) Say("rain_now", 2); } rainingWas = raining;
            if (t < airAt) return; airAt = t + 2f; if (c.onPit || boxing || t < askUntil || LapsLeft < 2 || !Since("ask", 55f)) return;
            float soon = (w.ahead[0] + w.ahead[2] + w.ahead[4]) / 3f; int best = RLWeather.Best(soon); bool wrong = (best > 2 || c.compound > 2) && best != c.compound && !(best < 3 && c.compound < 3) && RLWeather.Grip(best, soon) - RLWeather.Grip(c.compound, soon) > (Since("pit_out", 150f) && Since("pit_slow", 150f) ? 0.045f : 0.14f);
            if (!wrong || refusedAt >= 0 && g.player.lapsDone < refusedAt) return; Ask(best == 3 ? "to_inters" : best == 4 ? "to_wets" : "to_slicks", 2, best < 3 ? BestTyre() : best, "tyre");
        }

        // ---- the end ----
        void Finish(int p)
        {
            over = true; bool won = p == 1, pod = p <= 3, pts = p <= 10 && g.cars.Count > 12 || p <= g.cars.Count / 2; Say(won ? "win" : pod ? "podium" : pts ? "points" : "bad_finish", 3); var m = Make(pod ? "d_win" : pts ? "d_thanks" : "d_lost", true); if (m != null) { m.prio = 3; m.until = t + 25f; m.gap = 0.5f; queue.Add(m); }
        }

        // ---- one at a time, and not in the middle of a corner unless it matters ----
        void Speak()
        {
            if (wrongFix != null && t > wrongAt) { Put(wrongFix, 1); wrongFix = null; }
            if (now != null) { if (t < ends) { if (queue.Count > 0 && queue[0].prio == 3 && now.prio < 2 && !now.driver && now.pieces.Count > 0) { now = null; lastEnd = t; if (cut != null) cut(); } else return; } else { var d = now; now = null; lastEnd = t; if (d.asks) askUntil = t + 14f; if (d.then != null) d.then(); } }
            for (int i = queue.Count - 1; i >= 0; i--) if (t > queue[i].until) queue.RemoveAt(i);
            if (queue.Count == 0) return; var m = queue[0]; float wait = m.prio >= 2 ? m.gap : Mathf.Max(m.gap, lastId == m.id ? 3f : m.gap > 0.2f ? 1.6f : 0f); if (t - lastEnd < wait) return; if (m.prio < 2 && !over && started && m.gap > 0.2f && !Straight) return;
            queue.RemoveAt(0); now = m; lastId = m.id; ends = t + play(m);
        }
        public System.Action cut;

        // ======================================================================================== you, on the button
        public enum Wish { None, Gaps, Plan, Box, Stay, Soft, Medium, Hard, Inter, Wet, Weather, Check, Tyres, BadCar, BadTyres, BadDriver, Joke, TellJoke, Thanks, Sorry, Quiet, Talk, Yes, No, Check1, Where, LapsToGo }
        public static readonly string[] Spoken = { "", "Where is everyone?", "What's the plan?", "Box this lap", "Stay out longer", "Softs", "Mediums", "Hards", "Inters", "Full wets", "What's the weather doing?", "Check the car", "How are the tyres?", "The car", "The tyres", "Another driver", "Say something funny", "Tell me a joke", "Thank you", "Sorry", "Leave me alone", "You can talk again", "Yes", "No", "Radio check", "What position am I?", "How many laps to go?" };
        public void Do(Wish w, bool silent = false) // (silent: you said it yourself, into the microphone)
        {
            var me = g.player; if (w == Wish.None) return; if (over && w != Wish.Thanks && w != Wish.Sorry && w != Wish.Joke) return;
            System.Action<string> D = id => { if (!silent) Driver(id); }; bool fed = mood < -0.4f; lastEnd = Mathf.Min(lastEnd, t - 0.3f);
            switch (w)
            {
                case Wish.Yes: if (Asking == "") { D("d_copy"); return; } D("d_yes"); Yes(); return;
                case Wish.No: if (Asking == "") return; D("d_no"); No(); return;
                case Wish.Gaps: { D("d_gaps"); var a = Next(-1); var b = Next(1); if (a != null && Surname(a.code) != null) { Join(Reply("who_ahead", Name(a.code)), "gap_ahead", Gap(GapTo(a))); } if (b != null && Surname(b.code) != null) { Join(Reply("who_behind", Name(b.code)), "gap_behind", Gap(GapTo(b))); } infoAt = t + 30f; return; }
                case Wish.Where: D("d_gaps"); { var m = new Msg { id = "pos", by = eng, prio = 2, until = t + 12f, gap = 0.1f }; var q = Pos(Mathf.Max(1, pos)); m.pieces.Add(q); m.show = q.show; queue.Add(m); } return;
                case Wish.LapsToGo: D("d_plan"); Reply("laps_left", Laps(Mathf.Max(1, LapsLeft))); return;
                case Wish.Plan: { D("d_plan"); int n = boxing ? 0 : StopIn(me.wear); if (boxing) Reply("pit_ok_now"); else if (n < 0) Reply("pit_none"); else { Join(Reply("pit_plan", Laps(Mathf.Max(1, n + 1))), "pit_tyre", Tyre(nextTyre >= 0 ? nextTyre : BestTyre())); } return; }
                case Wish.Box: D("d_box"); if (!g.hasPit || LapsLeft < 1) return; if (Asking != "") { Yes(); return; } boxing = true; refusedAt = -1; if (nextTyre < 0) { int q = BestTyre(); Join(Reply("pit_ok_now"), "pit_tyre", Tyre(q)); } else Reply("pit_ok_now"); return;
                case Wish.Stay: D("d_no"); No(); return;
                case Wish.Soft: case Wish.Medium: case Wish.Hard: case Wish.Inter: case Wish.Wet: nextTyre = w - Wish.Soft; if (!silent) Driver("d_tyre", Tyre(nextTyre)); Reply("tyre_change", Tyre(nextTyre)); return;
                case Wish.Weather: { D("d_wx"); var x = g.wx; if (x == null || !x.on || x.meanRain < 0.03f && x.rainIn < 0 && x.meanLine < 0.03f) Reply("wx_dry"); else if (x.rainIn > 20f) Reply("rain_soon", Min(x.rainIn)); else Reply("wx_wet"); rainSaid = t; return; }
                case Wish.Check: D("d_check"); Reply(wingWas > 0.3f ? "wing_bad" : me.damage > 0.15f ? "car_hurt" : R() < 0.5f ? "car_ok" : "wing_ok"); return;
                case Wish.Tyres: D("d_tyreq"); Reply(me.wear > 0.85f ? "tyres_gone" : me.wear > 0.5f ? "tyres_worn" : "tyres_fine"); return;
                case Wish.BadCar: Rude("d_bad_car", silent, "re_car"); return;
                case Wish.BadTyres: if (me.wear > 0.7f) { D("d_bad_tyres"); Reply("tyres_worn"); } else Rude("d_bad_tyres", silent, "re_tyres"); return;
                case Wish.BadDriver: Rude("d_bad_driver", silent, "re_driver"); return;
                case Wish.Joke: D("d_joke"); Reply(fed ? "re_rude" : "joke_reply"); Mood(0.03f); return;
                case Wish.TellJoke: D("d_talk"); if (fed) Reply("mood_bad"); else Reply("joke"); return;
                case Wish.Thanks: D("d_thanks"); Reply("re_thanks"); Mood(0.3f); return;
                case Wish.Sorry: D("d_sorry"); Reply("re_sorry"); Mood(0.25f); return;
                case Wish.Quiet: D("d_quiet"); Reply("quiet"); quiet = true; Mood(-0.05f); return;
                case Wish.Talk: quiet = false; D("d_talk"); Reply("talk"); infoAt = t + 10f; return;
                case Wish.Check1: D("d_copy"); { var m = Make("radio_check", false); if (m != null) Put(m, 2); } return;
            }
        }
        // a moan: answered, unless it was rude
        void Rude(string id, bool silent, string answer) { Msg m = silent ? null : Driver(id); bool rude = m != null && m.show.Contains("****"); bool fed = mood < -0.4f; Mood(rude ? -0.12f : -0.03f); Reply(rude && R() < 0.6f ? "re_rude" : fed && R() < 0.5f ? "mood_bad" : answer); }
        void Yes() { bool weather = ask == "tyre"; boxing = true; askUntil = -1; if (askTyre >= 0 && (nextTyre < 0 || weather)) nextTyre = askTyre; ask = ""; if (now != null) now.asks = false; Reply("pit_in"); Mood(0.05f); }
        void No()
        {
            bool had = Asking != "" || boxing; askUntil = -1; ask = ""; boxing = false; if (now != null) now.asks = false; float wear = g.player.wear; refusedN++; refusedWear = wear; bool bad = wear > 0.66f || g.wx != null && g.wx.on && RLWeather.Grip(g.player.compound, g.player.isPlayer ? g.WaterUnder(g.player) : 0) < 0.8f;
            if (!had) { refusedAt = g.player.lapsDone + 2; Reply("pit_later"); return; }
            // (they were right to ask: they let you know; they can live with it: a new plan)
            if (bad || refusedN > 1) { Reply("pit_argue"); Mood(refusedN > 1 ? -0.35f : -0.2f); refusedAt = g.player.lapsDone + 1; } else { Reply("pit_later"); refusedAt = g.player.lapsDone + Mathf.Max(1, Mathf.FloorToInt((0.78f - wear) / PerLap)); }
        }
    }
}
