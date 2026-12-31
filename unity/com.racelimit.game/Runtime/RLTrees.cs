using UnityEngine;
using System.Collections.Generic;

namespace RaceLimit
{
    // The circuit's trees, grown here rather than taken from the web game's model (where they were cones and lumpy
    // balls): firs from drooping branch cards round a tapering trunk, broad-leaved trees with a crown of leaf clusters
    // on branches, bushes, palms with curved trunks and drooping fronds. Leaves and needles are textures with clear
    // edges (Resources/RL_HD, put together from photographed leaves by scripts/unity/pbr/plants.py), lit as a soft round crown. Each kind comes in three
    // shapes and three shades, each tree its own size and turn (where the circuit's .track.json says: `trees`).
    //
    // Drawn in batches (GPU instancing) by squares of the map: near ones in full, far ones simpler, the farthest not at
    // all; how far depends on Settings → Graphics.
    public class RLTrees : MonoBehaviour
    {
        const float CELL = 120f;
        class Kind { public Mesh[] near = new Mesh[3], far = new Mesh[3]; public Material bark; public Material[] leaf = new Material[3]; public float h0, r0; }
        class Batch { public int kind, shape, shade; public List<Matrix4x4> m = new List<Matrix4x4>(); public Matrix4x4[] arr; }
        class Cell { public Bounds b; public List<Batch> batches = new List<Batch>(); }
        readonly List<Cell> cells = new List<Cell>(); Kind[] kinds; float nearDist, farDist, shadowDist; int layer;
        readonly Plane[] planes = new Plane[6];

        public static RLTrees Build(TrackInfo track, bool sandy)
        {
            var d = track.data; if (d == null || d.trees == null || d.trees.Length < 8) return null;
            var go = new GameObject("RL_Trees"); var t = go.AddComponent<RLTrees>(); t.Setup(track, sandy); return t;
        }

