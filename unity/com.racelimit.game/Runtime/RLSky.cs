using UnityEngine;
using System.Collections.Generic;

namespace RaceLimit
{
    // The sky over each circuit: a photograph of a real one (Resources/RL_Sky, made by scripts/unity/pbr/sky.py from Poly
    // Haven's CC0 skies), all the way round, clouds and all. The light follows it: the sun stands where it does in the
    // photo and has its strength and colour, the shade is lit by the sky's own blue or grey, cars and windows reflect its
    // clouds, and the far distance fades into the haze at its horizon. Nights have their own: cloud lit from beneath by the
    // town, a clear one over the desert, the last of the sunset.
    // It is one picture drawn behind everything, so it costs nothing worth measuring; every graphics setting has it.
    public static class RLSky
    {
        [System.Serializable] public class Sky { public string name; public bool night; public float range, sunU, sunHeight, sun, cloud; public float[] colour, haze; }
        [System.Serializable] class All { public Sky[] skies; }
        static Sky[] skies;

        // which sky a circuit has: what its weather is mostly like
        static readonly Dictionary<string, string> Day = new Dictionary<string, string>
        {
            { "catalunya", "clear" }, { "austin", "clear" }, { "sakhir", "clear" }, { "lusail", "clear" }, { "madring", "clear" },
            { "miami", "cumulus" }, { "monte-carlo", "cumulus" }, { "spielberg", "cumulus" }, { "melbourne", "cumulus" }, { "suzuka", "cumulus" }, { "singapore", "cumulus" },
            { "silverstone", "summer" }, { "montreal", "summer" }, { "hungaroring", "summer" }, { "kuala-lumpur", "summer" },
            { "monza", "wisps" }, { "baku", "wisps" }, { "mexico-city", "wisps" }, { "shanghai", "wisps" }, { "jeddah", "wisps" },
            { "spa-francorchamps", "heavy" }, { "interlagos", "heavy" }, { "zandvoort", "heavy" },
            { "las-vegas", "evening" }, { "yas-marina-circuit", "evening" },
        };
        static readonly Dictionary<string, string> Night = new Dictionary<string, string>
        {
            { "yas-marina-circuit", "dusk" }, { "singapore", "night_city" }, { "las-vegas", "night_city" }, { "jeddah", "night_city" }, { "monte-carlo", "night_city" },
            { "baku", "night_city" }, { "miami", "night_city" }, { "shanghai", "night_city" }, { "melbourne", "night_city" }, { "madring", "night_city" },
        };

        public static Sky For(string slug, bool night)
        {
            string want; if (night) { if (!Night.TryGetValue(slug, out want)) want = "night_clear"; } else if (!Day.TryGetValue(slug, out want)) want = "cumulus";
            if (skies == null) { var t = Resources.Load<TextAsset>("RL_Sky/skies"); var all = t != null ? JsonUtility.FromJson<All>(t.text) : null; skies = all != null && all.skies != null ? all.skies : new Sky[0]; }
            foreach (var s in skies) if (s.name == want) return s;
            return null;
        }

        static Color C(float[] v) { return v != null && v.Length > 2 ? new Color(v[0], v[1], v[2]) : Color.white; }
        // (the numbers are light, not screen colours: turned into what Unity's colour fields expect)
        static Color Screen(Color c) { return new Color(Mathf.LinearToGammaSpace(c.r), Mathf.LinearToGammaSpace(c.g), Mathf.LinearToGammaSpace(c.b)); }

        // Puts the circuit's sky up and lights the scene by it. False if this project can't (then the old plain sky stays).
        public static bool Apply(string slug, bool night, Light sun)
        {
            var s = For(slug, night); var sh = Shader.Find("Skybox/Panoramic"); if (s == null || sh == null) return false;
            var tex = Resources.Load<Texture2D>("RL_Sky/" + s.name); if (tex == null) return false;
            var m = new Material(sh) { name = "RL_Sky_" + s.name };
            m.SetTexture("_MainTex", tex); m.SetFloat("_Exposure", s.range); m.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            m.SetFloat("_Mapping", 1); m.SetFloat("_ImageType", 0); m.SetFloat("_Layout", 0);
            // turn the picture so that its sun is on the side the scene's sun shines from, and tilt that sun to the picture's height
            float side = 40f; if (sun != null) { Vector3 f = -sun.transform.forward; side = Mathf.Atan2(f.z, f.x) * Mathf.Rad2Deg; }
            m.SetFloat("_Rotation", Mathf.Repeat(side - (0.5f - s.sunU) * 360f, 360f));
            // (Ultra: the same photo with a layer of moving, three-dimensional cloud in front: RL_Shaders/RLSky.shader)
            if (RaceSettings.Graphics >= 3)
            {
                var own = Resources.Load<Shader>("RL_Shaders/RLSky");
                if (own != null && own.isSupported)
                {
                    float turn = m.GetFloat("_Rotation"); m = new Material(own) { name = "RL_Sky_" + s.name + "_clouds" }; m.SetTexture("_MainTex", tex); m.SetFloat("_Exposure", s.range); m.SetFloat("_Rotation", turn);
                    float hgt = Mathf.Max(s.sunHeight, 11f) * Mathf.Deg2Rad, sa = side * Mathf.Deg2Rad; Color c = C(s.colour), h = C(s.haze);
                    m.SetVector("_SunDir", new Vector4(Mathf.Cos(sa) * Mathf.Cos(hgt), Mathf.Sin(hgt), Mathf.Sin(sa) * Mathf.Cos(hgt), 0)); m.SetVector("_SunLight", new Vector4(c.r, c.g, c.b, 0) * s.sun); m.SetVector("_SkyLight", new Vector4(h.r, h.g, h.b, 0) * (night ? 0.8f : 1f)); m.SetFloat("_Cover", s.cloud);
                }
            }
            RenderSettings.skybox = m;
            foreach (var cam in Camera.allCameras) if (cam.CompareTag("MainCamera")) cam.clearFlags = CameraClearFlags.Skybox;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = Screen(C(s.haze)); RenderSettings.fogDensity = night ? 0.0009f : s.name == "heavy" ? 0.00065f : 0.00045f;
            if (!night)
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox; RenderSettings.ambientIntensity = 1f;
                if (sun != null)
                {
                    float up = Mathf.Max(s.sunHeight, 11f) * Mathf.Deg2Rad, a = side * Mathf.Deg2Rad;
                    sun.transform.rotation = Quaternion.LookRotation(-new Vector3(Mathf.Cos(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(a) * Mathf.Cos(up)));
                    sun.color = Screen(C(s.colour)); sun.intensity = s.sun; sun.shadows = LightShadows.Soft; sun.shadowStrength = s.name == "heavy" ? 0.8f : 0.96f;
                    sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.35f; RenderSettings.sun = sun;
                }
            }
            DynamicGI.UpdateEnvironment(); // (the light and the reflections, from the new sky)
            return true;
        }
    }
}
