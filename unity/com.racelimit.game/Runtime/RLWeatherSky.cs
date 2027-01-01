using UnityEngine;

namespace RaceLimit
{
    // Shows the weather (RLWeather): clouds that form, grow and drift over, the rain hanging under them, the light going as they
    // cover the sun, drops falling, the sound of it, and haze. On a dry day none of this runs and the photographed sky stays (RLSky).
    //
    // The clouds are real volumes, worked out step by step along every line of sight. That's too much to do for the whole picture
    // each frame, and clouds are slow, so a round map of the sky is filled a few small squares at a time; each finished one fades in
    // over the last, moved along with the wind. That costs a laptop hardly anything, so every graphics setting has them.
    [DefaultExecutionOrder(205)]
    public class RLWeatherSky : MonoBehaviour
    {
        public static RLWeatherSky Current; public static float Open = 1f; // (how much of the sun gets through)
        RLWeather w; Light sun; float sun0; bool night; Camera cam; Material mapMat, sky, rainMat; readonly RenderTexture[] map = new RenderTexture[3]; Texture2D noise, wet; Color[] wetPx; RLWetRoad road;
        struct Snap { public float t; public Vector2 cam; } readonly Snap[] snap = new Snap[3]; readonly Vector4[] cellA = new Vector4[4], cellB = new Vector4[4];
        const int SIDE = 8; int a, b = 1, c = 2, tile, perFrame = 1, steps = 34; float mix; System.Random rnd = new System.Random(3);
        Color haze0, zenith0; float fog0, storm = -1, rain, open = 1, envAt, envStorm = -9, wetAt; Vector3 dropAt, camWas, camV; Mesh drops; AudioSource pour, hiss; RaceCar car;

        // after the circuit's sky and light are set up. False if this project can't (then the photo stays, and it still rains)
        public static bool Build(RLWeather w, TrackInfo track, RaceCar car, string slug, bool night)
        {
            Current = null; Open = 1f; if (w == null || !w.on) return false;
            Shader m = Resources.Load<Shader>("RL_Shaders/RL_CloudMap"), s = Resources.Load<Shader>("RL_Shaders/RL_WeatherSky"); if (m == null || s == null || !m.isSupported || !s.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)) return false;
            var go = new GameObject("RL_Weather"); var me = go.AddComponent<RLWeatherSky>(); me.w = w; me.night = night; me.car = car; me.Setup(track, m, s, slug); Current = me; return true;
        }

