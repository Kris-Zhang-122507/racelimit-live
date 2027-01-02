using System;
using System.Reflection;
using UnityEngine;
using RaceLimit;

namespace RaceLimit { public class CarGarage : MonoBehaviour { public int era = 2026; } public static class RaceSettings { public static int Era = 2026; } public static class CarShape { public static void Build(GameObject g, int era) { } }
    public class CarInput : MonoBehaviour { public float throttle, brake, steer; public bool analog, boost, lookBack, gearUp, gearDown, camera, reset, biasUp, biasDown, aero, info, pause; } }

public static class Program
{
    static RaceCar car; static Rigidbody rb; static CarInput inp; static Action fixedUpd, upd;
    static void Make(bool stability = true)
    {
        Sim.all.Clear();
        var g = new GameObject("PlayerCar"); rb = g.AddComponent<Rigidbody>(); g.AddComponent<Collider>();
        var model = new GameObject("RL_Car"); model.transform.parent = g.transform;
        foreach (var w in new[] { ("FL", -0.78f, 1.7f), ("FR", 0.78f, 1.7f), ("RL", -0.76f, -1.7f), ("RR", 0.76f, -1.7f) })
        {
            var p = new GameObject("RL_Wheel_" + w.Item1); p.transform.parent = model.transform; p.transform.localPosition = new Vector3(w.Item2, 0.352f, w.Item3);
            var s = new GameObject("RL_WheelSpin_" + w.Item1); s.transform.parent = p.transform;
        }
        var ig = new GameObject("RaceLimit"); inp = ig.AddComponent<CarInput>();
        car = g.AddComponent<RaceCar>(); car.input = inp; car.stabilityHelp = stability;
        var t = typeof(RaceCar); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        t.GetMethod("Awake", bf).Invoke(car, null);
        var fu = t.GetMethod("FixedUpdate", bf); var up = t.GetMethod("Update", bf);
        fixedUpd = () => fu.Invoke(car, null); upd = () => up.Invoke(car, null);
        g.transform.position = new Vector3(0, 0.45f, 0);
    }
    static float T;
    static void Step(float secs, Func<float, bool> stop = null)
    {
        float dt = Time.fixedDeltaTime; int n = (int)(secs / dt);
        for (int i = 0; i < n; i++) { upd(); fixedUpd(); rb.Integrate(dt); T += dt; Time.time = T; if (stop != null && stop(T)) break; }
    }
    static float Kmh { get { return Vector3.Dot(rb.linearVelocity, car.transform.forward) * 3.6f; } }
    static string State() { var e = car.transform.rotation; var f = car.transform.forward; var u = car.transform.up; return string.Format("pos {0} kmh {1:0.0} gear {2} rpm {3:0} y {4:0.000} pitch {5:0.00}° roll {6:0.00}° yawrate {7:0.00} latG {8:0.00} lonG {9:0.00}", car.transform.position, Kmh, car.gear, car.rpm, car.transform.position.y, Math.Asin(f.y) * 57.3, Math.Asin(car.transform.right.y) * 57.3, car.transform.InverseTransformDirection(rb.angularVelocity).y, car.lateralG, car.longitudinalG); }

