using UnityEngine;
#if RL_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace RaceLimit
{
    // How a circuit looks in Unity, past what the web game's model carries:
    //  - the ground: high-detail textures (Resources/RL_HD, made by scripts/unity/hdtextures.py) on the tarmac, run-off,
    //    grass, gravel and terrain, mapped by real metres (the model's own mapping stretched them across the road), with
    //    surface relief, in URP's Lit material;
    //  - the air: a sky with a sun, distance haze, light from the sky;
    //  - the picture: filmic tone mapping, a little bloom on bright highlights, a soft vignette, anti-aliasing, and on
    //    High a reflection of the surroundings in the car's paint.
    // All of it follows Settings → Graphics: Low leaves the web game's look (fastest), Medium and High add the rest.
    public static class RLLook
    {
        static readonly string[] Sandy = { "zandvoort", "lusail", "sakhir", "jeddah" };

        struct Surf { public string tex; public float tile, smooth, bump; public Color tint; public Surf(string t, float ti, float s, float b, Color c) { tex = t; tile = ti; smooth = s; bump = b; tint = c; } }

        static bool For(string mat, bool sandy, out Surf s)
        {
            s = default(Surf);
            if (mat.StartsWith("rl_ground_track")) s = new Surf("asphalt", 4f, 0.32f, 0.9f, Color.white);
            else if (mat.StartsWith("rl_ground_apron")) s = new Surf("apron", 4f, 0.28f, 0.8f, Color.white);
            else if (mat.StartsWith("rl_ground_runoff")) s = new Surf("runoff", 4f, 0.3f, 0.7f, new Color(0.86f, 0.93f, 1.05f));
            else if (mat.StartsWith("rl_ground_escape")) s = new Surf("runoff", 4f, 0.3f, 0.7f, Color.white);
            else if (mat.StartsWith("rl_ground_grass")) s = sandy ? new Surf("sand", 6f, 0.08f, 0.9f, Color.white) : new Surf("grass", 5f, 0.06f, 1f, Color.white);
            else if (mat.StartsWith("rl_ground_terrain")) s = sandy ? new Surf("sand", 9f, 0.06f, 0.8f, new Color(0.97f, 0.95f, 0.92f)) : new Surf("terrain", 11f, 0.05f, 0.9f, Color.white);
            else if (mat.StartsWith("rl_ground_gravel")) s = new Surf("gravel", 2.5f, 0.12f, 1.2f, sandy ? new Color(1.05f, 0.97f, 0.85f) : Color.white);
            else if (mat.StartsWith("rl_concrete")) s = new Surf("concrete", 3f, 0.2f, 0.6f, Color.white);
            else return false;
            return true;
        }

        // The circuit's ground in the high-detail look. Each piece's mesh gets its own copy with texture coordinates
        // from where it lies (x, z in metres ÷ the tile size), so the texture keeps its real size on every strip.
        // The material keeps its name: TrackInfo knows each surface (and makes it solid) by that name.
        public static int UpgradeGround(Transform model, string slug, bool night)
        {
            if (model == null || RaceSettings.Graphics == 0) return 0;
            var lit = Shader.Find("Universal Render Pipeline/Lit"); if (lit == null) return 0;
            bool sandy = System.Array.IndexOf(Sandy, slug) >= 0;
            var made = new System.Collections.Generic.Dictionary<string, Material>();
            int n = 0;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || r.sharedMaterial == null) continue;
                string mn = r.sharedMaterial.name.Replace(" (Instance)", ""); Surf s;
                if (!For(mn, sandy, out s)) continue;
                if (night && !mn.StartsWith("rl_concrete")) continue; // (at night the ground keeps the floodlights' pools of light, painted into the model)
                var src = mf.sharedMesh; if (!src.isReadable) continue;
                Material m;
                if (!made.TryGetValue(mn, out m))
                {
                    var a = Resources.Load<Texture2D>("RL_HD/" + s.tex + "_a"); var nm = Resources.Load<Texture2D>("RL_HD/" + s.tex + "_n");
                    if (a == null) continue;
                    m = new Material(lit) { name = mn };
                    m.SetTexture("_BaseMap", a); m.SetColor("_BaseColor", s.tint);
                    if (nm != null) { m.SetTexture("_BumpMap", nm); m.SetFloat("_BumpScale", s.bump); m.EnableKeyword("_NORMALMAP"); }
                    m.SetFloat("_Smoothness", s.smooth); m.SetFloat("_Metallic", 0f);
                    made[mn] = m;
                }
                var mesh = Object.Instantiate(src); mesh.name = src.name + " (HD)";
                var v = mesh.vertices; var uv = new Vector2[v.Length]; var tf = r.transform; float k = 1f / s.tile;
                for (int i = 0; i < v.Length; i++) { Vector3 w = tf.TransformPoint(v[i]); uv[i] = new Vector2(w.x * k, w.z * k); }
                mesh.uv = uv; mesh.RecalculateTangents();
                mf.sharedMesh = mesh;
                var mc = r.GetComponent<MeshCollider>(); if (mc != null) mc.sharedMesh = mesh;
                var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.Replace(" (Instance)", "") == mn) mats[i] = m;
                r.sharedMaterials = mats;
                n++;
            }
            return n;
        }

        // the sky, haze and light (day only: RLDayNight makes the night)
        public static void Atmosphere(bool night)
        {
            if (night || RaceSettings.Graphics == 0) return;
            var sky = Shader.Find("Skybox/Procedural");
            if (sky != null)
            {
                var m = new Material(sky) { name = "RL_Sky" };
                m.SetFloat("_SunSize", 0.035f); m.SetFloat("_SunSizeConvergence", 6f); m.SetFloat("_AtmosphereThickness", 0.95f);
                m.SetColor("_SkyTint", new Color(0.52f, 0.6f, 0.72f)); m.SetColor("_GroundColor", new Color(0.36f, 0.38f, 0.36f)); m.SetFloat("_Exposure", 1.2f);
                RenderSettings.skybox = m;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox; RenderSettings.ambientIntensity = 1.05f;
                DynamicGI.UpdateEnvironment();
            }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.00055f;
            RenderSettings.fogColor = new Color(0.70f, 0.77f, 0.86f);
            var sun = RenderSettings.sun; if (sun == null) { var go = GameObject.Find("Sun"); if (go != null) sun = go.GetComponent<Light>(); }
            if (sun != null)
            {
                sun.color = new Color(1f, 0.955f, 0.89f); sun.intensity = 1.35f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.82f;
                sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.35f;
                RenderSettings.sun = sun;
            }
        }

        // the picture: tone mapping and the rest, on the camera that draws the game
        public static void Picture(Camera cam)
        {
            if (cam == null) return;
            int g = Mathf.Clamp(RaceSettings.Graphics, 0, 2);
#if RL_URP
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = g > 0;
                data.antialiasing = g == 0 ? AntialiasingMode.None : g == 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
            }
            var go = GameObject.Find("RL_Look"); Volume vol = go != null ? go.GetComponent<Volume>() : null;
            if (go == null) { go = new GameObject("RL_Look"); vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10; }
            if (g == 0) { vol.enabled = false; return; }
            vol.enabled = true;
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); p.name = "RL_Look";
            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var ca = p.Add<ColorAdjustments>(true); ca.postExposure.Override(0.25f); ca.contrast.Override(12f); ca.saturation.Override(6f);
            var bl = p.Add<Bloom>(true); bl.threshold.Override(1.05f); bl.intensity.Override(g == 2 ? 0.35f : 0.22f); bl.scatter.Override(0.6f);
            var vg = p.Add<Vignette>(true); vg.intensity.Override(0.2f); vg.smoothness.Override(0.45f);
            if (g == 2 && RaceSettings.MotionBlur) { var mb = p.Add<MotionBlur>(true); mb.intensity.Override(0.18f); mb.quality.Override(MotionBlurQuality.Low); }
            vol.sharedProfile = p;
