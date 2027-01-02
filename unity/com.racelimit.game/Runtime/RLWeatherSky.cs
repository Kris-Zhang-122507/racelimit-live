using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // Shows the weather (RLWeather): clouds that form, grow and drift over, the rain hanging under them, the light going as they
    // cover the sun, drops falling, the sound of it, and haze. On a dry day none of this runs and the photographed sky stays (RLSky).
    //
    // The clouds are real volumes, worked out step by step along every line of sight (RL_Shaders/RLStorm.hlsl). That's too much to do
    // for the whole picture each frame, and clouds are slow, so each frame does one in every few points of it and keeps the others from
    // before, moved with the camera and the wind (RL_CloudView). The lower the graphics setting, the fewer points, and the more frames
    // they're shared over. Mirrors, puddles and the light only need a small round map of the sky, filled a few squares at a time.
    // On a dry day the same sky stands over the circuit, without a storm in it, if that's how it's set (Settings > Graphics > Clouds).
    [DefaultExecutionOrder(205)]
    public class RLWeatherSky : MonoBehaviour
    {
        public static RLWeatherSky Current; public static float Open = 1f; // (how much of the sun gets through)
        RLWeather w; Light sun; float sun0; bool night; Camera cam; Material mapMat, sky, rainMat; readonly RenderTexture[] map = new RenderTexture[3]; Texture2D noise, wet; Texture3D shape, detail; Material viewMat; readonly RenderTexture[] kept = new RenderTexture[2]; RenderTexture fresh, freshFar; Color[] wetPx; RLWetRoad road;
        struct Snap { public float t; public Vector2 cam; } readonly Snap[] snap = new Snap[3]; readonly Vector4[] cellA = new Vector4[4], cellB = new Vector4[4];
        const int SIDE = 8; int a, b = 1, c = 2, tile, perFrame = 1, steps = 34; float mix; System.Random rnd = new System.Random(3);
        Color haze0, zenith0; float fog0, storm = -1, rain, open = 1, envAt, envStorm = -9, wetAt; Vector3 dropAt, camWas, camV; Mesh drops; RaceCar car;

        // after the circuit's sky and light are set up. False if this project can't (then the photo stays, and it still rains)
        public static bool Build(RLWeather w, TrackInfo track, RaceCar car, string slug, bool night)
        {
            Current = null; Open = 1f; if (w == null || !w.on && (night || !RaceSettings.MovingClouds)) return false;
            Shader m = Resources.Load<Shader>("RL_Shaders/RL_CloudMap"), s = Resources.Load<Shader>("RL_Shaders/RL_WeatherSky"); if (m == null || s == null || !SystemInfo.supports3DTextures || !m.isSupported || !s.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)) return false;
            var go = new GameObject("RL_Weather"); var me = go.AddComponent<RLWeatherSky>(); me.w = w; me.night = night; me.car = car; if (!me.Setup(track, m, s, slug)) { Destroy(go); return false; } Current = me; return true;
        }

        static Texture3D Noise3(string name, int n, int ch)
        {
            var b = Resources.Load<TextAsset>("RL_Weather/" + name); if (b == null || b.bytes.Length != n * n * n * ch) return null;
            var t = new Texture3D(n, n, n, ch == 2 ? TextureFormat.RG16 : TextureFormat.R8, false) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; t.SetPixelData(b.bytes, 0); t.Apply(false, true); Resources.UnloadAsset(b); return t;
        }
        bool Setup(TrackInfo track, Shader m, Shader s, string slug)
        {
            shape = Noise3("RL_CloudShape", 96, 2); detail = Noise3("RL_CloudDetail", 64, 1); if (shape == null || detail == null) return false; Shader.SetGlobalTexture("rlShapeMap", shape); Shader.SetGlobalTexture("rlDetailMap", detail);
            if (!w.on) w.clear = Random.Range(0.1f, 0.42f);
            var stars = GameObject.Find("RL_Stars"); if (stars != null) Destroy(stars); // (none to see through cloud)
            int g = Mathf.Clamp(RaceSettings.Graphics, 0, 3), size = g == 0 ? 384 : g == 1 ? 512 : g == 2 ? 640 : 768; steps = g == 0 ? 44 : g == 1 ? 60 : g == 2 ? 80 : 112; perFrame = 1;
            sun = RenderSettings.sun; var photo = RLSky.For(slug, night); sun0 = night || sun == null ? 0 : Mathf.Max(1.65f, sun.intensity);
            float[] hz = photo != null ? photo.haze : null; haze0 = night ? new Color(0.045f, 0.05f, 0.062f) : hz != null && hz.Length > 2 ? Color.Lerp(new Color(hz[0], hz[1], hz[2]), new Color(0.5f, 0.57f, 0.66f), 0.6f) : new Color(0.5f, 0.57f, 0.66f);
            zenith0 = night ? new Color(0.006f, 0.009f, 0.02f) : new Color(0.12f, 0.235f, 0.49f); fog0 = night ? 0.00042f : 0.00027f;
            // the noise the clouds are made of: one channel, and the same again moved along (RLStorm.hlsl: rlN)
            const int N = 256; var r = grain = new float[N * N]; var q = new System.Random(11); for (int i = 0; i < r.Length; i++) r[i] = (float)q.NextDouble(); var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) px[y * N + x] = new Color(r[y * N + x], r[(y - 17 + N) % N * N + (x - 37 + N) % N], 0, 1);
            noise = new Texture2D(N, N, TextureFormat.RGBAHalf, false, true) { name = "RL_CloudNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; noise.SetPixels(px); noise.Apply(false);
            wet = new Texture2D(w.M, 1, TextureFormat.RGBAHalf, false, true) { name = "RL_WetMap", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; wetPx = new Color[w.M];
            Shader.SetGlobalTexture("rlNoiseMap", noise); Shader.SetGlobalTexture("rlWetMap", wet);
            for (int i = 0; i < 3; i++) { map[i] = new RenderTexture(size, size, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "RL_Clouds " + i, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false }; map[i].Create(); }
            mapMat = new Material(m) { name = "RL_CloudMap" }; sky = new Material(s) { name = "RL_WeatherSky" };
            cam = Camera.main; if (cam != null) camWas = cam.transform.position; Light(1f, true); Wetness();
            foreach (int i in new[] { a, b }) { c = i; Begin(); Squares(SIDE * SIDE); } c = 2; Begin();
            RenderSettings.skybox = sky; foreach (var k in Camera.allCameras) if (k.CompareTag("MainCamera")) k.clearFlags = CameraClearFlags.Skybox; Show(); DynamicGI.UpdateEnvironment(); envAt = Time.unscaledTime + 6f; envStorm = storm;
            var vs = Resources.Load<Shader>("RL_Shaders/RL_CloudView"); if (vs != null && vs.isSupported && SystemInfo.supportedRenderTargetCount > 1) viewMat = new Material(vs) { name = "RL_CloudView" }; Shader.SetGlobalVector("rlViewZ", Vector4.zero);
            // (how much of a hollow each bit of road lies in: level there, and lower than what's either side of it)
            low = new float[w.M]; for (int i = 0; i < w.M; i++) { System.Func<float, float> Y = by => track.centre[track.Wrap(Mathf.RoundToInt((i / (float)w.M * track.length + by) * track.N / track.length))].y; float y = Y(0), dip = (Y(-70f) + Y(70f)) / 2f - y, slope = Mathf.Abs(Y(35f) - Y(-35f)) / 70f; low[i] = Mathf.Clamp01(0.45f + dip * 0.5f - Mathf.Max(0, slope - 0.008f) * 14f); }
            if (w.on) { road = gameObject.AddComponent<RLWetRoad>(); road.Setup(track, w); Drops(g); Sounds(); } return true;
        }

        // ---- the map of the sky ----
        Vector2 CamKm() { if (cam == null) return Vector2.zero; Vector3 p = cam.transform.position; return new Vector2(p.x - w.mid.x, p.z - w.mid.y) * 0.001f; }
        void Begin()
        {
            tile = 0; var k = new Snap { t = w.t, cam = CamKm() }; snap[c] = k;
            Cells(k.cam); mapMat.SetVectorArray("rlCellA", cellA); mapMat.SetVectorArray("rlCellB", cellB); mapMat.SetVector("rlField", Field(k.cam)); mapMat.SetVector("rlSky0", new Vector4(w.clear, Mathf.Min(steps, 48), w.t, night ? 1 : 0)); mapMat.SetVector("rlWind", Blown()); mapMat.SetFloat("rlTurn", (float)rnd.NextDouble());
            Tell(mapMat);
        }
        float high; Vector2 Blown() { return w.wind.sqrMagnitude > 0.01f ? w.wind.normalized * 0.9f : new Vector2(0.9f, 0); }
        // where the rain clouds are from the camera, and how far the air and everything in it has moved (it also boils slowly: the third number)
        Vector4 Field(Vector2 at) { return new Vector4(at.x - w.wind.x * w.t * 0.001f + 60f, at.y - w.wind.y * w.t * 0.001f + 60f, w.t * 0.00028f, high); }
        void Cells(Vector2 from)
        {
            high = 4.9f; for (int i = 0; i < 4; i++)
            {
                if (i >= w.cells.Length) { cellA[i] = cellB[i] = Vector4.zero; continue; } var q = w.cells[i]; Vector2 at = (new Vector2(q.x, q.z) + w.wind * w.t - w.mid) * 0.001f - from;
                cellA[i] = new Vector4(at.x, at.y, q.r * 0.001f, RLWeather.Grown(q, w.t)); if (cellA[i].w > 0.05f) high = 9.5f; cellB[i] = new Vector4(q.peak, q.seed, 0, 0);
            }
        }

        // ---- what the camera sees, a few points at a time ----
        int block, frame, old_; Vector4 wasX, wasY, wasZ; Vector2 wasAt; float wasT = -1; bool first = true;
        static void Off(ref RenderTexture t) { if (t != null) { t.Release(); Destroy(t); } t = null; }
        static RenderTexture Pic(string n, int x, int y, RenderTextureFormat f) { var t = new RenderTexture(x, y, 0, f, RenderTextureReadWrite.Linear) { name = n, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false }; t.Create(); return t; }
        void View()
        {
            if (viewMat == null || cam == null) return; int g = Mathf.Clamp(RaceSettings.Graphics, 0, 3), most = g == 0 ? 640 : g == 1 ? 960 : g == 2 ? 1280 : 1920, W = Mathf.Max(64, Mathf.Min(most, cam.pixelWidth)), H = Mathf.Max(36, Mathf.RoundToInt(W * (float)cam.pixelHeight / Mathf.Max(1, cam.pixelWidth))); int bl = g == 0 ? 4 : g == 1 ? 3 : 2;
            if (kept[0] == null || kept[0].width != W || kept[0].height != H || bl != block || !kept[0].IsCreated() || !fresh.IsCreated())
            {
                for (int i = 0; i < 2; i++) { Off(ref kept[i]); kept[i] = Pic("RL_CloudView " + i, W, H, RenderTextureFormat.ARGBHalf); } Off(ref fresh); Off(ref freshFar); int x = (W + bl - 1) / bl, y = (H + bl - 1) / bl;
                fresh = Pic("RL_CloudView new", x, y, RenderTextureFormat.ARGBHalf); freshFar = Pic("RL_CloudView far", x, y, SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf) ? RenderTextureFormat.RHalf : RenderTextureFormat.ARGBHalf); block = bl; first = true;
            }
            // (a little wider than the camera sees, so its edges are there when it turns)
            var m = cam.projectionMatrix; var q = cam.transform; Vector4 X = q.right, Y = q.up, Z = q.forward; X.w = 1.06f / Mathf.Max(0.01f, m.m00); Y.w = 1.06f / Mathf.Max(0.01f, Mathf.Abs(m.m11)); Z.w = 1; Vector2 at = CamKm(); if ((at - wasAt).sqrMagnitude > 0.01f || Vector3.Dot(Z, wasZ) < 0.8f) first = true;
            frame++; int n = bl * bl, k = frame % n * (bl == 2 ? 3 : bl == 3 ? 4 : 7) % n; Vector2 moved = at - wasAt - w.wind * ((w.t - wasT) * 0.001f);
            Cells(at); viewMat.SetVectorArray("rlCellA", cellA); viewMat.SetVectorArray("rlCellB", cellB); viewMat.SetVector("rlField", Field(at)); viewMat.SetVector("rlSky0", new Vector4(w.clear, steps, w.t, night ? 1 : 0)); viewMat.SetVector("rlWind", Blown()); Tell(viewMat);
            viewMat.SetVector("rlNowX", X); viewMat.SetVector("rlNowY", Y); viewMat.SetVector("rlNowZ", Z); viewMat.SetVector("rlWasX", wasX); viewMat.SetVector("rlWasY", wasY); viewMat.SetVector("rlWasZ", wasZ); viewMat.SetVector("rlGrid", new Vector4(W, H, bl, frame / n * 0.618034f % 1f)); viewMat.SetVector("rlPick", new Vector4(k % bl, k / bl, 0, 0)); viewMat.SetVector("rlMoved", new Vector4(moved.x, 0, moved.y, first ? 1 : 0));
            var was = RenderTexture.active; Graphics.SetRenderTarget(new[] { fresh.colorBuffer, freshFar.colorBuffer }, fresh.depthBuffer); Whole(0); viewMat.SetTexture("rlNew", fresh); viewMat.SetTexture("rlNewFar", freshFar); viewMat.SetTexture("rlKept", kept[old_]); int to = 1 - old_; Graphics.SetRenderTarget(kept[to]); Whole(1); RenderTexture.active = was;
            old_ = to; wasX = X; wasY = Y; wasZ = Z; wasAt = at; wasT = w.t; first = false; Shader.SetGlobalTexture("rlViewMap", kept[to]); Shader.SetGlobalVector("rlViewX", X); Shader.SetGlobalVector("rlViewY", Y); Shader.SetGlobalVector("rlViewZ", Z);
        }
        void Whole(int pass) { GL.PushMatrix(); GL.LoadOrtho(); viewMat.SetPass(pass); GL.Begin(GL.QUADS); GL.TexCoord2(0, 0); GL.Vertex3(0, 0, 0); GL.TexCoord2(0, 1); GL.Vertex3(0, 1, 0); GL.TexCoord2(1, 1); GL.Vertex3(1, 1, 0); GL.TexCoord2(1, 0); GL.Vertex3(1, 0, 0); GL.End(); GL.PopMatrix(); }
        void LateUpdate() { if (w != null) { View(); Mirrored(); } }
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
            float lift = (night ? 1f : 1f + 1.05f * storm * (1f - 0.7f * open)) * (1f + 0.3f * flash); haze = Color.Lerp(haze0, night ? haze0 * 0.9f : new Color(0.3f, 0.325f, 0.35f), storm); zenith = Color.Lerp(zenith0, night ? zenith0 : new Color(0.17f, 0.19f, 0.22f), storm);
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
        void Wetness() { for (int i = 0; i < w.M; i++) wetPx[i] = new Color(w.water[i], w.lineWater[i], w.rain[i], low[i]); wet.SetPixels(wetPx); wet.Apply(false); Shader.SetGlobalFloat("rlRain", rain); }

        // standing water under a place on the road, 0 to 1 (RLWetFilm.hlsl: rlPool, the same sum)
        float[] grain, low;
        float V(float x, float y) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float a = x - i, b = y - j; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); i &= 255; j &= 255; int k = (i + 1) & 255, l = ((j + 1) & 255) * 256; j *= 256; return Mathf.Lerp(Mathf.Lerp(grain[j + i], grain[j + k], a), Mathf.Lerp(grain[l + i], grain[l + k], a), b); }
        public float Pool(Vector3 p, float along, float water)
        {
            if (!w.on || water < 0.12f || grain == null) return 0; int m = Mathf.Clamp((int)(along * w.M), 0, w.M - 1); float n = V(p.x * 0.085f, p.z * 0.085f) * 0.5f + V(p.x * 0.31f + 7f, p.z * 0.31f + 7f) * 0.36f + V(p.x * 1.3f + 3f, p.z * 1.3f + 3f) * 0.14f, edge = 0.97f - 0.42f * water - 0.2f * low[m]; return S(edge, edge + 0.11f, n) * S(0.12f, 0.45f, water);
        }

        // ---- what the wet road mirrors: it needs the picture drawn so far, and how far off everything in it is ----
        bool asks; void Mirrored()
        {
            int g = Mathf.Clamp(RaceSettings.Graphics, 0, 3), n = g == 0 || cam == null ? 0 : g == 1 ? 14 : g == 2 ? 22 : 34; bool want = n > 0 && w.on && Mathf.Max(w.meanWater, w.meanLine) > 0.01f;
#if RL_URP
            if (want != asks || want && camAsked != cam) { var d = cam != null ? UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam) : null; if (d != null) { d.requiresColorOption = d.requiresDepthOption = want ? UnityEngine.Rendering.Universal.CameraOverrideOption.On : UnityEngine.Rendering.Universal.CameraOverrideOption.UsePipelineSettings; asks = want; camAsked = cam; } }