    public static void Main()
    {
        // (WET=1: each tyre on roads from dry to soaked: 0-200, 250 to 80 on the brakes, and the most it corners at)
        if (Environment.GetEnvironmentVariable("WET") != null)
        {
            foreach (int ty in new[] { 1, 3, 4 }) foreach (float w in new[] { 0f, 0.1f, 0.3f, 0.5f, 0.8f })
            {
                Make(); car.FitTyres(ty); car.water = w; car.abs = car.tractionControl = true; car.autoGears = true; Step(1f); float tz = T, w200 = -1; inp.throttle = 1; Step(30f, (t) => { if (w200 < 0 && Kmh > 200) w200 = t - tz; return Kmh > 250; }); float w250 = T - tz;
                inp.throttle = 0; inp.brake = 1; float z0 = rb.position.z; Step(12f, (t) => Kmh < 80); float stop = rb.position.z - z0; inp.brake = 0;
                float most = 0, slide = 0; Make(); car.FitTyres(ty); car.water = w; car.abs = car.tractionControl = true; Step(0.5f); inp.throttle = 1; Step(20f, (t) => Kmh > 170); inp.steer = 1f; Step(4f, (t) => { inp.throttle = Kmh < 160 ? 1f : 0.3f; most = Math.Max(most, Math.Abs(car.lateralG)); slide = Math.Max(slide, Math.Abs(Vector3.Dot(rb.linearVelocity, car.transform.right)) / Math.Max(5f, rb.linearVelocity.magnitude)); return false; });
                Console.WriteLine("{0,-12} water {1:0.0}: 0-200 {2:0.0} s, 250-80 in {3:0} m, corner {4:0.0} g at {5:0} km/h, sideways {6:0.00}", RaceCar.CompoundNames[ty], w, w200, stop, most, Kmh, slide);
            }
            return;
        }
        // (TEMP=1: how warm the tyres get, in laps of made-up corners: fast, slow, left, right; then behind the safety car, with and without weaving; a fresh set; rain)
        if (Environment.GetEnvironmentVariable("TEMP") != null)
        {
            foreach (int ty in new[] { 0, 1, 2 })
            {
                Make(); car.tyres.mode = 2; car.FitTyres(ty); rb.linearVelocity = new Vector3(0, 0, 50); car.gear = 5; Step(0.3f); inp.analog = true; var L = new[] { 250f, 130f, 90f, 210f, 160f, 110f, 260f, 80f, 190f }; Console.WriteLine(RaceCar.CompoundNames[ty] + ", range " + TyreSet.Low[ty] + " to " + TyreSet.High[ty]);
                Action<float, string> lap = (push, name) =>
                {
                    float t0 = T, hi = 0; int side = 1; foreach (var v in L)
                    {
                        float want = v * push; inp.steer = 0; inp.throttle = push > 0.7f ? 1 : 0.35f; inp.brake = 0; Step(push > 0.7f ? 6f : 7f, (t) => { if (push <= 0.7f) inp.throttle = Kmh > want + 30 ? 0 : 0.4f; if (name.Contains("weav")) inp.steer = Mathf.Sin(t * 2.2f) * 0.5f; for (int k = 0; k < 4; k++) hi = Math.Max(hi, car.tyres.skin[k]); return false; });
                        inp.steer = 0; inp.throttle = 0; inp.brake = push > 0.7f ? 1 : 0.4f; Step(4f, (t) => Kmh < want); inp.brake = 0; side = -side; Step(push > 0.7f ? 2.6f : 3f, (t) => { inp.steer = side * (push > 0.7f ? 0.55f : 0.25f); inp.throttle = Mathf.Clamp((want - Kmh) * 0.15f, 0, 1); inp.brake = Mathf.Clamp((Kmh - want - 6) * 0.1f, 0, 0.6f); return false; });
                    }
                    var q = car.tyres; Console.WriteLine("   {0,-16} {1,4:0} s  skin {2:0} {3:0} {4:0} {5:0} (most {12:0})  body {6:0} {7:0} {8:0} {9:0}  grip front {10:0.000} rear {11:0.000}", name, T - t0, q.skin[0], q.skin[1], q.skin[2], q.skin[3], q.body[0], q.body[1], q.body[2], q.body[3], q.Grip(0, ty), q.Grip(2, ty), hi);
                };
                lap(0.5f, "formation"); lap(1f, "lap 1"); lap(1f, "lap 2"); lap(1f, "lap 3"); lap(1f, "lap 4"); lap(1f, "lap 5"); lap(0.45f, "safety car"); lap(0.45f, "safety car"); lap(0.45f, "weaving"); lap(1f, "racing again"); car.FitTyres(ty); lap(1f, "fresh set"); car.water = 0.3f; lap(0.9f, "rain on slicks");
                car.water = 0;
            }
            // lock-ups and spins: how flat they get, what's left of the grip, how much it shakes
            foreach (int mode in new[] { 1, 2 }) foreach (float from in new[] { 300f, 200f, 120f }) { Make(); car.tyres.mode = mode; car.FitTyres(1); car.tyres.New(95f); car.abs = false; car.lockUps = true; rb.linearVelocity = new Vector3(0, 0, from / 3.6f); car.gear = 7; Step(0.2f); inp.analog = true; inp.brake = 1; float lk = 0; Step(4f, (t) => { if (car.lockFront) lk += Time.fixedDeltaTime; return Kmh < 60; }); inp.brake = 0; var q = car.tyres; float f = q.WorstFlat, hot = Math.Max(q.skin[0], q.skin[1]); inp.throttle = 1; float sh = 0, yv = 0; Step(6f, (t) => { sh = Math.Max(sh, car.shake); yv = Math.Max(yv, Math.Abs(rb.linearVelocity.y)); return false; }); Console.WriteLine("LOCK {0}, braking from {1:0}: locked {2:0.0} s, flat {3:0.00}, skin {4:0} °C, grip {5:0.000}; then shaking {6:0.00}, bouncing {7:0.00} m/s", TyreSet.Names[mode], from, lk, f, hot, q.Grip(0, 1), sh, yv); }
            return;
        }
        // 1. settle at rest
        Make(); Step(3f); Console.WriteLine("REST     " + State());
        // 2. full throttle
        T = 0; float t100 = -1, t200 = -1, t300 = -1; inp.throttle = 1;
        Step(40f, (t) => { float k = Kmh; if (t100 < 0 && k >= 100) t100 = t; if (t200 < 0 && k >= 200) t200 = t; if (t300 < 0 && k >= 300) t300 = t; return false; });
        Console.WriteLine(string.Format("ACCEL    0-100 {0:0.00}s 0-200 {1:0.00}s 0-300 {2:0.00}s  after 40 s: {3}", t100, t200, t300, State()));
        // 3. brake from top speed to 80
        Vector3 p0 = car.transform.position; float v0 = Kmh; inp.throttle = 0; inp.brake = 1; T = 0;
        Step(15f, (t) => Kmh < 80); Console.WriteLine(string.Format("BRAKE    {0:0} -> 80 km/h in {1:0.0} m, {2:0.00} s  {3}", v0, Vector3.Distance(p0, car.transform.position), T, State()));
        Step(6f, (t) => Kmh < 0.5f); Console.WriteLine("STOPPED  " + State());
        // 4. steady corners at fixed speeds, analog steer
        foreach (var target in new[] { 80f, 150f, 230f })
        foreach (var st in new[] { 0.3f, 0.6f, 1f })
        {
            Make(); rb.linearVelocity = new Vector3(0, 0, target / 3.6f); car.gear = 4; Step(0.5f);
            inp.analog = true; inp.steer = st; float maxYaw = 0, sumLat = 0; int n = 0; bool spun = false;
            Step(6f, (t) => { float k = Kmh; inp.throttle = Mathf.Clamp((target - k) * 0.2f, 0, 1); inp.brake = Mathf.Clamp((k - target - 4) * 0.2f, 0, 1); var lv = car.transform.InverseTransformDirection(rb.linearVelocity); if (Math.Abs(Math.Atan2(lv.x, Math.Max(1, lv.z))) > 0.5) spun = true; if (t > 3) { sumLat += car.lateralG; n++; } return false; });
            Console.WriteLine(string.Format("CORNER   {0,3} km/h steer {1:0.0}: {2}  avg latG {3:0.00}{4}", target, st, State(), sumLat / Math.Max(1, n), spun ? "  SPUN" : ""));
        }
        // 5. keyboard: full lock at 150 km/h, aids on and off
        foreach (var stab in new[] { true, false })
        {
            Make(stab); rb.linearVelocity = new Vector3(0, 0, 150 / 3.6f); car.gear = 5; Step(0.3f); inp.analog = false; inp.steer = 1; inp.throttle = 0.6f; bool spun = false;
            Step(4f, (t) => { var lv = car.transform.InverseTransformDirection(rb.linearVelocity); if (Math.Abs(Math.Atan2(lv.x, Math.Max(1, lv.z))) > 0.5) spun = true; return false; });
            Console.WriteLine("KEYLOCK  stability " + stab + ": " + State() + (spun ? "  SPUN" : ""));
        }
        // 6. pulling away on full lock
        Make(); Step(1f); inp.analog = false; inp.steer = -1; inp.throttle = 1; Step(3f); Console.WriteLine("PULLAWAY " + State());
        // 7. lift mid-corner at 200 (lift-off oversteer?)
        Make(); rb.linearVelocity = new Vector3(0, 0, 200 / 3.6f); car.gear = 6; Step(0.3f); inp.analog = true; inp.steer = 0.5f; inp.throttle = 0.7f; Step(2f); inp.throttle = 0; inp.brake = 0.6f; bool sp = false;
        Step(2f, (t) => { var lv = car.transform.InverseTransformDirection(rb.linearVelocity); if (Math.Abs(Math.Atan2(lv.x, Math.Max(1, lv.z))) > 0.5) sp = true; return false; });
        Console.WriteLine("TRAILBRK " + State() + (sp ? "  SPUN" : ""));
        // 8. power out of a slow corner on the keyboard (full lock, then full throttle): how far the car slides sideways
        foreach (var tc in new[] { true, false })
        {
            Make(); car.tractionControl = tc; rb.linearVelocity = new Vector3(0, 0, 90 / 3.6f); car.gear = 2; Step(0.3f); inp.analog = false; inp.steer = 1; inp.throttle = 0.15f; Step(1.5f);
            inp.throttle = 1; float maxSlip = 0; bool spun2 = false;
            Step(2.5f, (t) => { var lv = car.transform.InverseTransformDirection(rb.linearVelocity); float b = (float)Math.Abs(Math.Atan2(lv.x, Math.Max(1, lv.z))); if (b > maxSlip) maxSlip = b; if (b > 0.5) spun2 = true; return false; });
            Console.WriteLine(string.Format("POWEROUT tc {0}: max body slide {1:0.0}°  {2}{3}", tc, maxSlip * 57.3, State(), spun2 ? "  SPUN" : ""));
        }

        // 9. overlapping surfaces and holes at 200 km/h (Unity's circuits had both): a 60 cm-high strip of run-off lying over
        //    the road for 3 m, then a 1 m hole down to a surface 35 cm lower. The car must stay on the road.
        foreach (var kind in new[] { "LEDGE", "HOLE" })
        {
            Make(); rb.linearVelocity = new Vector3(0, 0, 200 / 3.6f); car.gear = 6; Step(0.5f);
            float z0 = car.transform.position.z + 20f, maxY = -9, maxVy = -9;
            if (kind == "LEDGE") Physics.extra = (x, z) => z > z0 && z < z0 + 3 ? 0.6f : float.NaN;
            else { var g0 = Physics.ground; Physics.ground = (x, z) => z > z0 && z < z0 + 1 ? -0.35f : 0f; }
            inp.throttle = 0.6f; Step(1.5f, (t) => { maxY = Math.Max(maxY, car.transform.position.y); maxVy = Math.Max(maxVy, rb.linearVelocity.y); return false; });
            Physics.extra = (x, z) => float.NaN; Physics.ground = (x, z) => 0f;
            Console.WriteLine(string.Format("{0,-8} highest the car went {1:0.000} m, fastest upward {2:0.00} m/s  {3}", kind, maxY, maxVy, State()));
        }
        // 10. S (brake) held from 60 km/h, on the flat and on 6 % slopes both ways: it must stop, then reverse, then drive off again
        foreach (var sl in new[] { 0f, 0.06f, -0.06f })
        {
            Physics.ground = (x, z) => z * sl; Make(); Step(0.5f); rb.linearVelocity = new Vector3(0, 0, 60 / 3.6f); car.gear = 2; inp.analog = false; inp.throttle = 0; inp.brake = 1; T = 0; float tRev = -1;
            Step(8f, (t) => { if (tRev < 0 && Kmh < -5f) tRev = t; return false; }); string r = State(); inp.brake = 0; inp.throttle = 1; T = 0; float tFwd = -1; Step(5f, (t) => { if (tFwd < 0 && Kmh > 20) tFwd = t; return false; });
            Console.WriteLine(string.Format("REVERSE  slope {0:0.00}: backwards after {1:0.00} s, forwards again {2:0.00} s after pressing W  {3}", sl, tRev, tFwd, r));
            Make(); inp.brake = 1; Step(1f, (t) => { if (inp.brake > 0 && Kmh < -0.5f) inp.brake = 0.2f; return false; }); rb.linearVelocity = Vector3.zero; inp.throttle = 0; inp.brake = 0; Step(0.3f); var q0 = car.transform.position; Step(5f); Console.WriteLine(string.Format("PARKED   slope {0:0.00}: moved {1:0.00} m in 5 s with no pedals", sl, Vector3.Distance(q0, car.transform.position)));
        }
        Physics.ground = (x, z) => 0f;
        // 15. a dip and a climb at speed (Eau Rouge: 10% down, 16% up, turning over 45 m) and a crest: how deep it's squashed, how far it lifts off
        foreach (var v1 in new[] { 180f, 300f })
        {
            Func<float, float> g15 = (z) => { z -= 60; if (z < 0) return -0.10f * z; if (z < 45) return -0.10f * z + 0.26f * z * z / 90f; if (z < 200) return -0.10f * 45 + 0.26f * 22.5f + 0.16f * (z - 45); float c = z - 200, y0 = -4.5f + 5.85f + 24.8f; return c < 60 ? y0 + 0.16f * c - 0.16f * c * c / 120f : y0 + 4.8f; };
            Physics.ground = (x, z) => g15(z); Make(); car.transform.position = new Vector3(0, g15(0), 0); rb.linearVelocity = new Vector3(0, -0.1f * v1 / 3.6f, v1 / 3.6f); car.gear = 7; inp.throttle = 1; float lo = 9, hi = -9;
            Step(320 / (v1 / 3.6f), (t) => { var q = car.transform.position; float e = q.y - g15(q.z); if (t > 0) { lo = Math.Min(lo, e); hi = Math.Max(hi, e); } return false; });
            Console.WriteLine(string.Format("DIP      {0} km/h: lowest {1:0.000} m, highest {2:0.000} m above its place on the road  {3}", v1, lo, hi, State()));
        }
        Physics.ground = (x, z) => 0f;
        // 16. the tow and the dirty air: from 200 km/h flat out on a straight for 1 km, and the speed through a fast corner on full lock
        foreach (var tw in new[] { 0f, 0.5f, 1f })
        {
            Make(); rb.linearVelocity = new Vector3(0, 0, 200 / 3.6f); car.gear = 6; Step(0.3f); inp.throttle = 1; car.tow = tw; T = 0; float z0 = car.transform.position.z, t1 = 0; Step(30f, (t) => { t1 = t; return car.transform.position.z - z0 > 1000; }); float k1 = Kmh; Step(20f);
            float top = Kmh; Make(); rb.linearVelocity = new Vector3(0, 0, 230 / 3.6f); car.gear = 6; car.dirtyAir = tw; Step(0.3f); inp.analog = true; inp.steer = 1; float g = 0; int n = 0; Step(3f, (t) => { inp.throttle = Mathf.Clamp((230 - Kmh) * 0.2f, 0, 1); n++; if (n > 300) g += Math.Abs(Vector3.Dot(rb.linearVelocity, car.transform.forward) * rb.angularVelocity.y) / 9.81f; return false; });
            Console.WriteLine(string.Format("WAKE     {0:0.0}: 1 km from 200 km/h in {1:0.00} s at {2:0} km/h, top {3:0} km/h; fast corner {4:0.00} g", tw, t1, k1, top, g / (n - 300)));
        }
        // 13. how quickly the car answers the steering: time from pressing the key to 63 % and 90 % of the turning it settles at
        foreach (var ana in new[] { false, true }) foreach (var v1 in new[] { 80f, 150f, 230f, 290f })
        {
            Make(); rb.linearVelocity = new Vector3(0, 0, v1 / 3.6f); car.gear = v1 > 250 ? 7 : v1 > 180 ? 5 : 3; Step(0.4f); inp.analog = ana; inp.steer = 1; T = 0; var log = new System.Collections.Generic.List<float>(); float slipMax = 0;
            Step(1.5f, (t) => { inp.throttle = Mathf.Clamp((v1 - Kmh) * 0.2f, 0, 1); log.Add(car.transform.InverseTransformDirection(rb.angularVelocity).y); var lv = car.transform.InverseTransformDirection(rb.linearVelocity); slipMax = Math.Max(slipMax, (float)Math.Abs(Math.Atan2(lv.x, Math.Max(1, lv.z)))); return false; });
            float end = 0; for (int i = log.Count - 60; i < log.Count; i++) end += log[i] / 60; float dt = Time.fixedDeltaTime, t63 = log.FindIndex(y => y > 0.63f * end) * dt, t90 = log.FindIndex(y => y > 0.9f * end) * dt; float pk = 0; foreach (var y in log) pk = Math.Max(pk, y);
            Console.WriteLine(string.Format("RESPONSE {0,-8} {1,3} km/h: 63% in {2:0.00} s, 90% in {3:0.00} s, turning {4:0.00} rad/s (peak {5:0.00}), {6:0.00} g, slide {7:0.0} deg", ana ? "analog" : "keyboard", v1, t63, t90, end, pk, end * Kmh / 3.6f / 9.81f, slipMax * 57.3));
        }
        // 14. brakes held AND full steering (what most people do into a corner): how far round does it get in the first second or two?
        foreach (var ab in new[] { true, false }) foreach (var ana in new[] { false, true }) foreach (var v1 in new[] { 280f, 180f, 110f })
        {
            Make(ab); car.abs = ab; rb.linearVelocity = new Vector3(0, 0, v1 / 3.6f); car.gear = v1 > 250 ? 7 : v1 > 150 ? 5 : 3; Step(0.3f); inp.analog = ana; inp.brake = 1; Step(0.25f); inp.steer = 1; T = 0; float yaw0 = (float)Math.Atan2(car.transform.forward.x, car.transform.forward.z), h1 = 0, endV = 0, lk = 0; bool spunB = false;
            Step(1.0f, (t) => { var lv = car.transform.InverseTransformDirection(rb.linearVelocity); if (Math.Abs(Math.Atan2(lv.x, Math.Max(1, lv.z))) > 0.5) spunB = true; if (car.lockFront || car.lockRear) lk += Time.fixedDeltaTime; return Kmh < 25; });
            h1 = ((float)Math.Atan2(rb.linearVelocity.x, rb.linearVelocity.z) - yaw0) * 57.3f; endV = Kmh;
            Console.WriteLine(string.Format("TURN+BRK abs {0,-5} {1,-8} from {2}: path turned {3:0} deg in {4:0.0} s, now {5:0} km/h, locked {6:0.00} s{7}", ab, ana ? "analog" : "keyboard", v1, h1, T, endV, lk, spunB ? "  SPUN" : ""));
        }
        // 11. held on the grid with W pressed: revs, doesn't move
        { Make(); Step(0.5f); car.holdForLaunch = true; var q0 = car.transform.position; inp.throttle = 1; float hi = 0; Step(2f, (t) => { hi = Math.Max(hi, car.rpm); return false; }); Console.WriteLine(string.Format("REVS     held with W: up to {0:0} rpm, moved {1:0.000} m", hi, Vector3.Distance(q0, car.transform.position))); inp.throttle = 0; Step(2f); Console.WriteLine(string.Format("         let go: {0:0} rpm", car.rpm)); }
        // 12. braking and turning with and without ABS, keyboard and analog: can it still steer, how long does it take
        foreach (var abs in new[] { true, false }) foreach (var ana in new[] { true, false }) foreach (var v1 in new[] { 300f, 200f, 100f })
        {
            Make(); car.abs = abs; rb.linearVelocity = new Vector3(0, 0, v1 / 3.6f); car.gear = v1 > 250 ? 8 : v1 > 150 ? 6 : 3; Step(0.3f); inp.analog = ana; inp.throttle = 0; inp.brake = 1; T = 0; var q0 = car.transform.position; float lockT = 0; int nn = 0;
            Step(8f, (t) => { nn++; if (car.lockFront || car.lockRear) lockT += Time.fixedDeltaTime; return Kmh < 40; });
            Console.WriteLine(string.Format("BRAKES   abs {0,-5} {1,-8} {2} -> 40: {3:0.0} m, {4:0.00} s, locked for {5:0.00} s", abs, ana ? "analog" : "keyboard", v1, Vector3.Distance(q0, car.transform.position), T, lockT));
        }
    }
}
