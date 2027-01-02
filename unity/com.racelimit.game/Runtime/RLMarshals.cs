using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The marshals' posts round the circuit, where the FIA's maps have them: a stand in an opening of the fence, right behind the barrier (or, where
    // there's no room, a tower behind the fence), with its number on it and two marshals in orange. They wave the flag for the road ahead of them, the same as the light panels show (PanelPlan.Flags): yellow, two yellows, green,
    // blue, the chequered flag at the line; a yellow with an SC or VSC board beside it; the red and yellow stripes held still. Only the few posts near the
    // camera move; those too far off to see are switched off.
    public class RLMarshals : MonoBehaviour
    {
        const int COLS = 8, ROWS = 10, CW = 128, CH = 51, ACTORS = 7; const float SHOWN = 800f, MOVES = 480f;
        class Post { public GameObject go; public Vector3 at, x, z; public float deck, along; public int cars; public bool big, open; public PanelPlan.Flag flag; public bool wasYellow; public float greenUntil, since; }
        // one post's moving parts: an arm each, a pole and cloth each, and the board
        class Actor { public int post = -1; public readonly Transform[] arm = new Transform[2], pole = new Transform[2]; public readonly GameObject[] cloth = new GameObject[2]; public readonly MeshRenderer[] skin = new MeshRenderer[2]; public readonly Mesh[] mesh = new Mesh[2]; public GameObject board; public MeshFilter boardMesh; public readonly float[] up = new float[2]; public PanelPlan.Flag seen; }
        readonly List<Post> posts = new List<Post>(); readonly Actor[] actors = new Actor[ACTORS]; readonly Material[] mats = new Material[MarshalShape.KINDS]; readonly Dictionary<PanelPlan.Flag, Material> cloths = new Dictionary<PanelPlan.Flag, Material>(); readonly List<Object> mine = new List<Object>();
        Mesh scBoard, vscBoard; RaceSession session; float next; Camera cam; readonly List<int> order = new List<int>(); Vector3[] v, n; static readonly Vector3 Wind = new Vector3(1.6f, 0, 0.9f);

        public static void Build(RaceSession s, TrackInfo track, bool night)
        {
            var d = track.data; if (d == null || d.posts == null || d.posts.Length < 7 || track.N < 30) return;
            var me = new GameObject("RL_Marshals").AddComponent<RLMarshals>(); me.session = s; if (track.model != null) me.gameObject.layer = track.model.gameObject.layer; me.Make(track);
        }

        void Make(TrackInfo track)
        {
            var p = track.data.posts; int count = p.Length / 7; var atlas = Signs(p, count);
            mats[MarshalShape.STEEL] = Mat(new Color(0.52f, 0.54f, 0.56f), 0.45f, 0.4f); mats[MarshalShape.ORANGE] = Mat(new Color(0.95f, 0.3f, 0.04f), 0.12f); mats[MarshalShape.DARK] = Mat(new Color(0.05f, 0.05f, 0.06f), 0.2f); mats[MarshalShape.SKIN] = Mat(new Color(0.72f, 0.5f, 0.38f), 0.25f); mats[MarshalShape.WHITE] = Mat(new Color(0.88f, 0.89f, 0.9f), 0.3f); mats[MarshalShape.ROOF] = Mat(new Color(0.8f, 0.81f, 0.8f), 0.08f); mats[MarshalShape.SIGN] = Mat(Color.white, 0.25f, 0, atlas);
            for (int k = 0; k < count; k++)
            {
                int i = p[k * 7]; if (i < 0 || i >= track.N) continue; int side = p[k * 7 + 1] >= 0 ? 1 : -1; var q = new Post { at = track.Beside(i, side * p[k * 7 + 2] * 0.01f, p[k * 7 + 3] * 0.01f), deck = (p[k * 7 + 4] - p[k * 7 + 3]) * 0.01f, along = track.dist[i], big = (p[k * 7 + 6] & 1) != 0, open = p[k * 7 + 6] >= 2 };
                q.z = -track.left[i] * side; q.z.y = 0; q.z = q.z.normalized; q.x = Vector3.Cross(Vector3.up, q.z); q.cars = Vector3.Dot(q.x, track.forward[i]) < 0 ? 1 : -1;
                var P = MarshalShape.New(); Vector3 look = MarshalShape.Looks(q.cars); MarshalShape.Tower(P, q.deck, q.cars, q.big, Cell(k)); MarshalShape.Man(P, MarshalShape.Man1(q.deck, q.cars, q.big), look, 1); MarshalShape.Man(P, MarshalShape.Man2(q.deck, q.cars, q.big), look, 1);
                if (q.open) { var ys = side > 0 ? track.data.wallYL : track.data.wallYR; float foot = ys != null && ys.Length == track.N ? ys[i] : q.at.y, zf; Material fence; if (Open(track, q, foot, out zf, out fence)) { mats[MarshalShape.FENCE] = fence; MarshalShape.Screen(P, q.big, foot - q.at.y, zf); } }
                q.go = Thing("Post " + Name(p[k * 7 + 5]), P, transform); q.go.transform.SetPositionAndRotation(q.at, Quaternion.LookRotation(q.z, Vector3.up)); q.go.SetActive(false); posts.Add(q);
            }
            var arm = MarshalShape.New(); MarshalShape.Arm(arm); var pole = MarshalShape.New(); MarshalShape.Box(pole[MarshalShape.WHITE], new Vector3(0, MarshalShape.REACH + MarshalShape.POLE / 2 - 0.08f, 0), Vector3.right, Vector3.up, Vector3.forward, 0.024f, MarshalShape.POLE + 0.16f, 0.024f);
            scBoard = Board(count, "SC"); vscBoard = Board(count + 1, "VSC"); v = new Vector3[(MarshalShape.NS + 1) * (MarshalShape.NT + 1) * 2]; n = new Vector3[v.Length]; var uv = MarshalShape.ClothUv(); var tris = MarshalShape.ClothTris();
            for (int a = 0; a < ACTORS; a++)
            {
                var c = actors[a] = new Actor();
                for (int h = 0; h < 2; h++)
                {
                    c.arm[h] = Thing("Arm", arm, transform).transform; c.pole[h] = Thing("Flag pole", pole, c.arm[h]).transform; var g = c.cloth[h] = new GameObject("Flag"); g.layer = gameObject.layer; g.transform.SetParent(transform, false); var m = c.mesh[h] = new Mesh { name = "RL_Flag" }; mine.Add(m); m.MarkDynamic(); m.vertices = v; m.normals = n; m.uv = uv; m.triangles = tris; g.AddComponent<MeshFilter>().sharedMesh = m; c.skin[h] = g.AddComponent<MeshRenderer>(); c.arm[h].gameObject.SetActive(false); g.SetActive(false);
                }
                c.board = new GameObject("Board"); c.board.layer = gameObject.layer; c.board.transform.SetParent(transform, false); c.boardMesh = c.board.AddComponent<MeshFilter>(); c.board.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats[MarshalShape.DARK], mats[MarshalShape.SIGN] }; c.board.SetActive(false);
            }
            cloths[PanelPlan.Flag.Yellow] = Cloth(new Color(1f, 0.78f, 0.02f)); cloths[PanelPlan.Flag.DoubleYellow] = cloths[PanelPlan.Flag.SafetyCar] = cloths[PanelPlan.Flag.Vsc] = cloths[PanelPlan.Flag.Yellow]; cloths[PanelPlan.Flag.Red] = Cloth(new Color(0.86f, 0.02f, 0.02f)); cloths[PanelPlan.Flag.Green] = Cloth(new Color(0.02f, 0.55f, 0.14f)); cloths[PanelPlan.Flag.Blue] = Cloth(new Color(0.03f, 0.16f, 0.72f)); cloths[PanelPlan.Flag.White] = Cloth(new Color(0.93f, 0.93f, 0.93f));
            cloths[PanelPlan.Flag.Chequered] = Cloth(Color.white, Pattern(60, 48, (x, y) => (x / 10 + y / 12) % 2 == 0 ? new Color32(245, 245, 245, 255) : new Color32(16, 16, 18, 255))); cloths[PanelPlan.Flag.Slippery] = Cloth(Color.white, Pattern(70, 8, (x, y) => x / 10 % 2 == 0 ? new Color32(255, 205, 10, 255) : new Color32(205, 20, 20, 255)));
        }
        Material Mat(Color c, float smooth, float metal = 0, Texture2D tex = null) { var m = TrackMaterials.Lit(c, smooth, tex, metal); m.name = "RL_Marshal"; mine.Add(m); return m; }
        Material Cloth(Color c, Texture2D tex = null) { var m = Mat(c, 0.1f, 0, tex); m.name = "RL_Flag"; if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 0.35f); if (tex != null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex); } return m; } // (bright cloth, with the light coming through it)
        Texture2D Pattern(int w, int h, System.Func<int, int, Color32> f) { var px = new Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y); var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "RL_FlagCloth", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 4 }; t.SetPixels32(px); t.Apply(true); mine.Add(t); return t; }
        static string Name(int num) { return "M" + num % 1000 / 10 + (num % 10 == 0 ? "" : num >= 1000 ? ((char)('A' + num % 10 - 1)).ToString() : "." + num % 10); } // (72: M7.2, 1072: M7B)
        // every post's number (and the boards) in one picture
        static Rect Cell(int k) { float w = 1024f, h = 512f; return new Rect((k % COLS * CW + 1) / w, (k / COLS % ROWS * CH + 1) / h, (CW - 2) / w, (CH - 2) / h); }
        Texture2D Signs(int[] p, int count)
        {
            var f = Resources.Load<TextAsset>("RL_WheelFont"); var draw = new WheelScreen(f != null ? f.bytes : null); var t = new Texture2D(1024, 512, TextureFormat.RGBA32, true) { name = "RL_MarshalSigns", anisoLevel = 8, wrapMode = TextureWrapMode.Clamp }; Color32 white = new Color32(240, 240, 238, 255), ink = new Color32(18, 18, 20, 255); t.SetPixels32(new Color32[1024 * 512]);
            for (int k = 0; k < count + 2 && k < COLS * ROWS; k++) { int num = k < count ? p[k * 7 + 5] : 0; string s = k == count ? "SC" : k == count + 1 ? "VSC" : num == 0 && k == 0 ? "FINISH" : Name(num); t.SetPixels32(k % COLS * CW, k / COLS * CH, CW, CH, draw.Word(s, CW, CH, white, ink)); }
            t.Apply(true); mine.Add(t); return t;
        }
        // the board he holds up: a black rim and the letters on both sides
        Mesh Board(int cell, string name)
        {
            var P = MarshalShape.New(); var b = P[MarshalShape.DARK]; MarshalShape.Box(b, Vector3.zero, Vector3.right, Vector3.up, Vector3.forward, 0.98f, 0.46f, 0.02f); MarshalShape.Box(b, new Vector3(0, -0.34f, 0), Vector3.right, Vector3.up, Vector3.forward, 0.03f, 0.3f, 0.03f); MarshalShape.Sheet(P[MarshalShape.SIGN], Vector3.zero, Vector3.forward, 0.92f, 0.4f, 0.013f, Cell(cell)); return Solid(new[] { b, P[MarshalShape.SIGN] }, "RL_Board" + name);
        }
        Mesh Solid(MarshalShape.Part[] P, string name)
        {
            var m = new Mesh { name = name }; var vv = new List<Vector3>(); var nn = new List<Vector3>(); var uu = new List<Vector2>(); foreach (var q in P) { vv.AddRange(q.v); nn.AddRange(q.n); uu.AddRange(q.uv); } m.SetVertices(vv); m.SetNormals(nn); m.SetUVs(0, uu); m.subMeshCount = P.Length; int o = 0; for (int k = 0; k < P.Length; k++) { var t = new List<int>(P[k].t.Count); foreach (int i in P[k].t) t.Add(i + o); m.SetTriangles(t, k); o += P[k].v.Count; } m.RecalculateBounds(); mine.Add(m); return m;
        }
        GameObject Thing(string name, MarshalShape.Part[] P, Transform under)
        {
            var use = new List<MarshalShape.Part>(); var mt = new List<Material>(); for (int k = 0; k < P.Length; k++) if (P[k].t.Count > 0) { use.Add(P[k]); mt.Add(mats[k]); } var go = new GameObject(name); go.layer = gameObject.layer; go.transform.SetParent(under, false); go.AddComponent<MeshFilter>().sharedMesh = Solid(use.ToArray(), "RL_" + name); go.AddComponent<MeshRenderer>().sharedMaterials = mt.ToArray(); return go;
        }

        // Takes the fence and its steel posts away in front of a post (the mesh is copied once, then changed). zf: where it ran, from the middle of the post
        readonly Dictionary<Mesh, Mesh> copies = new Dictionary<Mesh, Mesh>(); List<MeshFilter> fences;
        bool Open(TrackInfo track, Post p, float foot, out float zf, out Material mat)
        {
            zf = 0; mat = null; if (track.model == null) return false; int cut = 0; float sum = 0;
            if (fences == null) { fences = new List<MeshFilter>(); foreach (var f in track.model.GetComponentsInChildren<MeshFilter>(true)) { var r = f.GetComponent<MeshRenderer>(); if (r == null || f.sharedMesh == null || r.sharedMaterial == null || !f.sharedMesh.isReadable) continue; string n = r.sharedMaterial.name; if (n.StartsWith("rl_fence") || !n.StartsWith("rl_") && f.sharedMesh.bounds.size.y > 3.5f) fences.Add(f); } }
            foreach (var f in fences)
            {
                var r = f.GetComponent<MeshRenderer>(); bool mesh = r.sharedMaterial.name.StartsWith("rl_fence"); var b = r.bounds; b.Expand(8f); if (!b.Contains(p.at)) continue; var m = f.sharedMesh; var v = m.vertices; var t = m.triangles; var w = f.transform.localToWorldMatrix; var left = new List<int>(t.Length); int was = cut;
                for (int k = 0; k < t.Length; k += 3)
                {
                    Vector3 a = w.MultiplyPoint3x4(v[t[k]]), c = w.MultiplyPoint3x4(v[t[k + 1]]), e = w.MultiplyPoint3x4(v[t[k + 2]]), d = (a + c + e) / 3f - p.at; float x = Vector3.Dot(d, p.x), z = Vector3.Dot(d, p.z); bool gone = Mathf.Abs(x) < MarshalShape.GAP + (mesh ? 0 : 0.05f) && z > -2.2f && z < 2.6f && d.y > foot - p.at.y - 1f && d.y < foot - p.at.y + 6f;
                    if (gone && !mesh) { float hi = Mathf.Max(a.y, Mathf.Max(c.y, e.y)) - Mathf.Min(a.y, Mathf.Min(c.y, e.y)); gone = hi > 3.5f && hi < 4.8f && (Flat(a - c) < 0.3f && Flat(c - e) < 0.3f); }
                    if (!gone) { left.Add(t[k]); left.Add(t[k + 1]); left.Add(t[k + 2]); } else { cut++; if (mesh) { sum += z; mat = r.sharedMaterial; } }
                }
                if (cut == was) continue; Mesh own; if (!copies.TryGetValue(m, out own)) { own = Instantiate(m); own.name = m.name; mine.Add(own); copies[own] = own; f.sharedMesh = own; foreach (var o in fences) if (o.sharedMesh == m) o.sharedMesh = own; } own.triangles = left.ToArray(); if (mesh) { zf = sum; sum = 0; zf /= cut - was; }
            }
            return mat != null;
        }
        static float Flat(Vector3 d) { return Mathf.Sqrt(d.x * d.x + d.z * d.z); }

        // twice a second or so: what each post shows, which are near enough to draw, and which of those move
        void Look(Vector3 eye)
        {
            var g = session.race != null ? session.race.logic : null; var w = session.weather; bool wet = w != null && w.on; order.Clear();
            for (int k = 0; k < posts.Count; k++)
            {
                var p = posts[k]; int y = g != null ? g.YellowAt(p.along + 1f) : 0; if (p.wasYellow && y == 0) p.greenUntil = Time.time + 6f; p.wasYellow = y > 0;
                var f = PanelPlan.Flags(g, p.along, wet ? w.WaterAt(p.along, 1.7f) : 0, Time.time < p.greenUntil, k == 0, k); if (f != p.flag) { if (p.flag == PanelPlan.Flag.None) p.since = Time.time; p.flag = f; }
                float d = (p.at - eye).sqrMagnitude; bool on = d < SHOWN * SHOWN; if (p.go.activeSelf != on) p.go.SetActive(on); if (d < MOVES * MOVES) order.Add(k);
            }
            order.Sort((a, b) => (posts[a].at - eye).sqrMagnitude.CompareTo((posts[b].at - eye).sqrMagnitude)); if (order.Count > ACTORS) order.RemoveRange(ACTORS, order.Count - ACTORS);
            foreach (var a in actors) if (a.post >= 0 && !order.Contains(a.post)) { a.post = -1; Rest(a); }
            foreach (int k in order) { bool has = false; foreach (var a in actors) if (a.post == k) has = true; if (has) continue; foreach (var a in actors) if (a.post < 0) { a.post = k; a.up[0] = a.up[1] = posts[k].flag == PanelPlan.Flag.None ? 0 : 1; a.seen = posts[k].flag; break; } }
        }
        static void Rest(Actor a) { for (int h = 0; h < 2; h++) { a.arm[h].gameObject.SetActive(false); a.cloth[h].SetActive(false); } a.board.SetActive(false); }

        void LateUpdate()
        {
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main; if (cam == null) return; Vector3 eye = cam.transform.position; if (Time.time >= next) { next = Time.time + 0.25f; Look(eye); }
            foreach (var a in actors) if (a.post >= 0) Move(a, posts[a.post]);
        }
        void Move(Actor a, Post p)
        {
            var f = p.flag; if (f != PanelPlan.Flag.None) a.seen = f; bool board = a.seen == PanelPlan.Flag.SafetyCar || a.seen == PanelPlan.Flag.Vsc; Vector3 look = p.go.transform.TransformDirection(MarshalShape.Looks(p.cars)); bool pair = board || a.seen == PanelPlan.Flag.DoubleYellow; float wide = pair ? 0.6f : 0.95f; float clock = Time.time + a.post * 1.37f;
            for (int h = 0; h < 2; h++)
            {
                bool busy = f != PanelPlan.Flag.None && (h == 0 || f == PanelPlan.Flag.DoubleYellow || board); float u = a.up[h] = Mathf.MoveTowards(a.up[h], busy ? 1 : 0, Time.deltaTime * 2.5f); u = u * u * (3 - 2 * u);
                Vector3 feet = p.go.transform.TransformPoint(h == 0 ? MarshalShape.Man1(p.deck, p.cars, p.big) : MarshalShape.Man2(p.deck, p.cars, p.big)), sh = MarshalShape.Shoulder(feet, look, 1), down = (Vector3.down + look * 0.16f + Vector3.Cross(Vector3.up, look) * 0.2f).normalized; bool still = a.seen == PanelPlan.Flag.Slippery, holds = h == 1 && board; float lean = MarshalShape.Lean(p.cars, h, pair);
                System.Func<float, Vector3> way = t => { Vector3 up = holds ? (Vector3.up + look * 0.25f).normalized : still ? MarshalShape.Held(look) : MarshalShape.Wave(t, look, wide, lean); return u >= 1 ? up : Vector3.Slerp(down, up, u); };
                Vector3 d = way(clock); var arm = a.arm[h]; if (!arm.gameObject.activeSelf) arm.gameObject.SetActive(true); arm.SetPositionAndRotation(sh, Quaternion.FromToRotation(Vector3.up, d)); bool flag = u > 0.02f && !holds && (h == 0 || a.seen == PanelPlan.Flag.DoubleYellow);
                if (a.pole[h].gameObject.activeSelf != flag) a.pole[h].gameObject.SetActive(flag); if (a.cloth[h].activeSelf != flag) a.cloth[h].SetActive(flag);
                if (flag) { Material m; if (cloths.TryGetValue(a.seen, out m) && a.skin[h].sharedMaterial != m) a.skin[h].sharedMaterial = m; MarshalShape.Cloth(v, Vector3.zero, way, clock, Wind, a.post); MarshalShape.ClothNormals(v, n); a.cloth[h].transform.SetPositionAndRotation(sh, Quaternion.identity); a.mesh[h].vertices = v; a.mesh[h].normals = n; a.mesh[h].RecalculateBounds(); }
                if (h == 1) { bool on = holds && u > 0.5f; if (a.board.activeSelf != on) a.board.SetActive(on); if (on) { a.boardMesh.sharedMesh = a.seen == PanelPlan.Flag.Vsc ? vscBoard : scBoard; a.board.transform.SetPositionAndRotation(sh + d * (MarshalShape.REACH + 0.42f), Quaternion.LookRotation(look, Vector3.up)); } }
            }
        }
        void OnDestroy() { foreach (var o in mine) if (o != null) Destroy(o); }
    }
}
