using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The wet road: a film of water over everything that's tarmac (RL_Shaders/RL_Wet), as wet at each place as RLWeather says, drier on
    // the racing line; and the grass, gravel and concrete beside it a shade darker. Laid over the circuit's own pieces, so it fits them exactly.
    public class RLWetRoad : MonoBehaviour
    {
        RLWeather w; TrackInfo track; Material film; readonly List<MeshRenderer> parts = new List<MeshRenderer>(); readonly List<Mesh> made = new List<Mesh>(); readonly List<KeyValuePair<Material, Color>> soak = new List<KeyValuePair<Material, Color>>(); string[] props = { "_BaseColor", "baseColorFactor" }; float shown = -1; int near = -1; bool[] roof;

        static bool Tarmac(string n) { return n.StartsWith("rl_ground_track") || n.StartsWith("rl_ground_apron") || n.StartsWith("rl_ground_runoff") || n.StartsWith("rl_ground_escape") || n.StartsWith("rl_ground_street") || n.StartsWith("rl_ground_kerb") || n.StartsWith("rl_ground_line") || n.StartsWith("rl_ground_terrain_paved"); }

        public void Setup(TrackInfo t, RLWeather weather)
        {
            w = weather; track = t; roof = Roof(t); if (t.model == null) return; var sh = Resources.Load<Shader>("RL_Shaders/RL_Wet"); if (sh != null && sh.isSupported) film = new Material(sh) { name = "RL_Wet" };
            var line = t.data != null && t.data.line != null && t.data.line.Length == t.N ? t.data.line : null; float L = t.length; var seen = new HashSet<Material>();
            foreach (var r in t.model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || r.sharedMaterial == null || !r.enabled) continue; string n = r.sharedMaterial.name;
                if (!Tarmac(n)) { if ((n.StartsWith("rl_ground") || n.StartsWith("rl_conc")) && seen.Add(r.sharedMaterial)) foreach (var p in props) if (r.sharedMaterial.HasProperty(p)) { soak.Add(new KeyValuePair<Material, Color>(r.sharedMaterial, r.sharedMaterial.GetColor(p))); break; } continue; }
                if (film == null || !mf.sharedMesh.isReadable) continue;
                // the same piece again, with each corner's place along the lap and how far it is off the racing line
                var src = mf.sharedMesh; var v = src.vertices; var uv = new Vector2[v.Length]; int at = -1;
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 p = r.transform.TransformPoint(v[i]); if (at >= 0) { at = t.Nearest(p, at, 12); if ((t.centre[at] - p).sqrMagnitude > 400f) at = -1; } if (at < 0) at = t.Nearest(p);
                    uv[i] = new Vector2(t.dist[at] / L, t.Lateral(p, at) - (line != null ? line[at] : 0));
                }
                // (a strip across the line has one end at the lap's start and the other at its end: joined the short way round)
                var tri = src.triangles; for (int i = 0; i < tri.Length; i += 3) { float a = uv[tri[i]].x, b = uv[tri[i + 1]].x, c = uv[tri[i + 2]].x; if (Mathf.Max(a, Mathf.Max(b, c)) - Mathf.Min(a, Mathf.Min(b, c)) > 0.5f) for (int j = 0; j < 3; j++) if (uv[tri[i + j]].x < 0.5f) uv[tri[i + j]].x += 1f; }
                var m = new Mesh { name = src.name + " (wet)", indexFormat = src.indexFormat }; m.vertices = v; m.uv = uv; m.triangles = tri; m.RecalculateBounds(); made.Add(m);
                var go = new GameObject("RL_Wet"); go.layer = r.gameObject.layer; go.transform.SetParent(r.transform, false); go.AddComponent<MeshFilter>().sharedMesh = m; var q = go.AddComponent<MeshRenderer>(); q.sharedMaterial = film; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q.receiveShadows = false; q.enabled = false; parts.Add(q);
            }
        }
        // where the road has a roof over it (tunnels), by metre of the lap
        public static bool[] Roof(TrackInfo t) { var b = new bool[t.N]; var r = t.data != null ? t.data.roof : null; if (r != null) for (int k = 0; k + 1 < r.Length; k += 2) for (int i = r[k]; i <= r[k + 1] && i < b.Length; i++) b[i] = true; return b; }
        public bool UnderRoof(Vector3 p) { if (track == null) return false; near = track.Nearest(p, near); return roof[near] && Mathf.Abs(track.Lateral(p, near)) < track.data.half + 6f; }

        void Update()
        {
            if (w == null) return; float m = Mathf.Max(w.meanWater, w.meanLine); if (Mathf.Abs(m - shown) < 0.01f) return; shown = m;
            foreach (var r in parts) if (r != null) r.enabled = m > 0.008f;
            float k = 1f - 0.3f * Mathf.Clamp01(m * 1.6f); foreach (var s in soak) { if (s.Key == null) continue; Color c = s.Value * k; c.a = s.Value.a; foreach (var p in props) if (s.Key.HasProperty(p)) { s.Key.SetColor(p, c); break; } }
        }
        void OnDestroy() { foreach (var m in made) if (m != null) Destroy(m); if (film != null) Destroy(film); foreach (var s in soak) if (s.Key != null) foreach (var p in props) if (s.Key.HasProperty(p)) { s.Key.SetColor(p, s.Value); break; } }
    }
}
