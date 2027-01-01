// Runs the game's own car (RaceCar.cs, CarShape.cs) without Unity and writes what the debug display would show at one moment:
// its numbers (values.txt) and the lines DebugDraw.cs makes (lines.json), seen from a camera behind the car.
//   mcs -langversion:7.2 -out:dbg.exe ../sim/SimUnity.cs More.cs Program.cs $R/Runtime/{RaceCar,RLSurface,CarShape,DebugDraw}.cs
//   mono dbg.exe corner|brake|hit out-folder
using System; using System.IO; using System.Reflection; using System.Text; using System.Globalization; using UnityEngine; using RaceLimit;
public static class Program
{
    static readonly CultureInfo CI = CultureInfo.InvariantCulture;
    public static void Main(string[] a)
    {
        string what = a[0]; var g = new GameObject("PlayerCar"); var rb = g.AddComponent<Rigidbody>();
        foreach (var w in new[] { ("FL", -0.78f, 1.7f), ("FR", 0.78f, 1.7f), ("RL", -0.76f, -1.7f), ("RR", 0.76f, -1.7f) })
        { var p = new GameObject("RL_Wheel_" + w.Item1); p.transform.parent = g.transform; p.transform.localPosition = new Vector3(w.Item2, 0.352f, w.Item3); var s = new GameObject("RL_WheelSpin_" + w.Item1); s.transform.parent = p.transform; }
        var inp = new GameObject("i").AddComponent<CarInput>(); var car = g.AddComponent<RaceCar>(); car.input = inp; car.record = true; var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        typeof(RaceCar).GetMethod("Awake", bf).Invoke(car, null); var fu = typeof(RaceCar).GetMethod("FixedUpdate", bf); g.transform.position = new Vector3(0, 0.02f, 0); inp.analog = true; float dt = Time.fixedDeltaTime;
        float kmh = what == "brake" ? 290 : 205; rb.linearVelocity = new Vector3(0, 0, kmh / 3.6f); car.gear = what == "brake" ? 7 : 5; int n = what == "brake" ? 190 : 260;
        for (int i = 0; i < n; i++)
        {
            if (what == "brake") { inp.brake = i > 60 ? 1 : 0; inp.throttle = i > 60 ? 0 : 1; inp.steer = i > 130 ? 0.12f : 0; } else { inp.steer = i > 60 ? 0.55f : 0; inp.throttle = 0.75f; }
            fu.Invoke(car, null); rb.Integrate(dt); Time.time += dt;
        }
        var t = car.transform;
        if (what == "hit") // (a hit as the physics would report it: the nose against a barrier on the left)
        {
            var c = new Collision { impulse = t.right * 5200f - t.forward * 2600f, relativeVelocity = rb.linearVelocity, collider = new GameObject("RL_Wall_L_120").AddComponent<BoxCollider>() }; c.contacts = new[] { new ContactPoint { point = t.TransformPoint(new Vector3(-0.86f, 0.38f, 2.72f)), normal = t.right } };
            typeof(RaceCar).GetMethod("OnCollisionEnter", bf).Invoke(car, new object[] { c }); for (int i = 0; i < 25; i++) { fu.Invoke(car, null); Time.time += dt; }
        }
        var d = new DebugDraw(); d.Clear(t.TransformPoint(new Vector3(float.Parse(a[2], CI), float.Parse(a[3], CI), float.Parse(a[4], CI)))); int mode = int.Parse(a[5]);
        if ((mode & 2) != 0) foreach (var q in g.GetComponentsInChildren<Collider>()) d.Shape(q, what == "hit" ? DebugDraw.Bad : DebugDraw.Solid);
        if ((mode & 1) != 0) d.Forces(car, t, rb.linearVelocity, t.TransformPoint(rb.centerOfMass)); d.Touches(car, Time.time, 4f);
        var sb = new StringBuilder("{\"v\":["); foreach (var v in d.v) { var l = t.InverseTransformPoint(v); sb.Append(l.x.ToString("0.###", CI) + "," + l.y.ToString("0.###", CI) + "," + l.z.ToString("0.###", CI) + ","); } sb.Length--; sb.Append("],\"c\":["); foreach (var q in d.c) sb.Append(string.Format(CI, "{0:0.##},{1:0.##},{2:0.##},{3:0.##},", q.r, q.g, q.b, q.a)); sb.Length--; sb.Append("],\"t\":[" + string.Join(",", d.t) + "]}"); File.WriteAllText(Path.Combine(a[1], "lines.json"), sb.ToString());
        var o = new StringBuilder(); Action<string, float> P = (k, v) => o.Append(k + " " + v.ToString("R", CI) + "\n");
        for (int k = 0; k < 4; k++) { var i = car.info[k]; P("down" + k, i.down ? 1 : 0); P("travel" + k, i.travel); P("load" + k, i.load); P("used" + k, (float)Math.Sqrt(i.side * i.side + i.along * i.along) / Math.Max(1, i.grip)); P("slip" + k, i.slip); }
        P("kmh", car.kmh); P("gear", car.gear); P("rpm", car.rpm); P("latG", car.lateralG); P("longG", car.longitudinalG); P("steer", car.steerAngle); P("yaw", t.InverseTransformDirection(rb.angularVelocity).y); P("down", car.downforce); P("drag", car.dragForce); P("engine", car.engineW); P("deploy", car.deployW); P("harvest", car.harvestW_now); P("brakes", car.brakeShare); P("ers", car.ers); P("pitch", (float)Math.Asin(t.forward.y)); P("roll", (float)Math.Atan2(t.right.y, t.up.y)); P("abs", car.absActive ? 1 : 0); P("tc", car.tcActive ? 1 : 0); P("stab", car.stabilityActive ? 1 : 0); P("wear", car.wear); P("stop", car.bumpStop); P("hits", car.hits.Count); if (car.hits.Count > 0) P("dv", car.hits[0].dv);
        File.WriteAllText(Path.Combine(a[1], "values.txt"), o.ToString()); Console.WriteLine(what + ": " + d.v.Count + " points, " + car.hits.Count + " hits, " + car.touches.Count + " touches, " + car.kmh + " km/h");
    }
}
