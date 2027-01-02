using UnityEngine;

namespace RaceLimit
{
    // The car: a Rigidbody on four ray-cast wheels. Each wheel has a spring and damper, and a tyre whose grip
    // comes from its load (weight + downforce, less sensitive the harder it's pressed), its slip angle (a Pacejka
    // "magic formula" curve) and the surface under it (RLSurface). Drive and braking share the same grip (friction
    // ellipse), but steering comes first: what a tyre needs to follow the steering is kept back from the brakes, so the
    // car always turns when you ask it to and simply slows down less while it does. Power unit, gears, battery, aero modes, ABS, traction
    // control and the stability help follow the web game (physics.js). Numbers are a 2026 car, roughly.
    [RequireComponent(typeof(Rigidbody))]
    public class RaceCar : MonoBehaviour
    {
        [Header("Car")]
        public float mass = 800f;
        public float frontWeight = 0.45f;          // share of the weight on the front axle
        public float cgHeight = 0.28f;             // centre of mass above the ground
        public Vector3 inertia = new Vector3(1100f, 1150f, 260f); // pitch, yaw, roll (kg m²)

        [Header("Aero (lift and drag coefficient × area, m²)")]
        public float clCorner = 5.2f, cdCorner = 1.3f, clStraight = 3.4f, cdStraight = 0.72f;
        public float aeroFront = 0.43f;            // share of the downforce on the front axle

        [Header("Power unit")]
        public float pIce = 400e3f, pErs = 260e3f, pErsBoost = 350e3f, batteryJ = 4e6f, harvestW = 350e3f, efficiency = 0.92f;
        public float[] gearTops = { 100, 140, 176, 211, 246, 281, 317, 356 }; // km/h at 12,000 rpm
        public float shiftRpm = 11800f, limiterRpm = 12500f, idleRpm = 4000f;

        [Header("Tyres and suspension")]
        // Set up like the web game's car: at the limit it runs wide (understeers) rather than spinning. The wide rear
        // tyres have a lot more sideways grip than the fronts and don't lose it past their limit (cRear 1), and
        // traction control and ABS always leave the tyres enough grip to keep turning.
        // the compound (0 soft, 1 medium, 2 hard, 3 intermediate, 4 full wet) and how worn the set is (0 new … 1 finished): softs grip more and wear
        // quicker. Worn tyres lose up to 11 % of their grip. A pit stop fits a new set (RaceSession).
        public int compound = 1;
        [System.NonSerialized] public float wear;
        public static readonly string[] CompoundNames = { "Soft", "Medium", "Hard", "Intermediate", "Wet" };
        [System.NonSerialized] public float standing; // (how deep in standing water it is, 0 to 1: the tyres float on it at speed)
        [System.NonSerialized] public float water; // (how wet the road is under it, 0 to 1: RLWeather, from RaceSession)
        static readonly float[] CompGrip = { 1.035f, 1f, 0.97f, 1f, 1f }, CompWearPerKm = { 0.013f, 0.0085f, 0.006f, 0.0075f, 0.0065f };
        public float TyreGrip { get { return CompGrip[Mathf.Clamp(compound, 0, 4)] * (1f - 0.11f * wear * wear) * RLWeather.Grip(compound, water); } }
        public void FitTyres(int c) { compound = Mathf.Clamp(c, 0, 4); wear = 0; tyres.New(TyreSet.BLANKET); }
        // how warm they are, and their flat spots (TyreSet); wheel order: front left, front right, rear left, rear right
        [System.NonSerialized] public readonly TyreSet tyres = new TyreSet(); public float TyreHeat { get { return tyres.mode == 0 ? 0 : tyres.State(compound); } } public float worstFlat { get { return tyres.mode == 0 ? 0 : tyres.WorstFlat; } }
        // ---- damage (Settings → race rules): hitting a barrier or another car breaks the front wing (less grip at the
        // front: the car pushes wide) and bends the car (less downforce, more drag). A new nose at a pit stop mends it. ----
        [System.NonSerialized] public float wingDamage, damage; [System.NonSerialized] public int damageMode; // 0 off, 1 light (slower, never out of the race), 2 full
        [System.NonSerialized] public float worstHit; float lastHitT = -9f;
        public System.Action<float, bool> onHit;     // (how hard, in m/s; whether it was another car)
        public void Repair() { wingDamage = 0; damage = 0; worstHit = 0; }
        // ---- a race start with the clutch (Settings → race rules): held, the car can't move and the engine revs freely;
        // let go at the right revs for a clean getaway ----
        [System.NonSerialized] public bool holdForLaunch; float freeRpm, launchT, launchDrive = 1f, launchGrip = 1f;
        public static int LaunchQuality(float rpm) { return rpm < 7000 ? 0 : rpm < 9500 ? 1 : rpm <= 11500 ? 2 : 3; } // bogged down, slow, clean, wheelspin
        public void Launch(int q) { holdForLaunch = false; launchT = q == 2 ? 0 : q == 3 ? 1.1f : q == 1 ? 0.7f : 1.3f; launchDrive = q == 0 ? 0.45f : q == 1 ? 0.8f : 1f; launchGrip = q == 3 ? 0.62f : 1f; }
        public float muFront = 2.22f;                 // front tyres, any direction
        public float muRearSide = 2.72f;              // rear tyres, sideways
        public float muRearDrive = 2.0f;             // rear tyres, driving and braking (traction-limited off the line)
        public float loadSensitivity = 0.04f;         // grip lost for each extra "static load" pressed on (0.04 = 4 %)
        public float bFront = 15f, cFront = 1.42f, bRear = 19f, cRear = 1.0f; // slip curve shape
        public float springRate = 110000f, damping = 7000f, bumpStop = 0.065f;
        public float wheelRadius = 0.352f;
        public float steerLock = 0.34f;            // radians at the front wheels, at low speed

        [Header("Driver aids")]
        // (off unless Settings → Brake lock-ups is on: with it off a wheel never locks, whatever the other aids are set to)
        public bool lockUps = false;
        public bool autoGears = true, abs = true, tractionControl = true, stabilityHelp = true;
        [Range(0.5f, 0.7f)] public float brakeBias = 0.62f;