#endif
            // (High: the surroundings reflected in the paint, updated a face at a time as the car moves)
            var probeGo = GameObject.Find("RL_Reflections");
            if (g == 2 && probeGo == null)
            {
                probeGo = new GameObject("RL_Reflections"); var pr = probeGo.AddComponent<ReflectionProbe>();
                pr.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime; pr.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.EveryFrame;
                pr.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces; pr.resolution = 128; pr.size = new Vector3(400, 200, 400);
                pr.farClipPlane = 600; pr.importance = 1; pr.boxProjection = false;
                probeGo.AddComponent<RLFollow>().target = cam.transform;
            }
            else if (g < 2 && probeGo != null) Object.Destroy(probeGo);
        }

        // The car's paint: glossy, like a lacquered body (the model's own materials are matte).
        public static void Gloss(Transform car)
        {
            if (car == null || RaceSettings.Graphics == 0) return;
            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.materials)
                {
                    if (m == null) continue; string n = m.name;
                    bool paint = n.StartsWith("rl_paint") || n.StartsWith("rl_livery") || n.StartsWith("rl_accent");
                    if (!paint) continue;
                    if (m.HasProperty("roughnessFactor")) m.SetFloat("roughnessFactor", 0.16f);
                    if (m.HasProperty("metallicFactor")) m.SetFloat("metallicFactor", 0.2f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.84f);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.2f);
                }
        }
    }

    // keeps an object over another (the reflection probe over the camera)
    public class RLFollow : MonoBehaviour
    {
        public Transform target; public float height = 2f;
        void LateUpdate() { if (target != null) transform.position = target.position + Vector3.up * height; }
    }
}