#else
            want = false;
#endif
            Vector4 f = cam != null ? cam.transform.forward : Vector3.forward; f.w = want ? n : 0; Shader.SetGlobalVector("rlSeeFrom", f);
        }
        Camera camAsked;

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

        // ---- the sound: real rain, as you'd hear it from where the camera is (RL_Weather/CREDITS.txt: whose recordings) ----
        // open: rain falling all round; drops: single ones on grass and puddles; car: drumming on the bodywork; helmet: fine rain on the visor; rush: the air past it; canvas: under a gazebo, and nowhere else.
        // heavy: the deep roar there is as well when it pours. Each has its own length and comes and goes by itself, as gusts do, so together they never repeat.
        class Layer { public AudioSource s; public AudioLowPassFilter f; public float vol, seed; }
        Layer open_, drop_, car_, canvas_, helmet_, rush_, spray_, heavy_; float tent; readonly AudioClip[] claps = new AudioClip[3]; ChaseCamera eye;
        Layer Loop(string name, float seed)
        {
            var c = Resources.Load<AudioClip>("RL_Weather/" + name); if (c == null) return null; var go = new GameObject(name); go.transform.SetParent(transform, false); var s = go.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.spatialBlend = 0; s.volume = 0; s.Play(); s.time = c.length * Mathf.Repeat(seed * 0.37f, 0.95f);
            return new Layer { s = s, f = go.AddComponent<AudioLowPassFilter>(), seed = seed };
        }
        void Sounds() { open_ = Loop("RL_RainOpen", 1.3f); drop_ = Loop("RL_RainDrops", 2.7f); canvas_ = Loop("RL_RainBody", 4.1f); car_ = Loop("RL_RainCar", 6.7f); rush_ = Loop("RL_HelmetWind", 8.3f); helmet_ = Loop("RL_RainHelmet", 5.9f); heavy_ = Loop("RL_RainHeavy", 3.3f); spray_ = Loop("RL_TyreSpray", 7.7f); for (int i = 0; i < 3; i++) claps[i] = Resources.Load<AudioClip>("RL_Weather/RL_Thunder" + (i + 1)); }
        void Play(Layer l, float vol, float pitch, float cut, float gust, float dt)
        {
            if (l == null) return; float g = 1f + gust * (Mathf.PerlinNoise(Time.time * 0.13f, l.seed) * 1.6f - 0.8f + (Mathf.PerlinNoise(Time.time * 0.71f, l.seed + 9f) - 0.5f) * 0.7f); l.vol = Mathf.Lerp(l.vol, vol * Mathf.Clamp(g, 0.25f, 1.6f), 1f - Mathf.Exp(-dt * 7f));
            l.s.volume = Mathf.Clamp01(l.vol); l.s.pitch = pitch * (1f + 0.03f * (Mathf.PerlinNoise(l.seed, Time.time * 0.05f) - 0.5f)); l.f.cutoffFrequency = cut;
        }
        void Hear(float dt)
        {
            if (open_ == null && drop_ == null) return; if (eye == null && cam != null) eye = cam.GetComponent<ChaseCamera>(); var v = eye != null ? eye.view : ChaseCamera.View.Chase; bool tv = RLBroadcast.On, inside = !tv && v == ChaseCamera.View.Cockpit, board = !tv && v >= ChaseCamera.View.TCam && v <= ChaseCamera.View.RearWing && !inside;
            float k = Mathf.Clamp01(rain), some = S(0.01f, 0.25f, k), much = S(0.2f, 0.85f, k), dry = 1f - 0.8f * roofed, u = car != null ? car.kmh / 300f : 0, cut = Mathf.Lerp(roofed > 0.5f ? 2600f : 20000f, 1500f, inside ? 1f : 0f);
            // (under a gazebo it drums on the canvas, and the rest sounds further off)
            tent = Mathf.MoveTowards(tent, cam != null ? RLPitLine.Under(cam.transform.position) : 0, dt * 3f); float pour = S(0.45f, 0.95f, k), off = 1f - 0.45f * tent;
            Play(open_, dry * off * (inside ? 0.13f : board ? 0.3f : 0.72f) * (0.12f * some + 0.88f * much), 1f, inside ? 1300f : tent > 0.5f ? 4500f : board ? 7000f : roofed > 0.5f ? 2600f : 20000f, 0.3f, dt);
            Play(drop_, dry * off * (inside ? 0 : board ? 0.12f : 0.95f) * some * (1f - 0.35f * much), 1f, 18000f, 0.45f, dt);
            Play(heavy_, dry * off * (inside ? 0.38f : board ? 0.65f : 1f) * pour, 1f, inside ? 1100f : 20000f, 0.5f, dt); // (the gusts show most in this one)
            Play(car_, dry * (1f - 0.9f * tent) * (inside ? 0.16f : board ? 0.85f : 0.1f) * some * (0.45f + 0.55f * much), 0.95f + 0.12f * u, inside ? 1600f : 14000f, 0.35f, dt);
            Play(canvas_, tent * (inside ? 0.6f : 0.95f) * (0.3f * some + 0.7f * much), 1f, inside ? 3000f : 14000f, 0.35f, dt); // (only ever under a gazebo)
            Play(helmet_, dry * (1f - tent) * (inside ? 0.85f : 0) * some * (0.5f + 0.5f * much) * (0.6f + 0.5f * u), 0.94f + 0.14f * u, 8500f, 0.45f, dt); // (fine rain on the visor; faster: more of it, and harder)
            Play(rush_, inside ? Mathf.Clamp01(k * 3f) * 0.9f * u * u : 0, 0.72f + 0.5f * u, 4500f, 0.25f, dt); // (and the wet air tearing past)
            Play(spray_, car != null && !tv ? (inside ? 0.45f : 0.7f) * Mathf.Sqrt(Mathf.Clamp01(car.water * 1.6f)) * S(0.05f, 0.8f, u) : 0, 0.75f + 0.45f * u, inside ? 1800f : 6500f, 0.15f, dt);
        }

        // ---- thunder, when it's a thunderstorm: the cloud lights up, and the sound comes as long after as it's far away ----
        class Strike { public float at, heard; public Vector2 km; public float far, big; public bool said; } readonly List<Strike> strikes = new List<Strike>(); float nextStrike = -1;
        float Flash(Strike s)
        {
            float q = Time.time - s.at; if (q < 0 || q > 1.6f) return 0; if (!RaceSettings.SafetyCarFlash) return 0.35f * s.big * Mathf.Sin(Mathf.Clamp01(q / 1.6f) * Mathf.PI); // (steady lights only: a slow glow)
            return s.big * (Mathf.Exp(-q * 9f) + (q > 0.38f ? 0.7f * Mathf.Exp(-(q - 0.38f) * 5f) : 0));
        }
        void Thunder()
        {
            float near = cam == null ? 0 : w.Thunder(cam.transform.position.x, cam.transform.position.z); if (near > 0.08f && nextStrike < 0) nextStrike = Time.time + 3f + 9f * Random.value;
            if (nextStrike > 0 && Time.time > nextStrike)
            {
                nextStrike = near > 0.08f ? Time.time + Mathf.Lerp(42f, 11f, near) * (0.5f + 1.1f * Random.value) : -1; float far = Mathf.Lerp(9f, 1.2f, near * (0.35f + 0.65f * Random.value)), a = Random.value * 6.2832f; Vector2 me = CamKm();
                if (near < 0.6f) { Vector2 to = Vector2.zero; foreach (var c in w.cells) if (c.thunder) to = (new Vector2(c.x, c.z) + w.wind * w.t - w.mid) * 0.001f - me; if (to.sqrMagnitude > 0.1f) a = Mathf.Atan2(to.y, to.x) + (Random.value - 0.5f) * 0.9f; }
                strikes.Add(new Strike { at = Time.time, heard = Time.time + far / 0.34f, km = me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, far = far, big = 0.55f + 0.45f * Random.value });
            }
            Vector4 bolt = Vector4.zero; for (int i = strikes.Count - 1; i >= 0; i--)
            {
                var s = strikes[i]; float f = Flash(s); if (f > bolt.w) { Vector2 r = s.km - CamKm(); bolt = new Vector4(r.x, r.y, s.far, f); }
                if (!s.said && Time.time > s.heard)
                {
                    s.said = true; var c = claps[Random.Range(0, 3)]; if (c != null) { var go = new GameObject("Thunder"); go.transform.SetParent(transform, false); var q = go.AddComponent<AudioSource>(); q.clip = c; q.spatialBlend = 0; q.panStereo = Random.Range(-0.5f, 0.5f); q.pitch = Random.Range(0.78f, 1.05f); q.volume = Mathf.Lerp(0.95f, 0.3f, Mathf.Clamp01(s.far / 9f)); go.AddComponent<AudioLowPassFilter>().cutoffFrequency = Mathf.Lerp(9000f, 380f, Mathf.Pow(Mathf.Clamp01(s.far / 8f), 0.6f)); q.Play(); Destroy(go, c.length / q.pitch + 0.5f); }
                }
                if (s.said && Time.time > s.at + 2f) strikes.RemoveAt(i);
            }
            Shader.SetGlobalVector("rlBolt", bolt); flash = bolt.w * Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(bolt.z / 9f));
        }
        float flash;

        void Update()
        {
            if (w == null) return; float dt = Time.deltaTime; if (!w.on) w.t += dt; if (cam == null || !cam.isActiveAndEnabled) { cam = Camera.main; if (cam == null) return; camWas = cam.transform.position; }
            if (dt > 1e-5f) { Vector3 v = (cam.transform.position - camWas) / dt; camV = v.sqrMagnitude > 150f * 150f ? Vector3.zero : Vector3.Lerp(camV, v, 0.3f); } camWas = cam.transform.position;
            Light(dt, false); Shader.SetGlobalFloat("rlClock", Time.time % 1000f); if (Time.time > wetAt) { wetAt = Time.time + 0.25f; Wetness(); }
            // (the maps: one being drawn, the newest fading in over the one before)
            if (!map[c].IsCreated() || !map[a].IsCreated()) { foreach (var m in map) m.Create(); foreach (int i in new[] { a, b }) { int keep = c; c = i; Begin(); Squares(SIDE * SIDE); c = keep; } Begin(); }
            Squares(perFrame); mix = tile / (float)(SIDE * SIDE); if (tile >= SIDE * SIDE) { int old = a; a = b; b = c; c = old; mix = 0; Begin(); } Show(); Fall(dt);
            // (what the cars, windows and water reflect: again when the sky has changed)
            if (Time.unscaledTime > envAt) { envAt = Time.unscaledTime + 5f; if (Mathf.Abs(storm - envStorm) > 0.06f) { envStorm = storm; DynamicGI.UpdateEnvironment(); } }
            Hear(dt); if (w.on) Thunder();
        }
        void OnDestroy()
        {
            if (Current == this) { Current = null; Open = 1f; } foreach (var m in map) if (m != null) { m.Release(); Destroy(m); } Off(ref kept[0]); Off(ref kept[1]); Off(ref fresh); Off(ref freshFar); foreach (Object o in new Object[] { noise, wet, shape, detail, viewMat, mapMat, sky, rainMat, drops }) if (o != null) Destroy(o);
        }
        public string Info() { return "cloud " + storm.ToString("0.00") + ", sun " + open.ToString("0.00") + ", rain " + rain.ToString("0.00"); }
    }
}
