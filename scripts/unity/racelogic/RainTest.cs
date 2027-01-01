// Races in the rain (RLWeather + RaceLogic): who changes tyres when, whether it pays, and that nobody gets stuck.
//   python3 prep.py spa-francorchamps > /tmp/spa.race.txt ; mcs -langversion:7.2 -out:/tmp/rain.exe Shim.cs RainTest.cs ../../../unity/com.racelimit.game/Runtime/{RaceLogic,RLWeather}.cs
//   mono /tmp/rain.exe <circuit>.race.txt [laps=10] [plan 0 dry 1 changeable 2 wet] [seeds=3] [story: 1 prints each lap]
using System; using System.Collections.Generic; using System.IO; using System.Linq; using RaceLimit;
static class RainTest
{
    static int Main(string[] a)
    {
        var d = new Dictionary<string, float[]>(); foreach (var ln in File.ReadAllLines(a[0])) { var p = ln.Split(' '); d[p[0]] = p.Skip(1).Where(x => x.Length > 0).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); }
        int laps = a.Length > 1 ? int.Parse(a[1]) : 10, plan = a.Length > 2 ? int.Parse(a[2]) : 1, seeds = a.Length > 3 ? int.Parse(a[3]) : 3, bad = 0; bool story = a.Length > 4;
        for (int seed = 1; seed <= seeds; seed++)
        {
            var rnd = new Random(seed * 977); var g = new RaceLogic { L = d["L"][0], N = (int)d["N"][0], half = d["half"][0], line = d["line"], vline = d["vline"], wallL = d["wallL"], wallR = d["wallR"], laps = laps, level = 2, rnd = new Random(seed), botPlayer = true, cornerS = d.ContainsKey("corners") ? d["corners"] : new float[0] };
            if (d.ContainsKey("pit")) { var p = d["pit"]; g.hasPit = true; g.pitEntryS = p[0]; g.pitExitS = p[1]; g.pitLen = p[2]; g.limFrom = p[3]; g.limTo = p[4]; g.pitSide = (int)p[5]; g.pitSpan = ((g.pitExitS - g.pitEntryS) % g.L + g.L) % g.L; g.boxPd = d["boxes"]; }
            float lap = 0; for (int i = 0; i < g.N; i++) lap += g.L / g.N / Math.Max(10f, g.vline[i]); g.wx = new RLWeather(d["x"], d["z"], g.L, plan, 0.5f, laps * lap * 1.1f + 100f, rnd);
            for (int k = 0; k < 20; k++) { var c = new RaceLogic.Car { code = k == 10 ? "YOU" : "C" + k.ToString("00"), team = "T" + k / 2, teamIdx = k / 2, isPlayer = k == 10, skill = RaceLogic.LevelSkill(2) * (1f - k * 0.0011f), launchDelay = 0.2f + 0.02f * k }; g.cars.Add(c); if (c.isPlayer) g.player = c; }
            foreach (var c in g.cars) c.compound = g.StartCompound(c); g.Begin(); g.player.s = g.player.slotS; g.player.lat = g.player.slotLat;
            float now = 0; const float dt = 0.02f; int lastLap = -1, trouble = 0, crashes = 0, shown = 0; float stuck = 0; var still = new Dictionary<RaceLogic.Car, float>(); var was = new Dictionary<RaceLogic.Car, int>(); var said = new List<string>();
            g.say = (t, s) => { if (t.Contains("afety")) said.Add(t); };
            while (now < 4 * 3600)
            {
                g.wx.Step(dt, g.cars.Count(c => !c.retired)); g.Step(dt, now); now += dt;
                if (g.phase != RaceLogic.Phase.Racing && g.phase != RaceLogic.Phase.Finished) continue;
                foreach (var c in g.cars) { if (float.IsNaN(c.s)) { Console.WriteLine("NaN"); return 2; } int w; was.TryGetValue(c, out w); if (c.trouble != w) { was[c] = c.trouble; if (c.trouble != 0) trouble++; if (c.trouble == 3) crashes++; } bool ok = c.retired || c.inBox || c.finished || c.trouble != 0 || g.raceT < 4f; float t; still.TryGetValue(c, out t); t = c.v < 1f && !ok ? t + dt : 0; still[c] = t; stuck = Math.Max(stuck, t); }
                int ld = g.Leader().lapsDone; if (ld != lastLap) { lastLap = ld; if (story) Console.WriteLine("  lap {0,2}  rain {1:0.00}  road {2:0.00} (off line {3:0.00})  {4}   last lap {5:0.0}   out {6} in {7}", ld + 1, g.wx.meanRain, g.wx.meanLine, g.wx.meanWater, string.Join("", g.cars.OrderByDescending(c => c.s).Select(c => c.retired ? "x" : "SMHIW".Substring(c.compound, 1) + (c.wantPit || c.inPit ? "*" : ""))), g.Leader().bestLap, Math.Round(g.wx.rainIn), Math.Round(g.wx.stopsIn)); shown++; }
                if (g.raceOver && g.cars.All(c => c.finished || c.retired)) break;
            }
            Console.WriteLine("seed {0}: race {1:0.0} min, dry laps would be {2:0.0} min, stops {3}, trouble {4} (crashes {5}), longest stop on track {6:0.0} s{7}", seed, g.raceT / 60, laps * lap / 0.95f / 60, string.Join("", g.cars.Select(c => c.stops.ToString())), trouble, crashes, stuck, said.Count > 0 ? ", safety car" : ""); if (stuck > 20) bad++;
        }
        return bad;
    }
}
