using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The teams' stands on the pit wall: the same kind of thing for everyone, a long box with a roof and a row of screens, but each
    // team's is a different length, with its own roof, sides, screens and seats. In the wall's own directions: x along it, y up
    // from the lane, z towards the garages; z = 0 is the face of the wall on the lane's side. Plain lists of triangles, as
    // MarshalShape: ORANGE the team's colour, ROOF its second one, SIGN its name (one picture), FENCE the screens (a picture
    // with CELLS of them), SKIN, DARK, STEEL and WHITE as there. So scripts/unity/racelogic can draw it too.
    public static class PitWallShape
    {
        public class Style
        {
            public int seats, rows, roof, sides, people; public bool bossInGarage; public float screen = 0.62f; // (roof: 0 flat slab, 1 arch, 2 slab with slanted visors, 3 open frame, 4 none but two parasols, 5 rising to the track; sides: 0 open, 1 half, 2 whole)
            public float Wide { get { return seats * 0.74f + 0.46f; } }
        }
        // in the order of GameData.Teams. Four to eight seats, as in real life; two teams' engineers and boss sit in the garage and leave a short stand here; one has a tiny one to save money
        public static readonly Style[] Styles =
        {
            new Style { seats = 6, rows = 2, roof = 2, sides = 1, people = 5 }, new Style { seats = 7, rows = 2, roof = 1, sides = 2, people = 6 }, new Style { seats = 5, rows = 1, roof = 5, sides = 1, people = 5, screen = 0.72f }, new Style { seats = 6, rows = 3, roof = 0, sides = 0, people = 5 }, new Style { seats = 8, rows = 2, roof = 0, sides = 2, people = 7 },
            new Style { seats = 4, rows = 2, roof = 1, sides = 1, people = 3, bossInGarage = true }, new Style { seats = 6, rows = 2, roof = 5, sides = 2, people = 6 }, new Style { seats = 5, rows = 2, roof = 3, sides = 0, people = 4 }, new Style { seats = 4, rows = 3, roof = 2, sides = 2, people = 3, bossInGarage = true }, new Style { seats = 3, rows = 1, roof = 4, sides = 0, people = 3 },
        };
        public const int CELLS = 6; // (pictures on the screens, two across and three down: timing, timing, map, weather, traces, plan)
        public static Rect Cell(int k) { k %= CELLS; return new Rect(k % 2 * 0.5f + 0.004f, k / 2 / 3f + 0.004f, 0.492f, 1 / 3f - 0.008f); }
        const int STEEL = MarshalShape.STEEL, TEAM = MarshalShape.ORANGE, DARK = MarshalShape.DARK, SKIN = MarshalShape.SKIN, WHITE = MarshalShape.WHITE, SECOND = MarshalShape.ROOF, SIGN = MarshalShape.SIGN, SCREEN = MarshalShape.FENCE;
        static void B(MarshalShape.Part p, float x, float y, float z, float w, float h, float d) { MarshalShape.Box(p, new Vector3(x, y, z), Vector3.right, Vector3.up, Vector3.forward, w, h, d); }
        // a box leaning back or forward (angle from upright, degrees, about x)
        static void Lean(MarshalShape.Part p, Vector3 c, float w, float h, float d, float deg) { float a = deg * Mathf.Deg2Rad; Vector3 y = new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)), z = new Vector3(0, -Mathf.Sin(a), Mathf.Cos(a)); MarshalShape.Box(p, c, Vector3.right, y, z, w, h, d); }

        public const float DECK = 0.42f, SEAT = 1.06f, DESK = 0.3f; // (the floor they climb up to, the seats, and how far the desk is above the wall)
        public static float SeatX(Style s, int k) { return (k - (s.seats - 1) / 2f) * 0.74f; }
        public static Vector3 SeatAt(Style s, int k) { return new Vector3(SeatX(s, k), SEAT, 0.66f); }

        // wall: how high the wall is (m)
        public static void Stand(MarshalShape.Part[] P, Style s, float wall)
        {
            float w = s.Wide, desk = wall + DESK, top = desk + (s.rows == 1 ? 1.5f : s.rows == 2 ? 1.62f : 1.86f), h = w / 2; var st = P[STEEL]; var dk = P[DARK];
            // the floor, on its feet, with a step at each end
            B(st, 0, DECK, 0.55f, w, 0.05f, 1.0f); B(dk, 0, DECK + 0.03f, 0.55f, w - 0.06f, 0.012f, 0.94f); for (int k = 0; k <= Mathf.Max(1, s.seats / 2); k++) { float x = Mathf.Lerp(-h + 0.06f, h - 0.06f, k / (float)Mathf.Max(1, s.seats / 2)); B(st, x, DECK / 2, 1.0f, 0.05f, DECK, 0.05f); B(st, x, DECK / 2, 0.1f, 0.05f, DECK, 0.05f); B(dk, x, 0.015f, 1.0f, 0.14f, 0.03f, 0.14f); }
            foreach (float d in new[] { -1f, 1f }) { B(st, d * (h + 0.16f), DECK * 0.5f, 0.6f, 0.28f, 0.03f, 0.5f); B(st, d * (h + 0.16f), DECK * 0.25f, 0.6f, 0.03f, DECK * 0.5f, 0.45f); }
            B(st, 0, DECK + 0.24f, 0.3f, w - 0.1f, 0.03f, 0.03f); // (the bar their feet rest on)
            // the desk over the wall, its panel on the lane's side, and the back of it in the team's colour to the track
            B(dk, 0, desk, 0.1f, w, 0.045f, 0.62f); Lean(P[TEAM], new Vector3(0, desk - 0.2f, 0.36f), w - 0.04f, 0.36f, 0.025f, 14f); B(P[SECOND], 0, desk - 0.03f, 0.415f, w, 0.03f, 0.02f); B(P[TEAM], 0, desk - 0.12f, -0.2f, w, 0.3f, 0.03f);
            // keyboards, a few headsets and bottles on the desk
            for (int k = 0; k < s.seats; k++) { float x = SeatX(s, k); B(dk, x, desk + 0.033f, 0.22f, 0.4f, 0.016f, 0.13f); B(st, x, desk + 0.043f, 0.22f, 0.37f, 0.005f, 0.105f); if (k % 3 == 1) { B(P[TEAM], x + 0.29f, desk + 0.12f, 0.12f, 0.065f, 0.19f, 0.065f); B(dk, x + 0.29f, desk + 0.23f, 0.12f, 0.035f, 0.03f, 0.035f); } else B(P[WHITE], x + 0.27f, desk + 0.03f, 0.25f, 0.15f, 0.008f, 0.21f); }
            // the screens: a row (or two or three), each leaning to the eye, on a frame behind them
            float sw = s.screen, sh = sw * 0.57f, y0 = desk + 0.1f + sh / 2; int n = Mathf.FloorToInt((w - 0.1f) / (sw + 0.03f)); for (int r = 0; r < s.rows; r++) for (int k = 0; k < n; k++)
            {
                float x = (k - (n - 1) / 2f) * (sw + 0.03f), y = y0 + r * (sh + 0.035f); float lean = r == 0 ? -7f : r == 1 ? 5f : 13f, a = lean * Mathf.Deg2Rad; var c = new Vector3(x, y, -0.1f + (r == 2 ? 0.045f : 0)); Lean(dk, c, sw, sh, 0.045f, lean); Vector3 up = new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)), f = new Vector3(0, -Mathf.Sin(a), Mathf.Cos(a));
                Glass(P[SCREEN], c + f * 0.0245f, Vector3.right, up, f, sw - 0.035f, sh - 0.035f, Cell((k * 5 + r * 3 + s.seats) % CELLS));
            }
            B(st, 0, y0 + (s.rows - 1) * (sh + 0.035f) * 0.5f, -0.16f, w - 0.2f, 0.04f, 0.04f); B(P[TEAM], 0, y0 + (s.rows - 1) * (sh + 0.035f) / 2, -0.2f, w - 0.02f, s.rows * (sh + 0.035f) + 0.02f, 0.02f); // (what the track sees: their backs, covered)
            MarshalShape.Sheet(P[SIGN], new Vector3(0, y0 + (s.rows - 1) * (sh + 0.035f) / 2, -0.215f), -Vector3.forward, Mathf.Min(w - 0.5f, 3.6f), Mathf.Min(w - 0.5f, 3.6f) / 8f, 0.004f, new Rect(0, 0, 1, 1));
            // the posts
            if (s.roof != 4) foreach (float d in new[] { -1f, 1f }) { B(st, d * (h - 0.05f), (desk + top) / 2, -0.17f, 0.07f, top - desk, 0.07f); if (s.sides == 0) B(st, d * (h - 0.05f), (DECK + top) / 2, 1.02f, 0.055f, top - DECK, 0.055f); }
            // the sides
            if (s.sides > 0) foreach (float d in new[] { -1f, 1f }) { float zz = s.sides == 2 ? 1.02f : 0.5f; B(P[TEAM], d * (h - 0.01f), (desk + top) / 2 - (s.sides == 2 ? 0.25f : 0), (zz - 0.2f) / 2, 0.035f, top - desk + (s.sides == 2 ? 0.5f : 0), zz + 0.2f); B(P[SECOND], d * (h + 0.01f), top - 0.3f, (zz - 0.2f) / 2, 0.02f, 0.06f, zz + 0.2f); if (s.sides == 1) B(st, d * (h - 0.05f), (DECK + top) / 2, 1.02f, 0.055f, top - DECK, 0.055f); }
            Roof(P, s, top, w);
            // the seats
            for (int k = 0; k < s.seats; k++) { var q = SeatAt(s, k); MarshalShape.Limb(st, new Vector3(q.x, DECK + 0.03f, q.z), new Vector3(q.x, SEAT - 0.05f, q.z), 0.03f, 0.03f); Disc(st, new Vector3(q.x, DECK + 0.03f, q.z), 0.19f, 0.02f); Disc(dk, new Vector3(q.x, SEAT - 0.045f, q.z), 0.185f, 0.07f); if (s.roof != 4) { Lean(dk, new Vector3(q.x, SEAT + 0.24f, q.z + 0.22f), 0.32f, 0.2f, 0.04f, 8f); B(st, q.x, SEAT + 0.07f, q.z + 0.19f, 0.04f, 0.22f, 0.02f); } }
        }
        static void Disc(MarshalShape.Part p, Vector3 c, float r, float h) { MarshalShape.Tube(p, new[] { c, c, c + Vector3.up * h * 0.8f, c + Vector3.up * h, c + Vector3.up * h }, new[] { new Vector2(0.004f, 0.004f), new Vector2(r, r), new Vector2(r, r), new Vector2(r * 0.85f, r * 0.85f), new Vector2(0.004f, 0.004f) }, Vector3.right, Vector3.forward, 14); }
        // a picture facing f, one side (right way round for whoever it faces)
        static void Glass(MarshalShape.Part p, Vector3 c, Vector3 x, Vector3 y, Vector3 f, float w, float h, Rect uv)
        {
            int o = p.v.Count; Vector3 r = Vector3.Cross(f, y).normalized * (w / 2), u = y * (h / 2); foreach (var v in new[] { c - r - u, c + r - u, c + r + u, c - r + u }) { p.v.Add(v); p.n.Add(f); } p.uv.Add(new Vector2(uv.x, uv.y)); p.uv.Add(new Vector2(uv.x + uv.width, uv.y)); p.uv.Add(new Vector2(uv.x + uv.width, uv.y + uv.height)); p.uv.Add(new Vector2(uv.x, uv.y + uv.height));
            bool turn = Vector3.Dot(Vector3.Cross(r, u), f) < 0; foreach (int q in turn ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) p.t.Add(o + q);
        }
        static void Roof(MarshalShape.Part[] P, Style s, float top, float w)
        {
            float h = w / 2, z0 = -0.42f, z1 = 1.32f, zm = (z0 + z1) / 2, dz = z1 - z0; var team = P[TEAM]; var two = P[SECOND]; var st = P[STEEL]; float name = Mathf.Min(w - 0.6f, 2.8f); var whole = new Rect(0, 0, 1, 1);
            System.Action<float, float> names = (y, off) => { MarshalShape.Sheet(P[SIGN], new Vector3(0, y, z1 + off), Vector3.forward, name, name / 8f, 0.006f, whole); MarshalShape.Sheet(P[SIGN], new Vector3(0, y, z0 - off), -Vector3.forward, name, name / 8f, 0.006f, whole); };
            if (s.roof == 0) { B(team, 0, top + 0.06f, zm, w + 0.3f, 0.12f, dz); foreach (float z in new[] { z0, z1 }) { B(two, 0, top + 0.11f, z, w + 0.32f, 0.4f, 0.04f); B(team, 0, top - 0.11f, z, w + 0.33f, 0.04f, 0.05f); } foreach (float d in new[] { -1f, 1f }) B(two, d * (h + 0.15f), top + 0.11f, zm, 0.04f, 0.4f, dz); names(top + 0.12f, 0.025f); Lamps(P, w, top - 0.01f); }
            else if (s.roof == 1)
            {
                const int N = 8; for (int k = 0; k < N; k++) { float a = k / (float)N, b = (k + 1f) / N; System.Func<float, Vector3> at = t => new Vector3(0, top - 0.06f + 0.34f * Mathf.Sin(t * Mathf.PI), Mathf.Lerp(z0 - 0.08f, z1 + 0.08f, t)); Vector3 p = at(a), q = at(b), d = (q - p).normalized, n = Vector3.Cross(d, Vector3.right).normalized; MarshalShape.Box(k == 0 || k == N - 1 ? two : team, (p + q) / 2, Vector3.right, n, d, w + 0.28f, 0.05f, (q - p).magnitude + 0.01f); }
                foreach (float d in new[] { -1f, 1f }) B(st, d * (h - 0.05f), top + 0.02f, zm, 0.05f, 0.05f, dz); foreach (float z in new[] { z0, z1 }) B(two, 0, top - 0.03f, z + (z < 0 ? -0.1f : 0.1f), w + 0.28f, 0.34f, 0.03f); names(top - 0.03f, 0.12f); Lamps(P, w, top - 0.06f);
            }
            else if (s.roof == 2)
            {
                B(team, 0, top + 0.05f, zm, w + 0.2f, 0.1f, dz - 0.3f); foreach (int k in new[] { -1, 1 }) { float z = k < 0 ? z0 : z1; Lean(two, new Vector3(0, top - 0.03f, z + k * 0.04f), w + 0.22f, 0.44f, 0.035f, -k * 32f); Lean(team, new Vector3(0, top + 0.15f, z - k * 0.07f), w + 0.24f, 0.05f, 0.05f, -k * 32f); }
                foreach (int k in new[] { -1, 1 }) { float a = k * 32f * Mathf.Deg2Rad; Vector3 n = new Vector3(0, Mathf.Sin(Mathf.Abs(a)), k * Mathf.Cos(a)), up = new Vector3(0, Mathf.Cos(a), -k * Mathf.Sin(Mathf.Abs(a))), c = new Vector3(0, top - 0.03f, (k < 0 ? z0 : z1) + k * 0.04f) + n * 0.022f; Glass(P[SIGN], c, Vector3.right, up, n, name, name / 8f, whole); } Lamps(P, w, top);
            }
            else if (s.roof == 3)
            {
                // an open frame of thin tubes, with a tight cloth on it
                foreach (float z in new[] { z0, z1 }) foreach (float y in new[] { top, top + 0.22f }) B(st, 0, y, z, w + 0.2f, 0.035f, 0.035f); int n = s.seats * 2; for (int k = 0; k < n; k++) foreach (float z in new[] { z0, z1 }) { float a = -h + k * w / n, b = a + w / n; MarshalShape.Bar(st, new Vector3(a, top + (k % 2) * 0.22f, z), new Vector3(b, top + ((k + 1) % 2) * 0.22f, z), 0.022f); }
                for (int k = 0; k <= 4; k++) { float x = -h + k * w / 4; B(st, x, top + 0.22f, zm, 0.03f, 0.03f, dz); } B(team, 0, top + 0.25f, zm, w + 0.1f, 0.015f, dz + 0.04f); foreach (float z in new[] { z0, z1 }) B(two, 0, top + 0.11f, z + (z < 0 ? 0.03f : -0.03f), name + 0.2f, 0.36f, 0.012f); names(top + 0.11f, 0.02f); Lamps(P, w, top + 0.18f);
            }
            else if (s.roof == 4)
            {
                // (no money for a roof: two parasols)
                foreach (float d in new[] { -1f, 1f }) { var c = new Vector3(d * (h * 0.55f), top + 0.55f, 0.5f); MarshalShape.Limb(st, new Vector3(c.x, DECK, 1.0f), new Vector3(c.x, c.y, 1.0f - 0.12f), 0.02f, 0.02f); const int N = 8; for (int k = 0; k < N; k++) { float a = k * Mathf.PI * 2 / N, b = (k + 1) * Mathf.PI * 2 / N; System.Func<float, Vector3> e = q => c + new Vector3(Mathf.Cos(q) * 0.92f, -0.3f, Mathf.Sin(q) * 0.92f + 0.3f); MarshalShape.Tri(P[k % 2 == 0 ? TEAM : SECOND], c + Vector3.forward * 0.38f, e(a), e(b)); } }
            }
            else
            {
                // one sheet rising to the track, like a wing, with an end plate each side
                Vector3 a = new Vector3(0, top + 0.5f, z0 - 0.16f), b = new Vector3(0, top - 0.02f, z1 + 0.05f), d = (b - a).normalized, n = Vector3.Cross(d, Vector3.right).normalized; MarshalShape.Box(team, (a + b) / 2, Vector3.right, n, d, w + 0.22f, 0.07f, (b - a).magnitude); MarshalShape.Box(two, a + d * 0.12f + n * 0.01f, Vector3.right, n, d, w + 0.24f, 0.075f, 0.16f);
                foreach (float k in new[] { -1f, 1f }) MarshalShape.Box(two, (a + b) / 2 + Vector3.right * (k * (h + 0.12f)), Vector3.right, n, d, 0.03f, 0.24f, (b - a).magnitude); B(two, 0, top - 0.06f, z1 + 0.1f, w + 0.1f, 0.34f, 0.03f); B(two, 0, top + 0.26f, z0 - 0.2f, w + 0.1f, 0.34f, 0.03f); MarshalShape.Sheet(P[SIGN], new Vector3(0, top - 0.06f, z1 + 0.12f), Vector3.forward, name, name / 8f, 0.006f, whole); MarshalShape.Sheet(P[SIGN], new Vector3(0, top + 0.26f, z0 - 0.22f), -Vector3.forward, name, name / 8f, 0.006f, whole); foreach (float k in new[] { -1f, 1f }) B(st, k * (h - 0.05f), top + 0.2f, -0.17f, 0.06f, 0.5f, 0.06f); Lamps(P, w, top - 0.1f);
            }
            // aerials, and the little camera every stand has
            if (s.roof != 4) { float y = top + (s.roof == 5 ? 0.3f : s.roof == 1 ? 0.25f : s.roof == 3 ? 0.25f : 0.12f); for (int k = 0; k < 2 + s.seats % 3; k++) { float x = -h * 0.8f + k * 0.5f; B(st, x, y + 0.3f, 0.3f, 0.016f, 0.6f, 0.016f); B(P[DARK], x, y + 0.02f, 0.3f, 0.09f, 0.05f, 0.09f); } B(P[WHITE], h * 0.7f, y + 0.08f, 0.2f, 0.16f, 0.12f, 0.24f); }
        }
        static void Lamps(MarshalShape.Part[] P, float w, float y) { B(P[WHITE], 0, y - 0.015f, 0.55f, w - 0.5f, 0.02f, 0.05f); }

        // the same people's desk in the garage: a wide table with screens on it, and the chairs behind (z: out to the lane)
        public static void GarageDesk(MarshalShape.Part[] P, int seats)
        {
            float w = seats * 0.8f + 0.2f; B(P[DARK], 0, 0.95f, 0, w, 0.05f, 0.7f); B(P[TEAM], 0, 0.6f, 0.33f, w - 0.05f, 0.66f, 0.03f); foreach (float d in new[] { -1f, 1f }) B(P[TEAM], d * (w / 2 - 0.02f), 0.47f, 0, 0.04f, 0.94f, 0.68f); MarshalShape.Sheet(P[SIGN], new Vector3(0, 0.62f, 0.35f), Vector3.forward, Mathf.Min(2f, w - 0.3f), Mathf.Min(2f, w - 0.3f) / 8f, 0.006f, new Rect(0, 0, 1, 1));
            for (int k = 0; k < seats; k++) for (int r = 0; r < 1; r++) { float x = (k - (seats - 1) / 2f) * 0.8f, y = 1.14f; B(P[DARK], x, y, 0.16f, 0.66f, 0.38f, 0.045f); Glass(P[SCREEN], new Vector3(x, y, 0.136f), Vector3.right, Vector3.up, -Vector3.forward, 0.62f, 0.345f, Cell(k * 2 + r * 3)); if (r == 0) { B(P[STEEL], x, 1.05f, 0.2f, 0.05f, 0.2f, 0.03f); Disc(P[DARK], new Vector3(x, 0.66f, -0.62f), 0.19f, 0.07f); MarshalShape.Limb(P[STEEL], new Vector3(x, 0.03f, -0.62f), new Vector3(x, 0.66f, -0.62f), 0.03f, 0.03f); B(P[DARK], x, 0.985f, -0.2f, 0.4f, 0.016f, 0.13f); } }
        }

        // ---- the people: a shirt in the team's colour, dark trousers, a headset ----
        // How each holds his arms and sits. Angles in degrees: lift: the upper arm, from hanging down to straight ahead (90) and up (180); out: away from the body; bend: the elbow
        public struct Pose { public float up, leanOn, turn, liftL, outL, bendL, liftR, outR, bendR, nod; } // (up: 0 sitting, 1 standing)
        public static readonly Pose Typing = new Pose { leanOn = 10, liftL = 34, outL = 8, bendL = 62, liftR = 34, outR = 8, bendR = 62, nod = 6 }, Talking = new Pose { leanOn = 6, liftL = 30, outL = 6, bendL = 60, liftR = 62, outR = 22, bendR = 118, nod = 0 }, Points = new Pose { leanOn = 16, turn = -6, liftL = 30, outL = 8, bendL = 55, liftR = 84, outR = 4, bendR = 12, nod = -4 }, ArmsUp = new Pose { up = 1, liftL = 168, outL = 22, bendL = 18, liftR = 172, outR = 20, bendR = 10, nod = -12 }, Fist = new Pose { up = 1, leanOn = 6, liftL = 24, outL = 12, bendL = 70, liftR = 96, outR = 14, bendR = 96, nod = 4 }, Head = new Pose { leanOn = 4, liftL = 118, outL = 34, bendL = 128, liftR = 118, outR = 34, bendR = 128, nod = 14 }, Holds = new Pose { up = 1, leanOn = 14, liftL = 92, outL = -4, bendL = 26, liftR = 92, outR = -4, bendR = 26, nod = -4 }, Watches = new Pose { up = 1, leanOn = 3, turn = 30, liftL = 10, outL = 10, bendL = 12, liftR = 62, outR = 20, bendR = 118, nod = 0 }, ArmsFolded = new Pose { leanOn = 2, liftL = 38, outL = -18, bendL = 96, liftR = 42, outR = -18, bendR = 92, nod = 0 };
        static float L(float a, float b, float k) { return a + (b - a) * k; }
        public static Pose Mix(Pose a, Pose b, float k) { return new Pose { up = L(a.up, b.up, k), leanOn = L(a.leanOn, b.leanOn, k), turn = L(a.turn, b.turn, k), liftL = L(a.liftL, b.liftL, k), outL = L(a.outL, b.outL, k), bendL = L(a.bendL, b.bendL, k), liftR = L(a.liftR, b.liftR, k), outR = L(a.outR, b.outR, k), bendR = L(a.bendR, b.bendR, k), nod = L(a.nod, b.nod, k) }; }

        // seat: the top of his seat; floor: what he stands on; front: the way he looks; look 0-3: hair, cap or none, and how big he is
        public static void Person(MarshalShape.Part[] P, Vector3 seat, float floor, Vector3 front, Pose q, int look)
        {
            front.y = 0; front = front.normalized; Vector3 up = Vector3.up, side = Vector3.Cross(up, front).normalized; float big = look % 3 == 1 ? 1.07f : look % 3 == 2 ? 0.95f : 1f;
            // (sitting, the hips are on the seat; standing, in front of it at their own height)
            float hipH = Mathf.Lerp(seat.y + 0.09f, floor + 0.93f * big, q.up); Vector3 hip = new Vector3(seat.x, hipH, seat.z) + front * (0.24f * q.up); float a = q.leanOn * Mathf.Deg2Rad; Vector3 spine = (up * Mathf.Cos(a) + front * Mathf.Sin(a)).normalized, chestF = Vector3.Cross(side, spine).normalized; if (Vector3.Dot(chestF, front) < 0) chestF = -chestF; float tw = q.turn * Mathf.Deg2Rad; Vector3 sh = (side * Mathf.Cos(tw) + chestF * Mathf.Sin(tw)).normalized;
            // the legs
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 h = hip + side * (s * 0.095f), foot = Vector3.Lerp(new Vector3(seat.x, Mathf.Max(floor + 0.09f, seat.y - 0.56f), seat.z) + front * 0.42f + side * (s * 0.12f), new Vector3(seat.x, floor + 0.09f, seat.z) + front * 0.24f + side * (s * 0.13f), q.up); Vector3 knee = Joint(h, foot, 0.44f * big, 0.44f * big, front + up * 0.35f * (1 - q.up)); MarshalShape.Limb(P[DARK], h, knee, 0.088f, 0.066f); MarshalShape.Limb(P[DARK], knee, foot, 0.064f, 0.05f); MarshalShape.Limb(P[look % 3 == 0 ? WHITE : DARK], foot + up * -0.035f - front * 0.03f, foot + up * -0.045f + front * 0.13f, 0.05f, 0.04f);
            }
            // the body, in the team's shirt with its second colour on the shoulders
            System.Func<float, float, Vector3> T = (y, z) => hip + spine * (y * big) + chestF * z; float b = look % 3 == 1 ? 1.13f : 1f;
            MarshalShape.Tube(P[DARK], new[] { T(-0.1f, 0), T(-0.08f, 0), T(0.02f, 0), T(0.06f, 0) }, new[] { new Vector2(0.06f, 0.05f), new Vector2(0.165f * b, 0.125f * b), new Vector2(0.168f * b, 0.125f * b), new Vector2(0.15f, 0.11f) }, side, chestF, 10);
            MarshalShape.Tube(P[TEAM], new[] { T(0.02f, 0), T(0.03f, 0), T(0.16f, 0.005f), T(0.3f, 0.01f), T(0.42f, 0.01f) }, new[] { new Vector2(0.15f, 0.11f), new Vector2(0.172f * b, 0.13f * b), new Vector2(0.168f * b, 0.124f * b), new Vector2(0.185f * b, 0.126f * b), new Vector2(0.2f * b, 0.122f * b) }, sh, Vector3.Cross(sh, spine).normalized, 12);
            MarshalShape.Tube(P[SECOND], new[] { T(0.42f, 0.01f), T(0.5f, 0.002f), T(0.55f, -0.005f), T(0.57f, -0.005f) }, new[] { new Vector2(0.2f * b, 0.122f * b), new Vector2(0.175f * b, 0.1f), new Vector2(0.085f, 0.07f), new Vector2(0.06f, 0.06f) }, sh, Vector3.Cross(sh, spine).normalized, 12);
            // the head: neck, face, hair or a cap, and the headset with its little microphone
            float nd = q.nod * Mathf.Deg2Rad; Vector3 hu = (up * Mathf.Cos(nd + a * 0.3f) + front * Mathf.Sin(nd + a * 0.3f)).normalized, hf0 = Vector3.Cross(sh, hu).normalized; if (Vector3.Dot(hf0, front) < 0) hf0 = -hf0; Vector3 hs = sh, c = T(0.6f, 0.015f); System.Func<float, float, float, Vector3> H = (x, y, z) => c + hs * x + hu * y + hf0 * z;
            MarshalShape.Limb(P[SKIN], T(0.52f, 0), H(0, 0.03f, 0), 0.05f, 0.05f); MarshalShape.Tube(P[SKIN], new[] { H(0, 0.0f, 0.02f), H(0, 0.03f, 0.022f), H(0, 0.1f, 0.016f), H(0, 0.17f, 0.008f), H(0, 0.235f, 0), H(0, 0.245f, 0) }, new[] { new Vector2(0.02f, 0.025f), new Vector2(0.053f, 0.068f), new Vector2(0.073f, 0.092f), new Vector2(0.077f, 0.098f), new Vector2(0.045f, 0.055f), new Vector2(0.004f, 0.004f) }, hs, hf0, 12); MarshalShape.Limb(P[SKIN], H(0, 0.115f, 0.1f), H(0, 0.095f, 0.118f), 0.012f, 0.014f);
            if (look % 4 == 0 || look % 4 == 3) { int m = look % 4 == 0 ? TEAM : SECOND; MarshalShape.Tube(P[m], new[] { H(0, 0.155f, 0), H(0, 0.165f, 0), H(0, 0.225f, -0.004f), H(0, 0.262f, -0.008f), H(0, 0.27f, -0.008f) }, new[] { new Vector2(0.08f, 0.102f), new Vector2(0.084f, 0.107f), new Vector2(0.076f, 0.096f), new Vector2(0.04f, 0.05f), new Vector2(0.004f, 0.004f) }, hs, hf0, 12); MarshalShape.Box(P[m], H(0, 0.163f, 0.13f), hs, hu, hf0, 0.125f, 0.01f, 0.085f); }
            else MarshalShape.Tube(P[DARK], new[] { H(0, 0.125f, -0.03f), H(0, 0.135f, -0.03f), H(0, 0.2f, -0.016f), H(0, 0.248f, -0.01f), H(0, 0.258f, -0.01f) }, new[] { new Vector2(0.06f, 0.06f), new Vector2(0.082f, 0.083f), new Vector2(0.082f, 0.1f), new Vector2(0.045f, 0.06f), new Vector2(0.004f, 0.004f) }, hs, hf0, 12);
            foreach (int s in new[] { -1, 1 }) { MarshalShape.Limb(P[DARK], H(s * 0.072f, 0.1f, 0), H(s * 0.1f, 0.1f, 0), 0.045f, 0.04f); MarshalShape.Bar(P[DARK], H(s * 0.095f, 0.13f, 0), H(s * 0.082f, 0.235f, 0), 0.02f); MarshalShape.Bar(P[DARK], H(s * 0.082f, 0.235f, 0), H(0, 0.282f, 0), 0.02f); } MarshalShape.Bar(P[DARK], H(0.095f, 0.075f, 0.02f), H(0.05f, 0.035f, 0.105f), 0.009f); MarshalShape.Limb(P[DARK], H(0.05f, 0.035f, 0.105f), H(0.03f, 0.033f, 0.112f), 0.012f, 0.012f);
            // the arms
            foreach (int s in new[] { -1, 1 })
            {
                float lift = (s < 0 ? q.liftL : q.liftR) * Mathf.Deg2Rad, ou = (s < 0 ? q.outL : q.outR) * Mathf.Deg2Rad, bd = (s < 0 ? q.bendL : q.bendR) * Mathf.Deg2Rad; Vector3 S = T(0.47f, 0) + sh * (s * 0.205f * b), fwd = Vector3.Cross(sh, spine).normalized; if (Vector3.Dot(fwd, front) < 0) fwd = -fwd;
                Vector3 dn = -spine * Mathf.Cos(lift) + fwd * Mathf.Sin(lift), d1 = (dn * Mathf.Cos(ou) + sh * (s * Mathf.Sin(ou))).normalized, perp = (spine * Mathf.Sin(lift) + fwd * Mathf.Cos(lift)).normalized, inn = -sh * (s * 0.35f), d2 = (d1 * Mathf.Cos(bd) + (perp + inn * Mathf.Sin(bd)).normalized * Mathf.Sin(bd)).normalized; Vector3 E = S + d1 * (0.27f * big), W = E + d2 * (0.235f * big);
                MarshalShape.Limb(P[TEAM], S, S + d1 * 0.17f, 0.066f * b, 0.056f * b); MarshalShape.Limb(P[SKIN], S + d1 * 0.15f, E, 0.043f, 0.038f); MarshalShape.Limb(P[SKIN], E, W, 0.038f, 0.028f); MarshalShape.Limb(P[SKIN], W + d2 * 0.02f, W + d2 * 0.085f, 0.033f, 0.03f);
            }
        }
        // Moving pictures: what everyone on a stand (or at the desk) is doing at picture k. All of them are made from these, so the
        // preview shows what the game does. The boss is in the middle, an engineer for each car beside him.
        public enum Mood { Work, Cheer, Point, Sad, Watch }
        public static readonly int[] Frames = { 24, 30, 10, 8, 10 }; public static readonly float[] Rate = { 7f, 20f, 16f, 10f, 14f }; public const int RISE = 7; // (pictures; how many a second; the cheer's first ones are them getting up, and then it goes round)
        static float Sm(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        public static Pose At(Mood m, int k, int who)
        {
            float t = k / (float)Frames[0] * Mathf.PI * 2, a = who * 1.7f; Pose rest = who % 5 == 1 ? Talking : who % 5 == 3 ? ArmsFolded : Typing;
            if (m == Mood.Work || true) { rest.nod += 3f * Mathf.Sin(t + a); rest.turn += 9f * Mathf.Sin(t + a * 2f) * (who % 2 == 0 ? 1f : 0.4f); rest.leanOn += 1.5f * Mathf.Sin(t + a); if (who % 5 != 3) { rest.bendL += 7f * Mathf.Sin(5f * t + a); rest.bendR += (who % 5 == 1 ? 5f : 7f) * Mathf.Sin(6f * t + a * 1.3f); rest.liftL += 3f * Mathf.Sin(3f * t + a); } }
            if (m == Mood.Work) return rest; Pose still = who % 5 == 1 ? Talking : who % 5 == 3 ? ArmsFolded : Typing;
            if (m == Mood.Cheer) { if (k < RISE) return Mix(still, who % 2 == 0 ? ArmsUp : Fist, Sm((k + 1f) / RISE)); float u = (k - RISE) / (float)(Frames[1] - RISE) * Mathf.PI * 2; var q = who % 2 == 0 ? ArmsUp : Fist; if (who % 2 == 0) { q.liftL += 13f * Mathf.Sin(2f * u + a); q.liftR += 13f * Mathf.Sin(2f * u + a + 0.7f); q.bendL += 16f * Mathf.Sin(2f * u + a); q.bendR += 16f * Mathf.Sin(2f * u + a + 0.6f); } else { q.liftR += 34f * Mathf.Max(-0.4f, Mathf.Sin(3f * u + a)); q.bendR -= 30f * Mathf.Max(0, Mathf.Sin(3f * u + a)); } q.turn += 14f * Mathf.Sin(u + a); q.leanOn += 4f * Mathf.Sin(2f * u + a); return q; }
            Pose to = m == Mood.Point ? who % 3 == 0 ? Points : who % 3 == 1 ? Talking : Typing : m == Mood.Sad ? who % 3 == 2 ? ArmsFolded : Head : who % 2 == 0 ? Watches : Talking; return Mix(still, to, Sm((k + 1f) / Frames[(int)m]));
        }
        // everyone there, as one thing. desk: in the garage, sitting behind the table
        public static void People(MarshalShape.Part[] P, Style s, Mood m, int k, int team, bool desk)
        {
            int n = desk ? 3 : s.seats, sat = 0; for (int i = 0; i < n; i++)
            {
                if (!desk && s.seats > s.people && (i == s.seats - 1 || i == 1 && s.seats > s.people + 1)) continue; int who = sat++ + team; var seat = desk ? new Vector3((i - 1) * 0.8f, 0.73f, -0.62f) : SeatAt(s, i); float look = (i % 3 - 1) * 0.16f; var q = At(m, k, who);
                Vector3 to = desk ? new Vector3(look, 0, 1) : new Vector3(look, 0, -1); if (m == Mood.Watch && who % 2 == 0 && !desk) { float f = Sm((k + 1f) / Frames[4]); to = Quaternion.AngleAxis((i < n / 2 ? -1 : 1) * 100f * f, Vector3.up) * to; } Person(P, seat, desk ? 0 : DECK + 0.03f, to, q, i * 3 + team * 5);
            }
        }
        // the one with the board, on the step at the end the cars come to first (end: 1 or -1; x: where he stands)
        public static float BoardX(Style s, int end) { return end * (s.Wide / 2 + 0.72f); }

        // where a knee is, between two ends, bent towards `to`
        static Vector3 Joint(Vector3 a, Vector3 b, float l0, float l1, Vector3 to) { Vector3 d = b - a; float n = Mathf.Min(d.magnitude, (l0 + l1) * 0.999f), x = (n * n + l0 * l0 - l1 * l1) / (2 * Mathf.Max(0.01f, n)), h = Mathf.Sqrt(Mathf.Max(0.0001f, l0 * l0 - x * x)); Vector3 f = d.normalized; to -= f * Vector3.Dot(to, f); return a + f * x + to.normalized * h; }

        // ---- the board held out over the wall as their car comes past: three lines of white letters on black (SIGN: its picture, the whole of it), in a frame, on a long handle ----
        public const float BOARD_W = 0.92f, BOARD_H = 1.06f;
        public static void Board(MarshalShape.Part[] P) // (at the origin: the middle of its handle; x across it, z towards whoever reads it)
        {
            B(P[DARK], 0, 0.95f, 0, BOARD_W, BOARD_H, 0.03f); Glass(P[SIGN], new Vector3(0, 0.95f, 0.018f), Vector3.right, Vector3.up, Vector3.forward, BOARD_W - 0.05f, BOARD_H - 0.05f, new Rect(0, 0, 1, 1)); foreach (float d in new[] { -1f, 1f }) { B(P[TEAM], d * BOARD_W / 2, 0.95f, 0, 0.04f, BOARD_H + 0.04f, 0.05f); B(P[TEAM], 0, 0.95f + d * BOARD_H / 2, 0, BOARD_W + 0.04f, 0.04f, 0.05f); B(P[STEEL], d * 0.2f, 0.2f, 0, 0.03f, 0.75f, 0.03f); } B(P[DARK], 0, -0.16f, 0, 0.46f, 0.035f, 0.035f);
        }
    }
}
