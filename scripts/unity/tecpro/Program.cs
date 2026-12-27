// Builds a circuit's Tecpro with the game's own code, optionally drives a car-shaped thing into it, and writes what would be drawn.
//   tec.exe <circuit.txt> <out.json> <sample> <side L|R> <metres each way> [speed km/h, angle° into the barrier]
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using UnityEngine; using RaceLimit;
static class Program
{
    static void Main(string[] a)
    {
        CultureInfo.DefaultThreadCurrentCulture = System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        var d = new TrackInfo.Data(); foreach (var ln in File.ReadAllLines(a[0])) { var q = ln.Split(' '); var f = typeof(TrackInfo.Data).GetField(q[0]); if (q[0] == "half") f.SetValue(d, float.Parse(q[1])); else if (q[0].StartsWith("tec")) f.SetValue(d, q.Skip(1).Select(int.Parse).ToArray()); else f.SetValue(d, q.Skip(1).Select(float.Parse).ToArray()); }
        var go = new GameObject("track"); var t = go.AddComponent<TrackInfo>(); t.data = d; var cg = new GameObject("car"); var car = cg.AddComponent<RaceCar>(); car.body = cg.AddComponent<Rigidbody>(); car.body.mass = 800; car.body.inertiaTensor = new Vector3(250, 1000, 900);
        var bx = cg.AddComponent<BoxCollider>(); bx.center = new Vector3(0, 0.62f, 0.1f); bx.size = new Vector3(1.8f, 0.5f, 5.2f);
#if SHAPES
        CarShape.Build(cg, 2026);
#endif
        if (a[1] == "tris") { foreach (TecproModel.Kind kd in Enum.GetValues(typeof(TecproModel.Kind))) Console.WriteLine(kd + ": near " + TecproModel.Make(kd, 0, true).t[0].Count / 3 + ", far " + TecproModel.Make(kd, 0, false).t[0].Count / 3 + " triangles"); return; }
        if (a[1] == "shapes")   // tec.exe <circuit.txt> shapes <year>: the car's solid shapes, to draw over its model
        {
            var g2 = new GameObject("c2"); CarShape.Build(g2, int.Parse(a[2])); var o2 = new List<string>();
            foreach (var part in g2.GetComponent<CarShape>().GetComponent<Transform>().children[0].children) { var tr = part.transform; var b2 = part.GetComponent<BoxCollider>(); var c2 = part.GetComponent<CapsuleCollider>();
                if (b2) o2.Add(string.Format("{{\"n\":\"{0}\",\"box\":[{1},{2},{3},{4},{5},{6}]}}", part.gameObject.name, -b2.center.x, b2.center.y, b2.center.z, b2.size.x, b2.size.y, b2.size.z));
                else { var f = tr.localRotation * Vector3.forward * (c2.height / 2 - c2.radius); var p0 = tr.localPosition; o2.Add(string.Format("{{\"n\":\"{0}\",\"bar\":[{1},{2},{3},{4},{5},{6},{7}]}}", part.gameObject.name, -(p0.x - f.x), p0.y - f.y, p0.z - f.z, -(p0.x + f.x), p0.y + f.y, p0.z + f.z, c2.radius)); } }
            Console.WriteLine("[" + string.Join(",", o2) + "]"); return;
        }
        var bar = go.AddComponent<TecproBarrier>(); bar.track = t; bar.car = car; Call(bar, "Start");
        int i0 = int.Parse(a[2]), k = a[3] == "L" ? 0 : 1, span = int.Parse(a[4]); float s = k == 0 ? 1 : -1;
        float[] W = k == 0 ? d.wallL : d.wallR; Vector3 outw = t.left[i0] * s;
        if (a.Length > 6)
        {
            float v = float.Parse(a[5]) / 3.6f, ang = float.Parse(a[6]) * Mathf.Deg2Rad; Vector3 dir = t.forward[i0] * Mathf.Cos(ang) + outw * Mathf.Sin(ang);
            Vector3 hit = t.Beside(i0, s * W[i0], d.y[i0]); car.transform.rotation = Quaternion.LookRotation(dir, Vector3.up); car.transform.position = hit - dir * 5f; car.body.linearVelocity = dir * v; float dt = 0.01f; Time.fixedDeltaTime = dt; float peak = 0; Vector3 pv = car.body.linearVelocity; float deep = 0;
            float yaw0 = (float)Math.Atan2(dir.x, dir.z);
            for (int n = 0; n < 220; n++)
            {
                Call(bar, "FixedUpdate"); var b = car.body; peak = Math.Max(peak, (b.linearVelocity - pv).magnitude / dt / 9.81f); if (n % 6 == 0 && n < 130 || n == 219) { float lat = Math.Abs(t.Lateral(car.transform.position, t.Nearest(car.transform.position))); var fwd = car.transform.forward; Console.WriteLine("t={0:0.00} v {1,5:0.0} km/h  lat-wall {2,6:0.00}  angle to it {3,4:0} deg  in foam {4}", n * dt, b.linearVelocity.magnitude * 3.6f, lat - W[i0], Math.Asin(Math.Max(-1, Math.Min(1, Vector3.Dot(fwd, t.left[t.Nearest(car.transform.position)] * s)))) * 57.3, bar.carInFoam); }
                { // the concrete behind it
                    float[] R = (k == 0 ? d.tecL : d.tecR).Select(q => q > 0 ? q * 0.31f + (q - 1) * 0.16f : 0f).ToArray();
                    foreach (var c in cg.GetComponent<CarShape>().outline) { var p = car.transform.TransformPoint(c); int i = t.Nearest(p); float over = Math.Abs(t.Lateral(p, i)) - W[i] - R[i]; if (over <= 0) continue; var n2 = t.left[i] * s; var arm = p - b.worldCenterOfMass; arm.y = 0; float vn = Vector3.Dot(b.GetPointVelocity(p), n2), x = Vector3.Cross(arm, n2).y, me = 1 / (1 / b.mass + x * x / 1000f); if (vn > 0) { if (vn > 2) Console.WriteLine("      concrete at " + (vn * 3.6f).ToString("0") + " km/h"); var ap = p; ap.y = b.worldCenterOfMass.y; b.AddForceAtPosition(-n2 * (me * vn * 1.1f), ap, ForceMode.Impulse); } car.transform.position = car.transform.position - n2 * over * 0.5f; }
                }
                pv = b.linearVelocity; var tr = car.transform; tr.position = tr.position + b.linearVelocity * dt; var w = b.angularVelocity; tr.rotation = Quaternion.AngleAxis(w.y * dt * Mathf.Rad2Deg, Vector3.up) * tr.rotation; if (!bar.carInFoam) { b.linearVelocity = b.linearVelocity * (1 - 0.6f * dt); b.angularVelocity = b.angularVelocity * (1 - 1.5f * dt); }
            }
            Console.WriteLine("peak {0:0} g", peak);
        }
        Graphics.calls.Clear(); if (Environment.GetEnvironmentVariable("FAR") != null) { var ff = typeof(TecproBarrier).GetField("near", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); ff.SetValue(bar, typeof(TecproBarrier).GetField("far", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(bar)); }
        Call(bar, "Update");
        Vector3 c0 = t.Beside(i0, s * W[i0], d.y[i0]); Func<Vector3, string> V = p => string.Format("{0:0.####},{1:0.####},{2:0.####}", -(p.x - c0.x), p.y - c0.y, p.z - c0.z); Func<Vector3, string> D = p => string.Format("{0:0.#####},{1:0.#####},{2:0.#####}", -p.x, p.y, p.z);
        var sb = new StringBuilder("{\"half\":" + d.half + ",\"parts\":["); bool first = true;
        foreach (var c in Graphics.calls)
        {
            var o = new StringBuilder(); var idx = new List<int>(); var pos = new List<string>(); var uv = new List<string>(); var nor = new List<string>(); int bn = 0;
            foreach (var m in c.m)
            {
                if (c.m.Length > 1 && (m.T - c0).magnitude > span) continue; var map = new Dictionary<int, int>();
                var T = c.mesh.t[c.sub]; for (int q = 0; q < T.Count; q += 3) { var p0 = m.MultiplyPoint3x4(c.mesh.v[T[q]]); if (c.m.Length == 1 && (p0 - c0).magnitude > span) continue; for (int e = 0; e < 3; e++) { int src = T[q + (e == 1 ? 2 : e == 2 ? 1 : 0)], dst; if (!map.TryGetValue(src, out dst)) { dst = bn++; map[src] = dst; pos.Add(V(m.MultiplyPoint3x4(c.mesh.v[src]))); if (c.mesh.n.Count > src) nor.Add(D((m.MultiplyPoint3x4(c.mesh.n[src]) - m.T).normalized)); if (c.mesh.uv.Count > src) uv.Add(c.mesh.uv[src].x + "," + c.mesh.uv[src].y); } idx.Add(dst); } }
            }
            if (idx.Count == 0) continue; sb.Append(first ? "" : ",").Append("{\"c\":[" + c.mat.color.r + "," + c.mat.color.g + "," + c.mat.color.b + "],\"tex\":\"" + (c.mat.mainTexture != null ? c.mat.mainTexture.name : "") + "\",\"n\":[" + string.Join(",", nor) + "],\"p\":[" + string.Join(",", pos) + "],\"uv\":[" + string.Join(",", uv) + "],\"i\":[" + string.Join(",", idx) + "]}"); first = false;
        }
        sb.Append("],\"road\":["); for (int n = -span; n <= span; n++) { int i = t.Wrap(i0 + n); sb.Append(n > -span ? "," : "").Append(V(t.Beside(i, d.half, d.y[i])) + "," + V(t.Beside(i, -d.half, d.y[i])) + "," + V(t.Beside(i, s * (W[i] + 3f), (k == 0 ? d.wallYL : d.wallYR)[i])) + "," + V(t.Beside(i, s * W[i], (k == 0 ? d.wallYL : d.wallYR)[i]))); }
        var cp = car.transform; { var tr2 = k == 0 ? d.tecL : d.tecR; sb.Append("],\"wall\":["); for (int n = -span; n <= span; n++) { int i = t.Wrap(i0 + n); sb.Append(n > -span ? "," : "").Append(V(t.Beside(i, s * (W[i] + Math.Max(0, tr2[i] * 0.58f) + 0.12f), (k == 0 ? d.wallYL : d.wallYR)[i]))); } }
        sb.Append("],\"in\":[" + D(-outw) + "],\"along\":[" + D(t.forward[i0]) + "],\"car\":[" + V(cp.position) + "," + D(cp.forward) + "]}"); File.WriteAllText(a[1], sb.ToString());
    }
    static void Call(object o, string m) { o.GetType().GetMethod(m, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Invoke(o, null); }
}