        void Setup(TrackInfo track, Shader m, Shader s, string slug)
        {
            var stars = GameObject.Find("RL_Stars"); if (stars != null) Destroy(stars); // (none to see through cloud)
            int g = Mathf.Clamp(RaceSettings.Graphics, 0, 3), size = g == 0 ? 768 : g == 1 ? 1024 : g == 2 ? 1408 : 1920; steps = g == 0 ? 26 : g == 1 ? 34 : g == 2 ? 46 : 64; perFrame = g >= 2 ? 2 : 1;
            sun = RenderSettings.sun; var photo = RLSky.For(slug, night); sun0 = night || sun == null ? 0 : Mathf.Max(1.65f, sun.intensity);
            float[] hz = photo != null ? photo.haze : null; haze0 = night ? new Color(0.045f, 0.05f, 0.062f) : hz != null && hz.Length > 2 ? Color.Lerp(new Color(hz[0], hz[1], hz[2]), new Color(0.5f, 0.57f, 0.66f), 0.6f) : new Color(0.5f, 0.57f, 0.66f);
            zenith0 = night ? new Color(0.006f, 0.009f, 0.02f) : new Color(0.12f, 0.235f, 0.49f); fog0 = night ? 0.00042f : 0.00027f;
            // the noise the clouds are made of: one channel, and the same again moved along (RLStorm.hlsl: rlN)
            const int N = 256; var r = new float[N * N]; var q = new System.Random(11); for (int i = 0; i < r.Length; i++) r[i] = (float)q.NextDouble(); var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) px[y * N + x] = new Color(r[y * N + x], r[(y - 17 + N) % N * N + (x - 37 + N) % N], 0, 1);
            noise = new Texture2D(N, N, TextureFormat.RGBAHalf, false, true) { name = "RL_CloudNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; noise.SetPixels(px); noise.Apply(false);
            wet = new Texture2D(w.M, 1, TextureFormat.RGBAHalf, false, true) { name = "RL_WetMap", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; wetPx = new Color[w.M];
            Shader.SetGlobalTexture("rlNoiseMap", noise); Shader.SetGlobalTexture("rlWetMap", wet);
            for (int i = 0; i < 3; i++) { map[i] = new RenderTexture(size, size, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "RL_Clouds " + i, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false }; map[i].Create(); }
            mapMat = new Material(m) { name = "RL_CloudMap" }; sky = new Material(s) { name = "RL_WeatherSky" };
            cam = Camera.main; if (cam != null) camWas = cam.transform.position; Light(1f, true); Wetness();
            foreach (int i in new[] { a, b }) { c = i; Begin(); Squares(SIDE * SIDE); } c = 2; Begin();
            RenderSettings.skybox = sky; foreach (var k in Camera.allCameras) if (k.CompareTag("MainCamera")) k.clearFlags = CameraClearFlags.Skybox; Show(); DynamicGI.UpdateEnvironment(); envAt = Time.unscaledTime + 6f; envStorm = storm;
            road = gameObject.AddComponent<RLWetRoad>(); road.Setup(track, w); Drops(g); Sounds();
        }

        // ---- the map of the sky ----
        Vector2 CamKm() { if (cam == null) return Vector2.zero; Vector3 p = cam.transform.position; return new Vector2(p.x - w.mid.x, p.z - w.mid.y) * 0.001f; }
        void Begin()
        {
            tile = 0; var k = new Snap { t = w.t, cam = CamKm() }; snap[c] = k;
            for (int i = 0; i < 4; i++)
            {
                if (i >= w.cells.Length) { cellA[i] = cellB[i] = Vector4.zero; continue; } var q = w.cells[i]; Vector2 at = (new Vector2(q.x, q.z) + w.wind * w.t - w.mid) * 0.001f - k.cam;
                cellA[i] = new Vector4(at.x, at.y, q.r * 0.001f, RLWeather.Grown(q, w.t)); cellB[i] = new Vector4(q.peak, q.seed, 0, 0);
            }
            mapMat.SetVectorArray("rlCellA", cellA); mapMat.SetVectorArray("rlCellB", cellB); mapMat.SetVector("rlSky0", new Vector4(w.clear, steps, w.t, night ? 1 : 0)); mapMat.SetVector("rlWind", w.wind.normalized * 0.9f); mapMat.SetFloat("rlTurn", (float)rnd.NextDouble());
            Tell(mapMat);
        }
        void Squares(int n)
        {
            var was = RenderTexture.active; Graphics.SetRenderTarget(map[c]); GL.PushMatrix(); GL.LoadOrtho(); mapMat.SetPass(0); GL.Begin(GL.QUADS); const float S = 1f / SIDE;
            for (; n > 0 && tile < SIDE * SIDE; n--, tile++) { float x = tile % SIDE * S, y = tile / SIDE * S; GL.TexCoord2(x, y); GL.Vertex3(x, y, 0); GL.TexCoord2(x, y + S); GL.Vertex3(x, y + S, 0); GL.TexCoord2(x + S, y + S); GL.Vertex3(x + S, y + S, 0); GL.TexCoord2(x + S, y); GL.Vertex3(x + S, y, 0); }
            GL.End(); GL.PopMatrix(); RenderTexture.active = was;
        }
        void Show()
        {
            Vector2 now = CamKm(), sa = now - snap[a].cam - w.wind * ((w.t - snap[a].t) * 0.001f), sb = now - snap[b].cam - w.wind * ((w.t - snap[b].t) * 0.001f);
            Shader.SetGlobalTexture("rlMapA", map[a]); Shader.SetGlobalTexture("rlMapB", map[b]); Shader.SetGlobalVector("rlShift", new Vector4(sa.x, sa.y, sb.x, sb.y)); Shader.SetGlobalFloat("rlMix", mix * mix * (3f - 2f * mix));
        }

        // ---- the light: the sun goes as the cloud covers it, and the shade greys ----
        static Color Gamma(Color k) { return new Color(Mathf.LinearToGammaSpace(k.r), Mathf.LinearToGammaSpace(k.g), Mathf.LinearToGammaSpace(k.b)); }
        static float S(float p, float q, float x) { float t = Mathf.Clamp01((x - p) / (q - p)); return t * t * (3f - 2f * t); }
        Color haze, zenith, shade; Vector4 sunDir, sunCol;
        void Light(float dt, bool now)
        {
            Vector3 at = cam != null ? cam.transform.position : new Vector3(w.mid.x, 0, w.mid.y), to = sun != null ? -sun.transform.forward : Vector3.up; if (night) to = Vector3.up; float up = Mathf.Max(0.15f, to.y);
            // (where the sun's rays come down through the cloud, and right above)
            float over = w.Cover(at.x, at.z, w.t), there = w.Cover(at.x + to.x / up * 1400f, at.z + to.z / up * 1400f, w.t); float k = now ? 1f : 1f - Mathf.Exp(-dt / 3f);
            storm = Mathf.Lerp(Mathf.Max(0, storm), S(w.clear + 0.12f, 0.98f, over), k); open = Mathf.Lerp(open, 1f - S(0.45f, 0.86f, there), k); rain = Mathf.Lerp(rain, w.Rain(at.x, at.z, w.t), now ? 1f : 1f - Mathf.Exp(-dt / 2f)); Open = open;
            // (the darker it gets, the more the eye and the camera open up: all of it is lifted, or a wet race would be a black one)
            float lift = night ? 1f : 1f + 1.05f * storm * (1f - 0.7f * open); haze = Color.Lerp(haze0, night ? haze0 * 0.9f : new Color(0.3f, 0.325f, 0.35f), storm); zenith = Color.Lerp(zenith0, night ? zenith0 : new Color(0.17f, 0.19f, 0.22f), storm);
            shade = night ? new Color(0.05f, 0.053f, 0.062f) : Color.Lerp(new Color(0.42f, 0.5f, 0.62f), new Color(0.3f, 0.325f, 0.36f), storm);
            haze *= lift; zenith *= lift; shade *= lift; Color c0 = sun != null ? sun.color.linear : Color.white; sunDir = new Vector4(to.x, to.y, to.z, 0); sunCol = new Vector4(c0.r, c0.g, c0.b, 0) * sun0 * (0.3f + 0.7f * open) * lift; // (the clouds' own sides stay lit: only their light on the ground goes)
            Tell(null); Shader.SetGlobalVector("rlSky0", new Vector4(w.clear, steps, w.t, night ? 1 : 0));
            if (!night && sun != null) { sun.intensity = sun0 * (0.07f * lift + 0.93f * open); sun.shadowStrength = 0.96f; }
            if (!night)
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = Gamma(shade * 1.05f); RenderSettings.ambientEquatorColor = Gamma(haze * 0.72f); RenderSettings.ambientGroundColor = Gamma(Color.Lerp(new Color(0.2f, 0.19f, 0.17f), new Color(0.11f, 0.115f, 0.12f), storm) * lift);
            }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = Gamma(haze); RenderSettings.fogDensity = Mathf.Lerp(fog0, fog0 * 1.5f, storm) + 0.0016f * rain;
        }
        void Tell(Material m)
        {
            Vector4 h = haze, z = zenith, s = shade; h.w = rain; if (m != null) { m.SetVector("rlSunDir", sunDir); m.SetVector("rlSunCol", sunCol); m.SetVector("rlAmb", s); m.SetVector("rlHaze", h); m.SetVector("rlZenith", z); return; }
            Shader.SetGlobalVector("rlSunDir", sunDir); Shader.SetGlobalVector("rlSunCol", sunCol); Shader.SetGlobalVector("rlAmb", s); Shader.SetGlobalVector("rlHaze", h); Shader.SetGlobalVector("rlZenith", z);
        }

