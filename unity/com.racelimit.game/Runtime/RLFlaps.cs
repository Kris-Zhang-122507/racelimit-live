using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The 2026 car's moving wings: the flaps of the front and rear wing lie flat on the straights and stand up again for the
    // corners. The model has each flap on its hinge (RL_Flap_<which>_<degrees it opens>, scripts/unity/export-cars.mjs). Your car
    // follows its own aero mode (RaceCar.straightMode); the others open theirs where a driver would.
    public class RLFlaps : MonoBehaviour
    {
        const float TIME = 0.3f; // seconds from one to the other (the rules allow 0.4)
        struct Flap { public Transform t; public Quaternion shut, open; }
        readonly List<Flap> flaps = new List<Flap>();
        RaceCar car; AiCar ai; float at, shown = -1, lastYaw, latG; bool wide;
        [System.NonSerialized] public int force; // (1 open, -1 closed: for the menu and for pictures)

        // after the car's model was made or swapped; nothing to do for the years whose wings don't move
        public static void Build(GameObject car)
        {
            var f = car.GetComponent<RLFlaps>(); if (f == null) f = car.AddComponent<RLFlaps>();
            foreach (var o in f.flaps) if (o.t != null) o.t.localRotation = o.shut; f.flaps.Clear(); f.shown = -1; f.at = 0; f.wide = false; f.car = car.GetComponent<RaceCar>(); f.ai = car.GetComponent<AiCar>();
            foreach (var t in car.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("RL_Flap_")) continue;
                float deg; if (!float.TryParse(t.name.Substring(t.name.LastIndexOf('_') + 1).Replace('p', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out deg)) continue;
                // (which way is down for it: whichever turn lowers the middle of the flap)
                var r = t.GetComponentInChildren<MeshFilter>(true); if (r == null || r.sharedMesh == null) continue;
                Vector3 mid = t.InverseTransformPoint(r.transform.TransformPoint(r.sharedMesh.bounds.center)); Quaternion q = t.localRotation, a = q * Quaternion.AngleAxis(deg, Vector3.right), b = q * Quaternion.AngleAxis(-deg, Vector3.right);
                float ya = car.transform.InverseTransformDirection(t.parent.TransformDirection(a * mid)).y, yb = car.transform.InverseTransformDirection(t.parent.TransformDirection(b * mid)).y;
                f.flaps.Add(new Flap { t = t, shut = q, open = ya < yb ? a : b });
            }
            f.enabled = f.flaps.Count > 0;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0 && shown >= 0) return;
            bool open = false;
            if (force != 0) open = force > 0;
            else if (ai != null) open = ForAi(dt);
            else if (car != null) open = car.straightMode;
            at = Mathf.MoveTowards(at, open ? 1f : 0f, dt / TIME); if (at == shown) return; shown = at;
            float k = at * at * (3f - 2f * at); foreach (var f in flaps) if (f.t != null) f.t.localRotation = Quaternion.Slerp(f.shut, f.open, k);
        }

        // the other cars: fast, on the power and going straight; shut again as soon as they brake or turn
        bool ForAi(float dt)
        {
            var c = ai.rc; if (c == null || c.isSafetyCar) return false;
            float yaw = transform.eulerAngles.y; if (dt > 0) latG = Mathf.Lerp(latG, Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)) * Mathf.Deg2Rad / dt * c.v / 9.81f, 1f - Mathf.Exp(-dt * 8f)); lastYaw = yaw;
            if (c.inPit || c.trouble != 0 || c.acc < -2f || latG > 1.3f) wide = false; else if (c.v > 47f && c.acc > -0.5f && latG < 0.8f) wide = true;
            return wide;
        }
    }
}
