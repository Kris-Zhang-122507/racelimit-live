using UnityEngine;

namespace RaceLimit
{
    // One of the other cars in a race, as you see and hear it. It doesn't run the full physics: RaceLogic decides
    // where it is (along the lap and across the track, or along the pit lane) and how fast it goes; this puts the
    // model there, resting on the ground, turns its wheels, spins it round when it spins, and plays its engine.
    // It is solid, so the player's car can hit it. The safety car is one of these too.
    public class AiCar : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<AiCar> All = new System.Collections.Generic.List<AiCar>(); // (every one that's out there now)
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public string team, code; public int number;
        [System.NonSerialized] public RaceLogic.Car rc;
        [System.NonSerialized] public Color colour = Color.white;

        Rigidbody rb; Transform[] spins; Transform[] steers; Quaternion[] steerRest; float spinAngle, wheelR = 0.352f;
        const float AXLE = 1.65f; float offSmooth, slopeSmooth, leanSmooth; bool placed; float yawOff; static readonly RaycastHit[] hits = new RaycastHit[12];
        AudioSource engine; float gearTop = 1; int gear = 1;

        CarGarage garage; CarShape shape;
        public void Setup(GameObject[] eraModels, int[] eraYears, bool[] eraMine, int era, TeamInfo t, string driver, int layer)
        {
            team = t.name; code = driver; colour = t.body;
            gameObject.layer = layer;
            Body(layer);
            var g = gameObject.AddComponent<CarGarage>(); g.applyPerformance = false; g.wheelDisplay = false; g.eraModels = eraModels; g.eraYears = eraYears;
            garage = g; g.Build(era, t.name);
            var near = GetComponentsInChildren<Renderer>(true); Renderer[] far = null;
            // from about 30 m on, a lighter model of the same car (a fifth of the triangles): twenty cars are a lot for a
            // laptop's graphics. Too small on screen to see: not drawn at all.
            bool mine = false; for (int i = 0; i < eraYears.Length && i < eraMine.Length; i++) if (eraYears[i] == g.era && eraMine[i]) mine = true;
            var light = mine ? null : Resources.Load<GameObject>("RL_Far/car_" + g.era);
            if (light != null)
            {
                var go = Instantiate(light, transform, false); go.name = "RL_Model (far)"; float zf = 0, zr = 0;
                foreach (var p in go.GetComponentsInChildren<Transform>(true)) { p.gameObject.layer = layer; if (p.name.StartsWith("RL_Wheel_F")) zf += transform.InverseTransformPoint(p.position).z; else if (p.name.StartsWith("RL_Wheel_R")) zr += transform.InverseTransformPoint(p.position).z; }
                if (zf < zr) go.transform.localRotation = Quaternion.Euler(0, 180, 0);
                CarGarage.Paint(go.transform, t); far = go.GetComponentsInChildren<Renderer>(true);
            }
            FindParts(); RLFlaps.Build(gameObject);
            RLLook.Gloss(transform); RLLook.CarDetail(transform, null, this);
            var lod = gameObject.AddComponent<LODGroup>();
            lod.SetLODs(far == null ? new[] { new LOD(0.012f, near) } : new[] { new LOD(0.16f, near), new LOD(0.012f, far) }); lod.RecalculateBounds();
        }

