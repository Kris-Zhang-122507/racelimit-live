using UnityEngine;

namespace RaceLimit
{
    // The cameras. C goes to the next one; the number keys (1 to 9, 0 and -) go straight to one:
    //   1 chase  2 far chase  3 free look  4 TV pod (over the airbox)  5 TV pod, offset  6 cockpit  7 nose  8 front wheel
    //   9 rear wing  0 helicopter  - trackside (the circuit's TV cameras, one after another)
    // Look around in any of them while driving: drag with the mouse, or push the controller's right stick. Outside the car
    // it swings round it, on board it turns the driver's head. Let go and it comes back behind the car (Settings can make it
    // stay); in free look it always stays where you leave it. The mouse wheel moves the outside ones nearer or further.
    // B looks back.
    public class ChaseCamera : MonoBehaviour
    {
        public enum View { Chase, Far, Free, TCam, TCamSide, Cockpit, Nose, Wheel, RearWing, Helicopter, Trackside }
        public static readonly string[] Names = { "Chase", "Far chase", "Free look", "TV pod", "TV pod, offset", "Cockpit", "Nose", "Front wheel", "Rear wing", "Helicopter", "Trackside" };
        static readonly View[] main = { View.Chase, View.Far, View.Free, View.TCam, View.Cockpit };
        static readonly KeyCode[] keys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0, KeyCode.Minus };

        public RaceCar car;
        public View view = View.Chase;
        public float eyeZ = 0.15f; // the driver's eyes, forward of the car's origin (from the export)
        public bool SeesWheel { get { return view == View.Cockpit || view == View.TCam || view == View.TCamSide; } } // (the steering wheel's screen and the mirrors are in the picture)

