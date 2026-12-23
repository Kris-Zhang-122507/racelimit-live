// Draws the Unity main menu's screens (MainMenu.cs) to SVGs, to compare with the web game's menu.
using System; using System.Text; using System.IO; using System.Globalization; using System.Reflection; using System.Text.RegularExpressions; using UnityEngine; using RaceLimit;
class Svg : IMenuPainter
{
    public StringBuilder sb = new StringBuilder(); public float Opacity { get; set; }
    static readonly CultureInfo CI = CultureInfo.InvariantCulture;
    static string F(float v) { return v.ToString("0.##", CI); }
    static string C(Color c) { return string.Format(CI, "rgba({0},{1},{2},{3:0.###})", (int)(c.r * 255), (int)(c.g * 255), (int)(c.b * 255), 1f); }
    float Al(Color c) { return c.a * Opacity; }
    public Svg() { Opacity = 1; }
    // (the car in the studio: MainMenu fills its box with one particular dark colour when there's no camera; a picture goes there instead)
    public static string CarPicture;
    int clips;
    public void Fill(Rect r, Color c, float rad) {
        if (CarPicture != null && Math.Abs(c.r * 255 - 12) < 1 && Math.Abs(c.g * 255 - 14) < 1 && Math.Abs(c.b * 255 - 19) < 1 && r.height > 100)
        {
            sb.AppendFormat(CI, "<clipPath id='c{0}'><rect x='{1}' y='{2}' width='{3}' height='{4}' rx='{5}'/></clipPath><image xlink:href='{6}' x='{1}' y='{2}' width='{3}' height='{4}' preserveAspectRatio='xMidYMid slice' clip-path='url(#c{0})'/>\n", clips++, F(r.x), F(r.y), F(r.width), F(r.height), F(rad), CarPicture);
            return;
        } sb.AppendFormat(CI, "<rect x='{0}' y='{1}' width='{2}' height='{3}' rx='{4}' fill='{5}' fill-opacity='{6:0.###}'/>\n", F(r.x), F(r.y), F(r.width), F(r.height), F(Math.Min(rad, Math.Min(r.width, r.height) / 2)), C(c), Al(c)); }
    public void Border(Rect r, Color c, float rad, float w) { sb.AppendFormat(CI, "<rect x='{0}' y='{1}' width='{2}' height='{3}' rx='{4}' fill='none' stroke='{5}' stroke-opacity='{6:0.###}' stroke-width='{7}'/>\n", F(r.x + w / 2), F(r.y + w / 2), F(r.width - w), F(r.height - w), F(rad), C(c), Al(c), F(w)); }
    static string Fam(HudFont f) { return f == HudFont.JB600 ? "JB" : f == HudFont.BC700 ? "BC" : "B"; }
    static int Wt(HudFont f) { return f == HudFont.B500 ? 500 : f == HudFont.B600 || f == HudFont.JB600 ? 600 : 700; }
    static System.Collections.Generic.Dictionary<string, float> adv; // (metrics.txt, from metrics.py)
    public float Width(string s, HudFont f, float size)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        if (adv == null) { adv = new System.Collections.Generic.Dictionary<string, float>(); foreach (var ln in File.ReadAllLines("metrics.txt")) { var q = ln.Split(' '); adv[q[0] + (char)int.Parse(q[1])] = float.Parse(q[2], CI); } }
        float w = 0; foreach (char c in s) { float a; w += adv.TryGetValue(f.ToString() + c, out a) ? a : 0.5f; } return w * size;
    }
    int grads;
    public void Shade(Rect r, Color c, int edge)
    {
        string dir = edge == 0 ? "x1='0' x2='1' y1='0' y2='0'" : edge == 1 ? "x1='1' x2='0' y1='0' y2='0'" : edge == 2 ? "x1='0' x2='0' y1='0' y2='1'" : "x1='0' x2='0' y1='1' y2='0'"; var st = new StringBuilder();
        for (int i = 0; i <= 8; i++) { float k = 1 - i / 8f; k = k * k * (3 - 2 * k); st.AppendFormat(CI, "<stop offset='{0:0.###}' stop-color='{1}' stop-opacity='{2:0.###}'/>", i / 8f, C(c), Al(c) * k); }
        sb.AppendFormat(CI, "<linearGradient id='g{0}' {1}>{2}</linearGradient><rect x='{3}' y='{4}' width='{5}' height='{6}' fill='url(#g{0})'/>\n", grads, dir, st, F(r.x), F(r.y), F(r.width), F(r.height)); grads++;
    }
    public void Text(Rect r, string s, HudFont f, float size, Color c, TextAnchor a)
    {
        if (string.IsNullOrEmpty(s)) return;
        string anchor = a == TextAnchor.MiddleCenter ? "middle" : a == TextAnchor.MiddleRight ? "end" : "start"; float x = a == TextAnchor.MiddleCenter ? r.x + r.width / 2 : a == TextAnchor.MiddleRight ? r.xMax : r.x;
        if (a == TextAnchor.UpperLeft) { sb.AppendFormat(CI, "<foreignObject x='{0}' y='{1}' width='{2}' height='{3}'><div xmlns='http://www.w3.org/1999/xhtml' style='font:{4} {5}px/1.45 {6};color:{7};opacity:{8:0.###}'>{9}</div></foreignObject>\n", F(r.x), F(r.y), F(r.width), F(r.height), Wt(f), F(size), Fam(f), C(c), Al(c), Esc(s)); return; }
        sb.AppendFormat(CI, "<text x='{0}' y='{1}' font-family='{2}' font-weight='{3}' font-size='{4}' fill='{5}' fill-opacity='{6:0.###}' text-anchor='{7}' dominant-baseline='central'>{8}</text>\n", F(x), F(r.y + r.height / 2), Fam(f), Wt(f), F(size), C(c), Al(c), anchor, Esc(s));
    }
    static string Esc(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;"); }
    public bool Hover(Rect r) { return false; } public bool Hit(Rect r) { return false; }
    public void Map(Rect r, HudMap m)
    {
        float k = r.width / 200f; Func<Vector2, string> P = (v) => F(r.x + v.x * k) + "," + F(r.y + v.y * k);
        Action<Vector2[], string, float> Path = (pts, col, w) => { var d = new StringBuilder(); for (int i = 0; i < pts.Length; i++) d.Append(i == 0 ? "M" : "L").Append(P(pts[i])); sb.AppendFormat(CI, "<path d='{0}' fill='none' stroke='{1}' stroke-width='{2}' stroke-linejoin='round' stroke-linecap='round'/>\n", d, col, F(w * k)); };
        if (m.pit != null) Path(m.pit, "#8E8C86", 2); Path(m.lap, "#0E0F11", 8.5f);
        if (m.segs != null) for (int s = 0; s < m.segs.Length; s++) Path(m.segs[s], m.segState[s] == 1 ? "#FF8A1F" : m.segState[s] == 2 ? "#4C9BFF" : "#F4F2EE", 3.4f); else Path(m.lap, "#F4F2EE", 3.4f);
        if (!m.showCar) return;
        for (int i = 0; i < m.others; i++) sb.AppendFormat(CI, "<circle cx='{0}' cy='{1}' r='{2}' fill='{3}' stroke='#0B0D12' stroke-width='{4}'/>\n", F(r.x + m.otherPos[i].x * k), F(r.y + m.otherPos[i].y * k), F(3.6f * k), C(m.otherCol[i]), F(1.2f * k));
        sb.AppendFormat(CI, "<circle cx='{0}' cy='{1}' r='{2}' fill='#FF7414' stroke='#F4F2EE' stroke-width='{3}'/>\n", F(r.x + m.car.x * k), F(r.y + m.car.y * k), F(5.2f * k), F(1.6f * k));
    }
}