        void Setup(TrackInfo track, bool sandy)
        {
            int g = RaceSettings.Graphics; layer = track.model != null ? track.model.gameObject.layer : 0;
            nearDist = g == 0 ? 90f : g == 1 ? 170f : g == 2 ? 260f : 380f; farDist = g == 0 ? 450f : g == 1 ? 750f : g == 2 ? 1100f : 1700f; shadowDist = g == 0 ? 0f : g == 1 ? 140f : g == 2 ? 260f : 380f;
            kinds = new Kind[4];
            var leafT = Resources.Load<Texture2D>("RL_HD/leaf_a"); var needleT = Resources.Load<Texture2D>("RL_HD/needle_a"); var frondT = Resources.Load<Texture2D>("RL_HD/frond_a");
            var barks = new Material[4]; string[] skin = { "firbark", "bark", "bark", "palmbark" }; for (int k = 0; k < 4; k++) barks[k] = Lit(Resources.Load<Texture2D>("RL_HD/" + skin[k] + "_a"), Resources.Load<Texture2D>("RL_HD/" + skin[k] + "_n"), Color.white, false, 0.08f);
            Color[] greens = sandy ? new[] { new Color(0.82f, 0.86f, 0.62f), new Color(0.74f, 0.8f, 0.55f), new Color(0.9f, 0.88f, 0.66f) } : new[] { new Color(0.92f, 1f, 0.85f), new Color(0.78f, 0.9f, 0.7f), new Color(1.02f, 1.02f, 0.8f) };
            Color[] firs = { new Color(0.8f, 0.92f, 0.82f), new Color(0.7f, 0.82f, 0.74f), new Color(0.88f, 0.96f, 0.84f) };
            for (int k = 0; k < 4; k++)
            {
                var kd = kinds[k] = new Kind();
                kd.bark = barks[k];
                for (int v = 0; v < 3; v++) kd.leaf[v] = Lit(k == 0 ? needleT : k == 3 ? frondT : leafT, null, k == 0 ? firs[v] : greens[v], true, 0.15f);
                for (int s = 0; s < 3; s++) { var rng = new System.Random(k * 31 + s * 7 + 3); kd.near[s] = Make(k, rng, false); kd.far[s] = Make(k, new System.Random(k * 31 + s * 7 + 3), true); }
                kd.h0 = k == 0 ? 12f : k == 1 ? 9f : k == 2 ? 2.4f : 12f; kd.r0 = k == 0 ? 3.6f : k == 1 ? 4f : k == 2 ? 1.8f : 4f;
            }
            // every tree into its square of the map, by kind, shape and shade
            var a = track.data.trees; var byCell = new Dictionary<long, Cell>();
            for (int i = 0; i + 7 < a.Length; i += 8)
            {
                int k = Mathf.Clamp((int)a[i], 0, 3); var kd = kinds[k];
                Vector3 p = track.Map(a[i + 1], a[i + 2], a[i + 3]); float h = Mathf.Max(0.5f, a[i + 4]), r = Mathf.Max(0.3f, a[i + 5]), yaw = a[i + 6] * Mathf.Rad2Deg, tint = a[i + 7];
                int shape = Mathf.Abs((int)(a[i + 1] * 7.31f + a[i + 3] * 3.17f)) % 3, shade = Mathf.Clamp((int)(tint * 3f), 0, 2);
                float sy = h / kd.h0, sxz = Mathf.Clamp(r / kd.r0, sy * 0.6f, sy * 1.5f);
                var m = Matrix4x4.TRS(p - Vector3.up * 0.15f, Quaternion.Euler(0, yaw, 0), new Vector3(sxz, sy, sxz));
                long key = ((long)Mathf.FloorToInt(p.x / CELL) << 32) ^ (uint)Mathf.FloorToInt(p.z / CELL);
                Cell c; if (!byCell.TryGetValue(key, out c)) { c = new Cell { b = new Bounds(p, Vector3.zero) }; byCell[key] = c; cells.Add(c); }
                c.b.Encapsulate(new Bounds(p + Vector3.up * h * 0.5f, new Vector3(r * 2.2f, h, r * 2.2f)));
                Batch bt = null; foreach (var x in c.batches) if (x.kind == k && x.shape == shape && x.shade == shade && x.m.Count < 1000) { bt = x; break; }
                if (bt == null) { bt = new Batch { kind = k, shape = shape, shade = shade }; c.batches.Add(bt); }
                bt.m.Add(m);
            }
            foreach (var c in cells) foreach (var b in c.batches) b.arr = b.m.ToArray();
            Debug.Log("RaceLimit: " + (a.Length / 8) + " trees in " + cells.Count + " squares");
        }