        Camera cam; RaceSession session;
        Vector3 smoothFwd; float lead;
        bool init, hidden, hiddenSet;
        Renderer[] hideInCockpit, cockpitOnly;
        // looking around: turned this far from straight ahead (degrees), and when it was last touched
        float yaw, pitch, touchedAt = -99, zoom = 1f; bool looking;
        // trackside: where the cameras stand
        Vector3[] posts; int post = -1; float postAt; Vector3 aim_; float fov_ = 40f;
        TrackInfo track;

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (car == null) car = FindAnyObjectByType<RaceCar>();
            zoom = Mathf.Clamp(PlayerPrefs.GetFloat("RaceLimit.camZoom", 1f), 0.6f, 2.2f);
            view = (View)Mathf.Clamp(PlayerPrefs.GetInt("RaceLimit.camView", (int)view), 0, Names.Length - 1);
        }

        void Parts()
        {
            var hide = new System.Collections.Generic.List<Renderer>(); var only = new System.Collections.Generic.List<Renderer>();
            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
                for (var t = r.transform; t != null && t != car.transform; t = t.parent)
                {
                    if (t.name.StartsWith("RL_HideInCockpit")) { hide.Add(r); break; }
                    if (t.name.StartsWith("RL_CockpitOnly")) { only.Add(r); break; }
                }
            hideInCockpit = hide.ToArray(); cockpitOnly = only.ToArray(); hiddenSet = false;
        }

        public void Next()
        {
            if (RaceSettings.CameraKey == 1) { Set((View)(((int)view + 1) % Names.Length)); return; }
            int at = System.Array.IndexOf(main, view); Set(main[(at + 1) % main.Length]);
        }
        public void Set(View v)
        {
            view = v; init = false; yaw = 0; pitch = v == View.Free ? 6f : 0; looking = false; post = -1; PlayerPrefs.SetInt("RaceLimit.camView", (int)v);
            if (session == null) session = FindAnyObjectByType<RaceSession>();
            if (session != null) session.Say("Camera: " + Names[(int)v], 1.4f);
        }

        // drag or right stick: turn; wheel: nearer or further
        void Look(CarInput input)
        {
            if (input != null && input.locked) { looking = false; return; }
            float dx, dy, wheel; bool drag, centre; RLKeys.Look(out dx, out dy, out wheel, out drag, out centre);
            float speed = RaceSettings.LookSpeed == 0 ? 0.6f : RaceSettings.LookSpeed == 2 ? 1.6f : 1f; bool board = view >= View.TCam && view <= View.RearWing;
            looking = drag;
            if (drag)
            {
                touchedAt = Time.unscaledTime;
                // (outside, you drag the world round the car; on board, you turn your head)
                yaw += dx * speed * (board ? 0.75f : 1f); pitch += dy * speed * (board ? 0.75f : 1f);
            }
            if (board) { yaw = Mathf.Clamp(yaw, -150f, 150f); pitch = Mathf.Clamp(pitch, -45f, 40f); } else { yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f; pitch = Mathf.Clamp(pitch, -12f, 80f); }
            bool stays = view == View.Free || RaceSettings.LookStays;
            if (centre || !drag && !stays && Time.unscaledTime - touchedAt > 0.45f)
            {
                float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * (centre ? 60f : 5f)); yaw = Mathf.Lerp(yaw, 0, k); pitch = Mathf.Lerp(pitch, centre && view == View.Free ? 6f : 0, k);
            }
            if (wheel != 0 && !board && view != View.Trackside) { zoom = Mathf.Clamp(zoom * Mathf.Pow(0.9f, wheel), 0.6f, 2.2f); PlayerPrefs.SetFloat("RaceLimit.camZoom", zoom); }
        }

        void LateUpdate()
        {
            if (car == null) return;
            var input = car.input;
            if (input != null && input.camera) { if (RLBroadcast.Here) RLBroadcast.Swap(); else Next(); }
            if (session == null) session = FindAnyObjectByType<RaceSession>();
            if ((input == null || !input.locked) && (session == null || !session.inStop) && !RLTeamRadio.Open) for (int i = 0; i < keys.Length; i++) if (RLKeys.KeyDown(keys[i])) Set((View)i);
            bool tv = RLBroadcast.On; if (!tv) Look(input);
            bool back = input != null && input.lookBack;
            Transform t = car.transform;
            bool inside = view == View.Cockpit && !tv;
            if (hideInCockpit == null || hideInCockpit.Length > 0 && hideInCockpit[0] == null) Parts(); // (the first time, and after the car's model has changed)
            if (!hiddenSet || inside != hidden) { foreach (var r in hideInCockpit) if (r != null) r.enabled = !inside; foreach (var r in cockpitOnly) if (r != null) r.enabled = inside; hidden = inside; hiddenSet = true; }
            if (tv) { RLBroadcast.Film(cam); init = false; post = -1; return; }
            float wide = RaceSettings.CameraAngle == 0 ? -7f : RaceSettings.CameraAngle == 2 ? 8f : 0f;

            if (view >= View.TCam && view <= View.RearWing) { OnBoard(t, back, wide); init = false; return; }
            if (view == View.Trackside && Trackside(t)) return;
            float dt = Time.deltaTime; Vector3 fwd = t.forward; fwd.y *= 0.3f; fwd.Normalize();
            if (view == View.Helicopter || view == View.Trackside)
            {
                if (!init) { smoothFwd = fwd; aim_ = t.position; init = true; }
                smoothFwd = Vector3.Slerp(smoothFwd, fwd, 1 - Mathf.Exp(-dt * 0.9f)).normalized;    // (it swings round slowly, like a real one)
                Vector3 dir = Quaternion.AngleAxis(yaw + 32f, Vector3.up) * smoothFwd; float el = Mathf.Clamp(34f + pitch, 12f, 85f) * Mathf.Deg2Rad, d = 44f * zoom;
                aim_ = Vector3.Lerp(aim_, t.position + t.forward * Mathf.Min(8f, car.kmh * 0.03f), 1 - Mathf.Exp(-dt * 7f)); if ((aim_ - t.position).sqrMagnitude > 900f) aim_ = t.position;
                Vector3 p = aim_ - dir * (Mathf.Cos(el) * d) + Vector3.up * (Mathf.Sin(el) * d);
                transform.position = p; transform.rotation = Quaternion.LookRotation(aim_ - p, Vector3.up); cam.fieldOfView = 26 + wide * 0.4f; cam.nearClipPlane = 0.3f; return;
            }
            // chase: fixed to the car, so it never trails behind (it used to be up to 7 m late at top speed, which made the
            // steering feel late too). Only the direction it looks from is eased, and it leans a little into the corner.
            float dist = (view == View.Far ? 9.2f : view == View.Free ? 6.6f : 5.9f) * zoom, height = (view == View.Far ? 2.8f : view == View.Free ? 1.6f : 1.75f) * Mathf.Lerp(1f, zoom, 0.7f);
            if (back) fwd = -fwd;
            if (!init) { smoothFwd = fwd; lead = 0; init = true; }
            smoothFwd = Vector3.Slerp(smoothFwd, fwd, 1 - Mathf.Exp(-dt * (view == View.Free ? 6f : 11f))).normalized;
            lead = Mathf.Lerp(lead, back ? 0 : Mathf.Clamp(car.steerAngle * 18f, -4f, 4f), 1 - Mathf.Exp(-dt * 7f));
            float off = Mathf.Clamp01((Mathf.Abs(yaw) + Mathf.Abs(pitch)) / 25f);              // (how far round: then it looks at the car, not up the road)
            Vector3 mid = t.position + Vector3.up * Mathf.Lerp(0.9f, 0.6f, off), look = Quaternion.AngleAxis(yaw, Vector3.up) * smoothFwd;
            float up = Mathf.Atan2(height - 0.9f, dist) + pitch * Mathf.Deg2Rad, reach = Mathf.Sqrt(dist * dist + (height - 0.9f) * (height - 0.9f));
            Vector3 from = mid - look * (Mathf.Cos(up) * reach) + Vector3.up * (Mathf.Sin(up) * reach);
            if (off > 0) from = Clear(mid, from);
            transform.position = from;
            Vector3 ahead = Quaternion.AngleAxis(lead, Vector3.up) * look;
            transform.rotation = Quaternion.LookRotation(mid + ahead * (5f * (1 - off)) - from, Vector3.up);
            cam.fieldOfView = 58 + wide + Mathf.Min(10, car.kmh / 3.6f * 0.09f); cam.nearClipPlane = 0.1f;
        }

        // never through the ground or a barrier: brought nearer until it's in the clear
        static Vector3 Clear(Vector3 mid, Vector3 from)
        {
            Vector3 d = from - mid; float m = d.magnitude; RaycastHit h; if (m < 0.1f) return from; d /= m;
            if (Physics.Raycast(mid, d, out h, m + 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) from = mid + d * Mathf.Max(1.2f, h.distance - 0.35f);
            return from;
        }

        // fixed to the car
        void OnBoard(Transform t, bool back, float wide)
        {
            float axle = eyeZ + 1.55f, fov = 62, near = 0.02f; Vector3 eye, look;
            switch (view)
            {
                case View.Cockpit: eye = new Vector3(0, 0.84f, eyeZ - 0.1f); look = new Vector3(0, back ? 0.5f : 0f, eyeZ + (back ? -14f : 14f)); fov = 60; break;
                case View.TCamSide: eye = new Vector3(0.36f, 1.12f, eyeZ - 0.55f); look = new Vector3(-0.35f, 0.55f, eyeZ + (back ? -14f : 14f)); fov = 64; break;
                case View.Nose: eye = new Vector3(0, 0.72f, axle + 0.05f); look = new Vector3(0, 0.45f, axle + (back ? -20f : 20f)); fov = 70; if (back) eye.z += 0.5f; break;
                case View.Wheel: eye = new Vector3(-0.42f, 0.74f, eyeZ + 0.68f); look = back ? new Vector3(-1.2f, 0.4f, eyeZ - 6f) : new Vector3(-1.75f, -0.35f, eyeZ + 4.4f); fov = 66; break;
                case View.RearWing: eye = new Vector3(0, 1.32f, -axle - 0.75f); look = new Vector3(0, back ? 0.8f : 0.35f, back ? -axle - 14f : axle + 4f); fov = 58; break;
                default: eye = new Vector3(0, 1.2f, eyeZ - 0.62f); look = new Vector3(0, 0.75f, eyeZ + (back ? -20f : 20f)); break;
            }
            transform.position = t.TransformPoint(eye) + (car.shake > 0.01f ? t.up * ((Mathf.PerlinNoise(Time.time * 34f, 1.7f) - 0.5f) * 0.016f * car.shake) : Vector3.zero); // (a flat spot: everything trembles)
            Quaternion q = Quaternion.LookRotation(t.TransformPoint(look) - transform.position, t.up);
            transform.rotation = Quaternion.AngleAxis(yaw, t.up) * q * Quaternion.Euler(pitch, 0, 0);
            cam.fieldOfView = fov + wide; cam.nearClipPlane = near;
        }

        // the circuit's own TV cameras: on stands behind the barrier, about every 170 m, each following the car past and zooming
        bool Trackside(Transform t)
        {
            if (track == null) track = FindAnyObjectByType<TrackInfo>();
            if (track == null || track.data == null || track.N < 50) return false;
            if (posts == null) Posts();
            // the one with the car coming towards it or just past, in plain sight; no quick changes back and forth
            Vector3 p = t.position + Vector3.up * 0.5f; int best = -1; float bs = 1e9f; Vector3 v = car.body != null ? car.body.linearVelocity : t.forward;
            for (int i = 0; i < posts.Length; i++)
            {
                Vector3 d = p + v * 1.2f - posts[i]; float s = d.magnitude; if (s > 260f) continue;
                if (Vector3.Dot(p - posts[i], v) > 0) s += 25f;                                  // (going away: less good)
                if (i == post) s -= 45f;
                if (s < bs) { RaycastHit h; Vector3 to = p - posts[i]; if (Physics.Raycast(posts[i], to.normalized, out h, to.magnitude - 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) s += 120f; if (s < bs) { bs = s; best = i; } }
            }
            if (best < 0) return false;
            bool cut = post != best && (post < 0 || Time.time - postAt > 1.6f);
            if (cut) { post = best; postAt = Time.time; }
            float dt = Time.deltaTime, far = Vector3.Distance(posts[post], p);
            Vector3 at = p + v * 0.06f; aim_ = cut ? at : Vector3.Lerp(aim_, at, 1 - Mathf.Exp(-dt * 14f)); // (a cameraman a touch behind the car)
            float f = Mathf.Clamp(2f * Mathf.Atan(5.2f / Mathf.Max(6f, far)) * Mathf.Rad2Deg, 7f, 48f); fov_ = cut ? f : Mathf.Lerp(fov_, f, 1 - Mathf.Exp(-dt * 3f));
            transform.position = posts[post]; transform.rotation = Quaternion.LookRotation(aim_ - posts[post], Vector3.up); cam.fieldOfView = fov_; cam.nearClipPlane = 0.3f; init = false;
            return true;
        }
        void Posts()
        {
            int n = track.N; float step = 170f; int count = Mathf.Max(6, Mathf.RoundToInt(track.length / step)); posts = new Vector3[count]; var d = track.data;
            for (int k = 0; k < count; k++)
            {
                int i = track.Wrap(Mathf.RoundToInt((k + 0.4f) * n / count));
                // on the outside of the bend if there is one, otherwise turn about
                float turn = Vector3.Cross(track.forward[track.Wrap(i - 30)], track.forward[track.Wrap(i + 30)]).y, side = Mathf.Abs(turn) > 0.12f ? Mathf.Sign(turn) : k % 2 == 0 ? 1f : -1f;
                float w = side > 0 ? d.wallL[i] : d.wallR[i]; w = Mathf.Min(w + 2.2f, 34f);
                float gy = side > 0 ? (d.wallYL != null && d.wallYL.Length == n ? d.wallYL[i] : d.y[i]) : (d.wallYR != null && d.wallYR.Length == n ? d.wallYR[i] : d.y[i]);
                posts[k] = track.Beside(i, side * w, gy) + Vector3.up * (4.2f + 1.6f * (k % 3));
            }
        }
    }
}
