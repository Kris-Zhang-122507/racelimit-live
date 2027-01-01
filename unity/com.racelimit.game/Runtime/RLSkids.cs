using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The black marks tyres leave when they slide: locked fronts into a corner, rears spinning out of one, a car going round.
    // Slicks, so each is one wide smooth band (30 cm for a front, 40 cm for a rear): RL_Fx/RL_Skid.shader draws it.
    // One mesh for all of them, about a kilometre of marks: when it is full the oldest go. The marks that were there before
    // the race, from everyone else's weekend, are part of the circuit (trackmesh.js, rl_rubber and rl_rubber_mark).
    public class RLSkids : MonoBehaviour
    {
        const int MAX = 4096; const float STEP = 0.4f, LIFT = 0.012f;
        static RLSkids me;
        class Trail { public bool on; public Vector3 last, side; public float v, a; public int q = -1, n; }
        readonly Dictionary<int, Trail> trails = new Dictionary<int, Trail>();
        readonly Vector3[] v = new Vector3[MAX * 4]; readonly Vector2[] uv = new Vector2[MAX * 4]; readonly Color[] col = new Color[MAX * 4];
        Mesh mesh; int next, laid; bool dirty;

        public static void Build(TrackInfo track)
        {
            me = null; var sh = Resources.Load<Shader>("RL_Fx/RL_Skid"); if (sh == null || !sh.isSupported || track.model == null) return;
            var go = new GameObject("RL_Skids"); var s = go.AddComponent<RLSkids>(); go.layer = track.model.gameObject.layer;
            s.mesh = new Mesh { name = "RL_Skids" }; s.mesh.MarkDynamic(); var tri = new int[MAX * 6];
            for (int i = 0; i < MAX; i++) { int q = i * 4, e = i * 6; tri[e] = q; tri[e + 1] = q + 2; tri[e + 2] = q + 1; tri[e + 3] = q + 1; tri[e + 4] = q + 2; tri[e + 5] = q + 3; }
            s.mesh.vertices = s.v; s.mesh.uv = s.uv; s.mesh.colors = s.col; s.mesh.triangles = tri; s.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            go.AddComponent<MeshFilter>().sharedMesh = s.mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = new Material(sh) { name = "RL_Skid" };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; me = s;
        }

        // One tyre this moment: `key` which one, where it touches, the ground's normal, how wide it is and how hard it slides (0 none, 1 locked)
        public static void Mark(int key, Vector3 at, Vector3 normal, float width, float slide, SurfaceKind on)
        {
            RLFoam.Tyre(key, at); RLFx.Tyre(key, at, slide, on); if (me == null) return; Trail t; if (!me.trails.TryGetValue(key, out t)) { if (slide < 0.05f) return; me.trails[key] = t = new Trail(); }
            if (slide < 0.05f || on == SurfaceKind.Grass || on == SurfaceKind.Gravel || on == SurfaceKind.Terrain) { if (t.on) { me.End(t); t.on = false; } return; }
            at += normal * LIFT; float want = Mathf.Clamp01(slide) * 0.85f;
            if (!t.on || (at - t.last).sqrMagnitude > 9f) { t.on = true; t.last = at; t.side = Vector3.zero; t.a = 0; return; }
            Vector3 d = at - t.last; float len = d.magnitude; if (len < STEP) return;
            Vector3 side = Vector3.Cross(normal, d / len) * (width * 0.5f); if (t.side.sqrMagnitude < 1e-8f) t.side = side; float a = Mathf.Lerp(t.a, want, 0.5f);
            int q = me.next * 4; me.next = (me.next + 1) % MAX;
            me.v[q] = t.last - t.side; me.v[q + 1] = t.last + t.side; me.v[q + 2] = at - side; me.v[q + 3] = at + side;
            me.uv[q] = new Vector2(0, t.v); me.uv[q + 1] = new Vector2(1, t.v); t.v += len; me.uv[q + 2] = new Vector2(0, t.v); me.uv[q + 3] = new Vector2(1, t.v);
            me.col[q] = me.col[q + 1] = new Color(0, 0, 0, t.a); me.col[q + 2] = me.col[q + 3] = new Color(0, 0, 0, a);
            t.last = at; t.side = side; t.a = a; t.q = q; t.n = me.laid++; me.dirty = true;
        }
        // (the end of a mark fades instead of stopping square)
        void End(Trail t) { if (t.q < 0 || laid - t.n >= MAX) return; col[t.q + 2].a = col[t.q + 3].a = 0; t.q = -1; dirty = true; }

        void LateUpdate() { if (!dirty) return; dirty = false; mesh.vertices = v; mesh.uv = uv; mesh.colors = col; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f); }
    }
}
