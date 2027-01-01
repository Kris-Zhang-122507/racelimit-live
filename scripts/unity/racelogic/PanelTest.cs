// Where the light panels stand on each circuit (PanelPlan.cs): how many, how far apart, how far off a driver sees them.
//   mcs -langversion:7.2 -out:/tmp/panels.exe Shim.cs PanelTest.cs ../../../unity/com.racelimit.game/Runtime/{PanelPlan,RaceLogic,RLWeather}.cs ; mono /tmp/panels.exe <circuit>.race.txt … (OUT=file.json for preview.mjs, PANELS=)
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Globalization; using RaceLimit;
static class PanelTest
{
    static void Main(string[] a)
    {
        foreach (var file in a)
        {
            var d = new Dictionary<string, float[]>(); foreach (var ln in File.ReadAllLines(file)) { var p = ln.Split(' '); d[p[0]] = p.Skip(1).Where(x => x.Length > 0).Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); }
            bool[] roof = null; if (d.ContainsKey("roof") && d["roof"].Length > 1) { roof = new bool[d["x"].Length]; for (int k = 0; k + 1 < d["roof"].Length; k += 2) for (int i = (int)d["roof"][k]; i <= (int)d["roof"][k + 1]; i++) roof[i] = true; }
            var s = PanelPlan.Places(d["x"], d["z"], d["wallL"], d["wallR"], d["L"][0], roof); float m = d["L"][0] / d["x"].Length; var gaps = s.Select((q, k) => (k + 1 < s.Count ? s[k + 1].i : s[0].i + d["x"].Length) - q.i).Select(g => g * m).ToList();
            Console.WriteLine("{0,-24} {1,2} panels, {2:0} to {3:0} m apart, seen from {4:0} m at least, {5:0} m on average, {6} on the left", Path.GetFileName(file), s.Count, gaps.Min(), gaps.Max(), s.Min(q => q.seen), s.Average(q => q.seen), s.Count(q => q.side > 0));
            var o = Environment.GetEnvironmentVariable("OUT"); if (o != null) File.WriteAllText(o, "[" + string.Join(",", s.Select(q => "[" + q.i + "," + q.side + "," + q.seen + "]")) + "]");
        }
    }
}
