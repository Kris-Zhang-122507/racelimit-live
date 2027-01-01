using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RaceLimit.EditorTools
{
    // Menu RaceLimit:
    //   Build Spa scene   — makes Assets/RaceLimit/Scenes/Spa.unity: the circuit (with colliders and surface types on the
    //                       ground, invisible collision walls), the sun and sky, the car on the grid, the cameras, the
    //                       timing and the on-screen display. Press Play to drive. (And the menu, the first time.)
    //   Build main menu   — makes Assets/RaceLimit/Scenes/RaceLimit Menu.unity, the first scene of the game.
    //   Track Builder     — see TrackBuilderMenu.
    //   Install glTFast   — Unity's glTF importer, which the circuit and car models need (asked for automatically).
    [InitializeOnLoad]
    public static class RaceLimitSetup
    {
        const string PKG = "Packages/com.racelimit.game";
        const string OUT = "Assets/RaceLimit";
        static AddRequest addRequest;

        static RaceLimitSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (HasGltfast() || SessionState.GetBool("RaceLimit.askedGltf", false)) return;
                SessionState.SetBool("RaceLimit.askedGltf", true);
                if (EditorUtility.DisplayDialog("RaceLimit", "RaceLimit needs Unity's glTF importer (glTFast) to load the circuit and car models. Install it now?", "Install", "Later"))
                    InstallGltfast();
            };
        }

        static bool HasGltfast()
        {
            return AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "glTFast");
        }

        [MenuItem("RaceLimit/Copy the console's errors", priority = 21)]
        static void CopyErrors()
        {
            string t = "Unity " + Application.unityVersion + ", " + SystemInfo.operatingSystem + ", " + SystemInfo.graphicsDeviceName + "\n" + RLConsole.Text(); EditorGUIUtility.systemCopyBuffer = t;
            EditorUtility.DisplayDialog("RaceLimit", "Every error since Unity was opened is copied: paste it where you're asking for help.", "OK");
        }
        [MenuItem("RaceLimit/Install glTFast", priority = 20)]
        public static void InstallGltfast()
        {
            if (addRequest != null) return;
            addRequest = Client.Add("com.unity.cloud.gltfast");
            EditorApplication.update += WaitForAdd;
            Debug.Log("RaceLimit: installing glTFast…");
        }

        static void WaitForAdd()
        {
            if (addRequest == null || !addRequest.IsCompleted) return;
            EditorApplication.update -= WaitForAdd;
            if (addRequest.Status == StatusCode.Success) Debug.Log("RaceLimit: glTFast " + addRequest.Result.version + " installed. Now use RaceLimit > Build Spa scene.");
            else Debug.LogError("RaceLimit: couldn't install glTFast: " + (addRequest.Error != null ? addRequest.Error.message : "unknown error") + ". Install it from Window > Package Manager > + > Add package by name: com.unity.cloud.gltfast");
            addRequest = null;
        }

        [MenuItem("RaceLimit/Build Spa scene", priority = 1)]
        public static void BuildSpa() { Build("spa-francorchamps", "Spa"); }

        // Ambient occlusion (the soft shadow where things meet) is a "renderer feature" of the project's URP renderer:
        // added here once, switched on only on High by RLLook. (By hand: select the URP Renderer asset → Add Renderer
        // Feature → Screen Space Ambient Occlusion.) Done by name, so it works whichever URP version is installed.
        static void AddAmbientOcclusion()
        {
            try
            {
                var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; if (rp == null || !rp.GetType().Name.Contains("Universal")) return;
                var listF = rp.GetType().GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var datas = listF != null ? listF.GetValue(rp) as Array : null; if (datas == null) return;
                Type ssao = null; foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) { ssao = asm.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion"); if (ssao != null) break; }
                if (ssao == null) return;
                foreach (var o in datas)
                {
                    var rd = o as ScriptableObject; if (rd == null) continue;
                    var featsP = rd.GetType().GetProperty("rendererFeatures"); var feats = featsP != null ? featsP.GetValue(rd) as System.Collections.IList : null; if (feats == null) continue;
                    bool has = false; foreach (var f in feats) if (f != null && f.GetType() == ssao) has = true;
                    if (has) continue;
                    var feat = ScriptableObject.CreateInstance(ssao); feat.name = "ScreenSpaceAmbientOcclusion";
                    AssetDatabase.AddObjectToAsset(feat, rd); feats.Add(feat);
                    string guid; long id; if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out guid, out id))
                    { var mapF = rd.GetType().GetField("m_RendererFeatureMap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); var map = mapF != null ? mapF.GetValue(rd) as List<long> : null; if (map != null) map.Add(id); }
                    var validate = rd.GetType().GetMethod("ValidateRendererFeatures", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public); if (validate != null) validate.Invoke(rd, null);
                    EditorUtility.SetDirty(rd); AssetDatabase.SaveAssets();
                    Debug.Log("RaceLimit: ambient occlusion added to " + rd.name + " (it's on with Graphics: High and Ultra)");
                }
            }
            catch (Exception e) { Debug.Log("RaceLimit: couldn't add ambient occlusion (" + e.Message + "). To add it by hand: the URP Renderer asset → Add Renderer Feature → Screen Space Ambient Occlusion."); }
        }

        // every circuit exported from the web game: folder in Tracks/, and the scene's name
        public static readonly string[,] Circuits = { { "melbourne", "Melbourne" }, { "shanghai", "Shanghai" }, { "suzuka", "Suzuka" }, { "miami", "Miami" }, { "montreal", "Montreal" }, { "monte-carlo", "Monaco" }, { "catalunya", "Barcelona" }, { "spielberg", "Spielberg" }, { "silverstone", "Silverstone" }, { "spa-francorchamps", "Spa" }, { "hungaroring", "Hungaroring" }, { "zandvoort", "Zandvoort" }, { "monza", "Monza" }, { "madring", "Madrid" }, { "baku", "Baku" }, { "kuala-lumpur", "Sepang" }, { "singapore", "Singapore" }, { "austin", "Austin" }, { "mexico-city", "Mexico City" }, { "interlagos", "Sao Paulo" }, { "las-vegas", "Las Vegas" }, { "lusail", "Lusail" }, { "yas-marina-circuit", "Abu Dhabi" }, { "sakhir", "Bahrain" }, { "jeddah", "Jeddah" } };

        [MenuItem("RaceLimit/Build all circuits", priority = 3)]
        public static void BuildAll()
        {
            if (!HasGltfast()) { Build("spa-francorchamps", "Spa"); return; } // (asks to install glTFast)
            int n = Circuits.GetLength(0);
            if (!EditorUtility.DisplayDialog("RaceLimit", "Build a scene for each of the " + n + " circuits?\n\nThe first time, Unity has to import every circuit's model (20 to 70 MB each), which can take a few minutes per circuit, and the project's Library folder grows by a few GB. You can cancel part-way and carry on later: circuits already built are kept. To try just one first, use RaceLimit > Build one circuit.", "Build them all", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int done = 0; var missing = new List<string>();
            try
            {
                for (int i = 0; i < n; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("RaceLimit · building all circuits", Circuits[i, 1] + " (" + (i + 1) + " of " + n + ")", i / (float)n)) break;
                    if (BuildScene(Circuits[i, 0], Circuits[i, 1], false)) done++; else missing.Add(Circuits[i, 1]);
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            BuildMenu();
            EditorSceneManager.OpenScene(OUT + "/Scenes/" + RaceSettings.MenuScene + ".unity");
            Debug.Log("RaceLimit: built " + done + " circuits" + (missing.Count > 0 ? "; couldn't build: " + string.Join(", ", missing.ToArray()) : "") + ". The main menu is open: press Play.");
        }

        [MenuItem("RaceLimit/Build one circuit/01 Melbourne", priority = 40)] static void B0() { Build("melbourne", "Melbourne"); }
        [MenuItem("RaceLimit/Build one circuit/02 Shanghai", priority = 41)] static void B1() { Build("shanghai", "Shanghai"); }
        [MenuItem("RaceLimit/Build one circuit/03 Suzuka", priority = 42)] static void B2() { Build("suzuka", "Suzuka"); }
        [MenuItem("RaceLimit/Build one circuit/04 Miami", priority = 43)] static void B3() { Build("miami", "Miami"); }
        [MenuItem("RaceLimit/Build one circuit/05 Montreal", priority = 44)] static void B4() { Build("montreal", "Montreal"); }
        [MenuItem("RaceLimit/Build one circuit/06 Monaco", priority = 45)] static void B5() { Build("monte-carlo", "Monaco"); }
        [MenuItem("RaceLimit/Build one circuit/07 Barcelona", priority = 46)] static void B6() { Build("catalunya", "Barcelona"); }
        [MenuItem("RaceLimit/Build one circuit/08 Spielberg", priority = 47)] static void B7() { Build("spielberg", "Spielberg"); }
        [MenuItem("RaceLimit/Build one circuit/09 Silverstone", priority = 48)] static void B8() { Build("silverstone", "Silverstone"); }
        [MenuItem("RaceLimit/Build one circuit/10 Spa", priority = 49)] static void B9() { Build("spa-francorchamps", "Spa"); }
        [MenuItem("RaceLimit/Build one circuit/11 Hungaroring", priority = 50)] static void B10() { Build("hungaroring", "Hungaroring"); }
        [MenuItem("RaceLimit/Build one circuit/12 Zandvoort", priority = 51)] static void B11() { Build("zandvoort", "Zandvoort"); }
        [MenuItem("RaceLimit/Build one circuit/13 Monza", priority = 52)] static void B12() { Build("monza", "Monza"); }
        [MenuItem("RaceLimit/Build one circuit/14 Madrid", priority = 53)] static void B13() { Build("madring", "Madrid"); }
        [MenuItem("RaceLimit/Build one circuit/15 Baku", priority = 54)] static void B14() { Build("baku", "Baku"); }
        [MenuItem("RaceLimit/Build one circuit/16 Sepang", priority = 55)] static void B15() { Build("kuala-lumpur", "Sepang"); }
        [MenuItem("RaceLimit/Build one circuit/17 Singapore", priority = 56)] static void B16() { Build("singapore", "Singapore"); }
        [MenuItem("RaceLimit/Build one circuit/18 Austin", priority = 57)] static void B17() { Build("austin", "Austin"); }
        [MenuItem("RaceLimit/Build one circuit/19 Mexico City", priority = 58)] static void B18() { Build("mexico-city", "Mexico City"); }
        [MenuItem("RaceLimit/Build one circuit/20 Sao Paulo", priority = 59)] static void B19() { Build("interlagos", "Sao Paulo"); }
        [MenuItem("RaceLimit/Build one circuit/21 Las Vegas", priority = 60)] static void B20() { Build("las-vegas", "Las Vegas"); }
        [MenuItem("RaceLimit/Build one circuit/22 Lusail", priority = 61)] static void B21() { Build("lusail", "Lusail"); }
        [MenuItem("RaceLimit/Build one circuit/23 Abu Dhabi", priority = 62)] static void B22() { Build("yas-marina-circuit", "Abu Dhabi"); }
        [MenuItem("RaceLimit/Build one circuit/24 Bahrain", priority = 63)] static void B23() { Build("sakhir", "Bahrain"); }
        [MenuItem("RaceLimit/Build one circuit/25 Jeddah", priority = 64)] static void B24() { Build("jeddah", "Jeddah"); }

        [MenuItem("RaceLimit/Build main menu", priority = 2)]
        public static void BuildMenuItem() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { BuildMenu(); } }

        public static void Build(string slug, string sceneName)
        {
            AddAmbientOcclusion();
            if (!HasGltfast())
            {
                if (EditorUtility.DisplayDialog("RaceLimit", "The circuit and car are glTF models, so Unity's glTF importer (glTFast) has to be installed first. Install it now? (Then run Build again.)", "Install", "Cancel")) InstallGltfast();
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                EditorUtility.DisplayProgressBar("RaceLimit", "Building the " + sceneName + " scene…", 0.1f);
                if (!BuildScene(slug, sceneName, true)) return;
                // (the menu is made again every time, so it always has the latest screens and every era's car)
                BuildMenu(sceneName);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // one circuit's scene; false if its files couldn't be loaded
        static bool BuildScene(string slug, string sceneName, bool tell)
        {
            string dir = PKG + "/Tracks/" + slug + "/", glbPath = TrackGlb(slug);
            var trackAsset = LoadModel(glbPath);
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(dir + slug + ".track.json");
            if (trackAsset == null || json == null || CarAsset() == null)
            {
                string what = "Couldn't load " + (trackAsset == null ? glbPath : json == null ? dir + slug + ".track.json" : PKG + "/Cars/car_2026.glb") + ". Check the Console for import errors.";
                if (tell) EditorUtility.DisplayDialog("RaceLimit", what, "OK"); else Debug.LogWarning("RaceLimit: " + what);
                return false;
            }
            var scene = NewScene();
            // ---- the circuit ----
            var track = (GameObject)PrefabUtility.InstantiatePrefab(trackAsset);
            track.name = "Track · " + sceneName;
            // (colliders are added by TrackInfo each time the game starts, so a re-exported model can't leave the track hollow;
            // and no static batching: it swaps each piece's mesh for one combined mesh, which the colliders can't use)
            var info = track.AddComponent<TrackInfo>(); info.trackJson = json; info.model = track.transform;
            info.Load();
            AddGame(info);
            SaveAndList(scene, sceneName, info, false);
            MusicFolder();
            return true;
        }

        // where the music exported from MuseScore goes (see RLCore)
        static void MusicFolder()
        {
            string dir = OUT + "/Resources/RL_Music"; if (Directory.Exists(dir)) return;
            Directory.CreateDirectory(dir);
            File.WriteAllText(dir + "/Put the music here.txt", "Put the audio exported from MuseScore here (File > Export > MP3 or OGG).\nThe game finds each piece by words in its file name, so the names MuseScore gives them work as they are:\n  Main Theme, Full Throttle, Dusk   the main menu's three songs, taking turns\n  Garage, Loading, Formation (or Starting Grid), Pause, Replay, Podium\n  Win Sting, Pole Position, Race Finish, Retired\nThere is no music while driving.\n");
            AssetDatabase.ImportAsset(dir + "/Put the music here.txt");
        }

        // ---- the pieces every scene shares ----

        public static readonly int[] EraYears = { 1998, 2009, 2014, 2017, 2022, 2026 };
        public static GameObject EraAsset(int year) { string mine = MY_CARS + "car_" + year + ".glb"; return LoadModel(System.IO.File.Exists(mine) ? mine : PKG + "/Cars/car_" + year + ".glb"); }

        // ---- your own versions of the models (edited in Blender): used instead of the package's when they're there,
        // and never touched by an update of the package ----
        public const string MY_TRACKS = OUT + "/MyTracks/", MY_CARS = OUT + "/MyCars/";
        public static string TrackGlb(string slug) { string mine = MY_TRACKS + slug + ".glb"; return System.IO.File.Exists(mine) ? mine : PKG + "/Tracks/" + slug + "/" + slug + ".glb"; }

        [MenuItem("RaceLimit/My models/Copy this scene's circuit to edit", false, 300)]
        static void CopyCircuit()
        {
            var ti = UnityEngine.Object.FindAnyObjectByType<TrackInfo>();
            string slug = ti != null && ti.trackJson != null ? JsonUtility.FromJson<TrackInfo.Data>(ti.trackJson.text).slug : null;
            if (string.IsNullOrEmpty(slug)) { EditorUtility.DisplayDialog("RaceLimit", "Open a circuit's scene first (RaceLimit > Build one circuit).", "OK"); return; }
            CopyForEditing(PKG + "/Tracks/" + slug + "/" + slug + ".glb", MY_TRACKS + slug + ".glb");
        }
        [MenuItem("RaceLimit/My models/Copy the cars to edit", false, 301)]
        static void CopyCars() { foreach (int y in EraYears) CopyForEditing(PKG + "/Cars/car_" + y + ".glb", MY_CARS + "car_" + y + ".glb", false); EditorUtility.RevealInFinder(MY_CARS); }
        [MenuItem("RaceLimit/My models/Show my models folder", false, 302)]
        static void ShowMine() { System.IO.Directory.CreateDirectory(MY_TRACKS); System.IO.Directory.CreateDirectory(MY_CARS); AssetDatabase.Refresh(); EditorUtility.RevealInFinder(OUT + "/MyTracks"); }
        static void CopyForEditing(string from, string to, bool reveal = true)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(to));
            if (System.IO.File.Exists(to) && !EditorUtility.DisplayDialog("RaceLimit", to + " is already there (your edited copy). Replace it with the original?", "Replace", "Keep mine")) return;
            System.IO.File.Copy(System.IO.Path.GetFullPath(from), to, true); AssetDatabase.Refresh();
            if (reveal) { EditorUtility.RevealInFinder(to); EditorUtility.DisplayDialog("RaceLimit", "Copied to " + to + ".\n\nOpen it in Blender (File > Import > glTF 2.0), change it, and export it back over the same file (File > Export > glTF 2.0, .glb). Then build the circuit again: your version is used from now on. Delete the file to go back to the original.\n\nThe full guide: the package's MODDING.md.", "OK"); }
        }
        public static GameObject CarAsset() { return EraAsset(2026) ?? LoadModel(PKG + "/Cars/car.glb"); }
        // the chosen era's model and the team's colours go on at the start of a session (or in the menu)
        static CarGarage AddGarage(GameObject root, bool performance)
        {
            var g = root.AddComponent<CarGarage>(); g.applyPerformance = performance;
            var models = new List<GameObject>(); var years = new List<int>(); var mine = new List<bool>();
            foreach (int y in EraYears) { var m = EraAsset(y); if (m != null) { models.Add(m); years.Add(y); mine.Add(System.IO.File.Exists(MY_CARS + "car_" + y + ".glb")); } }
            g.eraModels = models.ToArray(); g.eraYears = years.ToArray(); g.eraMine = mine.ToArray();
            return g;
        }

        // an empty scene with the sun, the sky and the lighting
        public static Scene NewScene()
        {
            Directory.CreateDirectory(OUT + "/Scenes"); Directory.CreateDirectory(OUT + "/Generated"); Directory.CreateDirectory(OUT + "/Resources");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); KeepShaders();
            var sunGo = new GameObject("Sun"); var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.7f; sun.color = new Color(1f, 0.96f, 0.9f); sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.85f;
            sunGo.transform.rotation = Quaternion.Euler(42f, -40f, 0f);
            RenderSettings.sun = sun;
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader) { name = "RL_Sky" };
                sky.SetFloat("_SunSize", 0.035f); sky.SetFloat("_AtmosphereThickness", 0.9f); sky.SetColor("_SkyTint", new Color(0.55f, 0.62f, 0.72f)); sky.SetColor("_GroundColor", new Color(0.4f, 0.42f, 0.42f)); sky.SetFloat("_Exposure", 1.25f);
                RenderSettings.skybox = SaveAsset(sky, OUT + "/Generated/RL_Sky.mat");
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.82f); RenderSettings.ambientEquatorColor = new Color(0.52f, 0.54f, 0.52f); RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.24f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.00045f; RenderSettings.fogColor = new Color(0.74f, 0.79f, 0.85f);
            return scene;
        }

        // Materials the game makes while it runs (RLLook, RLSky, RLTrees) use shaders that a built game would leave out, as no
        // asset asks for them: one saved material for each, with the switches they use, keeps them in.
        static void KeepShaders()
        {
            Keep("Universal Render Pipeline/Complex Lit", "RL_Keep_Lacquer", "_CLEARCOAT");
            Keep("Universal Render Pipeline/Lit", "RL_Keep_Ground", "_NORMALMAP", "_DETAIL_SCALED", "_METALLICSPECGLOSSMAP");
            Keep("Universal Render Pipeline/Lit", "RL_Keep_Steel", "_NORMALMAP", "_DETAIL_SCALED");
            Keep("Universal Render Pipeline/Lit", "RL_Keep_Water", "_NORMALMAP", "_DETAIL_MULX2");
            Keep("Universal Render Pipeline/Lit", "RL_Keep_Leaves", "_ALPHATEST_ON");
            Keep("Skybox/Panoramic", "RL_Keep_Sky");
        }
        static void Keep(string shader, string name, params string[] on)
        {
            string path = OUT + "/Resources/" + name + ".mat"; if (File.Exists(path)) return; var sh = Shader.Find(shader); if (sh == null) return;
            var m = new Material(sh) { name = name, enableInstancing = true }; foreach (var k in on) m.EnableKeyword(k); SaveAsset(m, path);
        }

        // the car on the grid, the game (input, timing, display, Tecpro) and the camera
        public static RaceCar AddGame(TrackInfo info)
        {
            var carRoot = new GameObject("PlayerCar");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(CarAsset()); model.transform.SetParent(carRoot.transform, false);
            model.name = CarGarage.ModelName;
            // (the car should face +Z: if the importer turned it round, turn it back)
            float zf = 0, zr = 0;
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) { if (t.name.StartsWith("RL_Wheel_F")) zf += t.position.z; else if (t.name.StartsWith("RL_Wheel_R")) zr += t.position.z; }
            if (zf < zr) model.transform.localRotation = Quaternion.Euler(0, 180, 0);
            carRoot.AddComponent<Rigidbody>();
            var box = carRoot.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.62f, 0.1f); box.size = new Vector3(1.8f, 0.5f, 5.2f);
            var car = carRoot.AddComponent<RaceCar>();
            AddGarage(carRoot, true);
            SetLayer(carRoot, 2); // (Ignore Raycast: the wheels' rays don't hit the car itself)
            var grid = info.PoseAt(-40, info.data.half * 0.4f, 0.45f);
            carRoot.transform.SetPositionAndRotation(grid.position, grid.rotation);

            var game = new GameObject("RaceLimit");
            var input = game.AddComponent<CarInput>(); var session = game.AddComponent<RaceSession>(); var hud = game.AddComponent<RaceHud>();
            session.track = info; session.car = car; session.input = input; car.input = input; hud.session = session; hud.car = car;
            hud.barlow500 = LoadFont("Barlow_500Medium"); hud.barlow600 = LoadFont("Barlow_600SemiBold"); hud.barlow700 = LoadFont("Barlow_700Bold"); hud.barlowCondensed700 = LoadFont("BarlowCondensed_700Bold"); hud.jetBrainsMono600 = LoadFont("JetBrainsMono_600SemiBold");
            var tec = game.AddComponent<TecproBarrier>(); tec.track = info; tec.car = car;
            // (saved as an asset, so a build keeps its shader and it can be changed in the editor)
            tec.blockMaterial = SaveMat(TecproBarrier.Textured("blocks", 0.38f, false), "RL_TecproBlocks");
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); cam.nearClipPlane = 0.1f; cam.farClipPlane = 6000f; cam.fieldOfView = 58f;
            camGo.AddComponent<AudioListener>();
            var chase = camGo.AddComponent<ChaseCamera>(); chase.car = car; chase.eyeZ = info.data.carEyeZ;
            camGo.transform.position = grid.position - grid.rotation * Vector3.forward * 6.2f + Vector3.up * 1.9f; camGo.transform.LookAt(grid.position + Vector3.up * 0.9f);
            UrpCameraExtras(camGo);
            UrpShadows();
            return car;
        }

        public static Font LoadFont(string file) { return AssetDatabase.LoadAssetAtPath<Font>(PKG + "/Fonts/" + file + ".ttf"); }

        // save the scene, put it in the build (after the menu) and in the menu's list of circuits
        public static void SaveAndList(Scene scene, string sceneName, TrackInfo info, bool built)
        {
            string path = OUT + "/Scenes/" + sceneName + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            AddToBuild(path, false);
            if (info != null && info.data != null)
            {
                var list = ReadList(); var entries = list.tracks.Where(t => t.scene != sceneName).ToList();
                entries.Add(TrackRegistry.Describe(info.data, sceneName, built));
                list.tracks = entries.ToArray(); WriteList(list);
            }
            Debug.Log("RaceLimit: built " + path + ". Press Play to drive" + (MenuExists() ? ", or open the RaceLimit Menu scene to start from the menu." : "."));
        }

        static void AddToBuild(string path, bool first)
        {
            var list = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            var item = new EditorBuildSettingsScene(path, true);
            if (first) list.Insert(0, item); else { int at = list.FindIndex(s => s.path.EndsWith("/" + RaceSettings.MenuScene + ".unity")); list.Insert(at >= 0 ? at + 1 : 0, item); }
            EditorBuildSettings.scenes = list.ToArray();
        }

        const string ListPath = OUT + "/Resources/" + TrackRegistry.ResourceName + ".json";
        static TrackList ReadList()
        {
            if (!File.Exists(ListPath)) return new TrackList();
            var l = JsonUtility.FromJson<TrackList>(File.ReadAllText(ListPath)); return l != null && l.tracks != null ? l : new TrackList();
        }
        static void WriteList(TrackList l) { Directory.CreateDirectory(OUT + "/Resources"); File.WriteAllText(ListPath, JsonUtility.ToJson(l)); AssetDatabase.ImportAsset(ListPath); }

        static bool MenuExists() { return File.Exists(OUT + "/Scenes/" + RaceSettings.MenuScene + ".unity"); }

        // ---- the main menu scene: a dark studio with the car on a turntable, filmed for the Race weekend card ----
        public static void BuildMenu(string reopen = null)
        {
            var carAsset = CarAsset(); if (carAsset == null) { Debug.LogError("RaceLimit: couldn't load the car model for the menu"); return; }
            Directory.CreateDirectory(OUT + "/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.2f); RenderSettings.skybox = null; RenderSettings.fog = false;
            // the floor, the car, the lights
            // the studio: a dark floor that disappears into black, one big light from the front, a cooler one from behind
            var dark = new Color(0.028f, 0.03f, 0.034f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = dark; RenderSettings.fogStartDistance = 11f; RenderSettings.fogEndDistance = 24f;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.45f, 0.5f); RenderSettings.ambientEquatorColor = new Color(0.26f, 0.27f, 0.29f); RenderSettings.ambientGroundColor = new Color(0.1f, 0.1f, 0.11f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.name = "Studio floor"; floor.transform.localScale = new Vector3(8, 1, 8);
            floor.GetComponent<Renderer>().sharedMaterial = SaveMat(TrackMaterials.Lit(new Color(0.12f, 0.125f, 0.135f), 0.35f), "RL_StudioFloor");
            var turntable = new GameObject("Turntable");
            var car = (GameObject)PrefabUtility.InstantiatePrefab(carAsset); car.transform.SetParent(turntable.transform, false);
            car.name = CarGarage.ModelName;
            float zf = 0, zr = 0;
            foreach (var t in car.GetComponentsInChildren<Transform>(true)) { if (t.name.StartsWith("RL_Wheel_F")) zf += t.position.z; else if (t.name.StartsWith("RL_Wheel_R")) zr += t.position.z; }
            if (zf < zr) car.transform.localRotation = Quaternion.Euler(0, 180, 0);
            turntable.transform.rotation = Quaternion.Euler(0, 140, 0);
            StudioLight(new Vector3(48, -42, 0), 1.7f, new Color(1f, 0.95f, 0.88f), true);
            StudioLight(new Vector3(28, 140, 0), 0.9f, new Color(0.74f, 0.82f, 1f), false);
            StudioLight(new Vector3(20, 25, 0), 0.45f, Color.white, false);
            // the camera that films the car (behind the menus: MainMenu moves it), and the one that draws the menu on the screen
            var studioGo = new GameObject("Studio camera"); var studio = studioGo.AddComponent<Camera>();
            studio.clearFlags = CameraClearFlags.SolidColor; studio.backgroundColor = dark; studio.fieldOfView = 31; studio.nearClipPlane = 0.1f; studio.farClipPlane = 100;
            studioGo.transform.position = new Vector3(-2.1f, 1.3f, -10.4f); studioGo.transform.rotation = Quaternion.LookRotation(new Vector3(0, -0.075f, 1));
            UrpCameraExtras(studioGo);
            var screenGo = new GameObject("Main Camera") { tag = "MainCamera" }; var sc = screenGo.AddComponent<Camera>();
            sc.clearFlags = CameraClearFlags.SolidColor; sc.backgroundColor = new Color(0.043f, 0.05f, 0.07f); sc.cullingMask = 0; sc.depth = 10; screenGo.AddComponent<AudioListener>();
            var menu = new GameObject("RaceLimit Menu").AddComponent<MainMenu>();
            menu.studioCamera = studio; menu.turntable = turntable.transform;
            menu.garage = AddGarage(turntable, false);
            menu.barlow500 = LoadFont("Barlow_500Medium"); menu.barlow600 = LoadFont("Barlow_600SemiBold"); menu.barlow700 = LoadFont("Barlow_700Bold"); menu.barlowCondensed700 = LoadFont("BarlowCondensed_700Bold"); menu.jetBrainsMono600 = LoadFont("JetBrainsMono_600SemiBold");
            string path = OUT + "/Scenes/" + RaceSettings.MenuScene + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            AddToBuild(path, true);
            Debug.Log("RaceLimit: built " + path + " (the first scene in the build). Press Play here to start from the menu.");
            if (reopen != null) EditorSceneManager.OpenScene(OUT + "/Scenes/" + reopen + ".unity");
        }

        static void StudioLight(Vector3 euler, float intensity, Color c, bool shadows)
        {
            var go = new GameObject("Studio light"); var l = go.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = intensity; l.color = c; l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            go.transform.rotation = Quaternion.Euler(euler);
        }

        static GameObject LoadModel(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) { AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); go = AssetDatabase.LoadAssetAtPath<GameObject>(path); }
            return go;
        }

        public static Material SaveMat(Material m, string name) { return SaveAsset(m, OUT + "/Generated/" + name + ".mat"); }

        public static T SaveAsset<T>(T obj, string path) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) { EditorUtility.CopySerialized(obj, existing); EditorUtility.SetDirty(existing); return existing; }
            AssetDatabase.CreateAsset(obj, path); return obj;
        }

        static void SetLayer(GameObject go, int layer) { go.layer = layer; foreach (Transform c in go.transform) SetLayer(c.gameObject, layer); }

        // URP, when it's the active pipeline: post-processing and anti-aliasing on the camera, shadows drawn further out.
        // (Done by name so this still compiles in a project without URP.)
        static void UrpCameraExtras(GameObject camGo)
        {
            var t = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (t == null) return;
            var data = camGo.GetComponent(t); if (data == null) data = camGo.AddComponent(t);
            Set(data, "renderPostProcessing", true);
            var aa = t.GetProperty("antialiasing");
            if (aa != null) { try { aa.SetValue(data, Enum.Parse(aa.PropertyType, "SubpixelMorphologicalAntiAliasing")); } catch { } }
        }

        static void UrpShadows()
        {
            var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            QualitySettings.shadowDistance = 300f;
            if (rp == null) return;
            Set(rp, "shadowDistance", 300f); Set(rp, "shadowCascadeCount", 4);
            EditorUtility.SetDirty(rp);
        }

        static void Set(object o, string prop, object value)
        {
            var p = o.GetType().GetProperty(prop);
            if (p != null && p.CanWrite) { try { p.SetValue(o, value); } catch { } }
        }
    }
}
