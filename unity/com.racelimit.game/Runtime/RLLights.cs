using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // What a bright light does to the eye and to a lens (Settings → Graphics → Light effects): at night every lamp of the
    // circuit has a glow, star spikes and a beam in the air under it; by day the sun has its glare and a chain of faint
    // ghosts across the picture. Seen through the outside and television cameras all of it; from the cockpit, as the driver's
    // own eyes see it, only the soft glow, the glare and fainter beams. Drawn by RL_Fx/RL_Light.shader: one mesh for the lamps,
    // one for the sun, so it costs next to nothing. Everything here is steady: nothing flashes.
    public class RLLights : MonoBehaviour
    {
        Material lampMat, sunMat; Mesh sunMesh; Transform sunGo; Light sun; ChaseCamera chase; float tv = 1, seen, want; int tick; bool lamps;
        readonly Vector3[] v = new Vector3[GHOSTS.Length * 4]; readonly Color[] col = new Color[GHOSTS.Length * 4];

        // the sun in the lens: how far along the line from the sun through the middle of the picture (0 the sun, 1 the middle), kind, size (share of the picture's height), colour
        struct Ghost { public float at, kind, size; public Color c; public Ghost(float a, float k, float s, float r, float g, float b) { at = a; kind = k; size = s; c = new Color(r, g, b); } }
        static readonly Ghost[] GHOSTS =
        {
            new Ghost(0f, 5, 0.750f, 0.100f, 0.092f, 0.075f), new Ghost(0f, 1, 0.620f, 0.360f, 0.330f, 0.280f), new Ghost(0.38f, 3, 0.030f, 0.065f, 0.044f, 0.019f), new Ghost(0.62f, 3, 0.070f, 0.017f, 0.037f, 0.029f),
            new Ghost(0.84f, 3, 0.020f, 0.069f, 0.062f, 0.038f), new Ghost(1.22f, 3, 0.050f, 0.037f, 0.025f, 0.048f), new Ghost(1.48f, 3, 0.110f, 0.015f, 0.029f, 0.042f), new Ghost(1.72f, 4, 0.190f, 0.037f, 0.031f, 0.021f), new Ghost(1.98f, 3, 0.055f, 0.040f, 0.023f, 0.013f),
        };

        public static void Build(TrackInfo track, bool night, float sunStrength)
        {
            if (RaceSettings.LightFx == 0 || track.data == null) return; var sh = Resources.Load<Shader>("RL_Fx/RL_Light"); if (sh == null || !sh.isSupported) return;
            var go = new GameObject("RL_Lights"); var me = go.AddComponent<RLLights>(); me.chase = FindAnyObjectByType<ChaseCamera>(); me.tv = RaceSettings.LightFx == 1 ? 0 : 1; bool ok = false;
            if (night) ok = me.lamps = me.Lamps(track, sh); else if (sunStrength > 1.2f && RenderSettings.sun != null) { me.Sun(sh); ok = true; }
            if (!ok) Destroy(go);
        }

        bool Lamps(TrackInfo track, Shader sh)
        {
            var a = track.data.lampHeads; if (a == null || a.Length < 7) return false; int n = a.Length / 7, kinds = RaceSettings.Graphics == 0 ? 1 : 3;
            var p = new List<Vector3>(); var aim = new List<Vector3>(); var uv = new List<Vector2>(); var kind = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                int o = i * 7; Vector3 at = track.Map(a[o], a[o + 1], a[o + 2]), to = track.Map(a[o] + a[o + 3], a[o + 1] + a[o + 4], a[o + 2] + a[o + 5]) - at; bool street = a[o + 6] > 0.5f;
                Color light = street ? new Color(1f, 0.80f, 0.55f) * 0.7f : new Color(1f, 0.95f, 0.85f); float size = street ? 0.6f : 1f;
                for (int k = 0; k < kinds; k++)
                {
                    int q = p.Count; float y0 = k == 2 ? 0 : -1; uv.Add(new Vector2(-1, y0)); uv.Add(new Vector2(1, y0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(-1, 1));
                    for (int j = 0; j < 4; j++) { p.Add(at); aim.Add(to); kind.Add(new Vector2(k, size)); c.Add(light); }
                    t.Add(q); t.Add(q + 1); t.Add(q + 2); t.Add(q); t.Add(q + 2); t.Add(q + 3);
                }
            }
            var m = new Mesh { name = "RL_Lamps", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(p); m.SetNormals(aim); m.SetUVs(0, uv); m.SetUVs(1, kind); m.SetColors(c); m.SetTriangles(t, 0); m.bounds = new Bounds(track.centre[0], Vector3.one * 20000f);
            lampMat = new Material(sh) { name = "RL_Lamps" }; Show("Lamps", m, lampMat, track.model != null ? track.model.gameObject.layer : 0); return true;
        }

        void Sun(Shader sh)
        {
            sun = RenderSettings.sun; int n = GHOSTS.Length; var uv = new Vector2[n * 4]; var kind = new Vector2[n * 4]; var nor = new Vector3[n * 4]; var t = new int[n * 6];
            for (int i = 0; i < n; i++) { int q = i * 4, e = i * 6; uv[q] = new Vector2(-1, -1); uv[q + 1] = new Vector2(1, -1); uv[q + 2] = new Vector2(1, 1); uv[q + 3] = new Vector2(-1, 1); for (int j = 0; j < 4; j++) { kind[q + j] = new Vector2(GHOSTS[i].kind == 1 ? 6 : GHOSTS[i].kind, 1); nor[q + j] = Vector3.up; } t[e] = q; t[e + 1] = q + 1; t[e + 2] = q + 2; t[e + 3] = q; t[e + 4] = q + 2; t[e + 5] = q + 3; }
            sunMesh = new Mesh { name = "RL_SunFlare" }; sunMesh.MarkDynamic(); sunMesh.vertices = v; sunMesh.normals = nor; sunMesh.uv = uv; sunMesh.uv2 = kind; sunMesh.colors = col; sunMesh.triangles = t; sunMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            sunMat = new Material(sh) { name = "RL_SunFlare" }; sunMat.SetFloat("_ZT", (float)UnityEngine.Rendering.CompareFunction.Always); sunGo = Show("Sun flare", sunMesh, sunMat, 0);
        }

        Transform Show(string name, Mesh m, Material mat, int layer)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.layer = layer; go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return go.transform;
        }

        void LateUpdate()
        {
            bool eyes = RaceSettings.LightFx == 1 || chase != null && chase.view == ChaseCamera.View.Cockpit; tv = Mathf.MoveTowards(tv, eyes ? 0 : 1, Time.unscaledDeltaTime * 2.5f);
            if (lamps) { lampMat.SetFloat("_Tv", tv); return; }
            var cam = Camera.main; if (cam == null || sun == null) return; Vector3 to = -sun.transform.forward, cp = cam.transform.position, vp = cam.WorldToViewportPoint(cp + to * 100f);
            // (in the picture, and nothing solid in front of it; looked for a few times a second, and eased, so it never blinks)
            if (tick++ % 6 == 0) want = vp.z > 0 && vp.x > -0.15f && vp.x < 1.15f && vp.y > -0.15f && vp.y < 1.15f && !Physics.Raycast(cp + to * 2.5f, to, 1500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? 1 : 0;
            seen = Mathf.MoveTowards(seen, want, Time.unscaledDeltaTime * 3f); sunGo.gameObject.SetActive(seen > 0.01f); if (seen <= 0.01f) return;
            float d = cam.nearClipPlane * 4f + 0.5f, h = d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), w = h * cam.aspect; Vector2 s = new Vector2(vp.x * 2 - 1, vp.y * 2 - 1); Vector3 R = cam.transform.right, U = cam.transform.up, mid = cp + cam.transform.forward * d;
            for (int i = 0; i < GHOSTS.Length; i++)
            {
                var g = GHOSTS[i]; int q = i * 4; float k = g.at > 0 ? 1 - g.at : 1, r = g.size * h * (g.kind == 1 ? 1.15f : 1f), a = seen * RLWeatherSky.Open * RLWeatherSky.Open * (g.at > 0 || g.kind == 1 ? tv : Mathf.Lerp(0.7f, 1f, tv));
                Vector3 c = mid + R * (s.x * k * w) + U * (s.y * k * h); v[q] = c - R * r - U * r; v[q + 1] = c + R * r - U * r; v[q + 2] = c + R * r + U * r; v[q + 3] = c - R * r + U * r;
                Color e = g.c * a; e.a = 1; col[q] = col[q + 1] = col[q + 2] = col[q + 3] = e;
            }
            sunMesh.vertices = v; sunMesh.colors = col; sunMesh.bounds = new Bounds(cp, Vector3.one * 20000f);
        }
    }
}
