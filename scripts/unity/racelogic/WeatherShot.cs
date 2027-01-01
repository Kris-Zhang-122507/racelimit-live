// The weather at some moment, for a picture of it (WX=file.json of scripts/unity/pbr/preview.mjs).
//   mcs -langversion:7.2 -out:/tmp/wxshot.exe Shim.cs WeatherShot.cs ../../../unity/com.racelimit.game/Runtime/RLWeather.cs ; mono /tmp/wxshot.exe <circuit>.race.txt <plan> <seed> <seconds the session lasts> <out prefix> <time> …
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Globalization; using RaceLimit;
static class WeatherShot
{
    static void Main(string[] a)
    {
        var d = new Dictionary<string, float[]>(); foreach (var ln in File.ReadAllLines(a[0])) { var p = ln.Split(' '); d[p[0]] = p.Skip(1).Where(x => x.Length > 0).Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); }
        var w = new RLWeather(d["x"], d["z"], d["L"][0], int.Parse(a[1]), 0.5f, float.Parse(a[3]), new Random(int.Parse(a[2]))); Func<float, string> G = (v) => v.ToString("0.####", CultureInfo.InvariantCulture); float t = 0;
        foreach (var at in a.Skip(5).Select(float.Parse).OrderBy(x => x))
        {
            while (t < at) { w.Step(0.5f, 20); t += 0.5f; } var c = w.cells[0]; float cx = c.x + w.wind.x * t - w.mid.x, cz = c.z + w.wind.y * t - w.mid.y;
            File.WriteAllText(a[4] + at + ".json", "{\"t\":" + G(t) + ",\"mid\":[" + G(w.mid.x) + "," + G(w.mid.y) + "],\"wind\":[" + G(w.wind.x) + "," + G(w.wind.y) + "],\"clear\":" + G(w.clear) + ",\"cells\":[" + string.Join(",", w.cells.Select(q => "[" + string.Join(",", new[] { q.x + w.wind.x * t, q.z + w.wind.y * t, q.r, RLWeather.Grown(q, t), q.peak, q.seed }.Select(G)) + "]")) + "],\"water\":[" + string.Join(",", w.water.Select(G)) + "],\"line\":[" + string.Join(",", w.lineWater.Select(G)) + "],\"rain\":[" + string.Join(",", w.rain.Select(G)) + "]}");
            Console.WriteLine("{0,5} s: {1}, road {2:0.00}, cloud's middle {3:0.0} km off, towards x {4:0.00} z {5:0.00}; {6}", at, RLWeather.Road(w.meanLine), w.meanLine, Math.Sqrt(cx * cx + cz * cz) / 1000, cx / Math.Sqrt(cx * cx + cz * cz), cz / Math.Sqrt(cx * cx + cz * cz), w.Forecast());
        }
    }
}
