using UnityEngine;
using System.Collections.Generic;

namespace RaceLimit
{
    // Mown grass on the grass beside the track (Settings → Graphics, Medium and High): patches a metre across, each a few
    // rows of fine blades (Resources/RL_HD/blades_a) the colour of the ground under them, laid close enough to read as one
    // carpet. Only those near the camera are drawn (in batches). On Zandvoort's dunes it's tall, pale and in clumps; the
    // desert circuits have none. Not where something else (run-off, gravel, a kerb) lies over the grass.
    public class RLGrass : MonoBehaviour
    {
        const float CELL = 24f, HEIGHT = 0.5f; // (HEIGHT: of the 22 cm the picture shows: mown grass, not a meadow)
        class Cell { public Bounds b; public Matrix4x4[] m; }
        readonly List<Cell> cells = new List<Cell>(); Mesh tuft; Material mat; float range; int layer;
        readonly Plane[] planes = new Plane[6];

        public static RLGrass Build(TrackInfo track, bool sandy)
        {
            int g = RaceSettings.Graphics; if (g == 0 || track.model == null || sandy) return null;
            var go = new GameObject("RL_Grass"); var t = go.AddComponent<RLGrass>();
            if (!t.Setup(track, sandy, g)) { Destroy(go); return null; }
            return t;
        }

        bool Setup(TrackInfo track, bool sandy, int g)
        {
            var tex = Resources.Load<Texture2D>("RL_HD/blades_a"); if (tex == null) return false;
            layer = track.model.gameObject.layer; range = g == 1 ? 45f : g == 2 ? 70f : 95f; bool dune = track.data.slug == "zandvoort";
            float density = (g == 1 ? 1.1f : g == 2 ? 1.9f : 2.6f) * (dune ? 0.6f : 1f), reach = track.data.half + (g == 1 ? 9f : 13f);
            // the track's middle on a coarse grid, to find how far a point is from it
            var grid = new Dictionary<long, List<int>>(); const float G = 24f;
            for (int i = 0; i < track.N; i += 3) { var c = track.centre[i]; long k = Key(c, G); List<int> l; if (!grid.TryGetValue(k, out l)) grid[k] = l = new List<int>(); l.Add(i); }
            var rnd = new System.Random(5); var byCell = new Dictionary<long, List<Matrix4x4>>(); int n = 0;
            foreach (var r in track.model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var mats = r.sharedMaterials; int sub = -1; bool hill = false;
                for (int s = 0; s < mats.Length; s++) if (mats[s] != null && (mats[s].name.StartsWith("rl_ground_grass") || dune && mats[s].name.StartsWith("rl_ground_terrain_dune"))) { sub = s; hill = mats[s].name.StartsWith("rl_ground_terrain"); } // (on the dunes themselves too: tall marram, thinner)
                if (sub < 0) continue;
                var mesh = mf.sharedMesh; var v = mesh.vertices; var tri = mesh.GetTriangles(Mathf.Min(sub, mesh.subMeshCount - 1)); var tf = r.transform;
                for (int t = 0; t + 2 < tri.Length; t += 3)
                {
                    Vector3 a = tf.TransformPoint(v[tri[t]]), b = tf.TransformPoint(v[tri[t + 1]]), c = tf.TransformPoint(v[tri[t + 2]]);
                    Vector3 cen = (a + b + c) / 3f; float dc = Dist(track, grid, G, cen); float far = hill ? reach + 48f : reach; if (dc > far + 20f || dc < track.data.half) continue;
                    float area = Vector3.Cross(b - a, c - a).magnitude * 0.5f, want = area * density * (hill ? 0.3f : 1f); int cnt = (int)want + (rnd.NextDouble() < want - (int)want ? 1 : 0);
                    for (int q = 0; q < cnt; q++)
                    {
                        float u = (float)rnd.NextDouble(), w = (float)rnd.NextDouble(); if (u + w > 1) { u = 1 - u; w = 1 - w; }
                        Vector3 p = a + (b - a) * u + (c - a) * w; float d = Dist(track, grid, G, p);
                        if (d > far || d < track.data.half + 1.2f) continue; if (dune && Mathf.PerlinNoise(p.x * 0.31f, p.z * 0.31f) < 0.45f) continue;
                        // nothing else lying over the grass here
                        RaycastHit hit; if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out hit, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        { var sf = hit.collider.GetComponent<RLSurface>(); if (sf != null && sf.kind != SurfaceKind.Grass && hit.point.y > p.y + 0.05f) continue; }
                        float sc = (hill ? 1.5f : 0.85f) + (float)rnd.NextDouble() * 0.35f, high = (hill ? 4.6f : dune ? 3.4f : 1f) * HEIGHT * (0.75f + (float)rnd.NextDouble() * 0.55f);
                        var m = Matrix4x4.TRS(p - Vector3.up * 0.012f, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0), new Vector3(sc, high, sc));
                        long k = Key(p, CELL); List<Matrix4x4> l; if (!byCell.TryGetValue(k, out l)) byCell[k] = l = new List<Matrix4x4>(); l.Add(m); n++;
                    }
                    if (n > 900000) break;
                }
            }
            if (n == 0) return false;
            foreach (var kv in byCell)
            {
                var list = kv.Value;
                for (int s = 0; s < list.Count; s += 1000)
                {
                    int c = Mathf.Min(1000, list.Count - s); var arr = new Matrix4x4[c]; list.CopyTo(s, arr, 0, c);
                    var b = new Bounds(arr[0].GetColumn(3), Vector3.one); foreach (var m in arr) b.Encapsulate((Vector3)m.GetColumn(3)); b.Expand(2f);
                    cells.Add(new Cell { b = b, m = arr });
                }
            }
            tuft = Tuft(); mat = Mat(tex, dune);
            Debug.Log("RaceLimit: " + n + " grass tufts");
            return true;
        }

