using UnityEngine;

namespace RaceLimit
{
    // The picture on the message screen beside the start lights: big square LEDs, 80 across and 40 down, one or two lines
    // of capitals. (Kept apart from RLStart so it can be drawn to a file outside Unity too: scripts/unity/startpreview.)
    // Nothing on it flashes.
    public class StartBoard
    {
        public const int COLS = 80, ROWS = 40, DOT = 8, W = COLS * DOT, H = ROWS * DOT;
        public readonly Color32[] px = new Color32[W * H]; // (the bottom row first, as Unity's textures are)
        readonly Color32[] led = new Color32[COLS * ROWS];
        public static readonly Color32 Amber = new Color32(255, 176, 40, 255), White = new Color32(240, 244, 250, 255), Green = new Color32(40, 230, 90, 255), Red = new Color32(255, 44, 40, 255), Yellow = new Color32(255, 214, 30, 255), Blue = new Color32(70, 130, 255, 255), Black = new Color32(5, 6, 7, 255);

        // 5 × 7 letters: each number is one row, its lowest five bits the dots from left to right
        const string SET = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789:/-.+";
        static readonly byte[] F =
        {
            14,17,17,31,17,17,17, 30,17,17,30,17,17,30, 14,17,16,16,16,17,14, 30,17,17,17,17,17,30, 31,16,16,30,16,16,31, 31,16,16,30,16,16,16, 14,17,16,23,17,17,14, 17,17,17,31,17,17,17, 14,4,4,4,4,4,14, 7,2,2,2,2,18,12,
            17,18,20,24,20,18,17, 16,16,16,16,16,16,31, 17,27,21,21,17,17,17, 17,25,21,19,17,17,17, 14,17,17,17,17,17,14, 30,17,17,30,16,16,16, 14,17,17,17,21,18,13, 30,17,17,30,20,18,17, 15,16,16,14,1,1,30, 31,4,4,4,4,4,4,
            17,17,17,17,17,17,14, 17,17,17,17,17,10,4, 17,17,17,21,21,27,17, 17,17,10,4,10,17,17, 17,17,10,4,4,4,4, 31,1,2,4,8,16,31,
            14,17,19,21,25,17,14, 4,12,4,4,4,4,14, 14,17,1,6,8,16,31, 14,17,1,6,1,17,14, 2,6,10,18,31,2,2, 31,16,30,1,1,17,14, 14,16,16,30,17,17,14, 31,1,2,4,4,8,8, 14,17,17,14,17,17,14, 14,17,17,15,1,1,14,
            0,4,4,0,4,4,0, 1,1,2,4,8,16,16, 0,0,0,31,0,0,0, 0,0,0,0,0,12,12, 0,4,4,31,4,4,0,
        };
        static int Adv(char ch, int k) { return ch == ' ' ? 3 * k : ch == ':' || ch == '.' ? 4 * k : 6 * k; }
        static int Width(string s, int k) { int w = 0; foreach (char c in s) w += Adv(c, k); return Mathf.Max(0, w - k); }

        // a: the top line (or the only one, bigger); b: the bottom line; fill: the whole board in the colour with black letters (flags)
        public void Draw(string a, string b, Color32 ca, Color32 cb, bool fill)
        {
            for (int i = 0; i < led.Length; i++) led[i] = fill ? ca : Black; if (fill) ca = cb = Black;
            if (!string.IsNullOrEmpty(b)) { Line(a, 2, 17, ca); Line(b, 21, 17, cb); } else Line(a, 3, 34, ca);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                Color32 c = led[(ROWS - 1 - y / DOT) * COLS + x / DOT]; float u = (x % DOT + 0.5f) / DOT - 0.5f, v = (y % DOT + 0.5f) / DOT - 0.5f, r = Mathf.Sqrt(u * u + v * v); float k = Mathf.Clamp01((0.46f - r) * 9f) * 0.92f + 0.08f; // (round LEDs, dark between them)
                px[y * W + x] = new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
            }
        }
        void Line(string s, int top, int room, Color32 c)
        {
            if (string.IsNullOrEmpty(s)) return; int k = room / 7; while (k > 1 && Width(s, k) > COLS - 2) k--; int x = (COLS - Width(s, k)) / 2, y = top + (room - 7 * k) / 2;
            foreach (char ch in s)
            {
                int g = SET.IndexOf(ch); if (g >= 0) for (int j = 0; j < 7; j++) for (int i = 0; i < 5; i++) if ((F[g * 7 + j] >> (4 - i) & 1) != 0) for (int q = 0; q < k * k; q++) { int X = x + i * k + q % k, Yy = y + j * k + q / k; if (X >= 0 && X < COLS && Yy >= 0 && Yy < ROWS) led[Yy * COLS + X] = c; }
                x += Adv(ch, k);
            }
        }
    }
}
