using UnityEngine;

namespace RaceLimit
{
    // What's on the screens on the pit wall, and on the board held out to you: drawn from the race as it is now, into plain
    // pixels (with the steering wheel's letters), a picture at a time so that it costs next to nothing.
    // Six pictures, two across and three down (PitWallShape.Cell): 0 and 1 the order with the gaps, 2 the map with the cars on
    // it, 3 the weather, 4 your speed and pedals round the lap, 5 the plan for your car.
    public class PitScreens
    {
        public const int CW = WheelScreen.W / 2, CH = WheelScreen.H / 2, TW = CW * 2, TH = CH * 3; readonly WheelScreen d; public readonly Color32[] px = new Color32[TW * TH];
        public PitScreens(WheelScreen letters) { d = letters; for (int i = 0; i < px.Length; i++) px[i] = new Color32(8, 10, 14, 255); }
        static Color32 C(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8 & 255), (byte)(rgb & 255), 255); }
        static readonly Color32 Ground = C(0x0A0D12), White = C(0xF2F4F6), Soft = C(0x8B96A4), Line = C(0x1C232C), Green = C(0x35C56A), Yellow = C(0xF2C21A), Red = C(0xF0443A), Blue = C(0x3F8CF0), Purple = C(0xB55CF0);
        static readonly Color32[] Comp = { C(0xF0443A), C(0xF2C21A), C(0xF4F2EE), C(0x3DB54A), C(0x3F8CF0) };
        // (the page: 768 wide and 496 high, with y from the top)
        void Clear() { for (int i = 0; i < d.px.Length; i++) d.px[i] = Ground; }
        void Text(string s, float x, float y, int size, Color32 c, int al = 0) { d.Text(s, x, y - WheelScreen.L, size, c, al); }
        void Box(float x, float y, float w, float h, Color32 c) { d.Box(x, y - WheelScreen.L, w, h, c); }
        void Keep(int cell)
        {
            int x0 = cell % 2 * CW, y0 = cell / 2 * CH; for (int y = 0; y < CH; y++) for (int x = 0; x < CW; x++) { int a = y * 2 * WheelScreen.W + x * 2, b = a + WheelScreen.W; Color32 p = d.px[a], q = d.px[a + 1], r = d.px[b], s = d.px[b + 1]; px[(y0 + y) * TW + x0 + x] = new Color32((byte)(p.r + q.r + r.r + s.r >> 2), (byte)(p.g + q.g + r.g + s.g >> 2), (byte)(p.b + q.b + r.b + s.b >> 2), 255); }
        }

        // what it needs to know: the race; the map's points (0–1 across and up) and where each car is on it (the same way; the first is you); how fast and how hard you were going at each part of the lap (0–1)
        public Vector2[] map; public Vector2[] dots; public Color32[] dotCol; public float[] speed, gas, stop; public int here; public TeamRadio radio;
        static string F(float v, string f) { return v.ToString(f, System.Globalization.CultureInfo.InvariantCulture); }
        public void Draw(int cell, RaceLogic g)
        {
            Clear(); var me = g.player; var o = g.order;
            if (cell < 2)
            {
                Box(0, 0, 768, 46, Line); Text(cell == 0 ? "LAP " + Mathf.Clamp(g.Leader().lapsDone + 1, 1, g.laps) + "/" + g.laps : "GAPS", 14, 25, 34, White); Text(g.control == RaceLogic.Control.Green ? "GREEN" : g.control == RaceLogic.Control.Red || g.control == RaceLogic.Control.Waiting ? "RED" : g.control == RaceLogic.Control.Vsc || g.control == RaceLogic.Control.VscEnding ? "VSC" : "SC", 754, 25, 34, g.control == RaceLogic.Control.Green ? Green : g.control == RaceLogic.Control.Red || g.control == RaceLogic.Control.Waiting ? Red : Yellow, 2);
                for (int k = 0; k < 10; k++)
                {
                    int i = k + cell * 10; if (i >= o.Count) break; var c = o[i]; float y = 50 + k * 44.5f; bool you = c.isPlayer; if (you) Box(0, y, 768, 42, White); Color32 ink = you ? Ground : White; Text((i + 1).ToString(), 62, y + 22, 34, you ? ink : Soft, 2); var tc = GameData.Team(c.team).body; Box(80, y + 6, 12, 30, tc); Text(c.code, 110, y + 22, 34, ink); Box(270, y + 10, 24, 24, Comp[Mathf.Clamp(c.compound, 0, 4)]);
                    Text(Mathf.Max(0, 100 - Mathf.RoundToInt(c.wear * 100)) + "%", 400, y + 22, 34, c.wear > 0.7f ? Red : you ? ink : Soft, 2); string gap = c.retired ? "OUT" : c.inPit ? "PIT" : i == 0 ? "" : "+" + F(Mathf.Min(99f, (o[i - 1].s - c.s) / Mathf.Max(20f, c.v)), "0.0"); Text(gap, 560, y + 22, 34, c.inPit ? Yellow : ink, 2); if (c.bestLap > 0) Text((int)(c.bestLap / 60) + ":" + F(c.bestLap % 60, "00.0"), 754, y + 22, 34, you ? ink : Soft, 2);
                }
            }
            else if (cell == 2)
            {
                Text("TRACK", 14, 25, 34, Soft); if (map != null) for (int i = 0; i < map.Length; i++) { Vector2 a = At(map[i]), b = At(map[(i + 1) % map.Length]); int n = Mathf.Max(1, (int)((b - a).magnitude / 4f)); for (int k = 0; k < n; k++) { var q = Vector2.Lerp(a, b, k / (float)n); Box(q.x - 4, q.y - 4, 8, 8, C(0x59636F)); } }
                if (dots != null) for (int i = dots.Length - 1; i >= 0; i--) { var q = At(dots[i]); float r = i == 0 ? 13 : 9; Box(q.x - r, q.y - r, r * 2, r * 2, i == 0 ? White : dotCol[i]); if (i == 0) Box(q.x - 8, q.y - 8, 16, 16, dotCol[0]); }
            }
            else if (cell == 3)
            {
                var w = g.wx; bool on = w != null && w.on; Text("WEATHER", 14, 25, 34, Soft); string now = !on || w.meanRain < 0.03f ? w != null && on && w.meanLine > 0.05f ? "DRYING" : "DRY" : w.meanRain > 0.6f ? "HEAVY RAIN" : "RAIN"; Text(now, 384, 96, 76, now == "DRY" ? White : Blue, 1);
                Text(!on ? "NO RAIN COMING" : w.rainIn > 0 && w.rainIn < 900f ? "RAIN IN " + Mathf.Max(1, Mathf.RoundToInt(w.rainIn / 60f)) + " MIN" : w.meanRain > 0.03f ? "ROAD " + Mathf.RoundToInt(w.meanLine * 100) + "% WET" : "NO RAIN COMING", 384, 166, 46, Soft, 1);
                for (int k = 0; k < 15; k++) { float v = on ? Mathf.Clamp01(w.ahead[Mathf.Min(k, w.ahead.Length - 1)]) : 0, h = 4 + 220 * v; Box(24 + k * 48, 460 - h, 40, h, v > 0.45f ? Blue : v > 0.13f ? Green : v > 0.03f ? Yellow : C(0x2A333E)); } Box(24, 464, 720, 3, Soft);
            }
            else if (cell == 4)
            {
                Text("SPEED", 14, 25, 34, Soft); if (speed != null) for (int i = 0; i < speed.Length; i++) { float x = 14 + i * 740f / speed.Length, w = 740f / speed.Length + 0.5f; if (speed[i] > 0) Box(x, 330 - 270 * speed[i], w, 7, White); Box(x, 410 - 60 * gas[i], w, 60 * gas[i] + 1, Green); Box(x, 480 - 54 * stop[i], w, 54 * stop[i] + 1, Red); if (i == here) Box(x, 50, 3, 430, Yellow); }
            }
            else
            {
                int p = Mathf.Max(1, o.IndexOf(me) + 1); Text("P" + p, 20, 70, 128, White); Text("LAP " + Mathf.Clamp(me.lapsDone + 1, 1, g.laps) + "/" + g.laps, 748, 50, 46, Soft, 2); Box(0, 132, 768, 3, Line); int cc = Mathf.Clamp(me.compound, 0, 4); Box(20, 158, 40, 40, Comp[cc]); Text(new[] { "SOFT", "MEDIUM", "HARD", "INTER", "WET" }[cc], 78, 180, 46, White); Text(Mathf.Max(0, 100 - Mathf.RoundToInt(me.wear * 100)) + "%", 748, 180, 46, me.wear > 0.7f ? Red : me.wear > 0.5f ? Yellow : Green, 2);
                Box(20, 214, 728, 16, Line); Box(20, 214, 728 * Mathf.Clamp01(1 - me.wear), 16, me.wear > 0.7f ? Red : me.wear > 0.5f ? Yellow : Green); int s = radio != null ? radio.boxing ? 0 : radio.StopIn(me.wear) : -1; Box(20, 262, 728, 96, radio != null && radio.boxing ? Yellow : Line); Text(radio != null && radio.boxing ? "BOX THIS LAP" : s < 0 ? "NO STOP" : s == 0 ? "STOP NOW" : "STOP IN " + s + (s == 1 ? " LAP" : " LAPS"), 384, 312, 76, radio != null && radio.boxing ? Ground : White, 1);
                int nt = radio == null ? 1 : radio.nextTyre >= 0 ? radio.nextTyre : radio.BestTyre(); Text("NEXT SET", 20, 414, 46, Soft); Box(250, 392, 40, 40, Comp[nt]); Text(new[] { "SOFT", "MEDIUM", "HARD", "INTER", "WET" }[nt], 306, 414, 46, White); Text(me.penalty > 0 ? "+" + F(me.penalty, "0") + " PEN" : "", 748, 414, 46, Red, 2);
            }
            Keep(cell);
        }
        static Vector2 At(Vector2 m) { return new Vector2(60 + m.x * 648, 470 - m.y * 420); }

        // the board: your place, the gap, and the laps to go (or BOX)
        public const int BW = 256, BH = 296;
        public Color32[] Board(string a, string b, string c)
        {
            for (int i = 0; i < d.px.Length; i++) d.px[i] = C(0x101113); string[] s = { a, b, c }; const float x0 = (768 - BW / WheelScreen.K) / 2, h = BH / WheelScreen.K / 3; float y0 = (496 - BH / WheelScreen.K) / 2; for (int k = 0; k < 3; k++) { if (k > 0) Box(x0, y0 + k * h - 2, BW / WheelScreen.K, 4, C(0x3A3D42)); Text(s[k], 384, y0 + (k + 0.5f) * h, 128, k == 0 ? White : Yellow, 1); }
            var o = new Color32[BW * BH]; int ox = (WheelScreen.W - BW) / 2, oy = (WheelScreen.H - BH) / 2; for (int y = 0; y < BH; y++) System.Array.Copy(d.px, (oy + y) * WheelScreen.W + ox, o, y * BW, BW); return o;
        }
    }
}
