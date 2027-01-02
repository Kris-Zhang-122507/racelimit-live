using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // While the start is delayed: marshals sweeping the water off the road in front of the grid, and television pictures of it
    // (DelayShots) in place of your car's camera. The camera key changes between the two.
    public class RLBroadcast : MonoBehaviour
    {
        static RLBroadcast me; public static bool On { get { return me != null && me.tv; } } public static bool Here { get { return me != null; } }
        class Man { public Transform t; public MeshFilter f; public float s, lat, turn, phase; public bool pushing; }
        readonly List<Man> men = new List<Man>(); readonly Mesh[] mesh = new Mesh[MarshalShape.SWEEP]; readonly List<Object> mine = new List<Object>(); TrackInfo track; bool tv = true, leaving; float t, gone;

        public static void Begin(TrackInfo track) { End(); var b = new GameObject("RL_Broadcast").AddComponent<RLBroadcast>(); b.track = track; b.Make(); me = b; }
        public static void End() { if (me != null) { var g = me.gameObject; me = null; Destroy(g); } }
        public static void Swap() { if (me != null) me.tv = !me.tv; }

        void Make()
        {
            System.Func<Color, float, float, Material> mat = (c, smooth, metal) => { var m = TrackMaterials.Lit(c, smooth, null, metal); m.name = "RL_Marshal"; mine.Add(m); return m; };
            var mats = new Material[MarshalShape.KINDS]; mats[MarshalShape.STEEL] = mat(new Color(0.52f, 0.54f, 0.56f), 0.45f, 0.4f); mats[MarshalShape.ORANGE] = mat(new Color(0.95f, 0.3f, 0.04f), 0.5f, 0); mats[MarshalShape.DARK] = mat(new Color(0.05f, 0.05f, 0.06f), 0.4f, 0); mats[MarshalShape.SKIN] = mat(new Color(0.72f, 0.5f, 0.38f), 0.3f, 0); mats[MarshalShape.WHITE] = mat(new Color(0.88f, 0.89f, 0.9f), 0.4f, 0); // (wet through: they shine more than usual)
            int[] kinds = { MarshalShape.STEEL, MarshalShape.ORANGE, MarshalShape.DARK, MarshalShape.SKIN, MarshalShape.WHITE }; var use = new Material[kinds.Length]; for (int k = 0; k < kinds.Length; k++) use[k] = mats[kinds[k]];
            for (int i = 0; i < mesh.Length; i++)
            {
                var P = MarshalShape.New(); MarshalShape.Sweep(P, i / (float)mesh.Length); var m = mesh[i] = new Mesh { name = "RL_Sweeper" }; mine.Add(m); var v = new List<Vector3>(); var n = new List<Vector3>(); foreach (int k in kinds) { v.AddRange(P[k].v); n.AddRange(P[k].n); }
                m.SetVertices(v); m.SetNormals(n); m.subMeshCount = kinds.Length; int o = 0; for (int k = 0; k < kinds.Length; k++) { var q = new List<int>(P[kinds[k]].t); for (int j = 0; j < q.Count; j++) q[j] += o; m.SetTriangles(q, k); o += P[kinds[k]].v.Count; } m.RecalculateBounds();
            }
            foreach (var w in MarshalShape.Sweepers(track.data.half))
            {
                var go = new GameObject("Marshal sweeping"); if (track.model != null) go.layer = track.model.gameObject.layer; go.transform.SetParent(transform, false); var a = new Man { t = go.transform, f = go.AddComponent<MeshFilter>(), s = w.x, lat = w.y, turn = w.z, phase = w.w }; go.AddComponent<MeshRenderer>().sharedMaterials = use; men.Add(a);
            }
            Move(0);
        }
        // a place s metres past the line, lat to the left, up off the road
        Vector3 At(float s, float lat, float up) { float f = s / track.length * track.N; int i = Mathf.FloorToInt(f); f -= i; int a = track.Wrap(i), b = track.Wrap(i + 1); return Vector3.Lerp(track.centre[a], track.centre[b], f) + track.left[a] * lat + Vector3.up * up; }
        void Move(float dt)
        {
            t += dt; foreach (var m in men)
            {
                float round = t / MarshalShape.ROUND + m.phase, u = Mathf.Repeat(round, 1f); m.f.sharedMesh = mesh[Mathf.FloorToInt(u * mesh.Length) % mesh.Length];
                Vector3 ahead = track.forward[track.Wrap(Mathf.RoundToInt(m.s / track.length * track.N))], go = Quaternion.AngleAxis(-m.turn, Vector3.up) * ahead, p = At(m.s + MarshalShape.WALK * t / MarshalShape.ROUND, m.lat, 0); m.t.SetPositionAndRotation(p, Quaternion.LookRotation(go, Vector3.up));
                Vector2 b = MarshalShape.Broom(u); if (b.y < 0.005f && Mathf.Repeat(u * 2f, 1f) > 0.06f && dt > 0) RLFx.Splash(p + go * b.x, go, Vector3.Cross(Vector3.up, go), MarshalShape.BROOM, 1f, p.y);
            }
        }
        void Update() { Move(Time.deltaTime); var d = RaceDirector.Active; leaving = d != null && d.logic != null && d.logic.clearing >= 0; if (leaving) gone += Time.deltaTime; } // (while the grid is cleared: from the crane)
        // the camera's place for this moment (ChaseCamera)
        public static void Film(Camera cam)
        {
            Vector3 eye, look; float fov; DelayShots.At(me.leaving ? DelayShots.EACH * 3f + Mathf.Min(DelayShots.EACH - 0.01f, me.gone) : me.t, me.track.data.half, me.At, out eye, out look, out fov); float j = me.t; // (held by someone: never quite still)
            look += new Vector3(Mathf.PerlinNoise(j * 0.5f, 1f) - 0.5f, Mathf.PerlinNoise(j * 0.6f, 5f) - 0.5f, Mathf.PerlinNoise(j * 0.5f, 9f) - 0.5f) * 0.14f;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye, Vector3.up)); cam.fieldOfView = fov; cam.nearClipPlane = 0.1f;
        }
        void OnDestroy() { if (me == this) me = null; foreach (var o in mine) if (o != null) Destroy(o); }
    }
}
