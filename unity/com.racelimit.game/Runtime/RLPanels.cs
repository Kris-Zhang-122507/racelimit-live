using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The marshals' light panels round the circuit: black boxes of LEDs on a post by the barrier, turned to face the cars coming. They
    // show the flags for the piece of road after them, the safety car and virtual safety car, blue for a car about to be lapped,
    // and on a wet day raindrops falling where it's raining, or red and yellow stripes where the road is still slippery. They flash
    // twice a second, as the real ones do, or are steady if that's what you set. Where they stand and what each shows: PanelPlan.
    public class RLPanels : MonoBehaviour
    {
        const float SIZE = 0.97f, DEEP = 0.18f; // (metres, as the real ones)
        List<PanelPlan.Spot> spots; float[] along; PanelPlan.Show[] now; float[] greenUntil; bool[] wasYellow; Vector2[] show; Mesh faces, boxes; Material face, black; RaceSession session; float next;

        public static void Build(RaceSession s, TrackInfo track, bool night)
        {
            var d = track.data; var sh = Resources.Load<Shader>("RL_Shaders/RL_Panel"); if (d == null || d.x == null || d.wallL == null || d.wallR == null || d.wallL.Length != track.N || d.wallR.Length != track.N || d.x.Length != track.N || sh == null || !sh.isSupported) return;
            var spots = PanelPlan.Real(d.panels, track.N); if (spots.Count == 0) spots = PanelPlan.Places(d.x, d.z, d.wallL, d.wallR, track.length, RLWetRoad.Roof(track)); if (spots.Count == 0) return;
            var me = new GameObject("RL_Panels").AddComponent<RLPanels>(); me.session = s; me.spots = spots; if (track.model != null) me.gameObject.layer = track.model.gameObject.layer; me.Make(track, sh, night);
        }

        void Make(TrackInfo track, Shader sh, bool night)
        {
            var d = track.data; int n = spots.Count; along = new float[n]; now = new PanelPlan.Show[n]; greenUntil = new float[n]; wasYellow = new bool[n]; show = new Vector2[n * 4];
            var v = new List<Vector3>(); var t = new List<int>(); var nr = new List<Vector3>(); var fv = new List<Vector3>(); var fu = new List<Vector2>(); var ft = new List<int>();
            for (int k = 0; k < n; k++)
            {
                var p = spots[k]; int i = p.i; along[k] = track.dist[i]; float w = p.side > 0 ? d.wallL[i] : d.wallR[i]; var ys = p.side > 0 ? d.wallYL : d.wallYR; float gy = ys != null && ys.Length == track.N ? ys[i] : d.y[i];
                Vector3 foot = track.Beside(i, p.side * (w + p.post - 0.83f), gy), c = foot + Vector3.up * p.up, eye = track.centre[track.Wrap(i - Mathf.RoundToInt(Mathf.Clamp(p.seen * 0.6f, 40f, 110f) * track.N / track.length))];
                Vector3 f = eye - c; f.y = 0; f = f.normalized; Vector3 right = Vector3.Cross(Vector3.up, f).normalized, outw = Vector3.Dot(right, track.left[i] * p.side) > 0 ? right : -right; // (f: towards the cars; outw: away from the road)
                float h = SIZE / 2;
                Box(v, nr, t, c - f * (DEEP / 2), right, f, SIZE, SIZE, DEEP);
                // the hood round its face
                Box(v, nr, t, c + Vector3.up * (h - 0.015f) + f * 0.05f, right, f, SIZE, 0.03f, 0.1f); foreach (float q in new[] { -1f, 1f }) Box(v, nr, t, c + right * (q * (h - 0.015f)) + f * 0.05f, right, f, 0.03f, SIZE, 0.1f);
                // the post on its far side, and the arm it hangs from
                Vector3 post = c + outw * (h + 0.34f) - f * (DEEP / 2); float top = h - 0.05f; post.y = (c.y + top + foot.y - 0.3f) / 2; Box(v, nr, t, post, right, f, 0.09f, c.y + top - foot.y + 0.3f, 0.09f);
                foreach (float y in new[] { top - 0.045f, -h + 0.2f }) Box(v, nr, t, c + outw * (h + 0.17f) - f * (DEEP / 2) + Vector3.up * y, right, f, 0.36f, 0.09f, 0.07f);
                // its face (seen from the front, the picture's left is at the viewer's left)
                float e = h - 0.055f; int o = fv.Count; Vector3 m = c + f * 0.004f; fv.Add(m + right * e - Vector3.up * e); fv.Add(m - right * e - Vector3.up * e); fv.Add(m - right * e + Vector3.up * e); fv.Add(m + right * e + Vector3.up * e);
                fu.Add(new Vector2(0, 0)); fu.Add(new Vector2(1, 0)); fu.Add(new Vector2(1, 1)); fu.Add(new Vector2(0, 1)); Face(fv, ft, o, f);
            }
            black = Lit(new Color(0.035f, 0.036f, 0.04f)); face = new Material(sh) { name = "RL_Panel" }; face.SetFloat("_Bright", night ? 0.8f : 1.35f);
            boxes = new Mesh { name = "RL_Panels", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; boxes.SetVertices(v); boxes.SetNormals(nr); boxes.SetTriangles(t, 0); boxes.RecalculateBounds(); faces = new Mesh { name = "RL_PanelFaces" }; faces.MarkDynamic(); faces.SetVertices(fv); faces.SetUVs(0, fu); faces.uv2 = show; faces.SetTriangles(ft, 0); faces.RecalculateBounds();
            Put("Boxes", boxes, black, true); Put("Faces", faces, face, false); Look(true);
        }
        static Material Lit(Color c) { var sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard"); var m = new Material(sh) { name = "RL_PanelBox" }; foreach (var p in new[] { "_BaseColor", "_Color" }) if (m.HasProperty(p)) m.SetColor(p, c); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f); return m; }
        void Put(string name, Mesh m, Material mat, bool shadow) { var go = new GameObject(name); go.layer = gameObject.layer; go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; }
        // two triangles for the four corners from o, turned so that they face along n
        static void Face(List<Vector3> v, List<int> t, int o, Vector3 n) { bool turn = Vector3.Dot(Vector3.Cross(v[o + 1] - v[o], v[o + 2] - v[o]), n) < 0; foreach (int q in turn ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) t.Add(o + q); }
        static void Box(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 c, Vector3 right, Vector3 f, float w, float h, float d)
        {
            var a = new[] { right * (w / 2), Vector3.up * (h / 2), f * (d / 2) };
            for (int k = 0; k < 3; k++) foreach (float s in new[] { -1f, 1f }) { Vector3 m = c + a[k] * s, p = a[(k + 1) % 3], q = a[(k + 2) % 3], nn = (a[k] * s).normalized; int o = v.Count; v.Add(m - p - q); v.Add(m + p - q); v.Add(m + p + q); v.Add(m - p + q); for (int j = 0; j < 4; j++) n.Add(nn); Face(v, t, o, nn); }
        }

        void Update() { if (Time.time >= next) { next = Time.time + 0.2f; Look(false); } }
        void Look(bool all)
        {
            face.SetFloat("_Flash", RaceSettings.SafetyCarFlash ? 1 : 0);
            var g = session.race != null ? session.race.logic : null; var w = session.weather; bool wet = w != null && w.on, changed = all;
            for (int k = 0; k < spots.Count; k++)
            {
                int y = g != null ? g.YellowAt(along[k] + 1f) : 0; if (wasYellow[k] && y == 0) greenUntil[k] = Time.time + 6f; wasYellow[k] = y > 0;
                var s = PanelPlan.For(g, along[k], wet ? w.WaterAt(along[k], 1.7f) : 0, wet ? w.RainAt(along[k]) : 0, Time.time < greenUntil[k]); if (s == now[k] && !all) continue; now[k] = s; changed = true; for (int j = 0; j < 4; j++) show[k * 4 + j] = new Vector2((int)s, 0);
            }
            if (changed) faces.uv2 = show;
        }
        void OnDestroy() { foreach (Object o in new Object[] { faces, boxes, face, black }) if (o != null) Destroy(o); }
    }
}