        static Material Lit(Texture2D tex, Texture2D nrm, Color tint, bool cutout, float smooth)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit"); bool urp = sh != null; if (!urp) sh = Shader.Find("Standard");
            var m = new Material(sh) { name = cutout ? "rl_tree_leaf" : "rl_tree_bark", enableInstancing = true };
            if (urp) { m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", smooth); if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); } }
            else { m.SetTexture("_MainTex", tex); m.SetColor("_Color", tint); m.SetFloat("_Glossiness", smooth); if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); } }
            if (cutout)
            {
                if (urp) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.42f); m.SetFloat("_Cull", 0); m.EnableKeyword("_ALPHATEST_ON"); }
                else { m.SetFloat("_Mode", 1); m.SetFloat("_Cutoff", 0.42f); m.EnableKeyword("_ALPHATEST_ON"); }
                if (m.HasProperty("_AlphaToMask")) m.SetFloat("_AlphaToMask", 1); // (softer edges where the screen is antialiased)
                m.renderQueue = 2450; m.doubleSidedGI = true;
            }
            return m;
        }

        // ---- the shapes (metres; a tree of the kind's usual size, its foot at the origin) ----
        class MB
        {
            public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int> bark = new List<int>(), leaf = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Rect r, List<int> into)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); n.Add(na); n.Add(nb); n.Add(nc); n.Add(nd);
                uv.Add(new Vector2(r.xMin, r.yMin)); uv.Add(new Vector2(r.xMax, r.yMin)); uv.Add(new Vector2(r.xMax, r.yMax)); uv.Add(new Vector2(r.xMin, r.yMax));
                into.Add(i); into.Add(i + 2); into.Add(i + 1); into.Add(i); into.Add(i + 3); into.Add(i + 2);
            }
            // a tapering tube along a path (trunk, branch), bark textured
            public void Tube(Vector3[] path, float r0, float r1, int sides)
            {
                int start = v.Count;
                for (int k = 0; k < path.Length; k++)
                {
                    Vector3 f = (k < path.Length - 1 ? path[k + 1] - path[k] : path[k] - path[k - 1]).normalized, s = Vector3.Cross(f, Mathf.Abs(f.y) > 0.9f ? Vector3.right : Vector3.up).normalized, u = Vector3.Cross(s, f);
                    float t = k / (float)(path.Length - 1), r = Mathf.Lerp(r0, r1, t);
                    for (int j = 0; j <= sides; j++) { float a = j / (float)sides * Mathf.PI * 2; Vector3 dir = s * Mathf.Cos(a) + u * Mathf.Sin(a); v.Add(path[k] + dir * r); n.Add(dir); uv.Add(new Vector2(j / (float)sides * 2f, t * (path[path.Length - 1] - path[0]).magnitude * 0.35f)); }
                }
                int row = sides + 1;
                for (int k = 0; k < path.Length - 1; k++) for (int j = 0; j < sides; j++) { int a = start + k * row + j, b = a + 1, c = a + row, d = c + 1; bark.Add(a); bark.Add(c); bark.Add(b); bark.Add(b); bark.Add(c); bark.Add(d); }
            }
            public Mesh Done(string name)
            {
                var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.subMeshCount = 2; m.SetTriangles(bark, 0); m.SetTriangles(leaf, 1); m.RecalculateBounds(); m.RecalculateTangents(); return m;
            }
        }
        static float Rf(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        // a leaf card: a square facing `face`, lit as part of a round crown (normals pointing out from the crown's middle)
        static void Card(MB b, Vector3 c, Vector3 face, float size, float roll, Vector3 crownC, float soft)
        {
            face = face.normalized; Vector3 s = Vector3.Cross(face, Vector3.up); if (s.sqrMagnitude < 1e-4f) s = Vector3.right; s.Normalize(); Vector3 u = Vector3.Cross(s, face);
            Quaternion q = Quaternion.AngleAxis(roll, face); s = q * s; u = q * u; float h = size / 2;
            Vector3 a = c - s * h - u * h, bb = c + s * h - u * h, cc = c + s * h + u * h, d = c - s * h + u * h;
            System.Func<Vector3, Vector3> N = (p) => Vector3.Lerp(face, (p - crownC).normalized, soft).normalized;
            b.Quad(a, bb, cc, d, N(a), N(bb), N(cc), N(d), new Rect(0, 0, 1, 1), b.leaf);
        }

        static Mesh Make(int kind, System.Random r, bool far)
        {
            var b = new MB();
            if (kind == 0)
            {
                // fir: a tall tapering trunk; whorls of drooping branch cards, longer lower down
                float H = 12f, R0 = 3.6f; b.Tube(new[] { Vector3.zero, new Vector3(0, H * 0.5f, 0), new Vector3(0, H, 0) }, 0.28f, 0.03f, far ? 4 : 7);
                int levels = far ? 9 : 21, per = far ? 4 : 7;
                for (int l = 0; l < levels; l++)
                {
                    float t = l / (float)(levels - 1), y0 = Mathf.Lerp(1.4f, H - 0.3f, t), len0 = Mathf.Lerp(R0, 0.45f, Mathf.Pow(t, 0.85f)) * Mathf.Lerp(0.8f, 1f, Mathf.Min(1f, t * 7f)), w = Mathf.Lerp(2.2f, 0.9f, t) * (far ? 1.5f : 1f);
                    for (int k = 0; k < per; k++)
                    {
                        float a = (k + Rf(r, -0.3f, 0.3f) + l * 0.5f) / per * Mathf.PI * 2; Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        // (every branch its own length and height, or the tree is a stack of discs; hanging low down, reaching up near the top)
                        float len = len0 * Rf(r, 0.62f, 1.18f), y = y0 + Rf(r, -0.35f, 0.35f) * (1f - t), droop = Mathf.Lerp(0.55f, -0.3f, t) + Rf(r, -0.12f, 0.12f); Vector3 tip = new Vector3(0, y, 0) + dir * len + Vector3.down * len * droop;
                        Vector3 root = new Vector3(0, y + 0.1f, 0), side = Vector3.Cross(dir, Vector3.up).normalized;
                        Vector3 cen = new Vector3(0, H * 0.45f, 0);
                        for (int c = 0; c < 2; c++)
                        {
                            Vector3 sd = c == 0 ? side : Vector3.Cross(side, tip - root).normalized; float hw = w * 0.5f * (c == 0 ? 1f : far ? 0.85f : 0.65f);
                            Vector3 p0 = root - sd * hw * 0.3f, p1 = root + sd * hw * 0.3f, p2 = tip + sd * hw, p3 = tip - sd * hw;
                            System.Func<Vector3, Vector3> N = (p) => Vector3.Lerp(Vector3.up, (p - cen).normalized, 0.7f).normalized;
                            b.Quad(p0, p3, p2, p1, N(p0), N(p3), N(p2), N(p1), new Rect(0, 0, 1, 1), b.leaf); // (the texture's twigs run along u: root to tip)
                        }
                    }
                }
                return b.Done("Fir");
            }
            if (kind == 3)
            {
                // palm: a curved trunk; fronds rising then drooping from the crown
                float H = 12f; var path = new Vector3[far ? 4 : 9]; float lean = Rf(r, 0.4f, 1.4f), dirA = Rf(r, 0, 6.28f);
                for (int k = 0; k < path.Length; k++) { float t = k / (float)(path.Length - 1); path[k] = new Vector3(Mathf.Cos(dirA) * lean * t * t, H * t, Mathf.Sin(dirA) * lean * t * t); }
                b.Tube(path, 0.26f, 0.17f, far ? 5 : 8);
                Vector3 top = path[path.Length - 1]; int fr = far ? 7 : 13;
                for (int k = 0; k < fr; k++)
                {
                    float a = (k + Rf(r, -0.2f, 0.2f)) / fr * Mathf.PI * 2; Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), side = Vector3.Cross(dir, Vector3.up).normalized;
                    float L = Rf(r, 3.6f, 4.6f), rise = Rf(r, 0.2f, 0.7f); int segs = far ? 2 : 4; Vector3 prev = top; float w = 1.1f;
                    for (int s = 0; s < segs; s++)
                    {
                        float t0 = s / (float)segs, t1 = (s + 1f) / segs;
                        System.Func<float, Vector3> P = (t) => top + dir * L * t + Vector3.up * (rise * Mathf.Sin(t * Mathf.PI * 0.6f) * 1.6f - t * t * 2.4f);
                        Vector3 a0 = P(t0), a1 = P(t1); float w0 = w * Mathf.Sin(Mathf.PI * Mathf.Max(0.12f, t0)), w1 = w * Mathf.Sin(Mathf.PI * Mathf.Min(0.95f, t1));
                        Vector3 nup = Vector3.Cross(a1 - a0, side).normalized; if (nup.y < 0) nup = -nup;
                        b.Quad(a0 - side * w0, a1 - side * w1, a1 + side * w1, a0 + side * w0, nup, nup, nup, nup, new Rect(t0, 0, t1 - t0, 1), b.leaf);
                    }
                }
                return b.Done("Palm");
            }
            // broad-leaved tree or bush: a crown of leaf clusters (cards) round an ellipsoid, on a trunk with branches
            bool bush = kind == 2; float Ht = bush ? 2.4f : 9f, Rc = bush ? 1.8f : 4f; Vector3 cc = new Vector3(0, bush ? 1.15f : 5.6f, 0);
            if (!bush)
            {
                b.Tube(new[] { Vector3.zero, new Vector3(Rf(r, -0.2f, 0.2f), 2.5f, Rf(r, -0.2f, 0.2f)), new Vector3(0, 4.6f, 0) }, 0.32f, 0.16f, far ? 5 : 8);
                if (!far) for (int k = 0; k < 5; k++) { float a = k / 5f * Mathf.PI * 2 + Rf(r, -0.4f, 0.4f); Vector3 dir = new Vector3(Mathf.Cos(a), Rf(r, 0.5f, 0.9f), Mathf.Sin(a)).normalized; Vector3 o = new Vector3(0, Rf(r, 3.4f, 4.4f), 0); b.Tube(new[] { o, o + dir * 1.4f, o + dir * 2.8f + Vector3.up * 0.3f }, 0.13f, 0.04f, 5); }
            }
            int cards = far ? (bush ? 8 : 16) : (bush ? 26 : 70);
            for (int k = 0; k < cards; k++)
            {
                // spread over the crown: mostly near its surface, some inside, lumpy
                Vector3 dir = new Vector3(Rf(r, -1, 1), Rf(r, -0.75f, 1), Rf(r, -1, 1)); if (dir.sqrMagnitude < 0.05f) dir = Vector3.up; dir.Normalize();
                float depth = Mathf.Sqrt(Rf(r, 0.25f, 1f)), lump = 1f + 0.15f * Mathf.Sin(dir.x * 5f + dir.z * 3f);
                Vector3 c = cc + new Vector3(dir.x * Rc, dir.y * Rc * 0.78f, dir.z * Rc) * depth * lump * 0.82f;
                Vector3 face = Vector3.Lerp(dir, new Vector3(Rf(r, -1, 1), Rf(r, -1, 1), Rf(r, -1, 1)), 0.45f);
                float size = (bush ? 1.5f : 2.7f) * Rf(r, 0.8f, 1.2f) * (far ? 1.7f : 1f);
                Card(b, c, face, size, Rf(r, 0, 360), cc, 0.78f);
            }
            return b.Done(bush ? "Bush" : "Leafy");
        }
        static float Rf(float a, float b, System.Random r) { return Rf(r, a, b); }

        public static bool behindToo; // (with the mirrors on: the trees close behind are drawn as well)
        void Update()
        {
            var cam = Camera.main; if (cam == null || kinds == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planes); Vector3 cp = cam.transform.position;
            foreach (var c in cells)
            {
                float d = Mathf.Sqrt(c.b.SqrDistance(cp)); if (d > farDist) continue; bool seen = GeometryUtility.TestPlanesAABB(planes, c.b); if (!seen && !(behindToo && d < 170f)) continue;
                bool near = d < nearDist && seen; var shadows = d < shadowDist ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (var bt in c.batches)
                {
                    var kd = kinds[bt.kind]; var mesh = near ? kd.near[bt.shape] : kd.far[bt.shape];
                    if (bt.kind != 2) Graphics.DrawMeshInstanced(mesh, 0, kd.bark, bt.arr, bt.arr.Length, null, shadows, true, layer);
                    Graphics.DrawMeshInstanced(mesh, 1, kd.leaf[bt.shade], bt.arr, bt.arr.Length, null, shadows, true, layer);
                }
            }
        }
    }
}
