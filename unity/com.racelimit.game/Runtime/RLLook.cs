using UnityEngine;
#if RL_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace RaceLimit
{
    // How a circuit looks in Unity, past what the web game's model carries:
    //  - the ground: photo-scanned textures (Resources/RL_HD, made by scripts/unity/pbr/ground.py) on the tarmac, run-off,
    //    grass, gravel and terrain, mapped by real metres (the model's own mapping stretched them across the road), with
    //    surface relief, in URP's Lit material;
    //  - the air: a sky with a sun, distance haze, light from the sky;
    //  - the picture: filmic tone mapping, a little bloom on bright highlights, a soft vignette, anti-aliasing, and on
    //    High a reflection of the surroundings in the car's paint.
    // All of it follows Settings → Graphics: Low leaves the web game's look (fastest), Medium and High add the rest.
    public static class RLLook
    {
        static readonly string[] Sandy = { "lusail", "sakhir", "jeddah" };
        public static bool IsSandy(string slug) { return System.Array.IndexOf(Sandy, slug) >= 0; }

        // a surface: its pictures, how many metres the large one and the close-up cover, how strong the close-up and its relief are, how shiny
        struct Surf { public string tex, det; public float tile, close, strong, bump, smooth; public Color tint; public bool own, wall; public float metal; public Surf(string t, string d, float ti, float cl, float st, float b, float sm, Color c) { tex = t; det = d; tile = ti; close = cl; strong = st; bump = b; smooth = sm; tint = c; own = wall = false; metal = 0; } }

        static bool For(string mat, bool sandy, out Surf s)
        {
            s = default(Surf); Color w = Color.white;
            if (mat.StartsWith("rl_ground_track")) s = new Surf("asphalt", "asphalt", 28f, 2.4f, 0.9f, 0.8f, 0.3f, w);
            else if (mat.StartsWith("rl_ground_apron")) s = new Surf("apron", "apron", 26f, 2.6f, 0.8f, 0.7f, 0.26f, w);
            else if (mat.StartsWith("rl_ground_runoff")) s = new Surf("runoff", "apron", 26f, 2.6f, 0.8f, 0.6f, 0.28f, new Color(0.98f, 0.99f, 1.01f));
            else if (mat.StartsWith("rl_ground_street_road")) s = new Surf("asphalt", "asphalt", 28f, 2.4f, 0.9f, 0.8f, 0.3f, w); // (open tarmac that's one with the road: Monaco's chicane)
            else if (mat.StartsWith("rl_ground_escape") || mat.StartsWith("rl_ground_street")) s = new Surf("runoff", "apron", 26f, 2.6f, 0.8f, 0.6f, 0.28f, w);
            else if (mat.StartsWith("rl_ground_grass_dune")) s = new Surf("grass", "grass", 34f, 1.7f, 0.9f, 0.9f, 0.05f, new Color(1.2f, 1.09f, 1.06f)); // (dune grass: dry and pale)
            else if (mat.StartsWith("rl_ground_terrain_dune")) s = new Surf("terrain", "terrain", 64f, 2.4f, 0.9f, 0.9f, 0.05f, new Color(1.16f, 1.08f, 0.98f));
            else if (mat.StartsWith("rl_ground_terrain_sand")) s = new Surf("sand", "sand", 40f, 2.6f, 0.9f, 0.9f, 0.06f, new Color(1.04f, 1.0f, 0.94f)); // (bare sand on the dunes)
            else if (mat.StartsWith("rl_ground_grass")) s = sandy ? new Surf("sand", "sand", 40f, 2.2f, 1f, 0.9f, 0.08f, w) : new Surf("grass", "grass", 34f, 1.7f, 0.9f, 0.9f, 0.06f, w);
            else if (mat.StartsWith("rl_ground_terrain_paved")) s = new Surf("paving", "paving", 24f, 4f, 0.8f, 0.7f, 0.16f, w);
            else if (mat.StartsWith("rl_ground_terrain")) s = sandy ? new Surf("sand", "sand", 40f, 2.6f, 0.9f, 0.8f, 0.06f, new Color(0.97f, 0.95f, 0.92f)) : new Surf("terrain", "terrain", 64f, 2.4f, 0.8f, 0.8f, 0.05f, w);
            else if (mat.StartsWith("rl_ground_line_tint")) { s = new Surf("concrete", "apron", 14f, 2.6f, 0.9f, 0.6f, 0.22f, w); s.own = true; } // (painted run-off: the stones show through)
            else if (mat.StartsWith("rl_ground_gravel")) s = new Surf("gravel", "gravel", 20f, 1.5f, 1f, 1.2f, 0.12f, sandy ? new Color(1.05f, 0.97f, 0.85f) : w);
            else if (mat.StartsWith("rl_concrete")) { s = new Surf("concrete", "concrete", 12f, 3f, 0.9f, 0.6f, 0.2f, w); s.wall = true; }
            // the rest of the place's plain parts: the model gives each its colour (own), these its make
            else if (mat.StartsWith("rl_conc_")) { s = new Surf("concrete", "concrete", 9f, 3f, 0.9f, 0.7f, 0.2f, w); s.wall = true; s.own = true; }
            else if (mat.StartsWith("rl_panel")) { s = new Surf("panel", "panel", 6f, 3f, 0.4f, 0.3f, 0.62f, w); s.wall = true; s.own = true; }
            else if (mat.StartsWith("rl_steel") || mat.StartsWith("rl_armco")) { s = new Surf("steel", "steel", 5f, 1.2f, 0.8f, 0.5f, 0.62f, w); s.wall = true; s.own = true; s.metal = 0.75f; }
            // the landmarks (public/race/landmarks.js): painted metal, and glass
            else if (mat.StartsWith("rl_coat_")) { s = new Surf("steel", "steel", 5f, 1.2f, 0.25f, 0.2f, 0.5f, w); s.wall = true; s.own = true; }
            else if (mat.StartsWith("rl_glaze_")) { s = new Surf("panel", "panel", 9f, 3f, 0.05f, 0.05f, 0.93f, w); s.wall = true; s.own = true; }
            else if (mat.StartsWith("rl_mirror_")) { s = new Surf("panel", "panel", 9f, 3f, 0.05f, 0.02f, 0.95f, w); s.wall = true; s.own = true; s.metal = 0.85f; } // (dark glass that shows the sky)
            // the teams' buildings in the paddock (public/race/teamhouses.js): timber boards and slats, carbon fibre
            else if (mat.StartsWith("rl_wood_")) { s = new Surf("timber", "timber", 4.8f, 2.4f, 0.6f, 0.8f, 0.22f, w); s.wall = true; }
            else if (mat.StartsWith("rl_beam_")) { s = new Surf("beam", "beam", 4.8f, 2.4f, 0.5f, 0.6f, 0.25f, w); s.wall = true; } // (the same timber, standing)
            else if (mat.StartsWith("rl_board_")) { s = new Surf("boards", "boards", 4.8f, 2.4f, 0.6f, 0.9f, 0.15f, w); s.wall = true; } // (boards gone silver grey)
            else if (mat.StartsWith("rl_slat_")) { s = new Surf("slats", "slats", 2.4f, 2.4f, 0.5f, 1f, 0.2f, w); s.wall = true; }
            else if (mat.StartsWith("rl_weave_")) { s = new Surf("weave", "weave", 0.6f, 0.6f, 0.1f, 0.35f, 0.82f, new Color(0.42f, 0.42f, 0.43f)); s.wall = true; }
            else return false;
            return true;
        }

        // The circuit's ground in the high-detail look: photo-scanned materials (scripts/unity/pbr/ground.py) in two layers, 20
        // to 60 m of the surface that never visibly repeats, and a close-up a couple of metres across multiplied over it, with
        // its relief. Each piece's mesh gets its own copy with texture coordinates
        // from where it lies (x, z in metres ÷ the tile size), so the texture keeps its real size on every strip.
        // The material keeps its name: TrackInfo knows each surface (and makes it solid) by that name.
        public static int UpgradeGround(Transform model, string slug, bool night)
        {
            if (model == null || RaceSettings.Graphics == 0) return 0;
            var lit = Shader.Find("Universal Render Pipeline/Lit"); if (lit == null) return 0;
            bool sandy = System.Array.IndexOf(Sandy, slug) >= 0;
            var made = new System.Collections.Generic.Dictionary<string, Material>();
            int n = 0, relief = 0;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || r.sharedMaterial == null) continue;
                string mn = r.sharedMaterial.name.Replace(" (Instance)", ""); Surf s;
                if (mn.StartsWith("rl_crowd")) { Crowd(r); continue; }
                if (!For(mn, sandy, out s)) continue;
                var src = mf.sharedMesh; if (!src.isReadable) continue;
                // (at night the ground keeps the floodlights' pools of light, painted into the model: the model's own material, with
                // the new picture in it, closer in as it has no second layer)
                bool lamps = night && mn.StartsWith("rl_ground"); if (lamps && s.own) continue; if (lamps) s.tile = Mathf.Min(s.tile, 9f);
                Material m;
                // (two-sided only where the model says so: a roof that was given two faces, drawn from both sides, flickers)
                bool both = r.sharedMaterial.doubleSidedGI; string id = both ? mn + "|2" : mn;
                if (!made.TryGetValue(id, out m))
                {
                    var a = Resources.Load<Texture2D>("RL_HD/" + s.tex + "_a"); if (a == null) continue;
                    if (lamps) { m = new Material(r.sharedMaterial) { name = mn }; Put(m, a, "baseColorTexture", "_BaseMap"); float lift = s.tex == "asphalt" ? 1.2f : s.tex == "paving" ? 0.7f : 1f; foreach (var p in new[] { "baseColorFactor", "_BaseColor" }) if (lift != 1f && m.HasProperty(p)) { Color bc = m.GetColor(p) * lift; bc.a = 1; m.SetColor(p, bc); break; } } // (as bright under the lamps as the picture it replaces)
                    else
                    {
                        m = new Material(lit) { name = mn }; m.SetTexture("_BaseMap", a); m.SetColor("_BaseColor", s.own ? Own(r.sharedMaterial, s.tex) : s.tint); if (both && s.wall) { m.SetFloat("_Cull", 0); m.doubleSidedGI = true; }
                        var d = Resources.Load<Texture2D>("RL_HD/" + s.det + "_d"); var dn = Resources.Load<Texture2D>("RL_HD/" + s.det + "_dn");
                        if (d != null && dn != null)
                        {
                            Vector2 k2 = Vector2.one * (s.tile / s.close); m.SetTexture("_DetailAlbedoMap", d); m.SetTexture("_DetailNormalMap", dn); m.SetTextureScale("_DetailAlbedoMap", k2); m.SetTextureScale("_DetailNormalMap", k2);
                            m.SetFloat("_DetailAlbedoMapScale", s.strong); m.SetFloat("_DetailNormalMapScale", s.bump); m.EnableKeyword(s.strong == 1f ? "_DETAIL_MULX2" : "_DETAIL_SCALED"); m.EnableKeyword("_NORMALMAP");
                        }
                        m.SetFloat("_Smoothness", s.smooth); m.SetFloat("_Metallic", s.metal);
                        // (how smooth from place to place: worn, sealed and cracked asphalt catch a low sun differently)
                        var sm = s.metal > 0 ? null : Resources.Load<Texture2D>("RL_HD/" + s.tex + "_s"); if (sm != null) { m.SetTexture("_MetallicGlossMap", sm); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
                    }
                    made[id] = m;
                }
                var mesh = Object.Instantiate(src); mesh.name = src.name + " (HD)";
                var v = mesh.vertices; var uv = new Vector2[v.Length]; var tf = r.transform; float k = 1f / s.tile;
                // (walls get theirs from the way they face: laid on from above, a texture smears down them)
                var nrm = s.wall ? src.normals : null; bool wall = nrm != null && nrm.Length == v.Length;
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 w = tf.TransformPoint(v[i]); uv[i] = new Vector2(w.x * k, w.z * k); if (!wall) continue;
                    Vector3 q = tf.TransformDirection(nrm[i]); float ax = Mathf.Abs(q.x), ay = Mathf.Abs(q.y), az = Mathf.Abs(q.z);
                    if (ay < Mathf.Max(ax, az)) uv[i] = new Vector2((ax > az ? w.z : w.x) * k, w.y * k);
                }
                mesh.uv = uv; mesh.RecalculateTangents();
                mf.sharedMesh = mesh;
                var mc = r.GetComponent<MeshCollider>(); if (mc != null) mc.sharedMesh = mesh;
                // (Ultra: the gravel's bumps are really there; the car still drives on the flat one)
                if (RaceSettings.Graphics >= 3 && mn.StartsWith("rl_ground_gravel")) { var rough = RLRelief.Gravel(mesh, tf, ref relief); if (rough != null) mf.sharedMesh = rough; }
                var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.Replace(" (Instance)", "") == mn) mats[i] = m;
                r.sharedMaterials = mats;
                n++;
            }
            return n;
        }

        // the model's own colour for a part, laid over the picture (evened out: how light the picture is on average)
        static Color Own(Material was, string tex)
        {
            Color c = Color.white; foreach (var p in new[] { "baseColorFactor", "_BaseColor", "_Color" }) if (was.HasProperty(p)) { c = was.GetColor(p); break; }
            if (tex == "panel" && c.r > 0.98f && c.g > 0.98f) c = new Color(0.79f, 0.8f, 0.81f); // (its grey was in the picture this one replaces)
            float k = tex == "concrete" ? 1.52f : 1.13f; return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        // The sea, harbours and pools: smooth, dark, reflecting the sky, with small waves going two ways over each other (RLWater).
        public static int Water(Transform model, bool night)
        {
            if (model == null || RaceSettings.Graphics == 0) return 0;
            var lit = Shader.Find("Universal Render Pipeline/Lit"); var waves = Resources.Load<Texture2D>("RL_HD/water_n"); if (lit == null || waves == null) return 0;
            int n = 0; Material sea = null, pool = null;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial == null) continue; string mn = r.sharedMaterial.name; bool p = mn.StartsWith("rl_pool"); if (!p && !mn.StartsWith("rl_water")) continue;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                Material m = p ? pool : sea;
                if (m == null)
                {
                    m = new Material(lit) { name = p ? "rl_pool" : "rl_water" }; m.SetColor("_BaseColor", p ? new Color(0.28f, 0.72f, 0.82f) : night ? new Color(0.06f, 0.10f, 0.13f) : new Color(0.09f, 0.21f, 0.25f));
                    m.SetTexture("_BumpMap", waves); m.SetFloat("_BumpScale", p ? 0.1f : 0.2f); m.SetTexture("_DetailNormalMap", waves); m.SetFloat("_DetailNormalMapScale", p ? 0.08f : 0.24f); m.SetTextureScale("_DetailAlbedoMap", Vector2.one * 6.3f); m.SetTextureScale("_DetailNormalMap", Vector2.one * 6.3f);
                    m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_DETAIL_MULX2"); m.SetFloat("_Smoothness", 0.94f); m.SetFloat("_Metallic", 0f); if (p) pool = m; else sea = m;
                    r.gameObject.AddComponent<RLWater>().water = m;
                }
                var mesh = Object.Instantiate(mf.sharedMesh); var v = mesh.vertices; var uv = new Vector2[v.Length]; var tf = r.transform; for (int i = 0; i < v.Length; i++) { Vector3 w = tf.TransformPoint(v[i]); uv[i] = new Vector2(w.x / 90f, w.z / 90f); }
                mesh.uv = uv; mesh.RecalculateTangents(); mf.sharedMesh = mesh; r.sharedMaterial = m; n++;
            }
            return n;
        }

        static void Put(Material m, Texture t, params string[] props) { foreach (var p in props) if (m.HasProperty(p)) { m.SetTexture(p, t); return; } }
        static void Put(Material m, float v, params string[] props) { foreach (var p in props) if (m.HasProperty(p)) { m.SetFloat(p, v); return; } }

        // The towns: detailed fronts for the buildings (rl_facade_<style><version>: scripts/unity/pbr/facades.py), their roofs,
        // and the kerbs' paint. The model's own materials with better pictures in them, so each building keeps its tint.
        // the landmarks' lights (rl_glow_<colour>_<strength>): lit at night, plain pale lamps by day
        static Material Glow(string mn, bool night)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit"); if (lit == null) return null; var p = mn.Split('_'); Color c; string k = p.Length > 2 ? p[2] : "white"; float s; if (p.Length < 4 || !float.TryParse(p[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out s)) s = 14f;
            c = k == "warm" ? new Color(1f, 0.85f, 0.63f) : k == "cool" ? new Color(0.81f, 0.89f, 1f) : k == "amber" ? new Color(1f, 0.60f, 0.24f) : k == "blue" ? new Color(0.24f, 0.49f, 1f) : k == "red" ? new Color(1f, 0.23f, 0.19f) : k == "green" ? new Color(0.22f, 0.88f, 0.54f) : k == "violet" ? new Color(0.64f, 0.36f, 1f) : Color.white;
            var m = new Material(lit) { name = mn }; m.SetColor("_BaseColor", night ? new Color(0.13f, 0.13f, 0.13f) : Color.Lerp(c, new Color(0.78f, 0.79f, 0.80f), 0.72f)); m.SetFloat("_Smoothness", 0.4f);
            if (night) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.SetColor("_EmissionColor", c.linear * (s / 10f)); }
            return m;
        }

        public static int Facades(Transform model, bool night)
        {
            if (model == null || RaceSettings.Graphics == 0) return 0;
            var made = new System.Collections.Generic.Dictionary<Material, Material>(); int n = 0;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue; string mn = mats[i].name.Replace(" (Instance)", ""); bool front = mn.StartsWith("rl_facade_"), roof = mn.StartsWith("rl_roof"), tiles = mn.StartsWith("rl_tiles"), kerb = mn.StartsWith("rl_ground_kerb");
                    if (night && mn.StartsWith("rl_far_")) // (the land beyond the circuit: no floodlights out there)
                    {
                        Material fm; if (!made.TryGetValue(mats[i], out fm)) { made[mats[i]] = fm = new Material(mats[i]) { name = mn }; foreach (var p in new[] { "baseColorFactor", "_BaseColor", "_Color" }) if (fm.HasProperty(p)) { Color fc = fm.GetColor(p) * 0.4f; fc.a = 1f; fm.SetColor(p, fc); break; } }
                        mats[i] = fm; changed = true; continue;
                    }
                    if (mn.StartsWith("rl_lamp_face")) // (the floodlights' faces: lit at night only)
                    {
                        Material lm; if (!made.TryGetValue(mats[i], out lm)) { made[mats[i]] = lm = new Material(mats[i]) { name = mn }; foreach (var p in new[] { "emissiveFactor", "_EmissionColor" }) if (lm.HasProperty(p)) { lm.EnableKeyword("_EMISSIVE"); lm.EnableKeyword("_EMISSION"); lm.SetColor(p, night ? new Color(1f, 0.95f, 0.86f) * 6f : Color.black); break; } }
                        mats[i] = lm; changed = true; continue;
                    }
                    if (mn.StartsWith("rl_glow_")) { Material gm; if (!made.TryGetValue(mats[i], out gm)) made[mats[i]] = gm = Glow(mn, night) ?? mats[i]; mats[i] = gm; changed = true; continue; }
                    if (!front && !roof && !kerb && !tiles) continue;
                    Material m;
                    if (!made.TryGetValue(mats[i], out m))
                    {
                        string key = "RL_HD/" + (front ? mn.Substring(3) : roof ? "roof" : tiles ? "tiles" : "kerb"); if (key.Length > 6 && front) { int cut = key.IndexOf('.'); if (cut > 0) key = key.Substring(0, cut); }
                        var a = Resources.Load<Texture2D>(key + "_a"); if (a == null) continue;
                        m = new Material(mats[i]) { name = mn }; Put(m, a, "baseColorTexture", "_BaseMap", "_MainTex");
                        if (front)
                        {
                            var nm = Resources.Load<Texture2D>(key + "_n"); var mr = Resources.Load<Texture2D>(key + "_m"); var em = night ? Resources.Load<Texture2D>(key + "_e") : null;
                            if (nm != null) Put(m, nm, "normalTexture", "_BumpMap");
                            if (mr != null && m.HasProperty("metallicRoughnessTexture")) { m.SetTexture("metallicRoughnessTexture", mr); Put(m, 1f, "roughnessFactor"); Put(m, 1f, "metallicFactor"); }
                            if (em != null) Put(m, em, "emissiveTexture", "_EmissionMap");
                        }
                        // (a circuit raced at night has its model made for the night, dark and lit, and the other way round: put right for the time chosen)
                        if (!kerb)
                        {
                            Color tileC = tiles && m.HasProperty("baseColorFactor") ? m.GetColor("baseColorFactor") : Color.white; float dim = tiles ? Mathf.Max(tileC.r, Mathf.Max(tileC.g, tileC.b)) : 1f;
                            Color day = tiles ? tileC * ((dim < 0.5f ? 1.74f : 1f)) : Color.white; if (night) day = tiles ? day * 0.58f : new Color(0.74f, 0.76f, 0.80f); day.a = 1f;
                            foreach (var p in new[] { "baseColorFactor", "_BaseColor", "_Color" }) if (m.HasProperty(p)) { m.SetColor(p, day); break; }
                            foreach (var p in new[] { "emissiveFactor", "_EmissionColor" }) if (m.HasProperty(p)) { m.EnableKeyword("_EMISSIVE"); m.EnableKeyword("_EMISSION"); m.SetColor(p, night && front ? new Color(1.1f, 1.1f, 1.1f) : Color.black); break; }
                        }
                        if (tiles) { var tn = Resources.Load<Texture2D>("RL_HD/tiles_dn"); if (tn != null) Put(m, tn, "normalTexture", "_BumpMap"); }
                        made[mats[i]] = m;
                    }
                    mats[i] = m; changed = true;
                }
                if (changed) { r.sharedMaterials = mats; n++; }
            }
            return n;
        }

        // the grandstands' people: a sharper row of seats and spectators (same layout as the web game's, twice the detail)
        static Texture2D crowdTex;
        static void Crowd(Renderer r)
        {
            if (crowdTex == null) crowdTex = Resources.Load<Texture2D>("RL_HD/crowd_a"); if (crowdTex == null) return;
            foreach (var m in r.materials) foreach (var prop in new[] { "baseColorTexture", "_BaseMap", "_MainTex" }) if (m.HasProperty(prop) && m.GetTexture(prop) != null) m.SetTexture(prop, crowdTex);
        }

        // ---- the cars (Medium and High): carbon fibre with a fine weave under lacquer, polished rims, and brake discs
        // that glow when they're hot (RLBrakeGlow). The paint is RLLook.Gloss. ----
        static Material carbonGloss, carbonMatte;
        public static void CarDetail(Transform car, RaceCar physics, AiCar ai)
        {
            if (car == null || RaceSettings.Graphics == 0) return;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null && carbonGloss == null)
            {
                var a = Resources.Load<Texture2D>("RL_HD/carbon_a"); var n = Resources.Load<Texture2D>("RL_HD/carbon_n");
                if (a != null)
                {
                    carbonGloss = new Material(lit) { name = "rl_carbon" }; carbonGloss.SetTexture("_BaseMap", a); carbonGloss.SetTexture("_BumpMap", n); carbonGloss.EnableKeyword("_NORMALMAP"); carbonGloss.SetFloat("_BumpScale", 0.6f); carbonGloss.SetFloat("_Smoothness", 0.68f); carbonGloss.SetFloat("_Metallic", 0f); carbonGloss.SetFloat("_Cull", 0);
                    carbonMatte = new Material(carbonGloss) { name = "rl_carbon_matte" }; carbonMatte.SetFloat("_Smoothness", 0.42f); carbonMatte.SetFloat("_BumpScale", 0.45f);
                }
            }
            var discs = new System.Collections.Generic.List<Renderer>();
            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue; string n = mats[i].name.Replace(" (Instance)", "");
                    if (carbonGloss != null && n.StartsWith("rl_carbon")) { mats[i] = n.StartsWith("rl_carbon_matte") ? carbonMatte : carbonGloss; changed = true; }
                    else if (n.StartsWith("rl_rim")) { if (mats[i].HasProperty("roughnessFactor")) mats[i].SetFloat("roughnessFactor", 0.34f); if (mats[i].HasProperty("_Smoothness")) mats[i].SetFloat("_Smoothness", 0.66f); }
                    else if (n.StartsWith("rl_disc")) discs.Add(r);
                }
                if (changed) r.sharedMaterials = mats;
            }
            if (discs.Count > 0 && lit != null) { var g = car.gameObject.GetComponent<RLBrakeGlow>(); if (g == null) g = car.gameObject.AddComponent<RLBrakeGlow>(); g.Setup(discs, lit, physics, ai); }
        }

        // ---- ambient occlusion (High): the soft shadow where things meet — under the cars, in the corners of the
        // buildings, between the barriers. Its renderer feature is added to the project by RaceLimit's setup (or by hand:
        // the URP renderer asset → Add Renderer Feature → Screen Space Ambient Occlusion); here it's only switched on and off. ----
        public static void AmbientOcclusion(bool on)
        {
#if RL_URP
            try
            {
                var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (asset == null) return;
                var f = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var list = f != null ? f.GetValue(asset) as ScriptableRendererData[] : null; if (list == null) return;
                foreach (var rd in list) if (rd != null) foreach (var feat in rd.rendererFeatures) if (feat != null && feat.GetType().Name == "ScreenSpaceAmbientOcclusion") feat.SetActive(on);
            }
            catch (System.Exception e) { Debug.Log("RaceLimit: ambient occlusion: " + e.Message); }
#endif
        }

        // the sky, haze and light: the circuit's photographed sky (RLSky). Where that can't be had, a plain one.
        public static void Atmosphere(string slug, bool night)
        {
            var light = RenderSettings.sun; if (light == null) { var lo = GameObject.Find("Sun"); if (lo != null) light = lo.GetComponent<Light>(); }
            if (RLSky.Apply(slug, night, light)) return;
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
            int g = Mathf.Clamp(RaceSettings.Graphics, 0, 3);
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
            var ca = p.Add<ColorAdjustments>(true); ca.postExposure.Override(0.6f); ca.contrast.Override(8f); ca.saturation.Override(4f);
            var bl = p.Add<Bloom>(true); bl.threshold.Override(1.7f); bl.intensity.Override(g >= 2 ? 0.45f : 0.3f); bl.scatter.Override(0.68f); // (only what's brighter than a white wall in the sun: the sun, its glint, lamps)
            var vg = p.Add<Vignette>(true); vg.intensity.Override(0.2f); vg.smoothness.Override(0.45f);
            if (g >= 2 && RaceSettings.MotionBlur) { var mb = p.Add<MotionBlur>(true); mb.intensity.Override(0.18f); mb.quality.Override(MotionBlurQuality.Low); }
            vol.sharedProfile = p;
#endif
            AmbientOcclusion(g >= 2);
            // (High: the surroundings reflected in the paint, updated a face at a time as the car moves)
            var probeGo = GameObject.Find("RL_Reflections");
            if (g >= 2 && probeGo == null)
            {
                probeGo = new GameObject("RL_Reflections"); var pr = probeGo.AddComponent<ReflectionProbe>();
                pr.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime; pr.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.EveryFrame;
                pr.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces; pr.resolution = g == 3 ? 256 : 128; pr.size = new Vector3(400, 200, 400);
                pr.farClipPlane = 600; pr.importance = 1; pr.boxProjection = false;
                probeGo.AddComponent<RLFollow>().target = cam.transform;
            }
            else if (g < 2 && probeGo != null) Object.Destroy(probeGo);
        }

        // The car's paint: satin colour, as most teams' cars are now, under a thin clear lacquer that picks up the sky
        // ("clear coat": URP's Complex Lit). Without that shader, or on Low, just the satin.
        public static void Gloss(Transform car)
        {
            if (car == null || RaceSettings.Graphics == 0) return;
            var lacquer = Shader.Find("Universal Render Pipeline/Complex Lit");
            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.materials)
                {
                    if (m == null) continue; string n = m.name;
                    bool paint = n.StartsWith("rl_paint") || n.StartsWith("rl_livery") || n.StartsWith("rl_accent");
                    if (!paint) continue;
                    if (lacquer != null && m.shader != lacquer)
                    {
                        Texture t = null; Color c = Color.white; foreach (var p in new[] { "baseColorTexture", "_BaseMap", "_MainTex" }) if (m.HasProperty(p)) { t = m.GetTexture(p); break; }
                        foreach (var p in new[] { "baseColorFactor", "_BaseColor", "_Color" }) if (m.HasProperty(p)) { c = m.GetColor(p); break; }
                        m.shader = lacquer; m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", c); m.SetFloat("_ClearCoat", 1f); m.SetFloat("_ClearCoatMask", 0.55f); m.SetFloat("_ClearCoatSmoothness", 0.9f); m.EnableKeyword("_CLEARCOAT"); m.renderQueue = -1;
                    }
                    if (m.HasProperty("roughnessFactor")) m.SetFloat("roughnessFactor", 0.34f);
                    if (m.HasProperty("metallicFactor")) m.SetFloat("metallicFactor", 0f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.58f);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                }
        }
    }

    // A car's brake discs glowing when hot: the heat builds with how hard and how fast it brakes and fades as the
    // air cools them (front discs hotter, as on the real cars); dark red, then orange. Solid colour, no flicker.
    public class RLBrakeGlow : MonoBehaviour
    {
        Material front, rear; RaceCar car; AiCar ai; float hf, hr; Color last = Color.clear;
        public void Setup(System.Collections.Generic.List<Renderer> discs, Shader lit, RaceCar physics, AiCar other)
        {
            car = physics; ai = other;
            front = Disc(lit); rear = Disc(lit);
            foreach (var r in discs)
            {
                bool isFront = false; for (var t = r.transform; t != null; t = t.parent) if (t.name.StartsWith("RL_Wheel_F")) { isFront = true; break; }
                var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.StartsWith("rl_disc")) mats[i] = isFront ? front : rear;
                r.sharedMaterials = mats;
            }
        }
        static Material Disc(Shader lit) { var m = new Material(lit) { name = "rl_disc" }; m.SetColor("_BaseColor", new Color(0.24f, 0.23f, 0.22f)); m.SetFloat("_Metallic", 0.55f); m.SetFloat("_Smoothness", 0.45f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; return m; }
        void Update()
        {
            float dt = Time.deltaTime, brake = 0, v = 0;
            if (car != null) { brake = car.brake; v = car.kmh / 3.6f; }
            else if (ai != null && ai.rc != null) { brake = Mathf.Clamp01(-ai.rc.acc / 35f); v = ai.rc.v; }
            float heat = brake * v / 80f;
            hf = Mathf.Clamp01(hf + heat * dt * 1.3f - hf * dt * (0.25f + v / 160f)); hr = Mathf.Clamp01(hr + heat * dt * 0.9f - hr * dt * (0.28f + v / 150f));
            Set(front, hf); Set(rear, hr);
        }
        static void Set(Material m, float h)
        {
            float g = Mathf.Clamp01((h - 0.3f) / 0.7f);
            Color c = g <= 0 ? Color.black : Color.Lerp(new Color(0.55f, 0.04f, 0f), new Color(1f, 0.42f, 0.08f), g) * (g * 3.5f);
            m.SetColor("_EmissionColor", c);
        }
    }

    // keeps an object over another (the reflection probe over the camera)
    public class RLFollow : MonoBehaviour
    {
        public Transform target; public float height = 2f;
        void LateUpdate() { if (target != null) transform.position = target.position + Vector3.up * height; }
    }

    // the waves moving: two layers of them sliding over each other
    public class RLWater : MonoBehaviour
    {
        public Material water;
        void Update()
        {
            if (water == null) return; float t = Time.time;
            water.SetTextureOffset("_BaseMap", new Vector2(t * 0.011f % 1f, t * 0.006f % 1f)); Vector2 d = new Vector2(-t * 0.021f % 1f, t * 0.034f % 1f); water.SetTextureOffset("_DetailAlbedoMap", d); water.SetTextureOffset("_DetailNormalMap", d);
        }
    }
}
