// The player doing the things real players do, against RaceLogic: checks the other cars react sensibly.
//   mcs -langversion:7.2 -out:/tmp/pt.exe Shim.cs PlayerTest.cs ../../../unity/com.racelimit.game/Runtime/{RaceLogic,RLWeather}.cs && mono /tmp/pt.exe /tmp/spa.race.txt
//  1 formation lap: pass two cars, then ease off: they must come back past; nobody rolls backwards
//  2 formation lap: stop on the track: the cars behind must go round
//  3 under the safety car: pass a car, then ease off: it must come back past, and no penalty
//  4 stop, then reverse, on the racing line with cars behind: none of them may go backwards
using System; using System.Collections.Generic; using System.IO; using System.Linq; using RaceLimit;
static class PlayerTest
{
    static Dictionary<string, float[]> d;
    static RaceLogic New(int grid, List<string> log, Func<float> now, bool formation)
    {
        var g = new RaceLogic { L = d["L"][0], N = (int)d["N"][0], half = d["half"][0], line = d["line"], vline = d["vline"], wallL = d["wallL"], wallR = d["wallR"], laps = 5, level = 1, rnd = new Random(3), formation = formation };
        g.cornerS = d.ContainsKey("corners") ? d["corners"] : new float[0];
        g.say = (t, s) => log.Add(string.Format("{0,6:0.0}s  {1}", now(), t));
        for (int k = 0; k < grid; k++) { var c = new RaceLogic.Car { code = k == grid / 2 ? "YOU" : "C" + k, team = "T", teamIdx = k / 2, isPlayer = k == grid / 2, skill = 0.93f - k * 0.001f, launchDelay = 0.3f }; g.cars.Add(c); if (c.isPlayer) g.player = c; }
        g.Begin(); g.player.s = g.player.slotS; g.player.lat = g.player.slotLat; return g;
    }
    static void DriveTo(RaceLogic g, float vt, float lat, float dt, float acc = 12f) { var p = g.player; p.v += Math.Max(-35f * dt, Math.Min(acc * dt, vt - p.v)); p.lat += Math.Max(-3f * dt, Math.Min(3f * dt, lat - p.lat)); p.s += p.v * dt; }
    static int fails = 0; static void Check(bool ok, string what) { Console.WriteLine((ok ? "  ok    " : "  FAIL  ") + what); if (!ok) fails++; }
    static void Main(string[] a)
    {
        d = new Dictionary<string, float[]>(); foreach (var ln in File.ReadAllLines(a[0])) { var q = ln.Split(' '); d[q[0]] = q.Skip(1).Where(x => x.Length > 0).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); }
        const float dt = 0.01f; bool verbose = a.Length > 1;
        foreach (int test in new[] { 1, 2, 3, 4 })
        {
            float now = 0; var log = new List<string>(); var g = New(20, log, () => now, test <= 2); var p = g.player; float back = 0; float phase = 0, t0 = -1, doneT = -1; int startPen = 0; var prev = g.cars.ToDictionary(c => c, c => c.s); float minV = 99, maxSpread = 0; string slowest = "";
            Console.WriteLine(new[] { "", "1 formation lap: pass two cars, then ease off", "2 formation lap: stop on the track", "3 safety car: pass a car, then ease off", "4 race: stop, then reverse, with cars behind" }[test]);
            while (now < 500)
            {
                int i = g.IndexAt(p.s); float pace = Math.Min(d["vline"][i] * 0.72f, 50f);
                var ahead = g.cars[p.startPos - 1]; var ahead2 = g.cars[p.startPos - 2];
                if (test == 1)
                {
                    if (g.phase == RaceLogic.Phase.Formation)
                    {
                        if (phase == 0) { DriveTo(g, Math.Max(0, ahead.v + (ahead.s - p.s - 14f) * 0.6f), 0, dt); if (now > 45) phase = 1; }
                        else if (phase == 1) { DriveTo(g, pace * 1.35f, g.half - 1.2f, dt, 20f); if (p.s > ahead2.s + 5f) { phase = 2; t0 = now; } }
                        else { DriveTo(g, 0.55f * pace, g.half - 1.4f, dt); if (doneT < 0 && ahead.s > p.s + 3 && ahead2.s > p.s + 3) { doneT = now - t0; break; } }
                    }
                }
                else if (test == 2) { if (g.phase == RaceLogic.Phase.Formation) { if (now < 40) DriveTo(g, Math.Max(0, ahead.v + (ahead.s - p.s - 14f) * 0.6f), 0, dt); else { DriveTo(g, 0, 0, dt); if (t0 < 0 && p.v <= 0.01f) t0 = now; if (t0 > 0 && g.cars.Skip(p.startPos + 1).All(c => c.s > p.s + 3)) { doneT = now - t0; break; } } } }
                else if (g.phase == RaceLogic.Phase.Racing)
                {
                    if (test == 3)
                    {
                        var front = g.cars.Where(c => c != p && c.s > p.s).OrderBy(c => c.s).FirstOrDefault();
                        if (phase == 0) { DriveTo(g, front != null ? Math.Max(5, Math.Min(d["vline"][i] * 0.9f, front.v + (front.s - p.s - 15f) * 0.6f)) : pace, d["line"][i], dt, 14f); if (g.raceT > 20 && g.control == RaceLogic.Control.Green) g.DeploySafetyCar(); if (g.control == RaceLogic.Control.SafetyCar && g.controlT > 45) { phase = 1; tgt = front; } }
                        else if (phase == 1) { DriveTo(g, tgt.v + 9f, tgt.lat > 0 ? -g.half + 1.2f : g.half - 1.2f, dt, 20f); if (p.s > tgt.s + 5f) { phase = 2; t0 = now; } }
                        else { DriveTo(g, tgt.v * 0.75f, p.lat, dt); if (tgt.s > p.s + 3) { doneT = now - t0; break; } }
                    }
                    else
                    {
                        if (g.raceT < 12) DriveTo(g, d["vline"][i] * 0.85f, d["line"][i], dt, 12f);
                        else if (g.raceT < 16) DriveTo(g, 0, d["line"][i], dt); else if (g.raceT < 24) { p.v = -5f; p.s += p.v * dt; } else { doneT = 0; break; }
                    }
                }
                g.Step(dt, now); now += dt;
                if (g.phase == RaceLogic.Phase.Formation && now > 25) foreach (var c in g.cars) if (!c.isPlayer && !c.lined && c.slotS + g.L - c.s > 260f) { float want = Math.Min(d["vline"][g.IndexAt(c.s)] * 0.72f, 54f); if (c.v / want < minV) { minV = c.v / want; slowest = c.code + " at " + now.ToString("0") + "s"; } }
                foreach (var c in g.cars) { if (!c.isPlayer && g.phase != RaceLogic.Phase.Lights && prev[c] - c.s < 1000f) back = Math.Max(back, prev[c] - c.s); prev[c] = c.s; }
            }
            Check(doneT >= 0, test == 4 ? "got through it" : doneT >= 0 ? string.Format("they came past after {0:0.0} s", doneT) : "they never came past");
            Check(back < 0.002f, string.Format("no car went backwards (worst {0:0.000} m in a step)", back));
            Check(p.penalty == startPen, "no penalty (" + p.penalty + " s)");
            if (verbose) foreach (var l in log) Console.WriteLine("      " + l);
        }
        // the whole field's pace on a normal formation lap
        {
            float now = 0; var log = new List<string>(); var g = New(20, log, () => now, true); g.botPlayer = true; float worstGap = 0, slowT = 0, worstSlow = 0; string who = "";
            var slow = new Dictionary<RaceLogic.Car, float>();
            while (g.phase != RaceLogic.Phase.Lights && now < 600)
            {
                g.Step(dt, now); now += dt; if (g.phase != RaceLogic.Phase.Formation) continue;
                for (int k = 1; k < 20; k++) if (g.cars[k].slotS + g.L - g.cars[k].s > 260 && now > 25) worstGap = Math.Max(worstGap, g.cars[k - 1].s - g.cars[k].s);
                foreach (var c in g.cars) { if (c.lined || now < 25 || c.slotS + g.L - c.s < 260) continue; float want = Math.Min(d["vline"][g.IndexAt(c.s)] * 0.72f, 54f), t; slow.TryGetValue(c, out t); t = c.v < want * 0.6f ? t + dt : 0; slow[c] = t; if (t > worstSlow) { worstSlow = t; who = c.code; } }
            }
            Console.WriteLine("5 a normal formation lap: " + now.ToString("0") + " s"); bool tight = d["L"][0] < 3500; Check(worstGap < (tight ? 125 : 110), "biggest gap between two cars " + worstGap.ToString("0") + " m"); Check(worstSlow < (tight ? 18 : 14), "longest anyone went under 60% of the pace: " + worstSlow.ToString("0.0") + " s (" + who + ")");
        }
        Console.WriteLine(fails == 0 ? "all good" : fails + " failed"); Environment.Exit(fails);
    }
    static RaceLogic.Car tgt;
}