        // the safety car or the medical car (a third of a metre longer, and taller): their own models (or a plain stand-in), no livery
        public SignalLights signals;
        public void SetupSafetyCar(GameObject model, int layer, bool medical = false)
        {
            team = medical ? "Medical car" : "Safety car"; code = medical ? "MC" : "SC"; float ext = medical ? 0.34f : 0, up = medical ? 0.09f : 0; colour = new Color(0.95f, 0.95f, 0.97f);
            gameObject.layer = layer; Body(layer);
            foreach (var q in new[] { new[] { 0.97f, 0.27f, 0.86f, -2.32f - ext, 2.34f }, new[] { 0.6f, 0.86f, 1.28f + up, -1.2f - ext, 0.55f } }) { var box = gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, (q[1] + q[2]) / 2, (q[3] + q[4]) / 2); box.size = new Vector3(q[0] * 2, q[2] - q[1], q[4] - q[3]); } // (body and cabin)
            if (model != null) { var m = Instantiate(model, transform); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.name = "Model"; }
            else
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(b.GetComponent<Collider>()); b.transform.SetParent(transform, false); b.transform.localPosition = new Vector3(0, 0.75f, 0); b.transform.localScale = new Vector3(1.95f, 0.9f, 4.6f);
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(bar.GetComponent<Collider>()); bar.transform.SetParent(transform, false); bar.transform.localPosition = new Vector3(0, 1.28f, 0); bar.transform.localScale = new Vector3(1.3f, 0.12f, 0.25f); bar.name = "RL_LightBar";
            }
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            FindParts(); signals = gameObject.AddComponent<SignalLights>(); signals.Build();
        }

        void Body(int layer)
        {
            rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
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

        static int made; readonly int skidId = made++; // (which car, for its tyre marks)

        // put the car where its numbers say it is (along the lap, across the track), resting on the ground, pointing along its path
        public void Place(TrackInfo track, float dt)
        {
            float L = track.length; int n = track.N;
            float sm = rc.s % L; if (sm < 0) sm += L;
            float fi = sm / L * n; int i0 = track.Wrap(Mathf.FloorToInt(fi)), i1 = track.Wrap(i0 + 1); float f = fi - Mathf.Floor(fi);
            Vector3 c = Vector3.Lerp(track.centre[i0], track.centre[i1], f), fw = Vector3.Slerp(track.forward[i0], track.forward[i1], f), lf = Vector3.Slerp(track.left[i0], track.left[i1], f);
            if (rc.trouble == 3 && rc.v > 0.5f && dt > 0) { if (shape == null) shape = GetComponent<CarShape>(); TecproBarrier.Hit(shape, i0); } // (crashing: its nose leaves a mark in the Tecpro)
            // (pointing a little across the track while it moves sideways)
            yawOff = Mathf.Lerp(yawOff, rc.v > 3 ? Mathf.Atan2(rc.latRate, Mathf.Max(rc.v, 8f)) : 0, 1f - Mathf.Exp(-dt * 8f));
            Vector3 dir = (fw + lf * Mathf.Tan(yawOff)).normalized;
            Vector3 a = track.centre[track.Wrap(i0 - 1)], b = track.centre[track.Wrap(i0 + 2)];
            PlaceAt(c + lf * rc.lat, dir, (b.y - a.y) / Mathf.Max(0.5f, new Vector2(b.x - a.x, b.z - a.z).magnitude), dt);
        }

        // the height of the ground here: the surface nearest where the road should be
        static Collider under;
        static float Ground(Vector3 p, out Vector3 n)
        {
            under = null; n = Vector3.up; float gy = p.y, bd = 0.6f;
            int nh = Physics.RaycastNonAlloc(p + Vector3.up * 2.5f, Vector3.down, hits, 7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int h = 0; h < nh; h++) { var hit = hits[h]; if (hit.rigidbody != null || hit.normal.y < 0.55f) continue; float dd = Mathf.Abs(hit.point.y - p.y); if (dd < bd) { bd = dd; gy = hit.point.y; n = hit.normal; under = hit.collider; } }
            return gy;
        }

        // ...or anywhere, given the point and the way it faces (the pit lane), on the ground nearest that height
        // (roadSlope: how steeply the road climbs there)
        public void PlaceAt(Vector3 p, Vector3 dir, float roadSlope, float dt)
        {
            // The ground under the front and the rear axle (the surface nearest the road's own height), and the car standing
            // on both: its nose follows the hill. What's smoothed is only how far the ground is from the road's own height
            // (a kerb, a strip of run-off), never the height itself: smoothing that left the cars up to half a metre in the
            // road, or above it, wherever a fast bit climbs or drops.
            Vector3 flat = new Vector3(dir.x, 0, dir.z); flat = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.forward;
            Vector3 nF, nR; float gF = Ground(p + (flat + Vector3.up * roadSlope) * AXLE, out nF), gR = Ground(p - (flat + Vector3.up * roadSlope) * AXLE, out nR);
            float off = (gF + gR) * 0.5f - p.y, slope = (gF - gR) / (2f * AXLE); Vector3 nn = (nF + nR).normalized;
            // (which way the ground leans, sideways only: the slope along the car comes from the two axles)
            Vector3 side = Vector3.Cross(Vector3.up, flat); float lean = -Vector3.Dot(nn, side) / Mathf.Max(0.3f, nn.y);
            if (!placed || dt <= 0) { offSmooth = off; slopeSmooth = slope; leanSmooth = lean; placed = true; }
            float k = 1f - Mathf.Exp(-dt * 16f), ks = 1f - Mathf.Exp(-dt * 30f);
            offSmooth = Mathf.Lerp(offSmooth, off, k); slopeSmooth = Mathf.Lerp(slopeSmooth, slope, ks); leanSmooth = Mathf.Lerp(leanSmooth, lean, k);
            p.y += offSmooth;
            dir = (flat + Vector3.up * slopeSmooth).normalized; Vector3 upNow = Vector3.Cross(dir, side + Vector3.up * leanSmooth).normalized; if (upNow.y < 0) upNow = -upNow;
            if (rc != null && Mathf.Abs(rc.yaw) > 0.001f) dir = Quaternion.AngleAxis(rc.yaw * Mathf.Rad2Deg, Vector3.up) * dir; // (spinning)
            dir = Vector3.ProjectOnPlane(dir, upNow).normalized; if (dir.sqrMagnitude < 0.5f) dir = Vector3.forward;
            var rot = Quaternion.LookRotation(dir, upNow);
            if (dt <= 0 || rb == null) { transform.SetPositionAndRotation(p, rot); if (rb != null) { rb.position = p; rb.rotation = rot; } }
            else { rb.MovePosition(p); rb.MoveRotation(rot); }
            // (spinning, sliding wide or getting away from the grid, it leaves its rubber on the road)
            if (rc != null && !rc.isSafetyCar && dt > 0)
            {
                float slide = rc.trouble == 3 || rc.trouble == 2 && Mathf.Abs(rc.yaw) > 0.05f ? 0.9f : rc.trouble == 1 ? 0.45f : rc.v < 14f && rc.v > 0.6f && rc.acc > 6f ? 0.55f : 0;
                if (rc.v < 0.5f) slide = 0; SurfaceKind on = SurfaceKind.Track; if ((rc.trouble != 0 || Mathf.Abs(rc.lat) > 4.2f) && under != null) { var sf = under.GetComponent<RLSurface>(); if (sf != null) on = sf.kind; } Vector3 r = Vector3.Cross(upNow, dir); int id = 16 + skidId * 4;
                for (int i = 0; i < 4; i++) { bool front = i < 2; if (front && rc.trouble < 2) continue; RLSkids.Mark(id + i, p + dir * (front ? AXLE : -AXLE) + r * (i % 2 == 0 ? -0.78f : 0.78f), upNow, front ? 0.3f : 0.4f, slide, on); }
            }
            if (rc != null) spinAngle = (spinAngle + rc.v / wheelR * Mathf.Rad2Deg * dt) % 360f;
        }

        void LateUpdate()
        {
            if (garage != null && rc != null) garage.Tyres(rc.compound);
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