        static long Key(Vector3 p, float s) { return ((long)Mathf.FloorToInt(p.x / s) << 32) ^ (uint)Mathf.FloorToInt(p.z / s); }
        static float Dist(TrackInfo track, Dictionary<long, List<int>> grid, float G, Vector3 p)
        {
            float best = float.MaxValue; int gx = Mathf.FloorToInt(p.x / G), gz = Mathf.FloorToInt(p.z / G);
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
            {
                List<int> l; if (!grid.TryGetValue(((long)(gx + a) << 32) ^ (uint)(gz + b), out l)) continue;
                foreach (int i in l) { Vector3 d = p - track.centre[i]; d.y = 0; float q = d.sqrMagnitude; if (q < best) best = q; }
            }
            return Mathf.Sqrt(best);
        }

        // ten short rows of blades, 60 cm long and up to 22 cm high, lying every way across a metre of ground (lit as the ground is: normals up)
        static Mesh Tuft()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var n = new List<Vector3>(); var r = new System.Random(3);
            for (int k = 0; k < 10; k++)
            {
                float a = k * 1.93f + 0.3f * (float)r.NextDouble(), o = ((k * 3) % 10 / 9f - 0.5f) * 0.8f, u0 = (float)r.NextDouble(); Vector3 s = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.3f, c = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * o, up = Vector3.up * 0.22f; int i = v.Count;
                v.Add(c - s); v.Add(c + s); v.Add(c + s + up); v.Add(c - s + up);
                uv.Add(new Vector2(u0, 0)); uv.Add(new Vector2(u0 + 0.5f, 0)); uv.Add(new Vector2(u0 + 0.5f, 1)); uv.Add(new Vector2(u0, 1));
                for (int q = 0; q < 4; q++) n.Add(Vector3.up);
                t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
            }
            var m = new Mesh { name = "Tuft" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents(); return m;
        }
        static Material Mat(Texture2D tex, bool dune)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit"); bool urp = sh != null; if (!urp) sh = Shader.Find("Standard");
            var m = new Material(sh) { name = "rl_grass_tuft", enableInstancing = true }; Color c = dune ? new Color(1.04f, 0.94f, 0.92f) : new Color(0.84f, 0.86f, 0.74f);
            if (urp) { m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.05f); m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.45f); m.SetFloat("_Cull", 0); m.EnableKeyword("_ALPHATEST_ON"); }
            else { m.SetTexture("_MainTex", tex); m.SetColor("_Color", c); m.SetFloat("_Mode", 1); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON"); }
            m.renderQueue = 2450; return m;
        }

        void Update()
        {
            var cam = Camera.main; if (cam == null || tuft == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planes); Vector3 cp = cam.transform.position; float r2 = range * range;
            foreach (var c in cells)
            {
                if (c.b.SqrDistance(cp) > r2 || !GeometryUtility.TestPlanesAABB(planes, c.b)) continue;
                Graphics.DrawMeshInstanced(tuft, 0, mat, c.m, c.m.Length, null, UnityEngine.Rendering.ShadowCastingMode.Off, true, layer);
            }
        }
    }
}
