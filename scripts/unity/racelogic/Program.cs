// Runs whole races of RaceLogic (the Unity version's race rules and other drivers) on a real circuit, outside Unity,
// with the player's car driven like the others, and checks what happens: the formation lap ends with everyone in
// their slot, nobody gets stuck, the pit stops happen, nobody passes under the safety car, the race finishes.
//   python3 prep.py spa-francorchamps > /tmp/spa.race.txt
//   mcs -langversion:7.2 -out:/tmp/race.exe Shim.cs Program.cs ../../../unity/com.racelimit.game/Runtime/{RaceLogic,RLWeather}.cs && mono /tmp/race.exe /tmp/spa.race.txt [laps] [level] [seed] [sc-at-lap] [grid]
using System; using System.Collections.Generic; using System.IO; using System.Linq;
using RaceLimit;

static class Program
{
    static int Main(string[] a)
    {
        var d = new Dictionary<string, float[]>();
        foreach (var ln in File.ReadAllLines(a[0])) { var p = ln.Split(' '); d[p[0]] = p.Skip(1).Where(x => x.Length > 0).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); }
        int laps = a.Length > 1 ? int.Parse(a[1]) : 10, level = a.Length > 2 ? int.Parse(a[2]) : 1, seed = a.Length > 3 ? int.Parse(a[3]) : 1;
        int scLap = a.Length > 4 ? int.Parse(a[4]) : -1, grid = a.Length > 5 ? int.Parse(a[5]) : 20;
        var g = new RaceLogic { L = d["L"][0], N = (int)d["N"][0], half = d["half"][0], line = d["line"], vline = d["vline"], wallL = d["wallL"], wallR = d["wallR"], laps = laps, level = level, rnd = new Random(seed), botPlayer = true };
        g.cornerS = d.ContainsKey("corners") ? d["corners"] : new float[0];
        if (d.ContainsKey("pit")) { var p = d["pit"]; g.hasPit = true; g.pitEntryS = p[0]; g.pitExitS = p[1]; g.pitLen = p[2]; g.limFrom = p[3]; g.limTo = p[4]; g.pitSide = (int)p[5]; g.pitSpan = ((g.pitExitS - g.pitEntryS) % g.L + g.L) % g.L; g.boxPd = d.ContainsKey("boxes") ? d["boxes"] : new float[0]; }
        float now = 0; var log = new List<string>();
        g.say = (t, s) => log.Add(string.Format("{0,7:0.0}s  {1}", now, t));
        var rnd = new Random(seed + 7);
        string[] codes = { "KAI", "ROS", "VEL", "MAR", "KES", "TRE", "NOV", "AST", "AXI", "OMR", "HAL", "CYO", "VOR", "TEX", "ORB", "ITA", "MER", "IDA", "BRA", "VOX" };
        for (int k = 0; k < grid; k++)
        {
            var c = new RaceLogic.Car { code = k == grid / 2 ? "YOU" : codes[k], team = "T" + (k / 2), teamIdx = k / 2, isPlayer = k == grid / 2 };
            c.skill = RaceLogic.LevelSkill(level) * (1f - k * 0.0011f) * (0.997f + (float)rnd.NextDouble() * 0.006f); c.launchDelay = 0.16f + (float)rnd.NextDouble() * 0.4f;
            g.cars.Add(c); if (c.isPlayer) g.player = c;
        }
        foreach (var c in g.cars) c.compound = g.StartCompound(c);
        g.Begin(); g.player.s = g.player.slotS; g.player.lat = g.player.slotLat;
        int lightsAt = -1; float formEnd = -1; bool scDone = false; int scPasses = 0, pitStops = 0, mistakes = 0; float stuckWorst = 0;
        var stillT = new Dictionary<RaceLogic.Car, float>(); var prevOrder = new List<RaceLogic.Car>();
        g.onGridReady = () => { formEnd = now; log.Add(string.Format("{0,7:0.0}s  -- formation lap done; player in slot: {1}", now, g.PlayerInSlot())); };
        g.onLightsOut = () => { lightsAt = (int)now; log.Add(string.Format("{0,7:0.0}s  -- lights out", now)); };
        const float dt = 0.01f; int prevStops = 0; var prevTrouble = g.cars.ToDictionary(c => c, c => 0);
        while (now < 6 * 3600)
        {
            g.Step(dt, now); now += dt;
            if (Environment.GetEnvironmentVariable("DBG") != null && Math.Abs(now - float.Parse(Environment.GetEnvironmentVariable("DBG"))) < dt / 2) foreach (var c in g.cars) Console.WriteLine("{0} s={1:0.0} slot+L={2:0.0} lat={3:0.0} v={4:0.0} lined={5}", c.code, c.s, c.slotS + g.L, c.lat, c.v, c.lined);
            foreach (var c in g.cars) { if (float.IsNaN(c.s) || float.IsNaN(c.lat) || float.IsNaN(c.v)) { Console.WriteLine("NaN " + c.code + " at " + now); return 2; } }
            if (g.phase == RaceLogic.Phase.Racing || g.phase == RaceLogic.Phase.Finished)
            {
                if (!scDone && scLap > 0 && g.Leader().lapsDone >= scLap) { scDone = true; g.DeploySafetyCar(); log.Add(string.Format("{0,7:0.0}s  -- (test) safety car sent out", now)); }
                foreach (var c in g.cars)
                {
                    if (c.trouble != prevTrouble[c]) { if (c.trouble != 0) { mistakes++; log.Add(string.Format("{0,7:0.0}s  {1} trouble {2} lap {3}", now, c.code, c.trouble == 1 ? "wide" : c.trouble == 2 ? "spin" : "CRASH", c.lapsDone + 1)); } prevTrouble[c] = c.trouble; }
                    bool expected = g.control == RaceLogic.Control.Red || g.control == RaceLogic.Control.Waiting || g.resuming || c.retired || c.inBox || c.finished || c.trouble == 2 || g.raceT < 3f;
                    float t; stillT.TryGetValue(c, out t); t = c.v < 1f && !expected ? t + dt : 0; stillT[c] = t; stuckWorst = Math.Max(stuckWorst, t);
                    if (t > 20f && t - dt <= 20f && g.control != RaceLogic.Control.Red && g.control != RaceLogic.Control.Waiting && !g.resuming) log.Add(string.Format("{0,7:0.0}s  !! {1} stuck at s={2:0} lat={3:0.0} inPit={4} pd={5:0}", now, c.code, c.s, c.lat, c.inPit, c.pd));
                }
                // order changes on the track while the safety car is out (not in the pit lane, not cars in trouble)
                if (g.control == RaceLogic.Control.SafetyCar && g.controlT > 25f)
                {
                    var run = g.cars.Where(c => !c.inPit && !c.retired && c.trouble == 0 && !c.finished).OrderByDescending(c => c.s).ToList();
                    if (prevOrder.Count > 0) for (int k = 0; k + 1 < run.Count; k++) { int ia = prevOrder.IndexOf(run[k]), ib = prevOrder.IndexOf(run[k + 1]); if (ia >= 0 && ib >= 0 && ia > ib) { scPasses++; if (scPasses < 6) log.Add(string.Format("{0,7:0.0}s  !! {1} passed {2} under the safety car", now, run[k].code, run[k + 1].code)); } }
                    prevOrder = run;
                }
                else prevOrder.Clear();
                int stops = g.cars.Sum(c => c.stops); if (stops > prevStops) { foreach (var c in g.cars) { } prevStops = stops; }
                if (g.raceOver && g.cars.All(c => c.finished || c.retired)) break;
            }
        }
        g.Order();
        foreach (var l in log) Console.WriteLine(l);
        Console.WriteLine("\nformation lap {0:0} s · race {1:0.0} min · stops {2} · mistakes {3} · passes under SC {4} · longest unexpected stop {5:0.0} s", formEnd, g.raceT / 60, g.cars.Sum(c => c.stops), mistakes, scPasses, stuckWorst);
        int pos = 1;
        foreach (var c in g.order) Console.WriteLine("{0,2} {1} {2,9} best {3,6:0.000} stops {4} tyre {5} wear {6:0.00} dmg {7:0.00}{8}", pos++, c.code, c.retired ? "DNF" : c.finished ? Fmt(g.EstimatedTime(c)) : "running", c.bestLap, c.stops, "SMHIW"[c.compound], c.wear, c.damage, c.penalty > 0 ? " +" + c.penalty + "s" : "");
        return scPasses > 0 || stuckWorst > 20f ? 1 : 0;
    }
    static string Fmt(float t) { int m = (int)(t / 60); return m + ":" + (t - m * 60).ToString("00.000"); }
}
