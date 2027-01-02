// What's said on the radio in a whole race: the engineer (TeamRadio) watches a race where a driver like the others has the player's car.
//   mcs -langversion:7.2 -out:/tmp/radio.exe Shim.cs RadioTest.cs ../../../unity/com.racelimit.game/Runtime/{RaceLogic,RLWeather,TeamRadio}.cs
//   mono /tmp/radio.exe <circuit>.race.txt <lines.txt> [laps=12] [weather 0 dry 1 changeable 2 wet] [engineer 0-19] [answers: yes no none] [seed=1] [print 0/1] [talk 0-2]
using System; using System.Collections.Generic; using System.IO; using System.Linq; using RaceLimit;
static class RadioTest
{
    static int Main(string[] a)
    {
        var d = new Dictionary<string, float[]>(); foreach (var ln in File.ReadAllLines(a[0])) { var p = ln.Split(' '); d[p[0]] = p.Skip(1).Where(x => x.Length > 0).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); }
        var script = new RadioScript(File.ReadAllText(a[1])); int laps = a.Length > 2 ? int.Parse(a[2]) : 12, plan = a.Length > 3 ? int.Parse(a[3]) : 0, who = a.Length > 4 ? int.Parse(a[4]) : 0, seed = a.Length > 6 ? int.Parse(a[6]) : 1, talk = a.Length > 8 ? int.Parse(a[8]) : 1; string ans = a.Length > 5 ? a[5] : "yes"; bool print = a.Length <= 7 || a[7] == "1";
        var rnd = new Random(seed * 977); var g = new RaceLogic { L = d["L"][0], N = (int)d["N"][0], half = d["half"][0], line = d["line"], vline = d["vline"], wallL = d["wallL"], wallR = d["wallR"], laps = laps, level = 2, rnd = rnd };
        if (d.ContainsKey("corners")) g.cornerS = d["corners"];
        if (d.ContainsKey("pit")) { var p = d["pit"]; g.hasPit = true; g.pitEntryS = p[0]; g.pitExitS = p[1]; g.pitLen = p[2]; g.limFrom = p[3]; g.limTo = p[4]; g.pitSide = (int)p[5]; g.pitSpan = ((g.pitExitS - g.pitEntryS) % g.L + g.L) % g.L; } if (d.ContainsKey("boxes")) g.boxPd = d["boxes"];
        float lap = 0; for (int i = 0; i < g.N; i++) lap += g.L / g.N / Math.Max(10f, g.vline[i]); g.wx = new RLWeather(d["x"], d["z"], g.L, plan, 0.5f, laps * lap * 1.1f + 100f, rnd);
        for (int k = 0; k < 20; k++) { var c = new RaceLogic.Car { code = k == 10 ? "YOU" : TeamRadio.Codes[k == 0 ? 10 : k], team = "T" + k / 2, teamIdx = k / 2, isPlayer = k == 10, skill = RaceLogic.LevelSkill(2) * (1f - k * 0.0015f), launchDelay = 0.2f + 0.2f * (float)rnd.NextDouble() }; g.cars.Add(c); if (k == 10) g.player = c; }
        g.botPlayer = true; foreach (var c in g.cars) c.compound = g.StartCompound(c); g.Begin();
        string ld = Environment.GetEnvironmentVariable("LISTS"); var have = new Dictionary<string, HashSet<string>>(); var lost = new HashSet<string>(); Func<string, HashSet<string>> Of = n => { HashSet<string> h; if (!have.TryGetValue(n, out h)) have[n] = h = new HashSet<string>(File.ReadAllLines(ld + "/" + n + "_list.txt").Select(x => x.Split(new[] { ' ' }, 3)[2])); return h; };
        var r = new TeamRadio(g, Engineer.All[who], script, new Random(seed)) { driver = "Sam", language = 2, talk = talk }; float now = 0; const float dt = 0.02f; var count = new Dictionary<string, int>(); int said = 0, corner = 0; float talked = 0, askAt = -1, lastLapT = -1, bestLap = -1, lapAt = 0, stopT = 0; int lastLap = 0, over = 0; float busyTill = -1; var est = r.play;
        r.play = m => { if (ld != null) { var h = Of(m.driver ? "drivera" : m.by.voice); foreach (var q in m.pieces) if (!h.Contains(q.mood + "|" + q.say)) lost.Add(q.mood + "|" + q.say); } float s = est(m); said++; talked += s; int n; count.TryGetValue(m.id, out n); count[m.id] = n + 1; if (now < busyTill - 0.5f) over++; busyTill = now + s; if (m.prio < 2 && !m.driver && g.inCorner[g.IndexAt(g.player.s)]) corner++; if (print) Console.WriteLine("{0,5:0} s lap {1,2} P{2,-2} {3,-12} {4}", g.raceT, g.player.lapsDone + 1, g.PositionOf(g.player), m.driver ? "YOU" : r.eng.First, m.show); return s; };
        var me = g.player; var wishes = new[] { TeamRadio.Wish.Gaps, TeamRadio.Wish.Plan, TeamRadio.Wish.Weather, TeamRadio.Wish.Check, TeamRadio.Wish.Tyres, TeamRadio.Wish.BadCar, TeamRadio.Wish.BadTyres, TeamRadio.Wish.BadDriver, TeamRadio.Wish.Joke, TeamRadio.Wish.TellJoke, TeamRadio.Wish.Thanks, TeamRadio.Wish.Sorry, TeamRadio.Wish.Quiet, TeamRadio.Wish.Talk, TeamRadio.Wish.Where, TeamRadio.Wish.LapsToGo, TeamRadio.Wish.Inter }; float wishAt = 90; int wi = seed; bool wasPit = false; float maxMood = 0, minMood = 0; int trouble = 0;
        while (now < 3 * 3600)
        {
            me.pitAt = 9f; me.wantPit = r.boxing; if (r.boxing && r.nextTyre >= 0) me.nextCompound = r.nextTyre; else if (r.boxing) me.nextCompound = r.BestTyre();
            g.wx.Step(dt, g.cars.Count(c => !c.retired)); g.Step(dt, now); now += dt; if ((int)(now * 5) != (int)((now - dt) * 5)) g.Order(); if (float.IsNaN(me.s)) { Console.WriteLine("NaN"); return 2; }
            if (me.lapsDone != lastLap) { lastLap = me.lapsDone; lastLapT = g.raceT - lapAt; lapAt = g.raceT; if (stopT <= 0 && (bestLap < 0 || lastLapT < bestLap)) bestLap = lastLapT; stopT = 0; }
            if (me.inBox) stopT += dt; float st = me.inPit ? 0 : stopT > 0 ? 2.5f : 0;
            r.Step(dt, new TeamRadio.Car { wear = me.wear, damage = me.damage, water = g.WaterUnder(me), batt = 0.5f, kmh = me.v * 3.6f, compound = me.compound, laps = me.lapsDone + (g.phase == RaceLogic.Phase.Racing ? 1 : 0), onPit = me.inPit, inStop = me.inBox, lastLap = lastLapT, bestLap = bestLap, stopTime = stopT > 0 ? 2.5f : 0, slip = me.trouble == 2 ? 90 : 0, offTrack = me.trouble == 1, hit = me.trouble == 3 && trouble != 3 ? 20 : 0 }); trouble = me.trouble;
            if (r.Asking != "") { if (askAt < 0) askAt = now + 3; if (now > askAt && ans != "none") { r.Do(ans == "yes" ? TeamRadio.Wish.Yes : TeamRadio.Wish.No); askAt = -1; } } else askAt = -1;
            if (g.phase == RaceLogic.Phase.Racing && g.raceT > wishAt && ans != "none") { wishAt = g.raceT + 120; r.Do(wishes[wi++ % wishes.Length]); } maxMood = Math.Max(maxMood, r.mood); minMood = Math.Min(minMood, r.mood);
            if ((me.finished || me.retired) && (lapAt -= 0) >= 0 && r.now == null && g.raceT > 0 && count.Keys.Any(k => k == "win" || k == "podium" || k == "points" || k == "bad_finish" || k == "retire") && now > busyTill + 4) break; if (g.raceOver && now > busyTill + 30) break;
        }
        Console.WriteLine("== {0} ({1}), {2} laps, {3:0} min: {4} messages ({5:0.0} a lap), {6:0}% of the time; {7} small ones begun in a corner, {8} overlapping; stops {9}; mood {10:0.0} to {11:0.0}", r.eng.name, r.eng.Kind, laps, g.raceT / 60, said, said / (float)Math.Max(1, me.lapsDone), 100 * talked / g.raceT, corner, over, r.stops, minMood, maxMood);
        if (lost.Count > 0) Console.WriteLine("NO SOUND FOR: " + string.Join("; ", lost)); return 0;
    }
}
