// Runs the game's RaceCar.cs one physics step at a time for crash.py: reads where the car is, how it's moving and what it
// touched in the last step; answers with the forces RaceCar asks for and any speed it changed itself.
using System; using System.Globalization; using System.Reflection; using UnityEngine; using RaceLimit;
namespace RaceLimit { public class CarGarage : MonoBehaviour { public int era = 2026; } public static class RaceSettings { public static int Era = 2026; } public static class CarShape { public static void Build(GameObject g, int era) { } }
    public class CarInput : MonoBehaviour { public float throttle, brake, steer; public bool analog = true, boost, lookBack, gearUp, gearDown, camera, reset, biasUp, biasDown, aero, info, pause; } }
public static class Bridge
{
    static RaceCar car; static Rigidbody rb; static CarInput inp; static MethodInfo fu, up, enter, stay; static float hit;
    static void Make()
    {
        Sim.all.Clear(); hit = 0;
        var g = new GameObject("PlayerCar"); rb = g.AddComponent<Rigidbody>(); g.AddComponent<Collider>();
        foreach (var w in new[] { ("FL", -0.78f, 1.7f), ("FR", 0.78f, 1.7f), ("RL", -0.76f, -1.7f), ("RR", 0.76f, -1.7f) })
        { var p = new GameObject("RL_Wheel_" + w.Item1); p.transform.parent = g.transform; p.transform.localPosition = new Vector3(w.Item2, 0.352f, w.Item3); var s = new GameObject("RL_WheelSpin_" + w.Item1); s.transform.parent = p.transform; }
        var ig = new GameObject("RaceLimit"); inp = ig.AddComponent<CarInput>(); car = g.AddComponent<RaceCar>(); car.input = inp; car.damageMode = 1; car.onHit = (dv, o) => { hit = Math.Max(hit, dv); };
        var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var t = typeof(RaceCar);
        t.GetMethod("Awake", bf).Invoke(car, null); fu = t.GetMethod("FixedUpdate", bf); up = t.GetMethod("Update", bf); enter = t.GetMethod("OnCollisionEnter", bf); stay = t.GetMethod("OnCollisionStay", bf);
    }
    static string N(Vector3 v) { return string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} ", v.x, v.y, v.z); }
    public static void Main()
    {
        string ln; Make(); var other = new GameObject("Other"); var otherRb = other.AddComponent<Rigidbody>(); var col = other.AddComponent<Collider>(); var gnd = new GameObject("Ground"); var gc = gnd.AddComponent<Collider>(); gnd.AddComponent<RLSurface>();
        while ((ln = Console.ReadLine()) != null)
        {
            var q = ln.Split(' ');
            if (q[0] == "STEP") { float sz = float.Parse(q[1], CultureInfo.InvariantCulture), sh = float.Parse(q[2], CultureInfo.InvariantCulture); Physics.ground = (x, z) => z > sz ? sh : 0f; Console.WriteLine("0"); Console.Out.Flush(); continue; }
            if (q[0] == "NEW") { Physics.ground = (x, z) => 0f; Make(); car.gear = int.Parse(q[1]); Console.WriteLine(N(rb.centerOfMass) + rb.maxDepenetrationVelocity.ToString(CultureInfo.InvariantCulture)); Console.Out.Flush(); continue; }
            int i = 0; Func<float> f = () => float.Parse(q[i++], CultureInfo.InvariantCulture); Func<Vector3> v3 = () => { float a = f(), b = f(), c = f(); return new Vector3(a, b, c); };
            var pos = v3(); var rot = new Quaternion(f(), f(), f(), f()); rb.transform.SetPositionAndRotation(pos, rot); rb.linearVelocity = v3(); rb.angularVelocity = v3();
            inp.throttle = f(); inp.brake = f(); inp.steer = f(); int n = (int)f();
            for (int k = 0; k < n; k++)
            {   // (first touch or still touching; the ground, a wall or a car)
                bool first = f() > 0; int what = (int)f(); var c = new Collision { impulse = v3(), relativeVelocity = v3(), collider = what == 0 ? gc : col, rigidbody = what == 2 ? otherRb : null }; c.contacts = new[] { new ContactPoint { point = v3(), normal = v3() } };
                var m = first ? enter : stay; if (m != null) m.Invoke(car, new object[] { c });
            }
            rb.F = new Vector3(); rb.T = new Vector3(); up.Invoke(car, null); fu.Invoke(car, null); Time.time += Time.fixedDeltaTime;
            Console.WriteLine(N(rb.F) + N(rb.T) + N(rb.linearVelocity) + N(rb.angularVelocity) + N(rb.transform.position - pos) + car.wheelsDown + " " + hit.ToString(CultureInfo.InvariantCulture)); Console.Out.Flush();
        }
    }
}
