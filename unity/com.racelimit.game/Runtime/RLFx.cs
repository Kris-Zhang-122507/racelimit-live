using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // Tyre smoke, dust and stones off the road, sparks from the floor and the barriers, and bits of broken car (RLPuffs moves and
    // draws them; this says where they come from). Settings > Graphics: Particles off, some or all.
    [DefaultExecutionOrder(210)]
    public class RLFx : MonoBehaviour
    {
        static RLFx me; RLPuffs puffs; Mesh mesh; Material mat; Camera cam; RaceSession session; Vector3 camAt, camV, toSun = Vector3.up; Color sun, day, ground; bool sandy, night; Light light_; float lookAt;
        struct Last { public Vector3 at; public float t; } readonly Dictionary<int, Last> tyres = new Dictionary<int, Last>(); readonly Dictionary<AiCar, float> crashed = new Dictionary<AiCar, float>();
        static readonly int[] Most = { 0, 700, 1700 }, MostWet = { 0, 1100, 2800 };

        public static void Build(RaceSession s, TrackInfo track, bool sandy, bool night)
        {
            me = null; int lv = Mathf.Clamp(RaceSettings.Particles, 0, 2); var sh = Resources.Load<Shader>("RL_Fx/RL_Puff"); if (lv == 0 || sh == null || !sh.isSupported) return;
            var go = new GameObject("RL_Fx"); if (track.model != null) go.layer = track.model.gameObject.layer; var f = go.AddComponent<RLFx>(); f.session = s; f.sandy = sandy; f.night = night; f.puffs = new RLPuffs((RaceSettings.Weather == RLWeather.DRY ? Most : MostWet)[lv]); f.ground = sandy ? RLPuffs.Sand : RLPuffs.Earth;
            const int S = 256; var px = RLPuffs.Picture(S); var c = new Color32[px.Length]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(px[i], px[i], px[i], px[i]);
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { name = "RL_Puffs", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; tex.SetPixels32(c); tex.Apply(true);
            f.mat = new Material(sh) { name = "RL_Puff" }; f.mat.SetTexture("_MainTex", tex);
            f.mesh = new Mesh { name = "RL_Puffs" }; f.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = f.mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = f.mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false;
            f.puffs.wind = new Vector3(0.9f, 0, 0.5f); f.Light(); me = f;
        }
        // (what lights it: the sun, or the lamps round a night race, and the sky)
        void Light()
        {
            light_ = RenderSettings.sun; if (light_ != null && !night) { Color c = light_.color.linear * light_.intensity; sun = c * 0.8f; toSun = -light_.transform.forward; Color h = RenderSettings.fogColor.linear; day = new Color(h.r * 0.5f + 0.05f, h.g * 0.5f + 0.05f, h.b * 0.5f + 0.05f); }
            else { sun = new Color(0.62f, 0.64f, 0.68f); toSun = Vector3.up; day = new Color(0.16f, 0.17f, 0.19f); }
        }
        static Color Lin(Color c) { return c.linear; }
        bool Near(Vector3 p, float d) { return (p - camAt).sqrMagnitude < d * d; }

        // A tyre of some car this moment (the same call that lays the tyre marks): slide 0 none, 1 locked
        public static void Tyre(int key, Vector3 at, float slide, SurfaceKind on)
        {
            if (me == null) return; Last l; float now = Time.time; bool had = me.tyres.TryGetValue(key, out l); me.tyres[key] = new Last { at = at, t = now }; float dt = now - l.t;
            if (!had || dt > 0.2f || dt < 1e-4f || !me.Near(at, 260f)) return; Vector3 v = (at - l.at) / dt; float u = v.magnitude; if (u > 130f) return;
            if (RLSurface.OffTrack(on)) { if (u > 5f) me.puffs.Dust(key, l.at, at, v, on, me.sandy, Mathf.Clamp01(slide), Lin(on == SurfaceKind.Gravel && !me.sandy ? RLPuffs.Gravel : me.ground)); }
            else if (slide > 0.12f) me.puffs.Smoke(key, l.at, at, v, Mathf.Clamp01(slide) * (on == SurfaceKind.Kerb || on == SurfaceKind.Line ? 0.7f : 1f));
        }
        // The floor touching the road: how hard, 0 to 1
        public static void Floor(Vector3 at, Vector3 vel, float hard, float ground)
        {
            if (me == null || !me.Near(at, 200f)) return; float wave = Mathf.PerlinNoise(Time.time * 7f, at.x * 0.01f); if (wave < 0.45f) return; // (it comes in bursts)
            int k = Mathf.FloorToInt(hard * 700f * Time.fixedDeltaTime * (wave - 0.35f) * 2f + Random.value); if (k > 0) me.puffs.Sparks(at, vel, Vector3.zero, 0.22f, k, ground);
        }
        // The car against something: where, which way it points, how hard (m/s), and how fast it scrapes along
        public static void Hit(Vector3 at, Vector3 normal, Vector3 vel, float hard, bool metal, Color a, Color b, float ground)
        {
            if (me == null || !me.Near(at, 260f)) return; Vector3 along = vel - normal * Vector3.Dot(vel, normal); float scrape = along.magnitude;
            if (hard > 4.5f) me.puffs.Shards(at, along, normal, hard, Lin(a), Lin(b), ground);
            if (metal && scrape > 8f) { int k = Mathf.Min(hard > 2f ? 80 : 9, Mathf.FloorToInt(scrape * (hard > 2f ? 1.4f : 0.12f) + Random.value)); if (k > 0) me.puffs.Sparks(at, along, normal, 0.08f, k, ground); }
        }

        // water off a marshal's broom
        public static void Splash(Vector3 at, Vector3 along, Vector3 right, float wide, float hard, float ground) { if (me != null && me.Near(at, 60f) && Random.value < Time.deltaTime * 34f) me.puffs.Splash(at, along, right, wide, hard, ground); }

        // the spray behind a car, where the road is wet
        void Wet(int key, Transform car, Vector3 vel, float water, float fdt, float deep = 0) { if (water > 0.04f && Near(car.position, 230f)) puffs.Spray(5000000 + key, car.position - car.forward * 1.9f, -car.forward, car.right, vel, water, fdt, deep); }

        void FixedUpdate()
        {
            var wx = session != null ? session.weather : null; if (wx != null && wx.on)
            {
                float fdt = Time.fixedDeltaTime; var pl = session.car; puffs.wind = new Vector3(wx.wind.x, 0, wx.wind.y) * 0.35f; if (pl != null && pl.body != null && pl.wheelsDown > 1) Wet(0, pl.transform, pl.body.linearVelocity, pl.water, fdt, pl.standing); int n = 1; var g = session.race != null ? session.race.logic : null;
                foreach (var ai in AiCar.All) { n++; var c = ai != null ? ai.rc : null; if (c != null && c.v > 9f) Wet(n, ai.transform, ai.transform.forward * c.v, g != null ? g.WaterUnder(c) : 0, fdt); }
            }
            // the others: sparks on the fast bits, and bits off the ones that crash
            foreach (var ai in AiCar.All)
            {
                var c = ai != null ? ai.rc : null; if (c == null || c.isSafetyCar || c.inPit || !Near(ai.transform.position, 220f)) continue; Vector3 f = ai.transform.forward, p = ai.transform.position;
                if (c.v > 66f && !c.retired) { float bump = Mathf.PerlinNoise(c.s * 0.021f, 3.3f); if (bump > 0.6f) Floor(p - f * 0.9f + Vector3.up * 0.03f, f * c.v, Mathf.Clamp01((c.v - 62f) / 25f) * (bump - 0.5f) * 3f, p.y); }
                float was; crashed.TryGetValue(ai, out was);
                if (c.trouble == 3) { if (was == 0) { crashed[ai] = Time.time; TeamInfo t; Color a = ai.colour; Hit(p + f * 2.3f + Vector3.up * 0.3f, -f, f * Mathf.Max(6f, c.v), 17f, true, a, Color.white * 0.85f, p.y); } } else if (was != 0) crashed.Remove(ai);
            }
        }

        void LateUpdate()
        {
            if (cam == null || !cam.isActiveAndEnabled) { cam = Camera.main; if (cam == null) return; camAt = cam.transform.position; }
            float dt = Time.deltaTime; Transform t = cam.transform; Vector3 at = t.position; if (dt > 1e-5f) { Vector3 v = (at - camAt) / dt; if (v.sqrMagnitude > 140f * 140f) v = Vector3.zero; camV = Vector3.Lerp(camV, v, 0.5f); } camAt = at;
            if (Time.unscaledTime > lookAt) { lookAt = Time.unscaledTime + (RLWeatherSky.Current != null ? 0.5f : 5f); Light(); }
            puffs.Step(Mathf.Min(dt, 0.05f)); var r = GetComponent<MeshRenderer>(); if (puffs.n == 0) { r.enabled = false; return; }
            puffs.Draw(at, t.right, t.up, t.forward, camV, toSun, sun, day); int n = puffs.quads; r.enabled = n > 0; if (n == 0) return; mesh.Clear();
            mesh.SetVertices(puffs.v, 0, n * 4); mesh.SetUVs(0, puffs.uv, 0, n * 4); mesh.SetColors(puffs.col, 0, n * 4); mesh.SetTriangles(puffs.tri, 0, n * 6, 0, false); mesh.bounds = new Bounds(at, Vector3.one * 2000f);
        }
        void OnDestroy() { if (me == this) me = null; if (mat != null) { Destroy(mat.GetTexture("_MainTex")); Destroy(mat); } if (mesh != null) Destroy(mesh); }
    }
}
