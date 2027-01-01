using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The debug display's lines in the world (RLDebug puts them on screen): thin ribbons that always face the camera and are as
    // thick near as far, drawn over everything. Forces on the car, and the shapes that are solid.
    public class DebugDraw
    {
        public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Color> c = new List<Color>(); public readonly List<int> t = new List<int>();
        Vector3 eye;
        public static readonly Color Good = new Color(0.24f, 0.85f, 0.45f, 0.95f), Mid = new Color(0.98f, 0.79f, 0.12f, 0.95f), Bad = new Color(0.97f, 0.27f, 0.23f, 0.95f), Plain = new Color(1, 1, 1, 0.9f),
            Faint = new Color(1, 1, 1, 0.38f), Move = new Color(0.33f, 0.68f, 1f, 0.95f), Solid = new Color(0.3f, 0.9f, 0.95f, 0.8f), Wall = new Color(0.98f, 0.55f, 0.15f, 0.7f), Other = new Color(0.8f, 0.5f, 1f, 0.75f);

        public void Clear(Vector3 eye) { v.Clear(); c.Clear(); t.Clear(); this.eye = eye; }
        float Thick(Vector3 p, float w) { return Mathf.Clamp(Vector3.Distance(p, eye), 0.4f, 400f) * 0.00075f * w; }
        public void Line(Vector3 a, Vector3 b, Color col, float w = 2f)
        {
            if (v.Count > 60000) return; Vector3 s = Vector3.Cross(b - a, eye - (a + b) * 0.5f).normalized; int n = v.Count; Vector3 sa = s * Thick(a, w), sb = s * Thick(b, w);
            v.Add(a - sa); v.Add(a + sa); v.Add(b - sb); v.Add(b + sb); for (int i = 0; i < 4; i++) c.Add(col);
            t.Add(n); t.Add(n + 1); t.Add(n + 2); t.Add(n + 2); t.Add(n + 1); t.Add(n + 3);
        }
        public void Arrow(Vector3 a, Vector3 d, Color col, float w = 3f)
        {
            float l = d.magnitude; if (l < 0.02f) return; Vector3 dir = d / l, b = a + d; float h = Mathf.Min(l * 0.5f, Mathf.Max(0.06f, Thick(b, w) * 7f)); Vector3 s = Vector3.Cross(dir, eye - b).normalized * (h * 0.5f), f = b - dir * h;
            Line(a, f, col, w); int n = v.Count; v.Add(f - s); v.Add(f + s); v.Add(b); for (int i = 0; i < 3; i++) c.Add(col); t.Add(n); t.Add(n + 1); t.Add(n + 2);
        }
        public void Cross(Vector3 p, float r, Color col, float w = 3f) { Line(p - Vector3.right * r, p + Vector3.right * r, col, w); Line(p - Vector3.up * r, p + Vector3.up * r, col, w); Line(p - Vector3.forward * r, p + Vector3.forward * r, col, w); }
        public void Circle(Vector3 p, Vector3 x, Vector3 y, Color col, float w = 1.5f, int n = 24) { Vector3 q = p + x; for (int i = 1; i <= n; i++) { float a = i * 2f * 3.14159265f / n; Vector3 r = p + x * Mathf.Cos(a) + y * Mathf.Sin(a); Line(q, r, col, w); q = r; } }

        static readonly Vector3[] k8 = new Vector3[8];
        public void Box(Transform at, Vector3 mid, Vector3 size, Color col, float w = 1.6f)
        {
            for (int i = 0; i < 8; i++) k8[i] = at.TransformPoint(mid + new Vector3((i & 1) == 0 ? -size.x : size.x, (i & 2) == 0 ? -size.y : size.y, (i & 4) == 0 ? -size.z : size.z) * 0.5f);
            for (int i = 0; i < 8; i++) for (int b = 1; b < 8; b <<= 1) if ((i & b) == 0) Line(k8[i], k8[i | b], col, w);
        }
        // (a capsule lying along its own z, as CarShape makes them)
        public void Capsule(Transform at, Vector3 mid, float r, float height, Color col, float w = 1.6f)
        {
            float h = Mathf.Max(0, height * 0.5f - r); Vector3 x = at.TransformPoint(mid + Vector3.right * r) - at.TransformPoint(mid), y = at.TransformPoint(mid + Vector3.up * r) - at.TransformPoint(mid), a = at.TransformPoint(mid - Vector3.forward * h), b = at.TransformPoint(mid + Vector3.forward * h), z = (at.TransformPoint(mid + Vector3.forward * r) - at.TransformPoint(mid));
            Circle(a, x, y, col, w, 10); Circle(b, x, y, col, w, 10); Line(a + x, b + x, col, w); Line(a - x, b - x, col, w); Line(a + y, b + y, col, w); Line(a - y, b - y, col, w);
            foreach (var s in new[] { x, y, x * -1f, y * -1f }) { Line(a + s, a - z * 0.7f + s * 0.7f, col, w); Line(a - z * 0.7f + s * 0.7f, a - z, col, w); Line(b + s, b + z * 0.7f + s * 0.7f, col, w); Line(b + z * 0.7f + s * 0.7f, b + z, col, w); }
        }

        // What holds the car up and moves it: at each tyre an arrow up for the weight on it (half a metre when it's what it carries
        // standing still), a ring for the most it can grip and an arrow in the ring for what it's using, green to red. Beside the
        // wheel a bar for how far its spring is squashed. Blue: where the car is really going.
        public void Forces(RaceCar car, Transform at, Vector3 velocity, Vector3 middle)
        {
            const float R = 0.62f;
            for (int k = 0; k < 4; k++)
            {
                var i = car.info[k]; float outw = k % 2 == 0 ? -1f : 1f; Vector3 p = at.TransformPoint(i.at + Vector3.up * 0.03f), up = at.up;
                if (!i.down) { Cross(p, 0.14f, Bad); continue; }
                float used = Mathf.Sqrt(i.side * i.side + i.along * i.along) / Mathf.Max(1f, i.grip);
                Circle(p, at.TransformDirection(i.sideWay) * R, at.TransformDirection(i.alongWay) * R, Faint);
                Arrow(p, (at.TransformDirection(i.sideWay) * i.side + at.TransformDirection(i.alongWay) * i.along) * (R / Mathf.Max(1f, i.grip)), Use(used), 4.5f);
                Arrow(p, up * (0.5f * i.load / Mathf.Max(1f, i.still)), Plain, 3.5f);
                // the spring: a bar 40 cm tall for all its travel, with a mark where it meets its stop
                Vector3 b = at.TransformPoint(i.at + new Vector3(outw * 0.34f, 0.12f, 0)); float full = RaceCar.MaxTravel, share = Mathf.Clamp01(i.travel / full);
                Line(b, b + up * 0.4f, Faint, 7f); Line(b, b + up * (0.4f * share), i.travel > car.bumpStop ? Bad : i.travel > car.bumpStop * 0.8f ? Mid : Good, 7f);
                Vector3 m = b + up * (0.4f * car.bumpStop / full), sx = at.right * 0.05f; Line(m - sx, m + sx, Plain, 2.5f);
            }
            Cross(middle, 0.07f, Plain); if (velocity.sqrMagnitude > 1f) Arrow(middle, velocity * 0.045f, Move, 4f);
        }
        public static Color Use(float u) { return u < 0.7f ? Good : u < 0.93f ? Mid : Bad; }

        public void Shape(Collider q, Color col)
        {
            var b = q as BoxCollider; if (b != null) { Box(b.transform, b.center, b.size, col); return; }
            var s = q as CapsuleCollider; if (s != null) Capsule(s.transform, Vector3.zero, s.radius, s.height, col);
        }
        // where the car touched something in the last few seconds: a mark, and an arrow for the push
        public void Touches(RaceCar car, float now, float keep)
        {
            foreach (var q in car.touches) { float age = now - q.t; if (age > keep || age < 0) continue; var col = Mid; col.a = 0.95f * (1f - age / keep * 0.7f); Cross(q.at, 0.05f, col, 4f); Arrow(q.at, q.n * Mathf.Clamp(q.push / 60000f, 0.1f, 1.6f), col, 3.5f); }
        }
    }
}
