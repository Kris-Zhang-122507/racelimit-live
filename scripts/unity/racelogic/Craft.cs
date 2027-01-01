// How the other cars race: whole races at a circuit, several seeds, and what a viewer would notice.
//   mcs -langversion:7.2 -out:/tmp/craft.exe Shim.cs Craft.cs ../../../unity/com.racelimit.game/Runtime/{RaceLogic,RLWeather}.cs && mono /tmp/craft.exe /tmp/spa.race.txt [laps=6] [seeds=4] [level=1] [trace]
// three wide in a corner, cars inside each other, places changed (and where), how they brake and move across the road.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using RaceLimit;
static class Craft
{
    const float LEN = 5.45f, WID = 1.9f;
    static void Main(string[] a)
    {
        var d = new Dictionary<string, float[]>(); foreach (var ln in File.ReadAllLines(a[0])) { var q = ln.Split(' '); d[q[0]] = q.Skip(1).Where(x => x.Length > 0).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); }
        int laps = a.Length > 1 ? int.Parse(a[1]) : 6, seeds = a.Length > 2 ? int.Parse(a[2]) : 4, level = a.Length > 3 ? int.Parse(a[3]) : 1; bool trace = a.Length > 4;
        float L = d["L"][0]; int N = (int)d["N"][0]; var vl = d["vline"]; const float dt = 0.02f;
        float t3T1 = 0, t3 = 0, t2c = 0, inside = 0, insideDeep = 0, carT = 0, latMax = 0, decMax = 0, latJerk = 0; int widest = 0, widestT1 = 0, passes = 0, passCorner = 0, pass1 = 0, retired = 0, mistakes = 0, stops = 0, latN = 0; float best = 999, median = 0, gap10 = 0, offT = 0; int nBest = 0; float slowLap1 = 0; int contacts = 0;
        float apex1 = d.ContainsKey("corners") && d["corners"].Length > 0 ? d["corners"][0] : 300;
        for (int seed = 1; seed <= seeds; seed++)
        {
            var g = new RaceLogic { L = L, N = N, half = d["half"][0], line = d["line"], vline = vl, wallL = d["wallL"], wallR = d["wallR"], laps = laps, level = level, rnd = new Random(seed), botPlayer = true, formation = false, safetyCars = false };
            g.cornerS = d.ContainsKey("corners") ? d["corners"] : new float[0];
            if (d.ContainsKey("pit")) { var p = d["pit"]; g.hasPit = true; g.pitEntryS = p[0]; g.pitExitS = p[1]; g.pitLen = p[2]; g.limFrom = p[3]; g.limTo = p[4]; g.pitSide = (int)p[5]; g.pitSpan = ((g.pitExitS - g.pitEntryS) % L + L) % L; g.boxPd = d.ContainsKey("boxes") ? d["boxes"] : new float[0]; }
            var rnd = new Random(seed + 7);
            for (int k = 0; k < 20; k++)
            {
                var c = new RaceLogic.Car { code = "C" + (k + 1), team = "T" + k / 2, teamIdx = k / 2, isPlayer = k == 10 };
                c.skill = RaceLogic.LevelSkill(level) * (1f - (k / 2) * 0.0028f + ((float)rnd.NextDouble() - 0.5f) * 0.012f); c.launchDelay = 0.16f + (float)rnd.NextDouble() * 0.4f;
                g.cars.Add(c); if (c.isPlayer) g.player = c;
            }
            foreach (var c in g.cars) c.compound = g.StartCompound(c);
            g.Begin(); g.player.s = g.player.slotS; g.player.lat = g.player.slotLat;
            var pv = g.cars.ToDictionary(c => c, c => 0f); var plr = g.cars.ToDictionary(c => c, c => 0f); var pt = g.cars.ToDictionary(c => c, c => 0); var lap2 = false; var touching = new HashSet<long>(); float now = 0;
            var ahead = new Dictionary<long, bool>(); int lastPr = -1;
            while (now < 7200)
            {
                g.Step(dt, now); now += dt; if (g.phase != RaceLogic.Phase.Racing && g.phase != RaceLogic.Phase.Finished) continue;
                var run = g.cars.Where(c => !c.inPit && !c.retired && !c.finished).ToList();
                if (trace && seed == 1 && g.raceT < 24 && (int)(g.raceT / 1f) != lastPr) { lastPr = (int)g.raceT; Console.WriteLine("t={0:0}  {1}", g.raceT, string.Join(" ", g.cars.OrderByDescending(c => c.s).Take(20).Select(c => string.Format("{0}:{1:0}/{2:0.0}/{3:0}", c.code, c.s, c.lat, c.v)))); }
                foreach (var c in run)
                {
                    carT += dt; int i = g.IndexAt(c.s); if (c.trouble == 0) { decMax = Math.Max(decMax, (pv[c] - c.v) / dt); latMax = Math.Max(latMax, Math.Abs(c.latRate)); latJerk += Math.Abs(c.latRate - plr[c]) / dt; latN++; if (Math.Abs(c.lat) > g.half - 0.6f) offT += dt; }
                    pv[c] = c.v; plr[c] = c.latRate; if (c.trouble != 0 && pt[c] == 0) mistakes++; pt[c] = c.trouble;
                    bool corner = vl[i] < 58f; float toT1 = apex1 - c.s; bool t1 = toT1 < 60 && toT1 > -30;
                    int beside = 1; var lats = new List<float> { c.lat };
                    foreach (var o in run)
                    {
                        if (o == c) continue; float gap = g.Wrapped(o.s - c.s), dl = o.lat - c.lat;
                        if (Math.Abs(gap) < LEN * 0.75f && lats.All(q => Math.Abs(q - o.lat) > 1.3f)) { lats.Add(o.lat); beside++; }
                        if (o.startPos > c.startPos && Math.Abs(gap) < LEN && Math.Abs(dl) < WID)
                        {
                            float depth = Math.Min(LEN - Math.Abs(gap), WID - Math.Abs(dl)); if (c.trouble == 0 && o.trouble == 0) { if (depth > 0.05f) inside += dt; if (depth > 0.4f) insideDeep += dt; }
                            long key = c.startPos * 100 + o.startPos; if (touching.Add(key)) { contacts++; if (Environment.GetEnvironmentVariable("HITS") != null && c.trouble == 0 && o.trouble == 0) { var r = gap > 0 ? c : o; var f = gap > 0 ? o : c; int ii = g.IndexAt(r.s); Console.WriteLine("seed {0} t={1:0.0} {2}>{3} gap {4:0.0} dlat {5:0.00} v {6:0}/{7:0} lat {8:0.0}/{9:0.0} rate {10:0.0}/{11:0.0} {12} toB {13:0} pass {14}/{15} want {16:0.0}/{17:0.0} lunge {18} n {19}", seed, g.raceT, r.code, f.code, Math.Abs(gap), Math.Abs(dl), r.v, f.v, r.lat, f.lat, r.offRate, f.offRate, g.inCorner[ii] ? "corner" : "straight", g.toBrake[ii], r.passSide, f.passSide, r.offWant, f.offWant, r.lunge, beside); } }
                        }
                        else if (o.startPos > c.startPos) touching.Remove(c.startPos * 100 + o.startPos);
                    }
                    if (beside >= 3 && corner) { t3 += dt; widest = Math.Max(widest, beside); } if (beside >= 3 && t1) { t3T1 += dt; widestT1 = Math.Max(widestT1, beside); }
                    if (beside == 2 && corner) t2c += dt;
                }
                // places changed on the road (a full car length ahead)
                for (int x = 0; x < run.Count; x++) for (int y = x + 1; y < run.Count; y++)
                {
                    float gp = run[x].s - run[y].s; if (Math.Abs(gp) < LEN) continue; long key = run[x].startPos * 100 + run[y].startPos; bool was;
                    if (ahead.TryGetValue(key, out was) && was != gp > 0 && run[x].trouble == 0 && run[y].trouble == 0 && Math.Abs(gp) < 40) { var w = gp > 0 ? run[x] : run[y]; if (w.lapsDone < 1) pass1++; else { passes++; if (vl[g.IndexAt(w.s)] < 50f) passCorner++; } }
                    ahead[key] = gp > 0;
                }
                if (g.raceOver && g.cars.All(c => c.finished || c.retired)) break;
            }
            retired += g.cars.Count(c => c.retired); stops += g.cars.Sum(c => c.stops); g.Order(); var fin = g.order.Where(c => c.finished).ToList();
            best = Math.Min(best, g.cars.Where(c => c.bestLap > 0).Min(c => c.bestLap)); if (fin.Count > 9) gap10 += (g.EstimatedTime(fin[9]) - g.EstimatedTime(fin[0])) / seeds;
        }
        Console.WriteLine("{0,-24} 3+ wide at T1 {1,5:0.0} s (widest {2}) · 3+ wide in corners {3,5:0.0} s (widest {4}) · two wide in corners {5,5:0} s", Path.GetFileName(a[0]).Split('.')[0], t3T1 / seeds, widestT1, t3 / seeds, widest, t2c / seeds);
        Console.WriteLine("{0,-24} overlapping {1:0.0} s ({2:0.0} s deep), touches {3:0.0} · passes lap 1 {4:0}, then {5:0.0}/lap ({6:0}% in slow bits) · mistakes {7:0.0} out {8:0.0} stops {9:0.0} · best lap {10:0.0} · P1-P10 {11:0.0} s", "", inside / seeds, insideDeep / seeds, (float)contacts / seeds, (float)pass1 / seeds, (float)passes / seeds / (laps - 1), 100f * passCorner / Math.Max(1, passes), (float)mistakes / seeds, (float)retired / seeds, (float)stops / seeds, best, gap10);
        Console.WriteLine("{0,-24} hardest braking {1:0.0} m/s², fastest across {2:0.0} m/s, average change across {3:0.00} m/s², at the edge {4:0.0} s", "", decMax, latMax, latJerk / latN, offT / seeds);
    }
}
