// Draws the Unity main menu's screens (MainMenu.cs) to SVGs, to compare with the web game's menu.
using System; using System.Text; using System.Linq; using System.IO; using System.Globalization; using System.Reflection; using System.Text.RegularExpressions; using UnityEngine; using RaceLimit;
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
    static string Fam(HudFont f) { return f == HudFont.X800 ? "SX" : f == HudFont.BC700 ? "SC" : "S"; }
    static int Wt(HudFont f) { return f == HudFont.B500 ? 500 : f == HudFont.B600 ? 600 : f == HudFont.X800 ? 800 : 700; }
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
    public bool Hover(Rect r) { return Lit != null && Mathf.Abs(r.x - Lit.Value.x) < 2 && Mathf.Abs(r.y - Lit.Value.y) < 2; } public bool Hit(Rect r) { return false; } public int Step(Rect r, Rect less) { return 0; }
    public static Rect? Lit; // (the box to show as the one you're on)
    public static string Pictures; // (the folder of RL_Ui)
    public bool Picture(Rect r, string name, float alpha) { string f = Path.Combine(Pictures ?? "", name); f = File.Exists(f + ".jpg") ? f + ".jpg" : File.Exists(f + ".png") ? f + ".png" : null; if (f == null) return false; sb.AppendFormat(CI, "<clipPath id='q{0}'><rect x='{1}' y='{2}' width='{3}' height='{4}'/></clipPath><image xlink:href='file://{5}' x='{1}' y='{2}' width='{3}' height='{4}' preserveAspectRatio='xMidYMid slice' opacity='{6:0.###}' clip-path='url(#q{0})'/>\n", clips++, F(r.x), F(r.y), F(r.width), F(r.height), f, alpha * Opacity); return true; }
    public float PixelScale { get { return 2.5f; } }
    public void Face(Rect r, DialArt art, bool changed) { sb.AppendFormat(CI, "<image xlink:href='data:image/png;base64,{0}' x='{1}' y='{2}' width='{3}' height='{4}'/>\n", Convert.ToBase64String(Png(art.px, art.n)), F(r.x), F(r.y), F(r.width), F(r.height)); }
    static byte[] Png(Color32[] px, int n)
    {
        var raw = new byte[n * (n * 4 + 1)]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var c = px[(n - 1 - y) * n + x]; int o = y * (n * 4 + 1) + 1 + x * 4; raw[o] = c.r; raw[o + 1] = c.g; raw[o + 2] = c.b; raw[o + 3] = c.a; }
        var z = new MemoryStream(); z.WriteByte(0x78); z.WriteByte(1); using (var d = new System.IO.Compression.DeflateStream(z, System.IO.Compression.CompressionMode.Compress, true)) d.Write(raw, 0, raw.Length); uint a = 1, b = 0; foreach (var v in raw) { a = (a + v) % 65521; b = (b + a) % 65521; } Be(z, b << 16 | a);
        var f = new MemoryStream(); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8); var h = new MemoryStream(); Be(h, (uint)n); Be(h, (uint)n); h.Write(new byte[] { 8, 6, 0, 0, 0 }, 0, 5); Chunk(f, "IHDR", h.ToArray()); Chunk(f, "IDAT", z.ToArray()); Chunk(f, "IEND", new byte[0]); return f.ToArray();
    }
    static void Be(Stream s, uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
    static void Chunk(Stream s, string t, byte[] d) { Be(s, (uint)d.Length); var q = new byte[4 + d.Length]; Encoding.ASCII.GetBytes(t, 0, 4, q, 0); d.CopyTo(q, 4); s.Write(q, 0, q.Length); uint c = 0xFFFFFFFF; foreach (var b in q) { c ^= b; for (int i = 0; i < 8; i++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1; } Be(s, ~c); }
    public void Map(Rect r, HudMap m)
    {
        float k = r.width / 200f; Func<Vector2, string> P = (v) => F(r.x + v.x * k) + "," + F(r.y + v.y * k);
        Action<Vector2[], string, float> Path = (pts, col, w) => { var d = new StringBuilder(); for (int i = 0; i < pts.Length; i++) d.Append(i == 0 ? "M" : "L").Append(P(pts[i])); sb.AppendFormat(CI, "<path d='{0}' fill='none' stroke='{1}' stroke-width='{2}' stroke-linejoin='round' stroke-linecap='round'/>\n", d, col, F(w * k)); };
        if (m.plain) { Path(m.lap, C(m.ink), 5.4f); return; }
        if (m.pit != null) Path(m.pit, "#8E8C86", 2); Path(m.lap, "#0E0F11", 8.5f);
        if (m.segs != null) for (int s = 0; s < m.segs.Length; s++) Path(m.segs[s], m.segState[s] == 1 ? "#FF8A1F" : m.segState[s] == 2 ? "#4C9BFF" : "#F4F2EE", 3.4f); else Path(m.lap, "#F4F2EE", 3.4f);
        if (!m.showCar) return;
        for (int i = 0; i < m.others; i++) sb.AppendFormat(CI, "<circle cx='{0}' cy='{1}' r='{2}' fill='{3}' stroke='#0B0D12' stroke-width='{4}'/>\n", F(r.x + m.otherPos[i].x * k), F(r.y + m.otherPos[i].y * k), F(3.6f * k), C(m.otherCol[i]), F(1.2f * k));
        sb.AppendFormat(CI, "<circle cx='{0}' cy='{1}' r='{2}' fill='#FFA51F' stroke='#F4F2EE' stroke-width='{3}'/>\n", F(r.x + m.car.x * k), F(r.y + m.car.y * k), F(5.2f * k), F(1.6f * k));
    }
}


static class Program
{
    static string Pic(string f) { return File.Exists(f) ? "data:image/jpeg;base64," + Convert.ToBase64String(File.ReadAllBytes(f)) : null; }
    static float[] Arr(string j, string k) { var m = Regex.Match(j, "\"" + k + "\":\\[([^\\]]*)\\]"); var p = m.Groups[1].Value.Split(','); var a = new float[p.Length]; for (int i = 0; i < p.Length; i++) a[i] = float.Parse(p[i], CultureInfo.InvariantCulture); return a; }
    static string Str(string j, string k) { var m = Regex.Match(j, "\"" + k + "\":\"([^\"]*)\""); return m.Success ? Regex.Unescape(m.Groups[1].Value) : ""; }
    // args: the Tracks folder, the output prefix, [width height]
    static void Main(string[] args)
    {
        Svg.Pictures = Path.Combine(Path.GetFullPath(args[0]), "../Runtime/Resources/RL_Ui");
        float W = args.Length > 3 ? float.Parse(args[2], CultureInfo.InvariantCulture) : 1440, H = args.Length > 3 ? float.Parse(args[3], CultureInfo.InvariantCulture) : 860;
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
        // what's "saved": Spa, a 2026 car (TEAM=VORTEX for another team's colours), a couple of best laps
        PlayerPrefs.SetInt("RaceLimit.era", 2026); PlayerPrefs.SetString("RaceLimit.team", Environment.GetEnvironmentVariable("TEAM") ?? "RACELIMIT"); MenuUi.Dress(GameData.Team(RaceSettings.Team)); PlayerPrefs.SetInt("RaceLimit.session", 3); PlayerPrefs.SetString("RaceLimit.lastTrack", "RaceLimit Spa");
        PlayerPrefs.SetFloat(RaceSettings.BestKey("spa-francorchamps", 2017, true), 104.812f); PlayerPrefs.SetFloat(RaceSettings.BestKey("spa-francorchamps", 2026, false), 107.433f);
        var menu = new MainMenu(); var t = typeof(MainMenu); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        t.GetField("tracks", bf).SetValue(menu, list);
        var maps = new HudMap[list.tracks.Length]; int pick = 0;
        for (int i = 0; i < maps.Length; i++) { maps[i] = TrackRegistry.MapOf(list.tracks[i]); maps[i].plain = true; maps[i].ink = MenuUi.Text; if (list.tracks[i].slug == "spa-francorchamps") pick = i; }
        t.GetField("maps", bf).SetValue(menu, maps); t.GetField("pick", bf).SetValue(menu, pick);
        t.GetField("loadingTrack", bf).SetValue(menu, list.tracks[pick]); t.GetField("loadingMap", bf).SetValue(menu, maps[pick]); t.GetField("tip", bf).SetValue(menu, GameData.Tips[3]);
        t.GetField("loading", bf).SetValue(menu, new AsyncOperation());
        string[] screens = { "Main", "Weekend", "Tracks", "Cars", "Settings:0", "Settings:1", "Settings:2", "Settings:3", "Settings:4", "Settings:5", "Loading" };
        foreach (var sc in screens)
        {
            string name = sc.Split(':')[0]; if (sc.Contains(":")) t.GetField("tab", bf).SetValue(menu, int.Parse(sc.Split(':')[1]));
            Svg.CarPicture = Pic(name == "Cars" ? "car-mid.jpg" : "car.jpg"); MenuUi.RowH = 42; Svg.Lit = LitFor(sc, W, H);
            var p = new Svg(); t.GetField("p", bf).SetValue(menu, p);
            p.Fill(new Rect(0, 0, W, H), MenuUi.Bg, 0);
            t.GetMethod(name, bf).Invoke(menu, new object[] { W, H });
            File.WriteAllText(args[1] + "-" + sc.Replace(":", "") + ".svg", "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='" + W + "' height='" + H + "' viewBox='0 0 " + W + " " + H + "'>\n" + p.sb + "</svg>", new UTF8Encoding(false));
        }
        Driving(maps[pick], W, H, args[1], "practice"); Driving(maps[pick], W, H, args[1], "race"); Driving(maps[pick], W, H, args[1], "sc"); Driving(maps[pick], W, H, args[1], "red"); Driving(maps[pick], W, H, args[1], "delay"); Driving(maps[pick], W, H, args[1], "lights"); Driving(maps[pick], W, H, args[1], "results"); Driving(maps[pick], W, H, args[1], "simple"); for (int i = 0; i < 4; i++) Dials(args[1], i);
    }

    // the display while driving, and the race's own part of it, over a picture (drive.jpg), with a race that's really been run
    // which box is lit in each picture
    static Rect? LitFor(string sc, float W, float H) { string v = Environment.GetEnvironmentVariable("LIT_" + sc.Replace(":", "")); if (v == null) return null; var q = v.Split(','); return new Rect(float.Parse(q[0], CultureInfo.InvariantCulture), float.Parse(q[1], CultureInfo.InvariantCulture), 1, 1); }
    // the four speedometers, each at middling revs and with the shift lights on
    static void Dials(string prefix, int style)
    {
        var p = new Svg(); p.sb.Append("<image xlink:href='drive.jpg' width='960' height='540' preserveAspectRatio='xMidYMid slice'/>");
        for (int i = 0; i < 2; i++) HudLayout.Speedometer(p, new HudState { rpm = i == 0 ? 9700 : 11900, throttle = i == 0 ? 0.7f : 1, brake = 0, soc = i == 0 ? 0.64f : 0.41f, battPct = i == 0 ? "64%" : "41%", barCls = i == 0 ? 0 : 1, gear = i == 0 ? "5" : "7", speed = i == 0 ? "214" : "301" }, i == 0 ? 440 : 920, 390, style);
        File.WriteAllText(prefix + "-dial" + style + ".svg", "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='1536' height='864' viewBox='0 0 960 540'>\n" + p.sb + "</svg>", new UTF8Encoding(false));
    }
    // the debug panel's pages over a picture (DEBUG=values.txt from ../debugpreview; page 4's figures are only examples)
    static string F(float v, string f) { return v.ToString(f, CultureInfo.InvariantCulture).Replace('-', '−'); }
    static void DebugPanel(IHudPainter p, float W, int page, RaceLogic g)
    {
        var q = new System.Collections.Generic.Dictionary<string, float>(); foreach (var l in File.ReadAllLines(Environment.GetEnvironmentVariable("DEBUG"))) { var z = l.Split(' '); q[z[0]] = float.Parse(z[1], CultureInfo.InvariantCulture); }
        int lines; int.TryParse(Environment.GetEnvironmentVariable("LINESMODE") ?? "1", out lines); var s = new DebugState { page = page, fps = "58 fps", fpsCls = 1, foot = "F3: next page", footR = "F4 lines: " + RaceSettings.DebugLineNames[lines].ToLower(), foot2 = "F5 time: normal", foot2R = "F6: save a report" }; float d = 57.29578f;
        if (page == 1)
        {
            s.stop01 = q["stop"] / 0.16f; for (int k = 0; k < 4; k++) { s.down[k] = q["down" + k] > 0; s.on[k] = "Track"; s.travel01[k] = q["travel" + k] / 0.16f; s.travel[k] = F(q["travel" + k] * 1000, "0") + " mm"; s.grip01[k] = q["used" + k]; s.grip[k] = F(q["used" + k] * 100, "0") + "%"; s.load[k] = F(q["load" + k] / 9.81f, "0") + " kg"; s.slip[k] = F(Math.Abs(q["slip" + k]) * d, "0.0") + "°"; }
            s.Add("Speed", F(q["kmh"], "0") + " km/h"); s.Add("Gear, revs", q["gear"] + ", " + F(q["rpm"], "0")); s.Add("Sideways", F(Math.Abs(q["latG"]), "0.0") + " g"); s.Add("Speeding up", F(q["longG"], "0.0") + " g"); s.Add("Nose up", F(q["pitch"] * d, "0.0") + "°"); s.Add("Leaning", F(Math.Abs(q["roll"]) * d, "0.0") + "°"); s.Add("Steering", F(Math.Abs(q["steer"]) * d, "0.0") + "°"); s.Add("Turning", F(Math.Abs(q["yaw"]) * d, "0") + "°/s");
            s.Add("Downforce", F(q["down"] / 9.81f, "0") + " kg"); s.Add("Drag", F(q["drag"] / 9.81f, "0") + " kg"); s.Add("Engine", F(q["engine"] / 1000, "0") + " kW"); s.Add("Electric", F((q["deploy"] - q["harvest"]) / 1000, "0") + " kW"); s.Add("Brakes, front", F(q["brakes"] * 100, "0") + "%"); s.Add("Battery", F(q["ers"] / 1e6f, "0.00") + " MJ"); s.Add("Slipstream", "0%"); s.Add("Dirty air", "0%"); string h = (q["abs"] > 0 ? "ABS " : "") + (q["tc"] > 0 ? "TC " : "") + (q["stab"] > 0 ? "Stability" : ""); s.Add("Helping now", h == "" ? "Nothing" : h.Trim(), h == "" ? 0 : 2); s.Add("Tyre wear", F(q["wear"] * 100, "0") + "%");
        }
        else if (page == 2)
        {
            s.Add("Touching", "Yes", 2); s.Add("Wheels down", "4 of 4"); s.Add("Off the ground", "0.00 m"); s.Add("Going up", "0.0 m/s"); s.Add("Barrier, left", "0.0 m"); s.Add("Barrier, right", "23.8 m"); s.Add("Nearest car", "–"); s.Add("Damage rules", "Light"); s.Add("Body damage", "2%"); s.Add("Front wing", "24% broken");
            s.head = new[] { "When", "Hit", "How hard", "Where", "Flew" }; s.at = new[] { 0f, 66f, 200f, 292f, 372f }; s.rows = 3; string[,] c = { { "0 s ago", "Barrier", F(q["dv"] * 3.6f, "0") + " km/h", "Nose", "0.00 m" }, { "41 s ago", "Another car", "9 km/h", "Side, rear", "0.00 m" }, { "96 s ago", "Tecpro", "38 km/h", "Nose", "0.03 m" } }; for (int r = 0; r < 3; r++) for (int k = 0; k < 5; k++) s.cell[r, k] = c[r, k];
        }
        else if (page == 3 && g != null)
        {
            s.Add("Round the lap", "2840 m"); s.Add("From the middle", "1.2 m left"); s.Add("Next corner", "7"); s.Add("On the track", "Yes", 1); s.Add("In the pit lane", "No"); s.Add("Escape road", "No"); s.Add("Race", "Racing"); s.Add("Under", "Green flag", 1); s.Add("Time", "412 s"); s.Add("Track limits", "1 of 3"); s.head = new[] { "Place", "Driver", "Gap", "Speed", "Tyres", "Doing" }; s.at = new[] { 0f, 48f, 108f, 172f, 246f, 316f }; s.rows = 7; string[] doing = { "Racing", "Racing", "Defending", "Driving", "Passing", "Pitting next", "Racing" };
            for (int r = 0; r < 7; r++) { var c = g.order[r + 3]; if (c.isPlayer) s.lit = r; s.cell[r, 0] = (r + 4).ToString(); s.cell[r, 1] = c.isPlayer ? "You" : c.code; s.cell[r, 2] = c.isPlayer ? "" : F(c.s - g.player.s, "+0;-0;0") + " m"; s.cell[r, 3] = F(204 - r * 3, "0") + " km/h"; s.cell[r, 4] = RaceCar.CompoundNames[c.compound].Substring(0, 1) + ", " + (18 + r * 5) + "%"; s.cell[r, 5] = doing[r]; }
        }
        else if (page == 4)
        {
            var rnd = new System.Random(4); for (int i = 0; i < 120; i++) s.frames[i] = 16.7f + (float)rnd.NextDouble() * 1.5f + (i % 37 == 20 ? 22 : 0); s.Add("Average", "58 fps", 1); s.Add("Slowest 1%", "27 fps", 3); s.Add("Worst frame", "39 ms"); s.Add("Waiting for", "Graphics card"); s.Add("Processor", "9.4 ms"); s.Add("Graphics card", "16.2 ms"); s.Add("Screen", "1920 × 1080"); s.Add("Drawn at", "85%"); s.Add("Quality", "Medium"); s.Add("Matches screen", "Yes"); s.Add("Triangles", "1.9 million"); s.Add("Things drawn", "1240"); s.Add("Memory", "3.1 GB"); s.Add("Physics", "200 a second");
        }
        DebugLayout.Draw(p, s, W);
    }
    // the team radio (RADIO="team|who|role|words|seconds left, or -1|menu: -1, or the line you're on[,the line whose list is open]|how open 0-1|seed of the bars"); more than one, apart by ";": only the radio, <prefix>-radio-000.svg …
    static void Radio(IHudPainter p, string what, float W, float H)
    {
        var q = what.Split('|'); var C = CultureInfo.InvariantCulture; var t = GameData.Team(q[0]); float x, y; RadioBox.Place(W, H, false, out x, out y); float left = float.Parse(q[4], C); var rnd = new System.Random(int.Parse(q[7])); var wave = new float[16]; for (int i = 0; i < 16; i++) wave[i] = q[3] == "" ? 0 : Mathf.Clamp01((float)(0.15 + 0.85 * rnd.NextDouble() * (0.5 + 0.5 * Math.Sin(i * 0.8 + rnd.NextDouble()))));
        if (q.Length > 8) wave = q[8].Split(',').Select(v => float.Parse(v, C)).ToArray(); // (or the bars themselves)
        if (q[3] != "") y += RadioBox.Talk(p, x, y, t, q[1], q[2], q[3], wave, float.Parse(q[6], C), left >= 0 ? "Y" : null, "N", left / 14f) + 10;
        if (!q[5].StartsWith("-")) { var m = q[5].Split(','); var e = RadioBox.Menu(false, false); if (m.Length > 1) { var s = e[int.Parse(m[1])]; RadioBox.List(p, x, y, t, s.label, s.sub, int.Parse(m[0]), "T"); } else RadioBox.List(p, x, y, t, "Radio", e, int.Parse(m[0]), "T"); }
    }
    // (SCREENS=folder: the pit wall's screens and the board, as raw pictures, from the same made-up race)
    static void Screens(RaceLogic g, HudMap lap, string folder)
    {
        var d = new PitScreens(new WheelScreen(File.ReadAllBytes(Path.Combine(Svg.Pictures, "../RL_WheelFont.bytes")))); float x0 = lap.lap.Min(v => v.x), x1 = lap.lap.Max(v => v.x), y0 = lap.lap.Min(v => v.y), y1 = lap.lap.Max(v => v.y), k = 1 / Math.Max(x1 - x0, y1 - y0); Func<Vector2, Vector2> M = v => new Vector2(0.5f + (v.x - (x0 + x1) / 2) * k, 0.5f - (v.y - (y0 + y1) / 2) * k);
        int n = lap.lap.Length; d.map = lap.lap.Select(M).ToArray(); d.dots = new Vector2[20]; d.dotCol = new Color32[20]; for (int i = 0; i < 20; i++) { int q = i == 0 ? 6 : i <= 6 ? i - 1 : i; d.dots[i] = M(lap.lap[(n * 3 / 10 - q * 4 + n * 2) % n]); d.dotCol[i] = GameData.Team(g.cars[q].team).body; }
        d.speed = new float[90]; d.gas = new float[90]; d.stop = new float[90]; d.here = 61; for (int i = 0; i < 90; i++) { float c = (float)Math.Abs(Math.Sin(i * 0.21) * Math.Sin(i * 0.083 + 1)); d.speed[i] = i > 61 && i < 64 ? 0 : 0.3f + 0.65f * (1 - c); d.gas[i] = c < 0.55f ? 1 : 0.2f; d.stop[i] = c > 0.75f ? 0.9f : 0; }
        g.wx = new RLWeather(new[] { 0f, 100f, 100f }, new[] { 0f, 0f, 100f }, 7004, 1, 0.9f, 900, new System.Random(5)); g.player.wear = 0.44f; for (int i = 0; i < 20; i++) g.cars[i].wear = 0.2f + i % 7 * 0.11f; for (int c = 0; c < 6; c++) d.Draw(c, g);
        var bt = (Environment.GetEnvironmentVariable("BOARDTEXT") ?? "P6|+1.4|L12").Split('|'); File.WriteAllBytes(folder + "/screens.raw", d.px.SelectMany(p => new[] { p.r, p.g, p.b }).ToArray()); File.WriteAllBytes(folder + "/board.raw", d.Board(bt[0], bt[1], bt[2]).SelectMany(p => new[] { p.r, p.g, p.b }).ToArray()); Console.WriteLine(PitScreens.TW + "x" + PitScreens.TH);
    }
    static void Driving(HudMap lap, float W, float H, string prefix, string what)
    {
        Svg.Lit = null; MenuUi.RowH = 42; var map = new HudMap { lap = lap.lap, pit = lap.pit, start = lap.start }; int n = lap.lap.Length, S = 60; map.segs = new Vector2[S][]; map.segState = new sbyte[S];
        for (int s = 0; s < S; s++) { var q = new System.Collections.Generic.List<Vector2>(); for (int i = s * (n - 1) / S; i <= (s + 1) * (n - 1) / S; i++) q.Add(lap.lap[i]); map.segs[s] = q.ToArray(); map.segState[s] = (sbyte)(s % 9 < 4 ? 1 : s % 9 < 6 ? 2 : 0); }
        map.car = lap.lap[n * 3 / 10]; bool race = what != "practice" && what != "simple";
        int dial; int.TryParse(Environment.GetEnvironmentVariable("DIAL") ?? "0", out dial); var st = new HudState { dial = dial, simple = what == "simple", race = race, map = map, circuit = "Spa", lapLabel = "Lap 3", cur = "0:41.207", delta = "−0.21", deltaCls = 1, last = "1:47.912", best = "1:46.530", pred = "1:46.320", progress = 0.3f, nextName = "T5 Les Combes", nextDist = "320 m",
            rpm = 11000, throttle = 0.9f, brake = 0, soc = 0.64f, battPct = "64%", mode = "Deploy", modeKw = "+260 kW", lapEnergy = "This lap: 1.8 out, 1.2 MJ in", barCls = 1, gear = "7", speed = "301", rpmText = "11,000", delta2 = "−0.214", delta2Cls = 1, bias = "62.0%", top = "318 km/h", overtake = "Ready", overtakeCls = 1, tyreSub = "38% worn", wear = 0.38f, compound = 1,
            hint = "W throttle, S brake\nA D steer, E / Q gears\nSpace overtake, C camera\nR back on the track, Esc pause", hintAlpha = what == "practice" ? 1 : 0 };
        { var wx = Environment.GetEnvironmentVariable("WXHUD"); if (wx != null) { var q = wx.Split('|'); st.weather = true; st.wxRoad = q[0]; st.wxNext = q[1]; st.wxWater = float.Parse(q[2], CultureInfo.InvariantCulture); st.wxRain = float.Parse(q[3], CultureInfo.InvariantCulture); st.compound = int.Parse(q[4]); st.compName = st.compound == 3 ? "Inter" : RaceCar.CompoundNames[st.compound]; st.compLetter = st.compName.Substring(0, 1); } } // (WXHUD="road|what's next|how wet|rain|tyre")
        st.secTimes = new[] { "31.884", "––.–––", "––.–––" }; st.secCls = new[] { 1, 0, 0 }; st.tyres = new[] { "TRK", "TRK", "TRK", "KERB" }; st.tyreCls = new[] { 1, 1, 1, 2 }; st.tc = 1; st.sc = 2;
        if (Environment.GetEnvironmentVariable("DEBUG") != null) { st.gear = "5"; st.speed = "204"; st.rpm = 9959; st.mode = "Hold"; st.modeKw = ""; st.barCls = 0; }
        float air; if (float.TryParse(Environment.GetEnvironmentVariable("AIR") ?? "", out air)) { st.air = 1; st.airLevel = Math.Abs(air); st.airDirty = air < 0; } // (AIR=0.7: in a slipstream; −0.7: dirty air)
        { var tv = Environment.GetEnvironmentVariable("TYREHEAT"); if (tv != null) { var q = tv.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); st.tyreHeat = true; for (int k = 0; k < 4; k++) { st.tyreState[k] = q[k]; st.tyreCls[k] = 1; } } } // (TYREHEAT=each tyre, -1 cold … 1 too hot)
        if (what == "red") { st.message = ""; st.gear = "N"; st.speed = "0"; st.rpm = 4200; st.rpmText = "4,200"; st.throttle = 0; st.delta = ""; st.delta2 = "–"; st.mode = "Hold"; st.modeKw = ""; st.barCls = 0; st.nextName = ""; st.nextDist = ""; }
        if (what == "sc") { st.message = "Safety car: no overtaking, close up behind the car ahead"; st.delta = ""; }
        if (what == "lights") { st.message = "Hold W to rev. The car goes when the lights go out"; st.gear = "1"; st.speed = "0"; st.delta = ""; st.delta2 = "–"; st.cur = "0:00.000"; st.last = st.best = "–:––.–––"; }
        var p = new Svg(); if (File.Exists("drive.jpg")) p.sb.Append("<image xlink:href='drive.jpg' width='" + W + "' height='" + H + "' preserveAspectRatio='xMidYMid slice'/>");
        DirectorView v = null;
        if (race)
        {
            var g = new RaceLogic { L = 7004, N = 7, half = 7, line = new float[7], vline = new[] { 80f, 80f, 80f, 80f, 80f, 80f, 80f }, wallL = new float[7], wallR = new float[7], laps = 10 }; g.cornerS = new float[0]; g.say = (t, s) => { };
            string[] codes = { "KAI", "ROS", "VEL", "MAR", "KES", "TRE", "NOV", "AST", "AXI", "OMR", "HAL", "CYO", "VOR", "TEX", "ORB", "ITA", "MER", "IDA", "BRA", "VOX" };
            for (int k = 0; k < 20; k++) { var c = new RaceLogic.Car { code = k == 6 ? "YOU" : codes[k], team = GameData.Teams[k == 6 ? 0 : k == 0 ? 3 : k / 2].name, teamIdx = k == 6 ? 0 : k == 0 ? 3 : k / 2, isPlayer = k == 6, skill = 0.9f }; g.cars.Add(c); if (c.isPlayer) g.player = c; }
            g.Begin(); g.phase = what == "lights" ? RaceLogic.Phase.Lights : RaceLogic.Phase.Racing; g.lightsOn = 3; g.formation = true;
            for (int k = 0; k < 20; k++) { var c = g.cars[k]; c.s = 7004 * 3.3f - k * 95 - (k % 4) * 22; c.v = 70; c.lapsDone = 3; c.compound = k % 3; c.bestLap = 106.4f + k * 0.13f; c.stops = k % 2; if (k == 9) c.inPit = true; if (k == 19) { c.retired = true; c.s = 7004; } if (k == 12) c.penalty = 5; }
            if (what == "sc") { g.control = RaceLogic.Control.SafetyCar; g.player.penalty = 5; }
            if (what == "delay") { g.phase = RaceLogic.Phase.Grid; g.delayed = true; for (int k = 0; k < 20; k++) { var c = g.cars[k]; c.s = -8 - 8 * k; c.v = 0; c.lapsDone = 0; c.inPit = c.retired = false; c.compound = 4; c.stops = 0; } }
            if (what == "red") { g.hasPit = true; g.pitLen = 900; g.limTo = 606; g.limFrom = 150; g.pitSpan = 800; g.control = RaceLogic.Control.Green; g.raceT = 300; g.pitEntryS = 6700; g.DeployRed("The road is blocked"); g.control = RaceLogic.Control.Waiting; foreach (var c in g.cars) { c.inPit = true; c.v = 0; } g.waitClock = float.Parse(Environment.GetEnvironmentVariable("WAIT") ?? "412", CultureInfo.InvariantCulture); g.nextPlayerTyre = 1; }
            if (what == "results") foreach (var c in g.cars) if (!c.retired) { c.finished = true; c.finishTime = 1068 + (7004 * 3.3f - c.s) / 70f; }
            g.Order(); v = new DirectorView { logic = g, playerPos = g.PositionOf(g.player), fieldSize = 20 }; v.track.length = 7004; v.track.data = new TrackInfo.Data { name = "Spa-Francorchamps", slug = "spa-francorchamps" }; if (what == "results") v.finishedAt = 1;
            for (int k = 0; k < 20; k++) { map.otherPos[k] = lap.lap[(n * 3 / 10 + k * 3 + n) % n]; map.otherCol[k] = GameData.Teams[k / 2].body; } map.others = 20;
        }
        if (what == "race" && Environment.GetEnvironmentVariable("SCREENS") != null) { Screens(v.logic, lap, Environment.GetEnvironmentVariable("SCREENS")); return; }
        // (WAITS=from|step|count: only the red flag's own part of the display, count times, as the clock runs: <prefix>-wait-000.svg …)
        var many = Environment.GetEnvironmentVariable("WAITS"); if (what == "red" && many != null) { var q = many.Split('|').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); for (int k = 0; k < (int)q[2]; k++) { var z = new Svg(); v.logic.waitClock = q[0] - q[1] * k; v.Top(z, W, H); File.WriteAllText(prefix + "-wait-" + k.ToString("000") + ".svg", "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='" + W + "' height='" + H + "' viewBox='0 0 " + W + " " + H + "'>\n" + z.sb + "</svg>", new UTF8Encoding(false)); } return; }
        // (BARS="message|0 to 3|seconds it's been there;…": only race control's bar: <prefix>-bar-000.svg …)
        var bars = Environment.GetEnvironmentVariable("BARS"); if (bars != null) { int k = 0; foreach (var b in bars.Split(';')) { var q = b.Split('|'); var z = new Svg(); DirectorView.Bar(z, W / 2, 22, q[0], (RaceLogic.Rc)int.Parse(q[1]), float.Parse(q[2], CultureInfo.InvariantCulture)); File.WriteAllText(prefix + "-bar-" + (k++).ToString("000") + ".svg", "<svg xmlns='http://www.w3.org/2000/svg' width='" + W + "' height='" + H + "' viewBox='0 0 " + W + " " + H + "'>\n" + z.sb + "</svg>", new UTF8Encoding(false)); } return; }
        if (what != "delay") HudLayout.Draw(p, st, W, H); if (v != null) { v.Top(new Svg(), W, H); Time.time += 1; v.Top(p, W, H); v.Tower(p, H); if (what == "results") v.Results(p, W, H); }
        { string rd = Environment.GetEnvironmentVariable("RADIO"); if (rd != null && what == "race") { var all = rd.Split(';'); if (all.Length == 1) Radio(p, rd, W, H); else { for (int k = 0; k < all.Length; k++) { var z = new Svg(); Radio(z, all[k], W, H); File.WriteAllText(prefix + "-radio-" + k.ToString("000") + ".svg", "<svg xmlns='http://www.w3.org/2000/svg' width='" + W + "' height='" + H + "' viewBox='0 0 " + W + " " + H + "'>\n" + z.sb + "</svg>", new UTF8Encoding(false)); } return; } } }
        int dbg; if (int.TryParse(Environment.GetEnvironmentVariable("DEBUGPAGE") ?? "", out dbg)) DebugPanel(p, W, dbg, v != null ? v.logic : null);
        File.WriteAllText(prefix + "-drive-" + what + ".svg", "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='" + W + "' height='" + H + "' viewBox='0 0 " + W + " " + H + "'>\n" + p.sb + "</svg>", new UTF8Encoding(false));
    }
}