using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The rows of polystyrene blocks across an escape road (Monza's first chicane), so nobody drives straight through. They weigh
    // next to nothing: a car that goes into one doesn't feel it, and the block flies off and tumbles to a stop. Where they stand is
    // in the circuit's .track.json (foam: x, y, z, turn, red or white); they're put back when the race restarts.
    public class RLFoam : MonoBehaviour
    {
        class Block { public Vector3 p, v, spin; public Quaternion q; public float floor; public bool moving; }
        struct Wheel { public Vector3 at; public float t; }
        static RLFoam me;
        readonly List<Block>[] blocks = { new List<Block>(), new List<Block>() }; readonly Matrix4x4[][] m = new Matrix4x4[2][]; readonly Material[] mats = new Material[2];
        readonly Dictionary<int, Wheel> wheels = new Dictionary<int, Wheel>(); Mesh cube; Bounds all; int layer; bool moving;

        public static void Build(TrackInfo track)
        {
            me = null; var d = track.data; if (d == null || d.foam == null || d.foam.Length < 5) return;
            var go = new GameObject("RL_Foam"); var s = go.AddComponent<RLFoam>(); s.layer = track.model != null ? track.model.gameObject.layer : 0;
            for (int i = 0; i + 4 < d.foam.Length; i += 5)
            {
                float yaw = d.foam[i + 3]; Vector3 p = track.Map(d.foam[i], d.foam[i + 1] + 0.25f, d.foam[i + 2]), along = track.Map(d.foam[i] + Mathf.Cos(yaw), d.foam[i + 1] + 0.25f, d.foam[i + 2] - Mathf.Sin(yaw)) - p;
                s.blocks[d.foam[i + 4] > 0.5f ? 1 : 0].Add(new Block { p = p, floor = p.y, q = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up) });
                if (i == 0) s.all = new Bounds(p, Vector3.one); else s.all.Encapsulate(p);
            }
            s.all.Expand(6f);
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube); s.cube = tmp.GetComponent<MeshFilter>().sharedMesh; Destroy(tmp);
            s.mats[0] = TecproBarrier.Mat(new Color(0.93f, 0.93f, 0.90f), 0.12f); s.mats[1] = TecproBarrier.Mat(new Color(0.72f, 0.09f, 0.11f), 0.12f);
            for (int k = 0; k < 2; k++) { s.m[k] = new Matrix4x4[s.blocks[k].Count]; s.Pose(k); }
            me = s;
        }

        void Pose(int k) { var L = blocks[k]; for (int i = 0; i < L.Count; i++) m[k][i] = Matrix4x4.TRS(L[i].p, L[i].q, new Vector3(1f, 0.5f, 0.5f)); }

        // A tyre of some car this moment (the same call that lays the tyre marks): a block in its way, or in the way of the nose ahead of it, goes flying
        public static void Tyre(int key, Vector3 at)
        {
            if (me == null || !me.all.Contains(at)) return;
            Wheel w; float now = Time.time; bool had = me.wheels.TryGetValue(key, out w); me.wheels[key] = new Wheel { at = at, t = now };
            if (!had || now - w.t > 0.2f || now - w.t < 1e-4f) return;
            Vector3 v = (at - w.at) / (now - w.t); v.y = 0; float u = v.magnitude; if (u < 0.6f || u > 120f) return; Vector3 dir = v / u;
            for (int k = 0; k < 2; k++) foreach (var b in me.blocks[k])
            {
                Vector3 o = b.p - at; o.y = 0; float f = Vector3.Dot(o, dir); if (f < -0.5f || f > 1.1f + u * 0.02f || b.p.y > at.y + 1.1f) continue;
                Vector3 side = o - dir * f; if (side.magnitude > 0.75f) continue;
                if (Vector3.Dot(b.v, dir) > u * 0.5f) continue; // (already on its way)
                float r = Mathf.Abs(Mathf.Sin(b.p.x * 12.9f + b.p.z * 78.2f));
                b.v = dir * u * (0.75f + 0.35f * r) + (side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.zero) * u * 0.18f + Vector3.up * Mathf.Min(7f, 0.8f + u * (0.05f + 0.09f * r));
                b.spin = new Vector3(r - 0.5f, 0.6f - r, 0.5f - r * 0.7f) * Mathf.Min(900f, 60f + u * 26f); b.moving = true; me.moving = true;
            }
        }

        void Update()
        {
            if (moving)
            {
                moving = false; float dt = Mathf.Min(Time.deltaTime, 0.05f);
                for (int k = 0; k < 2; k++)
                {
                    bool any = false;
                    foreach (var b in blocks[k])
                    {
                        if (!b.moving) continue; any = true;
                        b.v += Vector3.down * 9.81f * dt; b.v *= Mathf.Exp(-(0.5f + 0.045f * b.v.magnitude) * dt); b.p += b.v * dt; b.q = Quaternion.Euler(b.spin * dt) * b.q; // (so light that the air stops it)
                        if (b.p.y <= b.floor && b.v.y < 0) { b.p.y = b.floor; b.v.y = -b.v.y * 0.35f; b.v.x *= 0.72f; b.v.z *= 0.72f; b.spin *= 0.6f; }
                        if (b.p.y <= b.floor + 0.02f && b.v.sqrMagnitude < 0.5f) { b.moving = false; b.v = Vector3.zero; b.p.y = b.floor; b.q = Quaternion.Euler(0, b.q.eulerAngles.y, 0); } // (ends lying flat)
                    }
                    if (any) { Pose(k); moving = true; }
                }
            }
            for (int k = 0; k < 2; k++) if (m[k].Length > 0) Graphics.DrawMeshInstanced(cube, 0, mats[k], m[k], m[k].Length, null, UnityEngine.Rendering.ShadowCastingMode.On, true, layer);
        }
    }
}