        [Header("State (read only)")]
        public int gear = 1;
        public float rpm, kmh, ers, steerAngle, throttle, brake;
        public bool reverse, deploying, harvesting, overtake, clipping, straightMode, pitLimiter;
        public bool absActive, tcActive, stabilityActive, lockFront, lockRear, wheelspin;
        public float deployW, harvestW_now;
        // Behind another car (RaceDirector says how close, from RaceLogic.Wake): `tow` is the hole it leaves in the air, less drag
        // on the straights; `dirtyAir` is how stirred up that air is, less grip from the wings in the fast corners, the front
        // wing's most of all. Both 0 to 1.
        [System.NonSerialized] public float tow, dirtyAir;
        const float TOW_DRAG = 0.28f, DIRTY_CL = 0.09f, DIRTY_FRONT = 0.02f; // (the tow is worth what the other cars get from it)
        [System.NonSerialized] public float rpmShown = 1f; // (older engines rev higher: what the display shows is rpm × this)
        public SurfaceKind[] wheelSurface = new SurfaceKind[4];
        public bool offTrack;
        public int wheelsDown;
        public float lateralG, longitudinalG;

        public CarInput input;
        public Rigidbody body { get; private set; }

        // ---- what the debug display shows (RLDebug); written down only while it's on (`record`) ----
        public struct WheelInfo
        {
            public bool down, locked; public SurfaceKind on;
            public float travel, load, still;     // how far the spring is squashed (m), the weight on the tyre now and standing still (N)
            public float grip, side, along, slip; // the most it can hold, what it's holding sideways and along (N), its slip angle (rad)
            public Vector3 at, sideWay, alongWay; // where it touches and which way those two point, as the car sees them
        }
        public struct Touch { public Vector3 at, n; public float push, t; public bool car; }                    // one moment of touching something (n: away from it)
        public class HitInfo { public float t, dv, counted, speed, up, high; public string what; public bool front, other; } // one hit: m/s, and how high it threw the car
        [System.NonSerialized] public bool record;
        [System.NonSerialized] public readonly WheelInfo[] info = new WheelInfo[4];
        [System.NonSerialized] public readonly System.Collections.Generic.List<Touch> touches = new System.Collections.Generic.List<Touch>();
        [System.NonSerialized] public readonly System.Collections.Generic.List<HitInfo> hits = new System.Collections.Generic.List<HitInfo>();
        [System.NonSerialized] public float downforce, dragForce, engineW, brakeShare;
        public static float MaxTravel { get { return MAX_TRAVEL; } }
        void Note(float dv, float counted, string what, bool front, bool other) { if (!record) return; hits.Add(new HitInfo { t = Time.time, dv = dv, counted = counted, what = what, front = front, other = other, speed = preVel.magnitude }); if (hits.Count > 40) hits.RemoveAt(0); }
        string hitWhat = "";

        class Wheel
        {
            public Transform pivot, spin;
            public bool front, left;
            public Vector3 restLocal;   // wheel centre at rest, in the car's frame
            public Quaternion pivotRest;
            public float compression, lastCompression, load, grip, gripX, spinAngle, fy, staticLoad, overT;
            public bool grounded, locked;
            public RaycastHit hit;
            public SurfaceKind surface;
        }
        Wheel[] wheels;
        float wheelbase = 3.4f, aDist = 1.87f, bDist = 1.53f;
        float shiftT, revT;
        const float MAX_UP = 0.3f, MAX_TRAVEL = 0.16f;   // (how far above its resting point a wheel accepts ground, and the most the spring is counted as squashed)
        readonly RaycastHit[] rayHits = new RaycastHit[12];
        const float G = 9.81f, RHO = 1.225f, RAY_UP = 1.2f; // (the wheels look for the ground from well above the axle, so a dip or a lump can't put the ray's start below the road)

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (input == null) input = FindAnyObjectByType<CarInput>();
            Time.fixedDeltaTime = 1f / 200f; // (stiff springs and tyres need small steps)
            FindWheels();
            body.mass = mass;
            body.linearDamping = 0f; body.angularDamping = 0.05f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxAngularVelocity = 20f;
            body.maxDepenetrationVelocity = 2f; // (two cars overlapping are eased apart; the usual 10 m/s flicks them)
            // centre of mass between the axles by the weight split, low down
            float zF = 0, zR = 0; int nf = 0, nr = 0;
            foreach (var w in wheels) { if (w.front) { zF += w.restLocal.z; nf++; } else { zR += w.restLocal.z; nr++; } }
            if (nf > 0 && nr > 0) { zF /= nf; zR /= nr; wheelbase = Mathf.Abs(zF - zR); aDist = wheelbase * (1 - frontWeight); bDist = wheelbase * frontWeight; }
            body.centerOfMass = new Vector3(0f, cgHeight, zF - aDist);
            body.inertiaTensor = inertia; body.inertiaTensorRotation = Quaternion.identity;
            foreach (var w in wheels) w.staticLoad = mass * G * (w.front ? frontWeight : 1 - frontWeight) / 2f;
            ers = batteryJ;
            Physics.queriesHitBackfaces = true; // (a ground piece facing the wrong way still holds the car up)
            // what's solid: shapes that follow the bodywork, clear of the road so kerbs and bumps can't snag them
            { var g = GetComponent<CarGarage>(); CarShape.Build(gameObject, g != null && g.era != 0 ? g.era : RaceSettings.Era); }
        }

