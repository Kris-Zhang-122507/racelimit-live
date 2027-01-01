using UnityEngine;

namespace RaceLimit
{
    // Puts the chosen car on the PlayerCar (and on the menu's turntable): the model for its era (1998 … 2026), painted
    // in the chosen team's colours, with that era's weight, power, downforce and grip. Also turns the steering wheel
    // with the front wheels and keeps the display on it up to date (gear, speed, delta, battery) in the cockpit view.
    // The era models are set by the editor when it builds a scene; the liveries are in Resources/RL_Liveries.
    [DefaultExecutionOrder(-200)]
    public class CarGarage : MonoBehaviour
    {
        public GameObject[] eraModels = new GameObject[0];
        public int[] eraYears = new int[0];
        [Tooltip("Which of them are your own versions (Assets/RaceLimit/MyCars): those are used at every distance")] public bool[] eraMine = new bool[0];
        [Tooltip("Off on the menu's turntable: only the look changes there")] public bool applyPerformance = true;
        [Tooltip("Set to -1 if the steering wheel turns the wrong way")] public float steeringSign = 1f;
        [Tooltip("How far the steering wheel turns for the front wheels' angle")] public float steeringRatio = 4.2f;
        public bool wheelDisplay = true;

        [System.NonSerialized] public int era; [System.NonSerialized] public string team;
        public const string ModelName = "RL_Model";
        Transform model, steering; Quaternion steeringRest; float steeringDir = 1f;
        Renderer screen; float screenAt;
        RaceCar car; RaceSession session; ChaseCamera chase;
        // the 2026 car's numbers, which the other eras are worked out from
        float baseCl, baseClS, baseCd, baseCdS, baseMuF, baseMuRS, baseMuRD; Vector3 baseInertia; bool gotBase;

        void Awake()
        {
            car = GetComponent<RaceCar>();
            Build(RaceSettings.Era, RaceSettings.Team);
        }