        // ---- how wet each bit of road is, for RLWetRoad's shader ----
        void Wetness() { for (int i = 0; i < w.M; i++) wetPx[i] = new Color(w.water[i], w.lineWater[i], w.rain[i], 1); wet.SetPixels(wetPx); wet.Apply(false); Shader.SetGlobalFloat("rlRain", rain); }

        // ---- the drops ----
        void Drops(int g)
        {
            var sh = Resources.Load<Shader>("RL_Shaders/RL_Rain"); if (sh == null || !sh.isSupported) return; int n = g == 0 ? 700 : g == 1 ? 1500 : g == 2 ? 2600 : 4000; var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var k = new Color[n * 4]; var t = new int[n * 6];
            for (int i = 0; i < n; i++) { var p = new Vector3((float)rnd.NextDouble(), (float)rnd.NextDouble(), (float)rnd.NextDouble()); for (int j = 0; j < 4; j++) { v[i * 4 + j] = p; uv[i * 4 + j] = new Vector2(j & 1, j >> 1); k[i * 4 + j] = new Color((i + 0.5f) / n, 0, 0, 1); } int q = i * 4, e = i * 6; t[e] = q; t[e + 1] = q + 2; t[e + 2] = q + 1; t[e + 3] = q + 1; t[e + 4] = q + 2; t[e + 5] = q + 3; }
            drops = new Mesh { name = "RL_Rain" }; drops.vertices = v; drops.uv = uv; drops.colors = k; drops.triangles = t; drops.bounds = new Bounds(Vector3.zero, Vector3.one * 40000f); rainMat = new Material(sh) { name = "RL_Rain" };
            var go = new GameObject("Rain"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = drops; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = rainMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; fall = r; r.enabled = false;
        }
        MeshRenderer fall; float roofed;
        void Fall(float dt)
        {
            if (fall == null || cam == null) return; Vector3 v = new Vector3(w.wind.x * 0.45f, -9.5f, w.wind.y * 0.45f); dropAt += v * dt; if (dropAt.sqrMagnitude > 1e8f) dropAt = Vector3.zero;
            roofed = Mathf.MoveTowards(roofed, road != null && road.UnderRoof(cam.transform.position) ? 1f : 0f, dt * 6f); float much = S(0.015f, 0.7f, rain) * (1f - roofed); fall.enabled = much > 0.01f; if (!fall.enabled) return;
            Color l = Color.Lerp(haze, shade, 0.3f) * (night ? 6f : 1.5f); rainMat.SetVector("rlDrop", dropAt); rainMat.SetVector("rlDropV", v - camV); rainMat.SetVector("rlDropC", new Vector4(l.r, l.g, l.b, 0.12f + 0.9f * much));
        }

        // ---- the sound: rain drumming, and water off the tyres ----
        void Sounds()
        {
            int R = 22050, n = R * 3; var d = new float[n]; var q = new System.Random(5); float lo = 0, hi = 0; for (int i = 0; i < n; i++) { float x = (float)q.NextDouble() * 2 - 1; lo += (x - lo) * 0.55f; hi += (lo - hi) * 0.07f; d[i] = (lo - hi) * 0.34f; }
            for (int k = 0; k < 900; k++) { int at = q.Next(n); float f = 0.1f + 0.35f * (float)q.NextDouble(), amp = 0.05f + 0.18f * (float)q.NextDouble(); for (int i = 0; i < 160; i++) d[(at + i) % n] += amp * Mathf.Exp(-i / 26f) * Mathf.Sin(i * f); } // (single drops in it)
            for (int i = 0; i < 1500; i++) { float f = i / 1500f; d[i] = d[i] * f + d[n - 1500 + i] * (1f - f); } // (so it joins up)
            var clip = AudioClip.Create("RL_Rain", n - 1500, 1, R, false); var cut = new float[n - 1500]; System.Array.Copy(d, cut, cut.Length); clip.SetData(cut, 0);
            pour = gameObject.AddComponent<AudioSource>(); hiss = gameObject.AddComponent<AudioSource>(); foreach (var s in new[] { pour, hiss }) { s.clip = clip; s.loop = true; s.spatialBlend = 0; s.volume = 0; s.Play(); } hiss.pitch = 0.6f;
        }

        void Update()
        {
            if (w == null) return; float dt = Time.deltaTime; if (cam == null || !cam.isActiveAndEnabled) { cam = Camera.main; if (cam == null) return; camWas = cam.transform.position; }
            if (dt > 1e-5f) { Vector3 v = (cam.transform.position - camWas) / dt; camV = v.sqrMagnitude > 150f * 150f ? Vector3.zero : Vector3.Lerp(camV, v, 0.3f); } camWas = cam.transform.position;
            Light(dt, false); Shader.SetGlobalFloat("rlClock", Time.time % 1000f); if (Time.time > wetAt) { wetAt = Time.time + 0.25f; Wetness(); }
            // (the maps: one being drawn, the newest fading in over the one before)
            if (!map[c].IsCreated() || !map[a].IsCreated()) { foreach (var m in map) m.Create(); foreach (int i in new[] { a, b }) { int keep = c; c = i; Begin(); Squares(SIDE * SIDE); c = keep; } Begin(); }
            Squares(perFrame); mix = tile / (float)(SIDE * SIDE); if (tile >= SIDE * SIDE) { int old = a; a = b; b = c; c = old; mix = 0; Begin(); } Show(); Fall(dt);
            // (what the cars, windows and water reflect: again when the sky has changed)
            if (Time.unscaledTime > envAt) { envAt = Time.unscaledTime + 5f; if (Mathf.Abs(storm - envStorm) > 0.06f) { envStorm = storm; DynamicGI.UpdateEnvironment(); } }
            if (pour != null) { pour.volume = 0.42f * Mathf.Pow(Mathf.Clamp01(rain), 0.6f) * (1f - 0.75f * roofed); float u = car != null ? car.kmh / 300f : 0; hiss.volume = car != null ? 0.5f * Mathf.Clamp01(car.water * 2f) * Mathf.Clamp01(u * 1.4f) : 0; hiss.pitch = 0.55f + 0.5f * u; }
        }
        void OnDestroy()
        {
            if (Current == this) { Current = null; Open = 1f; } foreach (var m in map) if (m != null) { m.Release(); Destroy(m); } foreach (Object o in new Object[] { noise, wet, mapMat, sky, rainMat, drops }) if (o != null) Destroy(o);
        }
        public string Info() { return "cloud " + storm.ToString("0.00") + ", sun " + open.ToString("0.00") + ", rain " + rain.ToString("0.00"); }
    }
}