static class Program
{
    static float[] Arr(string j, string k) { var m = Regex.Match(j, "\"" + k + "\":\\[([^\\]]*)\\]"); var p = m.Groups[1].Value.Split(','); var a = new float[p.Length]; for (int i = 0; i < p.Length; i++) a[i] = float.Parse(p[i], CultureInfo.InvariantCulture); return a; }
    static string Str(string j, string k) { var m = Regex.Match(j, "\"" + k + "\":\"([^\"]*)\""); return m.Success ? Regex.Unescape(m.Groups[1].Value) : ""; }
    // args: the Tracks folder, the output prefix, [width height]
    static void Main(string[] args)
    {
        float W = args.Length > 3 ? float.Parse(args[2], CultureInfo.InvariantCulture) : 1440, H = args.Length > 3 ? float.Parse(args[3], CultureInfo.InvariantCulture) : 860;
        if (File.Exists("car.png")) Svg.CarPicture = "data:image/png;base64," + Convert.ToBase64String(File.ReadAllBytes("car.png"));
        var entries = new System.Collections.Generic.List<TrackEntry>();
        foreach (var dir in Directory.GetDirectories(args[0]))
        {
            string slug = Path.GetFileName(dir), file = Path.Combine(dir, slug + ".track.json"); if (!File.Exists(file)) continue;
            string j = File.ReadAllText(file);
            var d = new TrackInfo.Data { slug = slug, name = Str(j, "name"), x = Arr(j, "x"), y = Arr(j, "y"), z = Arr(j, "z"), hasPit = true };
            d.n = d.x.Length; d.len = float.Parse(Regex.Match(j, "\"len\":([0-9.]+)").Groups[1].Value, CultureInfo.InvariantCulture);
            d.corners = new TrackInfo.Corner[Regex.Matches(j.Substring(j.IndexOf("\"corners\"")), "\"n\":").Count];
            var f = GameData.Circuit(slug);
            entries.Add(TrackRegistry.Describe(d, f != null ? f.shortName : d.name, false));
        }
        var mine = TrackRegistry.Describe(new TrackInfo.Data { slug = "my-circuit", name = "My circuit", x = new float[] { 0, 300, 420, 380, 120, -40 }, y = new float[6], z = new float[] { 0, 0, 140, 330, 380, 200 }, n = 6, len = 1480, corners = new TrackInfo.Corner[6] }, "My circuit", true);
        entries.Add(mine);
        var list = new TrackList { tracks = entries.ToArray() };
        Array.Sort(list.tracks, (a, b) => { int c = GameData.CircuitOrder(a.kind == "Track Builder" ? "" : a.slug).CompareTo(GameData.CircuitOrder(b.kind == "Track Builder" ? "" : b.slug)); return c != 0 ? c : string.CompareOrdinal(a.name, b.name); });
        // what's "saved": Spa, a 2017 car in VORTEX colours, a couple of best laps
        PlayerPrefs.SetInt("RaceLimit.era", 2017); PlayerPrefs.SetString("RaceLimit.team", "VORTEX"); PlayerPrefs.SetInt("RaceLimit.session", 3); PlayerPrefs.SetString("RaceLimit.lastTrack", "RaceLimit Spa");
        PlayerPrefs.SetFloat(RaceSettings.BestKey("spa-francorchamps", 2017, true), 104.812f); PlayerPrefs.SetFloat(RaceSettings.BestKey("spa-francorchamps", 2026, false), 107.433f);
        var menu = new MainMenu(); var t = typeof(MainMenu); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        t.GetField("tracks", bf).SetValue(menu, list);
        var maps = new HudMap[list.tracks.Length]; int pick = 0;
        for (int i = 0; i < maps.Length; i++) { maps[i] = TrackRegistry.MapOf(list.tracks[i]); if (list.tracks[i].slug == "spa-francorchamps") pick = i; }
        t.GetField("maps", bf).SetValue(menu, maps); t.GetField("pick", bf).SetValue(menu, pick);
        t.GetField("loadingTrack", bf).SetValue(menu, list.tracks[pick]); t.GetField("loadingMap", bf).SetValue(menu, maps[pick]); t.GetField("tip", bf).SetValue(menu, GameData.Tips[3]);
        t.GetField("loading", bf).SetValue(menu, new AsyncOperation());
        string[] screens = { "Main", "Weekend", "Tracks", "Cars", "Settings:0", "Settings:1", "Settings:2", "Settings:3", "Loading" };
        foreach (var sc in screens)
        {
            string name = sc.Split(':')[0]; if (sc.Contains(":")) t.GetField("tab", bf).SetValue(menu, int.Parse(sc.Split(':')[1]));
            var p = new Svg(); t.GetField("p", bf).SetValue(menu, p);
            p.Fill(new Rect(0, 0, W, H), MenuUi.Bg, 0);
            t.GetMethod(name, bf).Invoke(menu, new object[] { W, H });
            File.WriteAllText(args[1] + "-" + sc.Replace(":", "") + ".svg", "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='" + W + "' height='" + H + "' viewBox='0 0 " + W + " " + H + "'>\n" + p.sb + "</svg>", new UTF8Encoding(false));
        }
        Driving(maps[pick], W, H, args[1], "practice"); Driving(maps[pick], W, H, args[1], "race"); Driving(maps[pick], W, H, args[1], "sc"); Driving(maps[pick], W, H, args[1], "lights"); Driving(maps[pick], W, H, args[1], "results"); Driving(maps[pick], W, H, args[1], "simple");
    }

