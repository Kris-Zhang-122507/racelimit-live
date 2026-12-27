using UnityEngine;

namespace RaceLimit
{
    // The team's garage round the car in the menus, built when the menu opens from a list of boxes (Resources/RL_Garage.txt):
    // dark walls with thin lights between the panels, the team's paint along the top, tool cabinets, timing screens, tyres, and
    // lights on a frame overhead. (About 500 small parts, sharing a couple of dozen materials so they're drawn in a few batches.)
    public static class RLStudio
    {
        static Color Col(string s) { int v = System.Convert.ToInt32(s, 16); return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f); }
        static float F(string s) { return float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }

        public static void Build(Camera cam)
        {
            var dark = new Color(0.03f, 0.034f, 0.04f); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = dark; RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.4f, 0.43f, 0.48f); RenderSettings.ambientEquatorColor = new Color(0.27f, 0.285f, 0.31f); RenderSettings.ambientGroundColor = new Color(0.14f, 0.145f, 0.15f);
            var floor = GameObject.Find("Studio floor"); var fr = floor != null ? floor.GetComponent<Renderer>() : null; var src = fr != null ? fr.sharedMaterial : null; if (src == null) return;
            if (fr != null) { Paint_(fr.material, new Color(0.115f, 0.122f, 0.135f), 0.86f, 0); }
            var text = Resources.Load<TextAsset>("RL_Garage"); if (text == null) return;
            var root = new GameObject("Garage").transform; var mats = new System.Collections.Generic.Dictionary<string, Material>(); own.Clear();
            foreach (var line in text.text.Split('\n'))
            {
                var q = line.Trim().Split(' '); if (q.Length < 7 || q[0].StartsWith("#")) continue; bool tyre = q[0] == "tyre"; int o = tyre ? 1 : 0;
                var g = GameObject.CreatePrimitive(tyre ? PrimitiveType.Cylinder : PrimitiveType.Cube); Object.Destroy(g.GetComponent<Collider>()); g.layer = floor.layer; g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(F(q[o]), F(q[o + 1]), F(q[o + 2]));
                g.transform.localScale = tyre ? new Vector3(F(q[4]) * 2, F(q[5]) / 2, F(q[4]) * 2) : new Vector3(F(q[3]), F(q[4]), F(q[5])); // (a cylinder is 2 high)
                string c = q[6]; float shine = tyre ? 0.25f : F(q[7]), glow = tyre ? 0 : F(q[8]); string key = c + shine + glow; Material m;
                if (!mats.TryGetValue(key, out m)) { m = new Material(src) { name = "RL garage " + c }; int t = c == "paint" ? 0 : c == "trim" ? 1 : c == "stripe" ? 2 : -1; Paint_(m, t >= 0 ? Color.white : Col(c), shine, glow); mats[key] = m; if (t >= 0) own.Add(new Own { m = m, t = t }); }
                var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = glow > 0 || F(q[tyre ? 2 : 1]) > 2.5f || !tyre && F(q[4]) < 0.03f ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }
            StaticBatchingUtility.Combine(root.gameObject); Paint(GameData.Team(RaceSettings.Team));
        }
        class Own { public Material m; public int t; }
        static readonly System.Collections.Generic.List<Own> own = new System.Collections.Generic.List<Own>();
        // the parts in the team's colours
        public static void Paint(TeamInfo t) { if (t == null) return; foreach (var o in own) if (o.m != null) Tint(o.m, o.t == 0 ? t.body : o.t == 1 ? t.accent : t.stripe); }
        static void Tint(Material m, Color c) { foreach (var n in new[] { "_BaseColor", "_Color" }) if (m.HasProperty(n)) m.SetColor(n, c); }
        static void Paint_(Material m, Color c, float shine, float glow)
        {
            Tint(m, c); foreach (var n in new[] { "_Smoothness", "_Glossiness" }) if (m.HasProperty(n)) m.SetFloat(n, shine);
            if (glow > 0 && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", c * glow); }
        }
    }
}