        public void Build(int wantEra, string wantTeam)
        {
            GameObject prefab = null; int year = wantEra;
            for (int i = 0; i < eraModels.Length && i < eraYears.Length; i++) if (eraYears[i] == wantEra && eraModels[i] != null) prefab = eraModels[i];
            // the model that's there already (the one the scene was built with)
            if (model == null) { var t = transform.Find(ModelName); if (t == null && transform.childCount > 0 && prefab == null) t = transform.GetChild(0); model = t; }
            if (prefab != null && (model == null || era != wantEra || !built))
            {
                if (model != null) { var old = model.gameObject; old.transform.SetParent(null, false); old.SetActive(false); Destroy(old); }
                var go = Instantiate(prefab, transform, false); go.name = ModelName; model = go.transform;
                model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity;
                // (the car should face +Z: if the importer turned it round, turn it back)
                float zf = 0, zr = 0;
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) { if (t.name.StartsWith("RL_Wheel_F")) zf += transform.InverseTransformPoint(t.position).z; else if (t.name.StartsWith("RL_Wheel_R")) zr += transform.InverseTransformPoint(t.position).z; }
                if (zf < zr) model.localRotation = Quaternion.Euler(0, 180, 0);
                SetLayer(go, gameObject.layer);
            }
            else if (prefab == null) year = model != null ? (era != 0 ? era : 2026) : wantEra; // (no model for that era in this scene: keep the car that's here)
            built = true; era = year; team = wantTeam;
            if (model == null) return;
            Paint(model, GameData.Team(wantTeam)); tyresOn = -1; if (car != null) { car.paintA = GameData.Team(wantTeam).body; car.paintB = GameData.Team(wantTeam).accent; }
            steering = Find(model, "RL_Steering");
            if (steering != null)
            {
                steeringRest = steering.localRotation;
                // (the wheel turns about its own column. Turning right is clockwise for the driver: a positive turn
                // about that axis when it points back at the driver, a negative one when it points forward)
                steeringDir = transform.InverseTransformDirection(steering.TransformDirection(Vector3.forward)).z <= 0 ? 1f : -1f;
            }
            var sc = Find(model, "RL_WheelScreen"); screen = sc != null ? sc.GetComponent<Renderer>() : null;
            RLFlaps.Build(gameObject); // (2026: the wings move)
            if (GetComponent<Rigidbody>() != null) CarShape.Build(gameObject, era);  // (solid in the shape of that year's car; not on the menu's turntable)
            if (applyPerformance && car != null) Performance(GameData.Era(era));
        }
        bool built;

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var r = Find(t.GetChild(i), name); if (r != null) return r; }
            return null;
        }
        static void SetLayer(GameObject go, int layer) { go.layer = layer; foreach (Transform c in go.transform) SetLayer(c.gameObject, layer); }

        // ---- the team's colours: the livery texture on the bodywork, the two colours on the plain painted parts ----
        static readonly string[] TexProps = { "baseColorTexture", "_BaseMap", "_MainTex" }, ColProps = { "baseColorFactor", "_BaseColor", "_Color" };
        public static void Paint(Transform model, TeamInfo t)
        {
            var livery = Resources.Load<Texture2D>("RL_Liveries/" + t.name);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials; bool any = false;
                foreach (var m in shared) if (m != null && m.name.StartsWith("rl_")) any = true;
                if (!any) continue;
                var mats = r.materials; // (this car's own copies)
                foreach (var m in mats)
                {
                    if (m == null) continue;
                    if (m.name.StartsWith("rl_livery")) { if (livery != null) foreach (var p in TexProps) if (m.HasProperty(p)) m.SetTexture(p, livery); }
                    else if (m.name.StartsWith("rl_paint")) { foreach (var p in ColProps) if (m.HasProperty(p)) m.SetColor(p, t.body); }
                    else if (m.name.StartsWith("rl_accent")) { foreach (var p in ColProps) if (m.HasProperty(p)) m.SetColor(p, t.accent); }
                }
            }
            RLLook.Gloss(model);
        }

        // ---- the tyres' markings: red soft, yellow medium, white hard (Resources/RL_Tyres; the 1998 car's are grooved) ----
        int tyresOn = -1;
        public void Tyres(int compound)
        {
            compound = Mathf.Clamp(compound, 0, 4); if (compound == tyresOn) return; tyresOn = compound;
            var tx = Resources.Load<Texture2D>("RL_Tyres/" + "SMHIW"[compound] + (era == 1998 && compound < 3 ? "_grooved" : "")); if (tx == null) return;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                bool any = false; foreach (var m in r.sharedMaterials) if (m != null && m.name.StartsWith("rl_tyre")) any = true;
                if (any) foreach (var m in r.materials) if (m != null && m.name.StartsWith("rl_tyre")) foreach (var p in TexProps) if (m.HasProperty(p)) m.SetTexture(p, tx);
            }
        }

        // ---- how each era's car drives, from the 2026 car's numbers ----
        void Performance(EraInfo e)
        {
            if (!gotBase) { baseCl = car.clCorner; baseClS = car.clStraight; baseCd = car.cdCorner; baseCdS = car.cdStraight; baseMuF = car.muFront; baseMuRS = car.muRearSide; baseMuRD = car.muRearDrive; baseInertia = car.inertia; gotBase = true; }
            float m = e.mass / 800f;
            car.mass = e.mass; car.inertia = baseInertia * m;
            car.pIce = e.power; car.pErs = e.ers * 0.75f; car.pErsBoost = e.ers;
            car.clCorner = baseCl * e.downforce; car.cdCorner = baseCd * e.drag;
            // (only the 2026 car opens its wings on the straights; the others get a smaller gain, like a drag-reduction flap)
            car.clStraight = e.activeAero ? baseClS : car.clCorner * 0.93f; car.cdStraight = e.activeAero ? baseCdS : car.cdCorner * 0.84f;
            car.muFront = baseMuF * e.grip; car.muRearSide = baseMuRS * e.grip; car.muRearDrive = baseMuRD * e.grip;
            car.rpmShown = e.limiterRpm / 12500f;
            var wr = Find(model, "RL_Wheel_FL"); // (the wheels' size differs between eras: the physics rolls on the model's own)
            if (wr != null) { float y = transform.InverseTransformPoint(wr.position).y; if (y > 0.25f && y < 0.45f) car.wheelRadius = y; }
        }

        // where the driver's eyes are in each era's car, forward of the car's origin (the cockpit moved back and forth)
        public static float EyeZ(int year) { return year == 1998 ? -0.025f : year == 2009 ? 0.05f : year == 2017 || year == 2022 ? 0.25f : 0.15f; }

        void Start()
        {
            session = FindAnyObjectByType<RaceSession>(); chase = FindAnyObjectByType<ChaseCamera>();
            if (chase != null && applyPerformance && era != 0) chase.eyeZ = EyeZ(era);
        }

        void LateUpdate()
        {
            if (car != null && applyPerformance) Tyres(car.compound);
            Dash();
            if (steering != null && car != null) steering.localRotation = steeringRest * Quaternion.Euler(0, 0, steeringSign * steeringDir * car.steerAngle * steeringRatio * Mathf.Rad2Deg);
        }

        // ---- the steering wheel's display (WheelScreen draws the picture), a few times a second while you can see it ----
        // The model's own display is hidden and two panes put in the same place on the wheel: the lights, and the screen under
        // them. They are laid out here in the wheel's own space (the driver looks along its -Z, so their right is its -X),
        // which is why the picture can't come out turned round or upside down.
        WheelScreen dash; Texture2D dashTex; GameObject dashGo;
        const float DashHalf = 0.048f, DashZ = 0.0123f;
        void Dash()
        {
            if (!wheelDisplay || steering == null || car == null) return;
            bool seen = chase == null || chase.SeesWheel; if (!seen || Time.unscaledTime - screenAt < 0.05f) return; screenAt = Time.unscaledTime;
            if (dash == null) { var f = Resources.Load<TextAsset>("RL_WheelFont"); dash = new WheelScreen(f != null ? f.bytes : null); dashTex = new Texture2D(WheelScreen.W, WheelScreen.H, TextureFormat.RGBA32, true) { name = "RL_WheelScreenTex", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 }; }
            if (dashGo == null)
            {
                if (screen != null) screen.enabled = false;
                dashGo = new GameObject("Wheel display"); dashGo.transform.SetParent(steering, false); dashGo.layer = gameObject.layer; var m = new Mesh { name = "Wheel display" };
                // (which way is the driver's right, and which way the wheel faces, worked out from the car itself)
                Vector3 right = steering.InverseTransformDirection(transform.right), back = steering.InverseTransformDirection(-transform.forward);
                float r = right.x < 0 ? -DashHalf : DashHalf, l = -r, face = back.z < 0 ? -1 : 1, v = 1 - WheelScreen.LightsShare, y0 = 0.001f, y1 = 0.057f, y2 = 0.063f, y3 = 0.069f, z = DashZ * face;
                m.vertices = new[] { new Vector3(l, y0, z), new Vector3(r, y0, z), new Vector3(r, y1, z), new Vector3(l, y1, z), new Vector3(l, y2, z), new Vector3(r, y2, z), new Vector3(r, y3, z), new Vector3(l, y3, z) };
                m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, v), new Vector2(0, v), new Vector2(0, v), new Vector2(1, v), new Vector2(1, 1), new Vector2(0, 1) };
                var N = new Vector3(0, 0, face); m.normals = new[] { N, N, N, N, N, N, N, N };
                m.triangles = new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6, 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 }; // (both sides, so it shows whatever the shader does)
                dashGo.AddComponent<MeshFilter>().sharedMesh = m; var rd = dashGo.AddComponent<MeshRenderer>(); rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rd.receiveShadows = false;
                var sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Texture"); var mt = new Material(sh) { name = "RL wheel display" };
                foreach (var p in new[] { "_BaseMap", "_MainTex" }) if (mt.HasProperty(p)) mt.SetTexture(p, dashTex);
                if (mt.HasProperty("_Cull")) mt.SetFloat("_Cull", 0); rd.sharedMaterial = mt;
            }
            var d = new WheelScreen.Data { rpm = car.rpm, shiftRpm = car.shiftRpm, kmh = car.kmh, wear = car.wear, compound = car.compound, bias = car.brakeBias * 100, wingsOpen = car.straightMode, limiter = car.pitLimiter,
                gear = car.reverse ? "R" : car.kmh < 1.8f && car.throttle < 0.05f ? "N" : car.gear.ToString(), hasBattery = car.pErsBoost > 1, battery = car.batteryJ > 0 ? car.ers / car.batteryJ : 0,
                overtake = car.overtake, clipping = car.clipping, deploying = car.deploying && car.deployW > 1000, charging = car.harvesting && car.harvestW_now > 1000, lapTime = "0:00.000" };
            if (session != null) { d.lap = session.lap; d.lapTime = RaceSession.Fmt(session.running ? session.lapTime : 0); d.hasDelta = session.hasDelta; d.delta = session.delta; d.pit = session.onPit; }
            dash.Draw(d); dashTex.SetPixels32(dash.px); dashTex.Apply(true);
        }

        void OnDestroy() { if (dashTex != null) Destroy(dashTex); }
    }
}