        void FindWheels()
        {
            var list = new System.Collections.Generic.List<Wheel>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("RL_Wheel_") || t.name.Length < 11) continue;
                string tag = t.name.Substring(9, 2);
                var w = new Wheel { pivot = t, front = tag[0] == 'F', left = tag[1] == 'L', pivotRest = t.localRotation };
                w.spin = FindChild(t, "RL_WheelSpin_") ?? (t.childCount > 0 ? t.GetChild(0) : t);
                w.restLocal = transform.InverseTransformPoint(t.position);
                list.Add(w);
            }
            if (list.Count != 4)
            {
                Debug.LogWarning("RaceLimit: expected 4 wheels named RL_Wheel_FL/FR/RL/RR, found " + list.Count + "; using default positions");
                list.Clear();
                for (int k = 0; k < 4; k++) { bool f = k < 2, l = k % 2 == 0; list.Add(new Wheel { front = f, left = l, restLocal = new Vector3(l ? -0.78f : 0.78f, wheelRadius, f ? 1.7f : -1.7f) }); }
            }
            // (the order FL, FR, RL, RR, to match the HUD)
            list.Sort((a, b) => (a.front ? 0 : 2) + (a.left ? 0 : 1) - ((b.front ? 0 : 2) + (b.left ? 0 : 1)));
            wheels = list.ToArray();
        }

        static Transform FindChild(Transform t, string prefix)
        {
            for (int i = 0; i < t.childCount; i++) { var c = t.GetChild(i); if (c.name.StartsWith(prefix)) return c; var r = FindChild(c, prefix); if (r != null) return r; }
            return null;
        }

        public void Teleport(Pose pose)
        {
            body.position = pose.position; body.rotation = pose.rotation;
            transform.SetPositionAndRotation(pose.position, pose.rotation); touches.Clear();
            body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; preVel = preSpin = Vector3.zero; touchT = -9f; hitT = -1f; tow = dirtyAir = 0;
            gear = 1; rpm = idleRpm; reverse = false; steerAngle = 0; throttle = brake = 0;
        }

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        float IceShape(float r) { return r < 10500 ? Mathf.Clamp(0.3f + 0.7f * (r - 4000) / 6500, 0.3f, 1f) : r < limiterRpm ? 1 - (r - 10500) / 2000 * 0.08f : 0; }

        bool wantUp, wantDown, wantAero;
        void Update()
        {
            if (input == null) return;
            if (input.gearUp) wantUp = true;
            if (input.gearDown) wantDown = true;
            if (input.aero) wantAero = true;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (Time.time - touchT < HIT_CALM) Calm(false);
            HitOver();
            Vector3 up = transform.up, fwd = transform.forward;
            Vector3 lv = transform.InverseTransformDirection(body.linearVelocity);
            float u = lv.z, yawRate = transform.InverseTransformDirection(body.angularVelocity).y;
            kmh = Mathf.Max(0, u) * 3.6f;

            // ---- pedals and steering (keys squeeze the throttle in over ~0.2 s and steer at a steady rate) ----
            float thrIn = input ? Mathf.Clamp01(input.throttle) : 0, brkIn = input ? Mathf.Clamp01(input.brake) : 0, steerIn = input ? Mathf.Clamp(input.steer, -1, 1) : 0;
            bool analog = input && input.analog;
            float thrRate = thrIn > throttle ? (analog ? 14 : 5) : 16;
            throttle += (thrIn - throttle) * Mathf.Clamp01(dt * thrRate);
            brake += (brkIn - brake) * Mathf.Clamp01(dt * 18);
            // reverse: stop, keep holding the brake a moment, then the brake pedal backs up
            // (it used to need less than 0.6 m/s while the brakes let go at 0.6: on a slope the car crept at just that
            // speed for ever and never went into reverse; a trigger resting at a few per cent stopped it too)
            if (!reverse && Mathf.Abs(u) < 1.2f && brkIn > 0.3f && brkIn > thrIn + 0.2f && !holdForLaunch) { revT += dt; if (revT > 0.25f) { reverse = true; gear = 1; } } else if (!reverse) revT = 0;
            if (reverse && (thrIn > 0.15f && thrIn > brkIn || u > 2.5f)) { reverse = false; revT = 0; }

            float dMax = steerLock / (1 + Mathf.Max(0, u - 8) / (analog ? 36 : 27)) + 0.14f * Mathf.Clamp01(1 - Mathf.Abs(u) / 14);
            float target = steerIn * dMax;
            stabilityActive = false;
            if (stabilityHelp && u > 8)
            {
                // never ask the front tyres for more than their best slip angle (measured from where the front is really going)
                float betaF = Mathf.Atan2(lv.x + yawRate * aDist, u), t0 = target;
                target = Mathf.Clamp(target, Mathf.Max(-dMax * 1.6f, betaF - 0.135f), Mathf.Min(dMax * 1.6f, betaF + 0.135f));
                if (steerIn == 0) { float rearSlide = Mathf.Atan2(lv.x - yawRate * bDist, u); if (Mathf.Abs(rearSlide) > 0.06f) target += Mathf.Clamp(rearSlide * 0.6f, -0.08f, 0.08f); }
                if (Mathf.Abs(target - t0) > 0.02f) stabilityActive = true;
            }
            bool back = Mathf.Abs(target) < Mathf.Abs(steerAngle) || target * steerAngle < 0;
            float rate = analog ? 5f * steerLock : Mathf.Max(0.55f, 2.3f / (1 + Mathf.Max(0, u) / 30)) * (back ? 1.7f : 1);
            steerAngle = Mathf.MoveTowards(steerAngle, target, rate * dt);

            // ---- gears and revs ----
            if (shiftT > 0) shiftT -= dt;
            float rpmRaw = 12000f * kmh / gearTops[Mathf.Clamp(gear, 1, 8) - 1];
            if (autoGears && !reverse)
            {
                if (gear < 8 && rpmRaw > shiftRpm) { gear++; shiftT = 0.04f; }
                else if (gear > 1 && 12000f * kmh / gearTops[gear - 2] < (brake > 0.1f ? 11000f : 8200f)) { gear--; shiftT = 0.03f; }
            }
            else if (!reverse)
            {
                if (wantUp && gear < 8) { gear++; shiftT = 0.04f; }
                if (wantDown && gear > 1 && 12000f * kmh / gearTops[gear - 2] < limiterRpm) { gear--; shiftT = 0.03f; }
            }
            wantUp = wantDown = false;
            rpmRaw = 12000f * kmh / gearTops[gear - 1];
            rpm = Mathf.Max(idleRpm + throttle * 3000 * (1 - Smooth(0, 60, kmh)), Mathf.Min(rpmRaw, limiterRpm + 50));
            // (clutch in: the engine revs freely with the throttle: up fast, down a little slower, bouncing off the limiter)
            if (holdForLaunch)
            {
                float revTo = idleRpm + thrIn * (limiterRpm + 200 - idleRpm); if (freeRpm < idleRpm) freeRpm = idleRpm;
                freeRpm += (revTo - freeRpm) * Mathf.Clamp01(dt * (revTo > freeRpm ? 6.5f : 3.2f)); if (freeRpm > limiterRpm) freeRpm = limiterRpm - 450f;
                rpm = freeRpm;
            }
            else freeRpm = 0;
            if (launchT > 0) { launchT -= dt; if (launchT <= 0) { launchDrive = 1f; launchGrip = 1f; } }

            // ---- aero: straight mode on the straights at full throttle, back to corner mode on the brakes ----
            if (!straightMode && throttle > 0.95f && kmh > 170 && Mathf.Abs(lateralG) < 0.8f && Mathf.Abs(steerAngle) < 0.02f) straightMode = true;
            else if (straightMode && (brake > 0.05f || throttle < 0.6f || Mathf.Abs(steerAngle) > 0.04f)) straightMode = false;
            if (wantAero) { straightMode = !straightMode && brake < 0.05f; wantAero = false; }
            float cl = straightMode ? clStraight : clCorner, cd = straightMode ? cdStraight : cdCorner;
            float q = 0.5f * RHO * u * u;
            Vector3 frontAxle = transform.TransformPoint(new Vector3(0, 0.2f, body.centerOfMass.z + aDist)), rearAxle = transform.TransformPoint(new Vector3(0, 0.2f, body.centerOfMass.z - bDist));
            cl *= 1f - 0.3f * Mathf.Clamp01(damage); cd *= 1f + 0.15f * Mathf.Clamp01(damage);
            cd *= 1f - TOW_DRAG * Mathf.Clamp01(tow); cl *= 1f - DIRTY_CL * Mathf.Clamp01(dirtyAir); float aeroFront = this.aeroFront - DIRTY_FRONT * Mathf.Clamp01(dirtyAir);
            body.AddForceAtPosition(-up * q * cl * aeroFront * (1f - 0.55f * Mathf.Clamp01(wingDamage)), frontAxle);
            body.AddForceAtPosition(-up * q * cl * (1 - aeroFront), rearAxle);
            downforce = q * cl; dragForce = 0.5f * RHO * body.linearVelocity.sqrMagnitude * cd;
            if (standing > 0) body.AddForce(-body.linearVelocity * (body.linearVelocity.magnitude * 0.38f * standing)); // (ploughing through it)
            if (body.linearVelocity.sqrMagnitude > 0.01f) body.AddForceAtPosition(-body.linearVelocity.normalized * 0.5f * RHO * body.linearVelocity.sqrMagnitude * cd, transform.TransformPoint(body.centerOfMass + Vector3.up * 0.15f));

            // ---- power unit (2026: the electric motor fades from 290 km/h and is gone at 355) ----
            overtake = input && input.boost && ers > 0.08f * batteryJ && throttle > 0.5f && !pitLimiter;
            float vmaxErs = 355f / 3.6f, taperFrom = overtake ? 325f : 290f, taper = Mathf.Clamp01((vmaxErs - u) / ((355f - taperFrom) / 3.6f));
            deploying = throttle > 0.9f && ers > 0 && u > 3 && !reverse;
            float iceW = throttle * pIce * IceShape(rpm) * (rpmRaw > limiterRpm ? 0 : 1);
            float soc = ers / batteryJ, mode = soc > 0.7f ? 1 : soc > 0.25f ? 0.25f + (soc - 0.25f) / 0.45f * 0.75f : soc;
            float ersW = deploying ? (overtake ? pErsBoost : pErs * mode) * taper : 0;
            clipping = throttle > 0.9f && u > 318f / 3.6f && ers < 0.45f * batteryJ;
            float clipW = clipping ? 130e3f * Mathf.Clamp01((u - 318f / 3.6f) / 5f) : 0;
            float drive = shiftT > 0.02f ? 0 : efficiency * (iceW + ersW - clipW) / Mathf.Max(u, 4);
            if (throttle < 0.05f && u > 2) drive = -(350 + 1100 * (rpm / 12000f)); // engine braking
            if (pitLimiter && u > 79.5f / 3.6f && drive > 0) drive = 0;
            if (reverse) drive = u > -10f ? -8000 * brake : 0;
            if (holdForLaunch) drive = 0; else if (drive > 0) drive *= launchDrive;
            float brakeTotal = Mathf.Abs(u) > 0.5f && !reverse && !holdForLaunch ? brake : 0;
            // the pit limiter holds 80 km/h: no power above it, and it brings a car that came in too fast down to it
            if (pitLimiter && u > 80.5f / 3.6f) brakeTotal = Mathf.Max(brakeTotal, Mathf.Clamp((u * 3.6f - 80f) / 25f, 0.08f, 0.5f));

            // ---- wheels: first where each one touches and how hard it's pressed down ----
            absActive = tcActive = lockFront = lockRear = wheelspin = false; offTrack = true;
            float dFront = 0, dRear = 0, rearLoad = 0, floats = RLWeather.Floats(compound, standing, body.linearVelocity.magnitude);
            for (int k = 0; k < wheels.Length; k++)
            {
                var w = wheels[k];
                Vector3 mount = transform.TransformPoint(w.restLocal + Vector3.up * RAY_UP);
                float maxLen = RAY_UP + wheelRadius + 0.09f;
                // The ground is the highest surface under the wheel that's within its reach: no more than MAX_UP above
                // where the tyre rests. Anything higher (a piece of run-off from another part of the track, the edge of a
                // building, a barrier's top) isn't ground: before, the first thing the ray met counted, so a surface up to
                // a metre above the road squashed the spring through its stop in one step and fired the car into the air.
                int nh = Physics.RaycastNonAlloc(mount, -up, rayHits, maxLen, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); // (the car itself is on Ignore Raycast)
                int best = -1; float bestD = float.MaxValue, minD = RAY_UP + wheelRadius - MAX_UP;
                for (int h = 0; h < nh; h++) { float dd = rayHits[h].distance; if (dd >= minD && dd < bestD && rayHits[h].normal.y > 0.55f) { bestD = dd; best = h; } }
                w.grounded = best >= 0;
                if (!w.grounded) { w.compression = 0; w.lastCompression = -1f; w.load = 0; w.grip = w.gripX = 0; w.fy = 0; continue; }
                w.hit = rayHits[best];
                w.compression = Mathf.Min(RAY_UP + wheelRadius - w.hit.distance, MAX_TRAVEL);
                // How fast the spring is being squashed. A wheel that has just found the ground wasn't squashed from nothing in
                // one step, it's coming down as fast as the car is: counted the other way, the damper alone threw the car up
                // after a hit had tipped it.
                float cvel = w.lastCompression < 0 ? Mathf.Max(0, -Vector3.Dot(body.GetPointVelocity(w.hit.point), up)) : (w.compression - w.lastCompression) / dt;
                cvel = Mathf.Clamp(cvel, -5f, 5f); w.lastCompression = w.compression;
                float fz = Mathf.Max(0, springRate * w.compression + damping * cvel);
                if (w.compression > bumpStop) fz += 400000f * (w.compression - bumpStop);
                if (w.compression > bumpStop * 0.97f && preVel.sqrMagnitude > 55f * 55f) RLFx.Floor(transform.TransformPoint(0, 0.03f, w.front ? 0.9f : -1.1f), preVel, Mathf.Clamp01((w.compression / bumpStop - 0.97f) / 0.25f), w.hit.point.y); // (the skid blocks under the floor)
                // (a wheel shoved a long way up, by a step in the ground or by the car being knocked down on it, holds enough
                // in its spring to throw the car over the barriers. It lifts the car back to its height, no faster: the
                // force fades out as the car comes up at more than about 1 m/s. Kerbs and bumps never get near that.)
                float rise = w.compression > bumpStop ? Mathf.Max(-cvel, Vector3.Dot(body.GetPointVelocity(w.hit.point), w.hit.normal)) : -cvel; // (past its travel the spring reads the same however deep it is, so there the car's own speed says)
                if (rise > 0.8f) fz *= Mathf.Clamp01(1f - (rise - 0.8f) / 0.6f);
                w.load = fz;
                body.AddForceAtPosition(up * fz, w.hit.point + up * wheelRadius * 0.5f);
                var surf = w.hit.collider ? w.hit.collider.GetComponent<RLSurface>() : null;
                w.surface = surf ? surf.kind : SurfaceKind.Track; wheelSurface[k] = w.surface;
                if (!RLSurface.OffTrack(w.surface)) offTrack = false;
                float sens = Mathf.Clamp(1 - loadSensitivity * (fz / Mathf.Max(1, w.staticLoad) - 1), 0.8f, 1.05f), sg = sens * RLSurface.Grip(w.surface) * fz;
                sg *= TyreGrip * floats * tyres.Grip(k, compound); if (water > 0) sg *= RLSurface.WhenWet(w.surface, water);
                w.grip = (w.front ? muFront : muRearSide) * sg;   // the most sideways force this tyre can make
                w.gripX = (w.front ? muFront : muRearDrive) * sg; // ...and along the car
                if (w.front) dFront += w.gripX; else { dRear += w.gripX; rearLoad += fz; }
            }
            // The brakes: a full pedal asks for just what the tyres can take. A key is all or nothing, so on the keyboard full
            // means a touch under locking; only the last bit of a trigger's travel goes over it. The split follows the
            // load on each axle (as the driver sets it for the big stops), moved by the brake bias: forwards of 62% the
            // fronts lock sooner, backwards the rears do. (Before, 62% of everything went to the front whatever the load
            // on it, so without ABS every firm stop locked the front wheels.)
            float gripAll = dFront + dRear, share = gripAll > 0 ? dFront / gripAll : 0.6f;
            float biasNow = Mathf.Clamp(share + (brakeBias - 0.62f) * 0.9f, 0.3f, 0.85f), pedal = brakeTotal * (!analog ? 0.93f : brakeTotal < 0.92f ? 1f : 1f + (brakeTotal - 0.92f) * 0.5f);
            brakeShare = biasNow; engineW = iceW;
            // ---- then the tyre forces ----
            float usedDrive = 0; wheelsDown = 0; foreach (var w in wheels) if (w.grounded) wheelsDown++;
            for (int k = 0; k < wheels.Length; k++)
            {
                var w = wheels[k];
                if (!w.grounded && record) info[k] = new WheelInfo { on = w.surface, still = w.staticLoad, at = w.restLocal + Vector3.down * (wheelRadius + 0.06f), sideWay = Vector3.right, alongWay = Vector3.forward };
                if (!w.grounded) { RLSkids.Mark(k, Vector3.zero, Vector3.up, 0, 0, SurfaceKind.Track); continue; }
                float D = w.grip, fz = w.load; // (D: sideways grip)
                Vector3 n = w.hit.normal;
                Vector3 heading = w.front ? Quaternion.AngleAxis(steerAngle * Mathf.Rad2Deg, up) * fwd : fwd;
                Vector3 wf = Vector3.ProjectOnPlane(heading, n).normalized, wr = Vector3.Cross(n, wf);
                Vector3 pv = body.GetPointVelocity(w.hit.point);
                float vx = Vector3.Dot(pv, wf), vy = Vector3.Dot(pv, wr);

                // longitudinal: drive (rear wheels, by load), brakes (as strong as all four tyres' grip, split by the bias), rolling, ploughing
                float DX = w.gripX, fx = 0, wLow = Smooth(3f, 9f, Mathf.Abs(vx));
                if (!w.front && rearLoad > 0) fx += drive * (fz / rearLoad);
                if (!w.front && launchGrip < 1f) { DX *= launchGrip; if (fx > DX) { wheelspin = true; fx = DX; } } // (too many revs off the line: the rears spin up)
                float axleD = w.front ? dFront : dRear;
                float fb = pedal * gripAll * (w.front ? biasNow : 1 - biasNow) * (axleD > 0 ? DX / axleD : 0);
                if (!w.front && drive < 0 && rearLoad > 0) fb = Mathf.Max(0, fb + drive * (fz / rearLoad)); // (the engine is slowing the rears too: brake-by-wire takes that off their brakes)
                float dir = vx >= 0 ? 1 : -1;
                fx -= fb * dir;
                fx -= (0.012f + RLSurface.Drag(w.surface, Mathf.Abs(vx))) * fz * Mathf.Clamp(vx, -1, 1);
                // (slip angle, from where this tyre is really going)
                float alpha = Mathf.Atan2(vy, Mathf.Max(Mathf.Abs(vx), 3f));
                // traction control and ABS keep back enough grip for cornering: what the tyre is making now plus a
                // margin, so getting on the power out of a corner can't snap the rear round, nor braking into one
                // push the front straight on
                // (worked out from the slip angle, not from last step's force: that was already cut down by the braking, so a
                // car on the brakes never got its cornering grip back and ploughed straight on)
                float want = Mathf.Abs(Mathf.Sin((w.front ? cFront : cRear) * Mathf.Atan((w.front ? bFront : bRear) * alpha))) * wLow;
                float keep = D * Mathf.Min(w.front ? (abs ? 0.93f : 0.88f) : 0.95f, Mathf.Max((w.front ? 1f : 1.15f) * want, abs ? 0.45f : 0.3f));
                float room = DX * Mathf.Sqrt(Mathf.Max(0, 1 - (keep / D) * (keep / D)));
                bool locked = false, spun = false;
                if (fb > 0 && fx * dir < 0)
                {
                    float hard = w.front ? 0.93f : 0.86f, soft = w.front ? 0.3f : 0.25f; bool help = abs || !lockUps;
                    if (help && -fx * dir > Mathf.Max(room, soft * DX)) { fx = -dir * Mathf.Min(DX * hard, Mathf.Max(room, soft * DX)); absActive = abs && Mathf.Abs(u) > 3; }
                    else if (!help && -fx * dir > DX && Mathf.Abs(u) > 4f)
                    {
                        // (over the limit for a moment is the tyre squirming; for longer than a tenth or so, it locks)
                        w.overT += dt;
                        if (w.overT > 0.25f) { fx = -dir * DX * 0.88f; locked = true; if (w.front) lockFront = true; else lockRear = true; }
                        else fx = -dir * DX * 0.98f;
                    }
                    else { w.overT = Mathf.Max(0, w.overT - dt * 3f); if (-fx * dir > DX) fx = -dir * DX; }
                }
                else w.overT = 0;
                w.locked = locked;
                if (fx > 0 && !(fb > 0 && dir < 0))
                {
                    float lim = tractionControl ? Mathf.Max(room, 0.25f * DX) : analog ? DX : Mathf.Max(room, 0.55f * DX); // (a key can't be squeezed: without traction control it still slides, but doesn't throw the car round)
                    if (stabilityHelp) lim *= Mathf.Clamp(1 - (Mathf.Abs(alpha) * wLow - 0.07f) * 7f, 0.25f, 1f); // (and eases the power while the rear slides)
                    if (fx > lim)
                    {
                        if (!tractionControl && analog && fx > DX) { spun = true; wheelspin = true; fx = DX * 0.7f; }
                        else { if (tractionControl && u > 2 && fx > lim * 1.03f) tcActive = true; fx = lim; }
                    }
                }
                if (fx > 0) usedDrive += fx;
                if ((!reverse || brakeTotal <= 0 && brake < 0.05f) && (holdForLaunch || thrIn < 0.05f && Mathf.Abs(u) < (brake > 0.05f ? 1f : 0.4f))) fx = Mathf.Clamp(-vx * (fz / G) / dt * 0.5f, -DX, DX); // (parked, or waiting on the grid: hold it, on a hill too)

                // lateral: the slip-angle curve, limited by what's left after braking or driving (friction ellipse)
                float dy = w.front ? Mathf.Sqrt(Mathf.Max((locked ? 0.9f : 1f) * D * D - fx * fx, (locked ? 0.09f : 0.0144f) * D * D))
                                   : D * Mathf.Sqrt(Mathf.Max((locked ? 0.35f : spun ? 0.5f : 1f) - (fx / DX) * (fx / DX), 0.0144f));
                float fy = -dy * Mathf.Sin((w.front ? cFront : cRear) * Mathf.Atan((w.front ? bFront : bRear) * alpha));
                // (below ~30 km/h the car moves as if on rails, like the web game: each tyre simply doesn't slide sideways)
                float fyStill = Mathf.Clamp(-vy * (fz / G) / dt * 0.25f, -dy, dy);
                fy = Mathf.Lerp(fyStill, fy, wLow);
                w.fy = fy;
                // (a tyre that slides leaves its rubber on the road: RLSkids)
                { float sideways = Mathf.Clamp01((Mathf.Abs(alpha) - (w.front ? 0.17f : 0.15f)) / 0.14f) * wLow; RLSkids.Mark(k, w.hit.point, n, w.front ? 0.3f : 0.4f, locked ? 1f : spun || wheelspin && !w.front && u < 40f ? 0.75f : sideways * 0.8f, w.surface); }

                if (tyres.mode > 0) { float vxs = Mathf.Abs(fx * vx); tyres.Step(k, dt, !w.front, Mathf.Abs(fy) * (Mathf.Abs(vy) + 0.022f * Mathf.Abs(vx)) * wLow + vxs * (locked ? 1f : spun || wheelspin && !w.front ? 0.35f : 0.035f), fz, Mathf.Abs(vx) + Mathf.Abs(vy) * 0.5f, water, locked && !RLSurface.OffTrack(w.surface), Mathf.Abs(alpha) > 0.75f && !RLSurface.OffTrack(w.surface)); if (tyres.flat[k] > 0.12f && u > 8f) Thump(k, w, up, u); }
                body.AddForceAtPosition(wf * fx + wr * fy, w.hit.point + up * 0.05f);
                if (record) info[k] = new WheelInfo { down = true, locked = locked, on = w.surface, travel = w.compression, load = fz, still = w.staticLoad, grip = D, side = fy, along = fx, slip = Mathf.Abs(vx) > 1f ? alpha : 0, at = transform.InverseTransformPoint(w.hit.point), sideWay = transform.InverseTransformDirection(wr), alongWay = transform.InverseTransformDirection(wf) };
            }

            // ---- stability help: if the car rotates faster than its grip allows, a calming turn force ----
            if (stabilityHelp && u > 8)
            {
                float rLim = 0.95f * (17.5f + 0.006f * u * u) / u, rRef = Mathf.Clamp(u * Mathf.Tan(steerAngle) / wheelbase, -rLim, rLim);
                float err = yawRate - rRef, rearSlip = Mathf.Atan2(lv.x - yawRate * bDist, u);
                if (Mathf.Abs(rearSlip) > 0.08f || Mathf.Abs(yawRate) > rLim) { body.AddTorque(up * Mathf.Clamp(-err * inertia.y * 9f, -9000f, 9000f)); if (Mathf.Abs(err) > 0.02f) stabilityActive = true; }
            }

            // ---- battery: pays for what the tyres put down; charges under braking, lifting and clipping ----
            deployW = ersW > 0 && usedDrive > 0 ? Mathf.Min(ersW, Mathf.Max(0, usedDrive * Mathf.Max(u, 4) / efficiency - iceW)) : 0;
            ers = Mathf.Max(0, ers - deployW * dt);
            harvesting = u > 5 && (brake > 0.05f || throttle < 0.9f || clipping);
            harvestW_now = !harvesting || ers >= batteryJ ? 0 : brake > 0.05f ? harvestW * Mathf.Min(1, brake * 2) : clipping ? clipW : throttle < 0.05f ? 250e3f : throttle < 0.9f && u > 15 ? 120e3f : 0;
            ers = Mathf.Min(batteryJ, ers + harvestW_now * dt);

            Vector3 acc = (body.linearVelocity - lastVel) / dt; lastVel = body.linearVelocity;
            preVel = body.linearVelocity; preSpin = body.angularVelocity;
            { Vector3 rn = Vector3.zero; foreach (var w in wheels) if (w.grounded) rn += w.hit.normal; if (rn.sqrMagnitude > 0.5f) roadUp = rn.normalized; } // (which way is up from the road here)
            lateralG = Mathf.Lerp(lateralG, Vector3.Dot(acc, transform.right) / G, 0.1f);
            // tyre wear: by distance, more when cornering hard and when the wheels spin or lock
            if (wheelsDown > 0 && !offTrack) wear = Mathf.Min(1f, wear + kmh / 3.6f * dt / 1000f * CompWearPerKm[Mathf.Clamp(compound, 0, 4)] * (compound > 2 || water > 0 ? RLWeather.Wear(compound, water) : 1f) * (1f + 0.25f * Mathf.Abs(lateralG) + (wheelspin || lockFront || lockRear ? 1.5f : 0f)) * tyres.Wear(compound)); shake = Mathf.MoveTowards(shake, 0, dt * 2f);
            longitudinalG = Mathf.Lerp(longitudinalG, Vector3.Dot(acc, fwd) / G, 0.1f);
        }
        Vector3 lastVel;
        // a flat spot comes round once each turn of the wheel: a knock, that you feel as a shake
        float[] turn = new float[4]; [System.NonSerialized] public float shake; void Thump(int k, Wheel w, Vector3 up, float u) { float f = Mathf.Clamp01(tyres.flat[k] * 1.7f) * (tyres.mode == 1 ? 0.5f : 1f); turn[k] += u / wheelRadius * Time.fixedDeltaTime; float a = Mathf.Sin(turn[k]), kick = a > 0.6f ? (a - 0.6f) / 0.4f : 0; body.AddForceAtPosition(up * (kick * f * 2600f), w.hit.point); shake = Mathf.Max(shake, f * Mathf.Clamp01(u / 45f)); }

        // ---- a hit mustn't throw the car into the air ----
        // The shapes are round and the other cars can't be moved, so where one car's wheel or nose rides up on another the
        // physics sends all of it upwards. In a real crash like these the cars stay on the road: they stop, spin and slide.
        // So from the first touch until a moment after the last one the car can only be lifted, tipped or rolled slowly,
        // whether by the other car, the wall or its own springs letting go. Everything along the road is left alone, and a
        // car already in the air (over a crest or a big kerb) keeps the speed it had.
        const float HIT_LIFT = 0.5f, HIT_TIP = 0.5f, HIT_SPIN = 5f, HIT_CALM = 0.4f; // m/s, rad/s, rad/s, s
        Vector3 preVel, preSpin, roadUp = Vector3.up, mostSpin; float mostUp, touchT = -9f;
        void Calm(bool touching)
        {
            Vector3 v = body.linearVelocity; float vu = Vector3.Dot(v, roadUp); if (touching && vu > mostUp) body.position -= roadUp * ((vu - mostUp) * Time.fixedDeltaTime); // (and back down what this step already lifted it)
            float low = touching ? Mathf.Min(-HIT_LIFT, Vector3.Dot(preVel, roadUp)) : vu; // (nor pushed down into the road)
            body.linearVelocity = v + roadUp * (Mathf.Clamp(vu, low, Mathf.Max(low, mostUp)) - vu);
            Vector3 w = transform.InverseTransformDirection(body.angularVelocity);
            body.angularVelocity = transform.TransformDirection(new Vector3(Mathf.Clamp(w.x, -mostSpin.x, mostSpin.x), Mathf.Clamp(w.y, -mostSpin.y, mostSpin.y), Mathf.Clamp(w.z, -mostSpin.z, mostSpin.z)));
            // (already leaning a lot, with another car pushing under it: it comes back down rather than going over)
            Vector3 back = Vector3.Cross(transform.up, roadUp); float lean = back.magnitude;
            if (lean < 0.2f && Vector3.Dot(transform.up, roadUp) > 0 || lean < 0.01f) return;
            back = back / lean; float turning = Vector3.Dot(body.angularVelocity, back); if (turning < 1f) body.angularVelocity += back * (1f - turning);
        }
        void KeepDown(Collision c)
        {
            if (c.collider == null || c.collider.GetComponent<RLSurface>() != null) return; // (the ground)
            if (record) foreach (var ct in c.contacts) { if (touches.Count > 300) touches.RemoveRange(0, 100); touches.Add(new Touch { at = ct.point, n = ct.normal, push = c.impulse.magnitude / Time.fixedDeltaTime, t = Time.time, car = c.rigidbody != null }); }
            Settle(); Calm(true);
        }
        void Settle()
        {
            if (Time.time - touchT > HIT_CALM)
            {
                Vector3 w = transform.InverseTransformDirection(preSpin); mostUp = Mathf.Max(HIT_LIFT, Vector3.Dot(preVel, roadUp));
                mostSpin = new Vector3(Mathf.Max(HIT_TIP, Mathf.Abs(w.x)), Mathf.Max(HIT_SPIN, Mathf.Abs(w.y)), Mathf.Max(HIT_TIP, Mathf.Abs(w.z)));
            }
            touchT = Time.time;
        }
        // something else that shoved the car: the Tecpro
        public void Shoved() { Settle(); }
        public void Foam(float dv, bool front) { if (dv > 0.3f) Note(dv, dv * 0.6f, "RL_Tecpro", front, false); Knock(dv * 0.6f, front, false); }
        // the car's own floor or nose on the ground, after a knock has tipped it or where the ground steps up: it's pushed
        // clear, but doesn't bounce off it
        void OffGround(Collision c)
        {
            if (c.collider == null || c.collider.GetComponent<RLSurface>() == null) return;
            Vector3 n = Vector3.zero; foreach (var ct in c.contacts) n += ct.normal; if (n.sqrMagnitude < 1e-4f) return; n.Normalize();
            if (n.y < 0) n = -n; if (n.y < 0.5f) n = roadUp;   // (caught on an edge: up from the road, not back off it)
            Vector3 v = body.linearVelocity; float vn = Vector3.Dot(v, n), most = Mathf.Max(HIT_LIFT, Vector3.Dot(preVel, n));
            if (vn > most) { body.linearVelocity = v - n * (vn - most); body.position -= n * ((vn - most) * Time.fixedDeltaTime * 0.5f); }
            Vector3 w = transform.InverseTransformDirection(body.angularVelocity), w0 = transform.InverseTransformDirection(preSpin); const float T = 1.5f;
            body.angularVelocity = transform.TransformDirection(new Vector3(Mathf.Clamp(w.x, Mathf.Min(w0.x, -T), Mathf.Max(w0.x, T)), w.y, Mathf.Clamp(w.z, Mathf.Min(w0.z, -T), Mathf.Max(w0.z, T))));
        }
        void OnCollisionStay(Collision c) { KeepDown(c); OffGround(c); Feel(c); Bits(c, false); }
        [System.NonSerialized] public Color paintA = new Color(0.9f, 0.9f, 0.9f), paintB = new Color(0.1f, 0.1f, 0.1f);
        // what flies off where it touches: sparks along a barrier, broken bodywork from a hard knock
        void Bits(Collision c, bool first)
        {
            if (c.collider == null || c.contacts.Length == 0 || c.collider.GetComponent<RLSurface>() != null) return; var ct = c.contacts[0]; Vector3 n = ct.normal; bool other = c.rigidbody != null;
            bool soft = c.collider.name.StartsWith("RL_Tecpro"); RLFx.Hit(ct.point, n, preVel, first ? Mathf.Abs(Vector3.Dot(other ? c.relativeVelocity : preVel, n)) : 0, !soft, paintA, paintB, transform.position.y - 0.02f);
        }

        // a hit: how hard (the change of speed it caused) and where
        void OnCollisionEnter(Collision c)
        {
            OffGround(c);
            if (c.collider == null || c.collider.GetComponent<RLSurface>() != null) return;   // (the ground)
            Bits(c, true); KeepDown(c);
            if (hitT < 0) { hitWhat = c.collider.name; hitT = Time.time; hitSum = Vector3.zero; hitFront = false; hitOther = c.rigidbody != null; }
            Feel(c);
        }
        // How hard a hit was: the push over its first tenth of a second. (The first instant alone often missed it: two
        // cars' wheels touch lightly and then lock together, and a hit that sent the car flying counted as nothing.)
        Vector3 hitSum; float hitT = -1f; bool hitFront, hitOther;
        void Feel(Collision c)
        {
            if (hitT < 0 || c.collider == null || c.collider.GetComponent<RLSurface>() != null) return;
            hitSum += c.impulse;
            foreach (var ct in c.contacts) if (transform.InverseTransformPoint(ct.point).z > 1.3f) hitFront = true;
        }
        void HitOver()
        {
            if (hitT < 0 || Time.time - hitT < 0.1f) return;
            hitT = -1f; hitSum -= roadUp * Vector3.Dot(hitSum, roadUp);
            float dv = hitSum.magnitude / Mathf.Max(1f, mass);
            // (the other cars are moved by the game, so they hit like something immovable: a third of it counts. Scraping along
            // a wall or another car is one hit, not dozens: that's how a few brushes used to add up to being out.)
            if (dv > 0.3f) Note(dv, hitOther ? dv * 0.35f : dv, hitWhat, hitFront, hitOther);
            Knock(hitOther ? dv * 0.35f : dv, hitFront, hitOther);
        }

        // what a hit that changed the car's speed by dv (m/s) does to it (the walls and cars above, and the Tecpro)
        public void Knock(float dv, bool front, bool other)
        {
            if (dv < 2.5f) return;
            if (damageMode > 0 && Time.time - lastHitT > 0.7f && dv > 3f)
            {
                lastHitT = Time.time; worstHit = Mathf.Max(worstHit, dv);
                if (front) wingDamage = Mathf.Min(damageMode == 1 ? 0.6f : 1f, wingDamage + (dv - 3f) / 18f);
                damage = Mathf.Min(damageMode == 1 ? 0.5f : 1f, damage + Mathf.Max(0, dv - 6f) / 45f);
                if (damageMode == 2 && dv > 26f) damage = 1f;   // (a stop from nearly 100 km/h in one hit)
            }
            if (onHit != null) onHit(dv, other);
        }

        float FrontLoad() { float s = 0; foreach (var w in wheels) if (w.front && w.grounded) s += w.load; return s; }

        // the wheels follow the suspension, spin with the road and steer
        void LateUpdate()
        {
            if (wheels == null) return;
            float u = transform.InverseTransformDirection(body.linearVelocity).z;
            foreach (var w in wheels)
            {
                if (w.pivot == null) continue;
                Vector3 rest = w.restLocal;
                float drop = w.grounded ? w.compression : -0.06f;
                w.pivot.position = transform.TransformPoint(rest + Vector3.up * drop);
                w.pivot.localRotation = w.front ? w.pivotRest * Quaternion.Euler(0, steerAngle * Mathf.Rad2Deg, 0) : w.pivotRest;
                if (!w.locked) w.spinAngle = (w.spinAngle + u * Time.deltaTime / wheelRadius * Mathf.Rad2Deg) % 360f;
                if (w.spin != null && w.spin != w.pivot) w.spin.localRotation = Quaternion.Euler(w.spinAngle, 0, 0);
            }
        }

    }
}
