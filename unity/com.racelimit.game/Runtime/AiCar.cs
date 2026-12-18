using UnityEngine;

namespace RaceLimit
{
    // One of the other cars in a race, as you see and hear it. It doesn't run the full physics: RaceLogic decides
    // where it is (along the lap and across the track, or along the pit lane) and how fast it goes; this puts the
    // model there, resting on the ground, turns its wheels, spins it round when it spins, and plays its engine.
    // It is solid, so the player's car can hit it. The safety car is one of these too.
    public class AiCar : MonoBehaviour
    {
        public string team, code; public int number;
        [System.NonSerialized] public RaceLogic.Car rc;
        [System.NonSerialized] public Color colour = Color.white;

        Rigidbody rb; Transform[] spins; Transform[] steers; Quaternion[] steerRest; float spinAngle, wheelR = 0.352f;
        Vector3 upSmooth = Vector3.up; float ySmooth; bool placed; float yawOff; static readonly RaycastHit[] hits = new RaycastHit[12];
        AudioSource engine; float gearTop = 1; int gear = 1;

        public void Setup(GameObject[] eraModels, int[] eraYears, int era, TeamInfo t, string driver, int layer)
        {
            team = t.name; code = driver; colour = t.body;
            gameObject.layer = layer;
            Body(layer);
            var g = gameObject.AddComponent<CarGarage>(); g.applyPerformance = false; g.wheelDisplay = false; g.eraModels = eraModels; g.eraYears = eraYears;
            g.Build(era, t.name);
            FindParts();
            RLLook.Gloss(transform); RLLook.CarDetail(transform, null, this);
            // (too small on screen to see: not drawn at all — twenty cars are a lot for a laptop's graphics)
            var lod = gameObject.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(0.012f, GetComponentsInChildren<Renderer>(true)) }); lod.RecalculateBounds();
        }

        // the safety car: its own model (or a plain stand-in), no livery
        public void SetupSafetyCar(GameObject model, int layer)
        {
            team = "Safety car"; code = "SC"; colour = new Color(0.95f, 0.95f, 0.97f);
            gameObject.layer = layer; Body(layer);
            if (model != null) { var m = Instantiate(model, transform); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.name = "Model"; }
            else
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(b.GetComponent<Collider>()); b.transform.SetParent(transform, false); b.transform.localPosition = new Vector3(0, 0.75f, 0); b.transform.localScale = new Vector3(1.95f, 0.9f, 4.6f);
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(bar.GetComponent<Collider>()); bar.transform.SetParent(transform, false); bar.transform.localPosition = new Vector3(0, 1.28f, 0); bar.transform.localScale = new Vector3(1.3f, 0.12f, 0.25f); bar.name = "RL_LightBar";
            }
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            FindParts();
        }

        void Body(int layer)
        {
            rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var box = gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.62f, 0.1f); box.size = new Vector3(1.8f, 0.5f, 5.2f);
        }

        void FindParts()
        {
            var sp = new System.Collections.Generic.List<Transform>(); var stl = new System.Collections.Generic.List<Transform>();
            foreach (var c in GetComponentsInChildren<Transform>(true))
            {
                if (c.name.StartsWith("RL_WheelSpin_")) sp.Add(c);
                else if (c.name.StartsWith("RL_Wheel_F")) stl.Add(c);
                if (c.name == "RL_Wheel_FL") { float y = transform.InverseTransformPoint(c.position).y; if (y > 0.25f && y < 0.45f) wheelR = y; }
            }
            spins = sp.ToArray(); steers = stl.ToArray(); steerRest = new Quaternion[steers.Length]; for (int i = 0; i < steers.Length; i++) steerRest[i] = steers[i].localRotation;
            foreach (var cam in GetComponentsInChildren<Camera>(true)) cam.enabled = false;
            foreach (var al in GetComponentsInChildren<AudioListener>(true)) al.enabled = false;
        }

        // ---- its engine: one shared loop of engine sound (made by RLEngine at the start), pitched by its revs, heard from where it is ----
        public void Sound(AudioClip loop, float loopRpm, float[] gearTops, float rpmShown)
        {
            if (loop == null) return;
            engine = gameObject.AddComponent<AudioSource>(); engine.clip = loop; engine.loop = true; engine.spatialBlend = 1f; engine.dopplerLevel = 0.7f;
            engine.rolloffMode = AudioRolloffMode.Logarithmic; engine.minDistance = 7f; engine.maxDistance = 400f; engine.volume = 0; engine.priority = 160;
            engine.time = Random.value * loop.length; engine.Play();
            this.loopRpm = loopRpm; this.gearTops = gearTops; this.rpmShown = rpmShown;
        }
        float loopRpm = 10500, rpmShown = 1; float[] gearTops;
        void Update()
        {
            if (engine == null || rc == null) return;
            // a rough gearbox: up at 11,800, down at 8,200 (the revs of the 2026 car; older engines rev higher)
            float kmh = rc.v * 3.6f;
            if (gearTops != null && gearTops.Length > 0)
            {
                gear = Mathf.Clamp(gear, 1, gearTops.Length);
                float r = 12000f * kmh / gearTops[gear - 1];
                if (r > 11800 && gear < gearTops.Length) gear++; else if (gear > 1 && 12000f * kmh / gearTops[gear - 2] < 8200) gear--;
                gearTop = gearTops[gear - 1];
            }
            float rpm = Mathf.Max(4200f, 12000f * kmh / gearTop) * rpmShown;
            bool on = rc.acc > -2f && rc.v > 1f;
            engine.pitch = Mathf.Clamp(rpm / loopRpm, 0.3f, 2.2f);
            float vol = (rc.retired || !gameObject.activeInHierarchy) ? 0 : (on ? 0.85f : 0.45f) * (0.55f + 0.45f * Mathf.Clamp01(rpm / (12000f * rpmShown)));
            engine.volume = Mathf.MoveTowards(engine.volume, vol, Time.deltaTime * 3f);
        }

        // put the car where its numbers say it is (along the lap, across the track), resting on the ground, pointing along its path
        public void Place(TrackInfo track, float dt)
        {
            float L = track.length; int n = track.N;
            float sm = rc.s % L; if (sm < 0) sm += L;
            float fi = sm / L * n; int i0 = track.Wrap(Mathf.FloorToInt(fi)), i1 = track.Wrap(i0 + 1); float f = fi - Mathf.Floor(fi);
            Vector3 c = Vector3.Lerp(track.centre[i0], track.centre[i1], f), fw = Vector3.Slerp(track.forward[i0], track.forward[i1], f), lf = Vector3.Slerp(track.left[i0], track.left[i1], f);
            // (pointing a little across the track while it moves sideways)
            yawOff = Mathf.Lerp(yawOff, rc.v > 3 ? Mathf.Atan2(rc.latRate, Mathf.Max(rc.v, 8f)) : 0, 1f - Mathf.Exp(-dt * 8f));
            Vector3 dir = (fw + lf * Mathf.Tan(yawOff)).normalized;
            PlaceAt(c + lf * rc.lat, dir, track.centre[i0].y, dt);
        }

        // ...or anywhere, given the point and the way it faces (the pit lane), on the ground nearest that height
        public void PlaceAt(Vector3 p, Vector3 dir, float roadY, float dt)
        {
            Vector3 up = Vector3.up; float gy = p.y;
            int nh = Physics.RaycastNonAlloc(p + Vector3.up * 2.5f, Vector3.down, hits, 7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); float bd = 0.6f;
            for (int h = 0; h < nh; h++) { var hit = hits[h]; if (hit.rigidbody != null || hit.normal.y < 0.55f) continue; float dd = Mathf.Abs(hit.point.y - p.y); if (dd < bd) { bd = dd; gy = hit.point.y; up = hit.normal; } }
            if (!placed) { ySmooth = gy; upSmooth = up; placed = true; }
            float k = 1f - Mathf.Exp(-dt * 14f);
            ySmooth = dt <= 0 ? gy : Mathf.Lerp(ySmooth, gy, k); upSmooth = dt <= 0 ? up : Vector3.Slerp(upSmooth, up, k).normalized;
            p.y = ySmooth;
            if (rc != null && Mathf.Abs(rc.yaw) > 0.001f) dir = Quaternion.AngleAxis(rc.yaw * Mathf.Rad2Deg, Vector3.up) * dir; // (spinning)
            dir = Vector3.ProjectOnPlane(dir, upSmooth).normalized; if (dir.sqrMagnitude < 0.5f) dir = Vector3.forward;
            var rot = Quaternion.LookRotation(dir, upSmooth);
            if (dt <= 0 || rb == null) { transform.SetPositionAndRotation(p, rot); if (rb != null) { rb.position = p; rb.rotation = rot; } }
            else { rb.MovePosition(p); rb.MoveRotation(rot); }
            if (rc != null) spinAngle = (spinAngle + rc.v / wheelR * Mathf.Rad2Deg * dt) % 360f;
        }

        void LateUpdate()
        {
            if (spins == null) return;
            for (int i = 0; i < spins.Length; i++) if (spins[i] != null) spins[i].localRotation = Quaternion.Euler(spinAngle, 0, 0);
            for (int i = 0; i < steers.Length; i++) if (steers[i] != null && steers[i] != (i < spins.Length ? spins[i] : null)) steers[i].localRotation = steerRest[i] * Quaternion.Euler(0, Mathf.Clamp(yawOff * Mathf.Rad2Deg * 2.5f, -18, 18), 0);
        }

        void OnCollisionEnter(Collision c)
        {
            // hit by the player's car
            if (rc != null && !rc.isSafetyCar && c.rigidbody != null && c.rigidbody.GetComponent<RaceCar>() != null) RaceDirector.Contact(this, c.relativeVelocity.magnitude);
        }
    }
}
