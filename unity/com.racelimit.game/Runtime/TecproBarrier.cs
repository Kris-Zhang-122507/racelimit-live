using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RaceLimit
{
    // Tecpro like the real thing, laid the way the makers say. In front, a line of strong grey blocks, each locked into the
    // next by its rounded end and strapped to it, so the line bends at the joints and moves as one. Behind it hollow red
    // blocks at intervals, which do the crumpling; where it's three deep (fast corners) a second grey line stands behind
    // those. Then the hard wall. Here and there a printed sponsor sheet is tied over the front line, with long bare
    // stretches between; a rounded piece ends each line.
    // A car going in is slowed hard by the foam — harder the less room is left — and its sides are gripped. The line
    // bows back where it's hit and leans, the red blocks behind are squashed and knocked about, and a hard enough hit pulls
    // the sheet off its top; it all stays that way. As far back as it can be squashed is the hard wall (the circuit's
    // rl_col_wall strip). Built from the track data when the game starts; drawn with GPU instancing, in 40 m sections.
    [DefaultExecutionOrder(60)]
    public class TecproBarrier : MonoBehaviour
    {
        public TrackInfo track;
        public RaceCar car;
        [Tooltip("Left empty, it's made when the game starts")]
        public Material blockMaterial;
        [Tooltip("Sections further than this from the camera aren't drawn (m)")]
        public float drawDistance = 480f;

        [System.NonSerialized] public float lastImpact; // m/s the car was going into the foam at, the last time it went in
        [System.NonSerialized] public bool carInFoam;

        // (rows of blocks 3 cm apart, joints 1.32 m apart along a line)
        const float ROWD = TecproModel.Depth, GAP = 0.03f, ROWP = ROWD + GAP, ALONG = TecproModel.Pitch, SHEET_LEN = ALONG * 3f;
        const float CRUSH_ROW = 0.31f, CRUSH_GAP = 0.16f; // how far each row squashes (as the exported hard wall assumes)
        static readonly string[] Sponsors = { "racelimit", "northwind", "arclight", "tideline", "quillon", "bluefern" };

        const int GREY = 0, WORN = 1, RED = 2, NOSE = 3, KINDS = 4;
        class Block { public int row, rows, slot, k, kind; public float at, d, h, knock; public bool back; public Run run; } // (at: how far along its own row; h: its own random number; back: a rounded end that faces back down the line)
        class Chunk { public int k; public List<Block> blocks = new List<Block>(); public Matrix4x4[][] m = new Matrix4x4[KINDS][]; public int[] count = new int[KINDS]; public Bounds bounds; public bool dirty = true; }
        // a printed sheet tied over part of a line
        class Sheet { public Run run; public float a0, a1, torn = -1; public int sponsor, cols; public Mesh mesh; public Bounds bounds; public bool dirty = true; public List<Vector3> v = new List<Vector3>(); }
        // one unbroken stretch of barrier: its face as a smooth line of its own (not the track's), with the way out from it
        class Run
        {
            public int k; public float s; public int[] idx, rows; public Vector3[] p, n, t; public float[] along; // each metre: the lap's sample there, rows of blocks; its face, the way out from the road, along it, metres from its start
            public float[] dent, crush;      // how far each metre has been pushed back, and how far it can be
            public float start; public int blocks;   // the front line: where its first joint is, and how many blocks
        }

        int[][] rows; float[][] wallY;
        int[][] runAt, runPos, runEnd;   // which stretch each metre of the lap belongs to (-1: none), and which of its points (first, last)
        readonly List<Run> runs = new List<Run>();
        readonly List<Block> blocks = new List<Block>();
        readonly List<Chunk> chunks = new List<Chunk>(); readonly List<Sheet> sheets = new List<Sheet>();
        Mesh[] near, far; Material blockMat; Material[] sheetMats;
        CarShape shape; int carIdx = -1; float foamT, foamDv, foamAge; bool foamFront, ready;
        static TecproBarrier active;

        void Start()
        {
            if (track == null) track = FindAnyObjectByType<TrackInfo>();
            if (car == null) car = FindAnyObjectByType<RaceCar>();
            if (track == null || !track.Load() || track.data.tecL == null || track.data.tecL.Length != track.N)
            {
                Debug.LogWarning("RaceLimit: no Tecpro data in this circuit's .track.json (re-export it), so its Tecpro isn't drawn");
                return;
            }
            Build();
            ready = true; active = this;
        }
        void OnDestroy() { if (active == this) active = null; }

        public static Material Mat(Color c, float smooth)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh) { enableInstancing = true, color = c };
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Glossiness", smooth);
            return m;
        }

        // the blocks' picture, and a sponsor's
        public static Material Textured(string name, float smooth, bool bothSides)
        {
            var m = Mat(Color.white, smooth); var tex = Resources.Load<Texture2D>("RL_Tecpro/" + name); if (tex != null) { tex.anisoLevel = 8; m.mainTexture = tex; }
            if (bothSides) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
            return m;
        }

        void Build()
        {
            int n = track.N; var d = track.data;
            rows = new[] { d.tecL, d.tecR };
            wallY = new[] { d.wallYL ?? d.y, d.wallYR ?? d.y };
            blockMat = blockMaterial != null ? blockMaterial : Textured("blocks", 0.38f, false); blockMat.enableInstancing = true;
            sheetMats = new Material[Sponsors.Length]; for (int i = 0; i < Sponsors.Length; i++) sheetMats[i] = Textured("cover_" + Sponsors[i], 0.30f, true);
            near = new Mesh[KINDS]; far = new Mesh[KINDS];
            for (int lod = 0; lod < 2; lod++)
            {
                var set = lod == 0 ? near : far;
                set[GREY] = TecproModel.Make(TecproModel.Kind.Wall, TecproModel.Paint.Grey, lod == 0); set[WORN] = TecproModel.Make(TecproModel.Kind.Wall, TecproModel.Paint.Worn, lod == 0);
                set[RED] = TecproModel.Make(TecproModel.Kind.Absorber, TecproModel.Paint.Red, lod == 0); set[NOSE] = TecproModel.Make(TecproModel.Kind.Nose, TecproModel.Paint.Grey, lod == 0);
            }

            runAt = new[] { new int[n], new int[n] }; runPos = new[] { new int[n], new int[n] }; runEnd = new[] { new int[n], new int[n] };
            for (int k = 0; k < 2; k++) for (int i = 0; i < n; i++) runAt[k][i] = -1;
            for (int k = 0; k < 2; k++) foreach (var ids in Stretches(k)) Lay(k, ids);
            // sections of 40 m a side: small, so only the blocks near the camera are drawn in full detail
            var byKey = new Dictionary<int, Chunk>();
            foreach (var bl in blocks)
            {
                int key = bl.k * 100000 + Mathf.FloorToInt(bl.d / 40f); Chunk ch;
                if (!byKey.TryGetValue(key, out ch)) { ch = new Chunk { k = bl.k }; chunks.Add(ch); byKey[key] = ch; }
                ch.blocks.Add(bl); bl.slot = ch.count[bl.kind]++;
            }
            foreach (var ch in chunks) for (int t = 0; t < KINDS; t++) ch.m[t] = new Matrix4x4[Mathf.Max(1, ch.count[t])];
            Debug.Log("RaceLimit: " + blocks.Count + " Tecpro blocks in " + chunks.Count + " sections, " + sheets.Count + " sponsor sheets");
        }

        // The stretches of barrier on a side: unbroken runs of Tecpro.
        List<List<int>> Stretches(int k)
        {
            var list = new List<List<int>>(); int n = track.N, start = 0;
            while (start < n && rows[k][start] > 0) start++;
            List<int> cur = null;
            for (int q = start; q < start + n; q++)
            {
                int i = track.Wrap(q); bool on = rows[k][i] > 0;
                if (cur != null && !on) { if (cur.Count >= 5) list.Add(cur); cur = null; }
                if (on) { if (cur == null) cur = new List<int>(); cur.Add(i); }
            }
            if (cur != null && cur.Count >= 5) list.Add(cur);
            return list;
        }
        const float JUMP = 1.7f;

        // One stretch: its face, the line of wall blocks, the absorbers behind and the sheets. The face is smoothed (the wall's distance is stored to the nearest 10 cm, which made the blocks zigzag),
        // and where the wall steps sideways the barrier turns the corner with it, standing clear of the concrete by its own
        // depth. Before, the blocks there were set square to the road and came through the cover.
        void Lay(int k, List<int> ids)
        {
            int m0 = ids.Count; float s = k == 0 ? 1 : -1; var W = k == 0 ? track.data.wallL : track.data.wallR;
            var w = new float[m0]; for (int q = 0; q < m0; q++) w[q] = W[ids[q]];
            for (int pass = 0; pass < 3; pass++)
            {
                var o = new float[m0];
                for (int q = 0; q < m0; q++)
                {
                    int r = 0; while (r < 4 && q - r - 1 >= 0 && q + r + 1 < m0 && Mathf.Abs(w[q - r - 1] - w[q - r]) < JUMP && Mathf.Abs(w[q + r + 1] - w[q + r]) < JUMP) r++;
                    float sum = 0; for (int e = -r; e <= r; e++) sum += w[q + e]; o[q] = sum / (2 * r + 1);
                }
                w = o;
            }
            var raw = new List<Vector3>(); for (int q = 0; q < m0; q++) raw.Add(track.Beside(ids[q], s * w[q], wallY[k][ids[q]]));
            // a point every metre along it, the steps included
            var P = new List<Vector3>(); var I = new List<int>(); float carry = 0;
            for (int q = 0; q < m0 - 1; q++)
            {
                float L = Flat(raw[q + 1] - raw[q]).magnitude; if (L < 1e-3f) continue;
                float at = carry; for (; at < L; at += 1f) { P.Add(Vector3.Lerp(raw[q], raw[q + 1], at / L)); I.Add(at < L / 2 ? ids[q] : ids[q + 1]); }
                carry = at - L;
            }
            int m = P.Count; if (m < 4) return;
            bool lapped = m0 >= track.N - 1;                               // (barrier all the way round the lap: no ends)
            var run = new Run { k = k, s = s, idx = I.ToArray(), rows = new int[m], n = new Vector3[m], t = new Vector3[m], along = new float[m], dent = new float[m], crush = new float[m], };
            for (int q = 0; q < m; q++) { int nr = run.rows[q] = Mathf.Max(1, rows[k][I[q]]); run.crush[q] = nr * CRUSH_ROW + (nr - 1) * CRUSH_GAP; }
            var p = P.ToArray(); Turn(run, p, 1);
            // (where the wall runs across, there's no room behind its line for the blocks: out from it by their depth)
            for (int q = 0; q < m; q++) p[q] = p[q] - run.n[q] * ((run.rows[q] * ROWP - GAP) * (1f - Mathf.Clamp01(Vector3.Dot(run.n[q], track.left[I[q]] * s))));
            for (int pass = 0; pass < 4; pass++)
            {
                var o = new Vector3[m]; for (int q = 0; q < m; q++) o[q] = q == 0 || q == m - 1 ? p[q] : (p[q - 1] + p[q] * 2f + p[q + 1]) / 4f;
                p = o;
            }
            Turn(run, p, 1); run.p = p;
            for (int q = 0; q < m; q++)
            {
                if (q > 0) run.along[q] = run.along[q - 1] + Flat(p[q] - p[q - 1]).magnitude;
                int id = I[q]; if (runAt[k][id] != runs.Count) { runAt[k][id] = runs.Count; runPos[k][id] = q; } runEnd[k][id] = q;
            }
            runs.Add(run);
            float end = run.along[m - 1]; int nb = Mathf.FloorToInt((end - 0.04f) / ALONG); if (nb < 1) return;
            run.blocks = nb; run.start = (end - nb * ALONG) / 2;
            // the line in front, joint to joint, and a rounded piece at each end of it
            Line(run, 0, 0, nb, !lapped);
            // behind it: red blocks, one to every two of the line — or, three deep, one to every three and a second line behind them
            int from = -1;
            for (int c = 0; c <= nb; c++)
            {
                bool deep = c < nb && run.rows[At(run, run.start + c * ALONG)] > 2 && run.rows[At(run, run.start + (c + 1) * ALONG)] > 2;
                if (deep && from < 0) from = c;
                if (!deep && from >= 0) { if (c - from >= 4) { Line(run, 2, from, c, !lapped || from > 0 || c < nb); } else for (int e = from; e < c; e += 2) Add(run, 2, RED, run.start + (e + 0.5f) * ALONG); from = -1; }
            }
            for (int c = 0; c < nb;) { float at = run.start + (c + 0.5f) * ALONG; int nr = run.rows[At(run, at)]; if (nr > 1) Add(run, 1, RED, at); c += nr > 2 ? 3 : 2; }
            // the sheets: 12 to 28 m each, whole panels, on the joints; nine to twenty-four bare blocks between them, so most of the barrier is bare
            int seed = ids[0] * 7 + k * 31, last = -1, b0 = nb >= 14 ? 3 + Mathf.FloorToInt(Hash(seed + 0.3f) * 5.99f) : 1;
            while (true)
            {
                float h = Hash(seed++); int panels = Mathf.Min(3 + Mathf.FloorToInt(h * 4.99f), (nb - b0 - 1) / 3); if (panels < 2) break;
                int sp = Mathf.FloorToInt(Hash(seed++ + 0.5f) * (Sponsors.Length - 0.01f)); if (sp == last) sp = (sp + 1) % Sponsors.Length; last = sp;
                var sh = new Sheet { run = run, a0 = run.start + b0 * ALONG, a1 = run.start + (b0 + panels * 3) * ALONG, sponsor = sp, cols = panels * 18, mesh = new Mesh { name = "RL_TecproSheet" } };
                Hang(sh); sheets.Add(sh); b0 += panels * 3 + 9 + Mathf.FloorToInt(Hash(seed++) * 15.99f);
            }
        }
        static float Hash(float x) { float v = Mathf.Sin(x * 12.9898f + 4.1f) * 43758.5453f; return v - Mathf.Floor(v); }
        // a line of wall blocks, joint to joint, from joint c0 to joint c1 of a stretch, each a shade of its own, with its rounded ends
        void Line(Run r, int row, int c0, int c1, bool ends)
        {
            for (int c = c0; c < c1; c++) Add(r, row, Hash(c * 3.1f + row * 11f + r.idx[0]) < 0.62f ? GREY : WORN, r.start + (c + 0.5f) * ALONG);
            if (ends) { Add(r, row, NOSE, r.start + c0 * ALONG).back = true; Add(r, row, NOSE, r.start + c1 * ALONG); }
        }
        Block Add(Run r, int row, int kind, float at)
        {
            int q = At(r, at); var b = new Block { run = r, k = r.k, row = row, rows = r.rows[q], kind = kind, at = at, d = track.dist[r.idx[q]], h = Hash(at * 1.7f + row * 7.3f + r.idx[0]) }; blocks.Add(b); return b;
        }

        // which way it runs at each point, and the way out from it (away from the road)
        static void Turn(Run r, Vector3[] p, int span)
        {
            int m = p.Length;
            for (int q = 0; q < m; q++) { Vector3 t = Flat(p[Mathf.Min(m - 1, q + span)] - p[Mathf.Max(0, q - span)]).normalized; r.t[q] = t; r.n[q] = Vector3.Cross(Vector3.up, t) * -r.s; }
        }

        // the metre of a stretch that a distance along it falls in
        static int At(Run r, float at) { int lo = 0, hi = r.along.Length - 1; while (hi - lo > 1) { int mid = (lo + hi) / 2; if (r.along[mid] <= at) lo = mid; else hi = mid; } return lo; }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        // How the thickness left is shared out: the strong line in front keeps most of its own, the hollow rows behind give.
        // Where the middle of a row is behind the pushed-back face, and how squashed it is.
        static void Share(int rowsHere, float D, int row, out float mid, out float sq)
        {
            float T0 = rowsHere * ROWP - GAP, left = Mathf.Max(0.14f, (T0 - D) / T0), front = rowsHere == 1 ? left : Mathf.Pow(left, 0.75f);
            if (rowsHere == 3)                                     // (a strong line in front and another at the back: the red between them goes first)
            {
                float all = left * (T0 + GAP), red = Mathf.Max(0.07f, all - 2f * front * ROWP), each2 = Mathf.Min(front, (all - red) / (2f * ROWP));
                sq = row == 1 ? Mathf.Min(1f, red / ROWP) : each2; mid = row == 0 ? ROWD * each2 / 2 : row == 1 ? each2 * ROWP + (red - GAP * sq) / 2 : each2 * ROWP + red + ROWD * each2 / 2; return;
            }
            if (row == 0) { sq = front; mid = ROWD * front / 2; return; }
            float each = Mathf.Max(0.06f, (left * (T0 + GAP) - front * ROWP) / (rowsHere - 1)); sq = Mathf.Min(1f, each / ROWP); mid = front * ROWP + (row - 0.5f) * each - GAP * sq / 2;
        }
        static float Lean(float D) { return 0.11f * Mathf.Clamp01(D / 0.8f); }   // the line leans back where it's been hit (its top, per metre up)

        // a point on a stretch: `at` metres along it, in the middle of row `row` (or on its face, row -1), where it is now
        Vector3 On(Run r, float at, int row, out float D, out float sq, out Vector3 nn)
        {
            int q = At(r, at), j = Mathf.Min(q + 1, r.p.Length - 1); float f = j > q ? Mathf.Clamp01((at - r.along[q]) / Mathf.Max(1e-3f, r.along[j] - r.along[q])) : 0, mid = 0; sq = 1;
            D = Mathf.Lerp(r.dent[q], r.dent[j], f); if (row >= 0) Share(r.rows[q], D, Mathf.Min(row, r.rows[q] - 1), out mid, out sq);
            nn = Vector3.Lerp(r.n[q], r.n[j], f).normalized; return Vector3.Lerp(r.p[q], r.p[j], f) + nn * (D + mid);
        }

        // block j of the line in front: its two joints, the way it runs, the way out through it, how squashed it is and how far it leans (radians)
        void Front(Run r, int row, int j, out Vector3 a, out Vector3 b, out Vector3 dir, out Vector3 n, out float sq, out float lean)
        {
            float D, d2, s2; Vector3 x; a = On(r, r.start + j * ALONG, row, out D, out sq, out x); b = On(r, r.start + (j + 1) * ALONG, row, out d2, out s2, out x);
            dir = Flat(b - a).normalized; n = Vector3.Cross(Vector3.up, dir) * -r.s; sq = (sq + s2) / 2; lean = Lean((D + d2) / 2);
        }

        // where a block sits
        void Pose(Block bl, Chunk ch)
        {
            float D, sq; Vector3 n; var r = bl.run; Matrix4x4 m;
            if (bl.kind == RED)
            {
                Vector3 p = On(r, bl.at, bl.row, out D, out sq, out n), dir = Vector3.Cross(Vector3.up, n) * r.s; if (Vector3.Dot(dir, r.t[At(r, bl.at)]) < 0) dir = -dir;
                // knocked about: turned most at the edges of a hit, where there's still room; leaning, some sideways, where it's deep
                float kn = bl.knock, edge = kn * Mathf.Exp(-(D - 0.2f) * (D - 0.2f) / 0.05f), way = bl.h < 0.5f ? -1 : 1; p += dir * ((bl.h - 0.5f) * 0.35f * kn);
                m = Matrix4x4.TRS(p, Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(way * bl.h * 5f * kn, (bl.h - 0.5f) * 2.4f + way * 20f * edge, -r.s * Lean(D) * 40f), new Vector3(sq, 1 - 0.10f * (1 - sq), 1 + 0.12f * (1 - sq)));
            }
            else if (bl.kind == NOSE)
            {
                Vector3 p = On(r, bl.at, bl.row, out D, out sq, out n), dir = r.t[At(r, bl.at)] * (bl.back ? -1f : 1f);
                m = Matrix4x4.TRS(p, Quaternion.LookRotation(dir, Vector3.up), new Vector3(sq, 1, 1));
            }
            else
            {
                // from joint to joint, so the line never opens up as it bends; only where a hit has stretched it do the blocks part, held by the straps
                Vector3 a, b, dir; float lean; Front(r, bl.row, Mathf.RoundToInt((bl.at - r.start) / ALONG - 0.5f), out a, out b, out dir, out n, out sq, out lean);
                m = Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0, 0, r.s * lean * Mathf.Rad2Deg), new Vector3(sq, 1, Mathf.Clamp((b - a).magnitude / ALONG, 0.9f, 1.05f)));
            }
            ch.m[bl.kind][bl.slot] = m;
        }

        // ---- the sheets: up the face from just off the ground, over the rounded top edge and a little way back ----
        static readonly float[] Out = { 0.026f, 0.032f, 0.030f, 0.032f, 0.026f, 0.012f, -0.026f, -0.300f }, Up = { 0.05f, 0.33f, 0.62f, 0.90f, 1.12f, 1.197f, 1.224f, 1.227f }, V = { 0f, 0.192f, 0.390f, 0.582f, 0.733f, 0.786f, 0.815f, 1f };
        void Hang(Sheet sh)
        {
            var uv = new List<Vector2>(); var tri = new List<int>(); int R = Out.Length;
            for (int c = 0; c <= sh.cols; c++)
            {
                float u = c / 18f * (sh.run.s > 0 ? 1 : -1);           // (the other way on the right, so the words read the right way round)
                for (int k = 0; k < R; k++) uv.Add(new Vector2(u, V[k]));
                if (c > 0) for (int k = 0; k < R - 1; k++) { int b = (c - 1) * R + k; tri.Add(b); tri.Add(b + R); tri.Add(b + 1); tri.Add(b + 1); tri.Add(b + R); tri.Add(b + R + 1); }
            }
            Drape(sh); sh.mesh.MarkDynamic(); sh.mesh.SetVertices(sh.v); sh.mesh.SetUVs(0, uv); sh.mesh.SetTriangles(tri, 0); sh.mesh.RecalculateNormals(); sh.mesh.RecalculateBounds(); Around(sh);
        }
        void Drape(Sheet sh)
        {
            // (it follows the faces of the blocks under it, turned and leaning as they are; over a joint, halfway between the two)
            var r = sh.run; sh.v.Clear(); int R = Out.Length, first = Mathf.RoundToInt((sh.a0 - r.start) / ALONG), blocks = sh.cols / 6;
            for (int c = 0; c <= sh.cols * R + R - 1; c++) sh.v.Add(Vector3.zero);
            for (int j = 0; j < blocks; j++)
            {
                Vector3 a, b, dir, n; float sq, lean; Front(r, 0, first + j, out a, out b, out dir, out n, out sq, out lean); float cos = Mathf.Cos(lean), sin = Mathf.Sin(lean);
                for (int e = 0; e <= 6; e++)
                {
                    int c = j * 6 + e; float at = Mathf.Lerp(sh.a0, sh.a1, (float)c / sh.cols), D = 0, x; Vector3 p = Vector3.Lerp(a, b, e / 6f), nn; On(r, at, -1, out D, out x, out nn);
                    // a little loose between its ties, and hanging in small scallops along the bottom; more so where it's been hit
                    float loose = 0.005f * Mathf.Sin(at * 2.3f) + 0.003f * Mathf.Sin(at * 5.9f + 1f) + 0.022f * Mathf.Min(1f, D / 0.5f) * (0.6f + Mathf.Sin(at * 7.7f)), tie = Mathf.Abs(Mathf.Sin(at / 0.44f * Mathf.PI));
                    float off = sh.torn < 0 ? 0 : Mathf.Exp(-(at - sh.torn) * (at - sh.torn) / 2.2f);
                    for (int k = 0; k < R; k++)
                    {
                        float o = Out[k], y = Up[k]; if (k > 0 && k < 5) o += loose * (k == 4 ? 0.4f : 1f); if (k == 0) { y += 0.014f * tie; o += 0.008f * tie; }
                        // (pulled off its ties along the top: it folds forward and hangs down over the face)
                        if (off > 0.02f && k >= 4) { y = Mathf.Lerp(y, 1.10f - 0.55f * (k - 4) / 3f, off); o = Mathf.Lerp(o, 0.07f + 0.10f * Mathf.Sin((k - 4) / 3f * 2.2f) + 0.03f * Mathf.Sin(at * 9f), off); }
                        float w = ROWD * sq / 2 + o; Vector3 q = p - n * (w * cos - y * sin) + Vector3.up * (y * cos + w * sin);
                        int i = c * R + k; if (e == 0 && j > 0) { Vector3 was = sh.v[i]; q = (q + was) / 2 - n * (Mathf.Abs(Vector3.Dot(q - was, n)) / 2 + 0.004f); } sh.v[i] = q; // (over a joint: halfway between the two blocks, out as far as the one that sticks out more)
                    }
                }
            }
        }
        void Around(Sheet sh) { var b = new Bounds(sh.v[0], Vector3.one); foreach (var p in sh.v) b.Encapsulate(p); b.Expand(1f); sh.bounds = b; sh.dirty = false; }

        // How far a point has gone into the barrier near lap sample i (from its face as built; minus: not touching), and where.
        float Depth(Vector3 p, int i, int k, out Run run, out int q)
        {
            run = null; q = -1; float best = 1e9f, depth = -99f;
            for (int e = -9; e <= 9; e++)
            {
                int j = track.Wrap(i + e), ri = runAt[k][j]; if (ri < 0) continue;
                var r = runs[ri];
                for (int c = runPos[k][j]; c <= runEnd[k][j]; c++) { Vector3 d = Flat(p - r.p[c]); float al = d.sqrMagnitude; if (al < best) { best = al; run = r; q = c; depth = Vector3.Dot(d, r.n[c]); } }
            }
            return best < 9f ? depth : -99f;
        }

        void FixedUpdate()
        {
            if (!ready || car == null || car.body == null) return;
            // ---- the car going into the foam: at each point of its edge that's in it ----
            if (shape == null) { shape = car.GetComponent<CarShape>(); if (shape == null) return; }
            var body = car.body; float dt = Time.fixedDeltaTime; Vector3 at = car.transform.position;
            carIdx = track.Nearest(at, carIdx, carIdx < 0 ? 60 : 12);
            if ((track.centre[carIdx] - at).sqrMagnitude > 400f) { int far = track.Nearest(at); if ((track.centre[far] - at).sqrMagnitude < (track.centre[carIdx] - at).sqrMagnitude - 1f) carIdx = far; } // (out on an escape road the nearest bit of track jumps ahead)
            bool was = foamT > 0; carInFoam = false; if (foamT > 0) foamT -= dt;
            if (!was) foamAge = 0; else foamAge += dt;
            if (foamDv > 0 && (!was || foamAge > 0.4f)) { car.Knock(foamDv * 0.6f, foamFront, false); foamDv = 0; foamFront = false; } // (the damage: less than concrete does; scraping along it afterwards is free)
            Vector3 before = body.linearVelocity; int touching = 0; for (int pass = 0; pass < 2; pass++)
            {
                foreach (var c in shape.outline)
                {
                    Vector3 p = car.transform.TransformPoint(c + Vector3.up * 0.28f); int i = track.Nearest(p, carIdx, 8), k = track.Lateral(p, i) >= 0 ? 0 : 1;
                    Run r; int q; float in_ = Depth(p, i, k, out r, out q); if (r == null || in_ <= 0) continue;
                    if (in_ <= r.dent[q] || in_ > r.crush[q] + 1.6f) continue;
                    if (pass == 0) { touching++; continue; }
                    Vector3 n = r.n[q], t = r.t[q], v = body.GetPointVelocity(p); float vn = Vector3.Dot(v, n), vt = Vector3.Dot(v, t);
                    if (vn > 0.2f)
                    {
                        // The foam slows that corner of the car hard, harder the less room is left, and drags on its side: so a
                        // glancing hit swings the car round, as it does for real, instead of stopping it dead and straight.
                        float room = Mathf.Max(0.08f, r.crush[q] - in_), A = Mathf.Clamp(vn * vn / (1.5f * room), 160f, 1400f) / Mathf.Max(1, touching);
                        Vector3 arm = Flat(p - body.worldCenterOfMass); float x = Vector3.Cross(arm, n).y, mEff = 1f / (1f / body.mass + x * x / Mathf.Max(50f, body.inertiaTensor.y));
                        float J = mEff * Mathf.Min(vn, A * dt), Jt = Mathf.Min(0.45f * J, mEff * Mathf.Abs(vt) * dt * 4f);
                        Vector3 ap = p; ap.y = body.worldCenterOfMass.y;    // (level with its middle: it turns, it doesn't roll over)
                        body.AddForceAtPosition(-n * J - t * (Jt * Mathf.Sign(vt)), ap, ForceMode.Impulse);
                        if (!was) lastImpact = Mathf.Max(carInFoam ? lastImpact : 0, vn);
                        carInFoam = true; foamT = 0.3f; if (c.z > 1.3f) foamFront = true;
                    }
                    Press(r, q, Mathf.Min(in_, r.crush[q]), vt);
                }
                if (touching == 0) break;
            }
            if (carInFoam) car.Shoved();
            if (carInFoam) { body.angularVelocity *= Mathf.Max(0, 1 - dt * 1.6f); if (foamAge < 0.4f) foamDv += (body.linearVelocity - before).magnitude; }
        }

        // another car (moved by the game, not by the physics) that has gone in: it leaves its shape in the barrier too
        public static void Hit(CarShape other, int near)
        {
            var b = active; if (b == null || !b.ready || other == null) return;
            foreach (var c in other.outline)
            {
                Vector3 p = other.transform.TransformPoint(c); int i = b.track.Nearest(p, near, 12), k = b.track.Lateral(p, i) >= 0 ? 0 : 1; Run r; int q; float d = b.Depth(p, i, k, out r, out q);
                if (r != null && d > r.dent[q] + 0.01f && d < r.crush[q] + 2f) b.Press(r, q, Mathf.Min(d, r.crush[q]), 5f);
            }
        }

        // the barrier's face pushed back to `depth` at metre q of a stretch, dragging what's either side along with it
        void Press(Run r, int q, float depth, float vt)
        {
            int k = r.k; bool moved = false;
            for (int j = -5; j <= 5; j++)
            {
                int c = q + j; if (c < 0 || c >= r.idx.Length) continue; float v = Mathf.Min(r.crush[c], depth * Mathf.Exp(-(j / 2.1f) * (j / 2.1f)));
                if (v > r.dent[c] + 0.002f) { r.dent[c] = v; moved = true; }
            }
            if (!moved) return;
            float a0 = r.along[q];
            foreach (var sh in sheets) if (sh.run == r && a0 > sh.a0 - 6f && a0 < sh.a1 + 6f) { sh.dirty = true; if (r.dent[q] > 0.6f && sh.torn < 0 && a0 > sh.a0 && a0 < sh.a1) sh.torn = a0; }
            foreach (var ch in chunks)
            {
                if (ch.k != k || !ch.dirty && (ch.bounds.ClosestPoint(r.p[q]) - r.p[q]).sqrMagnitude > 150f) continue;
                foreach (var bl in ch.blocks)
                {
                    float away = Mathf.Abs(bl.at - a0); if (bl.run != r || away > 7f) continue;
                    ch.dirty = true; bl.knock = Mathf.Max(bl.knock, Mathf.Clamp01(depth / 0.5f) * Mathf.Exp(-away * away / 9f) * Mathf.Clamp01(0.6f + Mathf.Abs(vt) * 0.03f));
                }
            }
        }

        // the barrier as new again
        public void ResetAll()
        {
            if (!ready) return;
            foreach (var r in runs) System.Array.Clear(r.dent, 0, r.dent.Length);
            foreach (var bl in blocks) bl.knock = 0;
            foreach (var ch in chunks) ch.dirty = true;
            foreach (var sh in sheets) { sh.torn = -1; sh.dirty = true; }
        }

        void Update()
        {
            if (!ready) return;
            var cam = Camera.main; Vector3 cp = cam != null ? cam.transform.position : car != null ? car.transform.position : Vector3.zero;
            float reach = drawDistance * drawDistance;
            foreach (var ch in chunks)
            {
                if (ch.dirty)
                {
                    foreach (var bl in ch.blocks) Pose(bl, ch);
                    var f = ch.blocks[0]; var b = new Bounds(ch.m[f.kind][f.slot].GetColumn(3), Vector3.one);
                    for (int t = 0; t < KINDS; t++) for (int q = 0; q < ch.count[t]; q++) b.Encapsulate(ch.m[t][q].GetColumn(3));
                    b.Expand(3f); ch.bounds = b; ch.dirty = false;
                }
                float away = (ch.bounds.ClosestPoint(cp) - cp).sqrMagnitude; if (away > reach) continue;
                var set = away < NEAR * NEAR ? near : far;
                var rp = new RenderParams(blockMat) { worldBounds = ch.bounds, shadowCastingMode = away < 170f * 170f ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true };
                for (int t = 0; t < KINDS; t++) if (ch.count[t] > 0) Graphics.RenderMeshInstanced(rp, set[t], 0, ch.m[t], ch.count[t]);
            }
            foreach (var sh in sheets)
            {
                if (sh.dirty) { Drape(sh); sh.mesh.SetVertices(sh.v); sh.mesh.RecalculateNormals(); sh.mesh.RecalculateBounds(); Around(sh); }
                float away = (sh.bounds.ClosestPoint(cp) - cp).sqrMagnitude; if (away > reach) continue;
                Graphics.RenderMesh(new RenderParams(sheetMats[sh.sponsor]) { worldBounds = sh.bounds, receiveShadows = true, shadowCastingMode = away < 170f * 170f ? ShadowCastingMode.On : ShadowCastingMode.Off }, sh.mesh, 0, Matrix4x4.identity);
            }
        }
        const float NEAR = 30f; // (closer than this a section is drawn in full detail)
    }
}