    // the display while driving, and the race's own part of it, over a picture (drive.jpg), with a race that's really been run
    static void Driving(HudMap lap, float W, float H, string prefix, string what)
    {
        var map = new HudMap { lap = lap.lap, pit = lap.pit, start = lap.start }; int n = lap.lap.Length, S = 60; map.segs = new Vector2[S][]; map.segState = new sbyte[S];
        for (int s = 0; s < S; s++) { var q = new System.Collections.Generic.List<Vector2>(); for (int i = s * (n - 1) / S; i <= (s + 1) * (n - 1) / S; i++) q.Add(lap.lap[i]); map.segs[s] = q.ToArray(); map.segState[s] = (sbyte)(s % 9 < 4 ? 1 : s % 9 < 6 ? 2 : 0); }
        map.car = lap.lap[n * 3 / 10]; bool race = what != "practice" && what != "simple";
        var st = new HudState { simple = what == "simple", race = race, map = map, circuit = "Spa", lapLabel = "Lap 3", cur = "0:41.207", delta = "−0.21", deltaCls = 1, last = "1:47.912", best = "1:46.530", pred = "1:46.320", progress = 0.3f, nextName = "T5 Les Combes", nextDist = "320 m",
            rpm = 11000, throttle = 0.9f, brake = 0, soc = 0.64f, battPct = "64%", mode = "Deploy", modeKw = "+260 kW", lapEnergy = "This lap: 1.8 out, 1.2 MJ in", barCls = 1, gear = "7", speed = "301", rpmText = "11,000", delta2 = "−0.214", delta2Cls = 1, bias = "62.0%", top = "318 km/h", overtake = "Ready", overtakeCls = 1, tyreSub = "38% worn", wear = 0.38f, compound = 1,
            hint = "W throttle, S brake\nA D steer, E / Q gears\nSpace overtake, C camera\nR back on the track, Esc pause", hintAlpha = what == "practice" ? 1 : 0 };
        st.secTimes = new[] { "31.884", "––.–––", "––.–––" }; st.secCls = new[] { 1, 0, 0 }; st.tyres = new[] { "TRK", "TRK", "TRK", "KERB" }; st.tyreCls = new[] { 1, 1, 1, 2 }; st.tc = 1; st.sc = 2;
        if (what == "sc") { st.message = "Safety car: no overtaking, close up behind the car ahead"; st.delta = ""; }
        if (what == "lights") { st.message = "Hold W to rev. The car goes when the lights go out"; st.gear = "1"; st.speed = "0"; st.delta = ""; st.delta2 = "–"; st.cur = "0:00.000"; st.last = st.best = "–:––.–––"; }
        var p = new Svg(); if (File.Exists("drive.jpg")) p.sb.Append("<image xlink:href='drive.jpg' width='" + W + "' height='" + H + "' preserveAspectRatio='xMidYMid slice'/>");
        DirectorView v = null;
        if (race)
        {
            var g = new RaceLogic { L = 7004, N = 7, half = 7, line = new float[7], vline = new[] { 80f, 80f, 80f, 80f, 80f, 80f, 80f }, wallL = new float[7], wallR = new float[7], laps = 10 }; g.cornerS = new float[0]; g.say = (t, s) => { };
            string[] codes = { "KAI", "ROS", "VEL", "MAR", "KES", "TRE", "NOV", "AST", "AXI", "OMR", "HAL", "CYO", "VOR", "TEX", "ORB", "ITA", "MER", "IDA", "BRA", "VOX" };
            for (int k = 0; k < 20; k++) { var c = new RaceLogic.Car { code = k == 6 ? "YOU" : codes[k], team = GameData.Teams[k / 2].name, teamIdx = k / 2, isPlayer = k == 6, skill = 0.9f }; g.cars.Add(c); if (c.isPlayer) g.player = c; }
            g.Begin(); g.phase = what == "lights" ? RaceLogic.Phase.Lights : RaceLogic.Phase.Racing; g.lightsOn = 3; g.formation = true;
            for (int k = 0; k < 20; k++) { var c = g.cars[k]; c.s = 7004 * 3.3f - k * 95 - (k % 4) * 22; c.v = 70; c.lapsDone = 3; c.compound = k % 3; c.bestLap = 106.4f + k * 0.13f; c.stops = k % 2; if (k == 9) c.inPit = true; if (k == 19) { c.retired = true; c.s = 7004; } if (k == 12) c.penalty = 5; }
            if (what == "sc") { g.control = RaceLogic.Control.SafetyCar; g.player.penalty = 5; }
            if (what == "results") foreach (var c in g.cars) if (!c.retired) { c.finished = true; c.finishTime = 1068 + (7004 * 3.3f - c.s) / 70f; }
            g.Order(); v = new DirectorView { logic = g, playerPos = g.PositionOf(g.player), fieldSize = 20 }; v.track.length = 7004; v.track.data = new TrackInfo.Data { name = "Spa-Francorchamps" }; if (what == "results") v.finishedAt = 1;
            for (int k = 0; k < 20; k++) { map.otherPos[k] = lap.lap[(n * 3 / 10 + k * 3 + n) % n]; map.otherCol[k] = GameData.Teams[k / 2].body; } map.others = 20;
        }
        HudLayout.Draw(p, st, W, H); if (v != null) { v.Top(p, W, H); v.Tower(p, H); if (what == "results") v.Results(p, W, H); }
        File.WriteAllText(prefix + "-drive-" + what + ".svg", "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='" + W + "' height='" + H + "' viewBox='0 0 " + W + " " + H + "'>\n" + p.sb + "</svg>", new UTF8Encoding(false));
    }
}