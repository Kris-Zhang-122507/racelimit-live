using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The crews at work in the pit lane under a red flag (PitLineShape): they come to their cars when everyone's in line, the tyre blankets come off at
    // 5 minutes, and at 15 seconds they clear the lane. RaceDirector makes one of these; there's nothing of it the rest of the time.
    public class RLPitLine : MonoBehaviour
    {
        class Team { public RaceLogic.Car c; public GameObject root, left, right, blankets, umbrella; }
        readonly List<Team> teams = new List<Team>(); readonly List<Object> mine = new List<Object>(); readonly Dictionary<int, Material> suits = new Dictionary<int, Material>(); Material[] mats;
        public System.Func<float, Pose> pose; RaceLogic g; bool rain;

        public static RLPitLine Build(Transform under, RaceLogic g, System.Func<float, Pose> pose)
        {
            var me = new GameObject("RL_PitLine").AddComponent<RLPitLine>(); me.transform.SetParent(under, false); me.g = g; me.pose = pose; return me;
        }
        Material Mat(Color c, float smooth) { var m = TrackMaterials.Lit(c, smooth, null, 0); m.name = "RL_PitCrew"; mine.Add(m); return m; }
        void Make()
        {
            mats = new Material[MarshalShape.KINDS]; mats[MarshalShape.STEEL] = Mat(new Color(0.5f, 0.52f, 0.54f), 0.5f); mats[MarshalShape.DARK] = Mat(new Color(0.05f, 0.05f, 0.06f), 0.25f); mats[MarshalShape.SKIN] = Mat(new Color(0.72f, 0.5f, 0.38f), 0.25f); mats[MarshalShape.WHITE] = Mat(new Color(0.88f, 0.89f, 0.9f), 0.35f);
            int kinds = MarshalShape.KINDS; System.Func<System.Action<MarshalShape.Part[]>, KeyValuePair<Mesh, List<int>>> mesh = f =>
            {
                var P = MarshalShape.New(); f(P); var m = new Mesh { name = "RL_PitCrew" }; var v = new List<Vector3>(); var n = new List<Vector3>(); var use = new List<int>(); foreach (var q in P) { v.AddRange(q.v); n.AddRange(q.n); } m.SetVertices(v); m.SetNormals(n); int o = 0; for (int k = 0; k < kinds; k++) if (P[k].t.Count > 0) use.Add(k); m.subMeshCount = use.Count; int s = 0;
                for (int k = 0; k < kinds; k++) { if (P[k].t.Count > 0) { var t = new List<int>(P[k].t.Count); foreach (int i in P[k].t) t.Add(i + o); m.SetTriangles(t, s++); } o += P[k].v.Count; } m.RecalculateBounds(); mine.Add(m); return new KeyValuePair<Mesh, List<int>>(m, use);
            };
            var L = mesh(P => PitLineShape.Crew(P, -1)); var R = mesh(P => PitLineShape.Crew(P, 1)); var B = mesh(PitLineShape.Blankets); var U = mesh(PitLineShape.Umbrella);
            foreach (var c in g.cars)
            {
                if (c.retired || c.finished) continue; var q = new Team { c = c, root = new GameObject("Crew of " + c.code) }; q.root.transform.SetParent(transform, false); Material suit; int ti = c.isPlayer ? GameData.TeamIndex(RaceSettings.Team) : c.teamIdx; if (!suits.TryGetValue(ti, out suit)) suits[ti] = suit = Mat(GameData.Teams[Mathf.Clamp(ti, 0, GameData.Teams.Length - 1)].body, 0.15f);
                System.Func<KeyValuePair<Mesh, List<int>>, GameObject> put = k => { var go = new GameObject("RL_Crew"); go.transform.SetParent(q.root.transform, false); go.AddComponent<MeshFilter>().sharedMesh = k.Key; var mm = new Material[k.Value.Count]; for (int i = 0; i < mm.Length; i++) mm[i] = k.Value[i] == MarshalShape.ORANGE ? suit : mats[k.Value[i]]; go.AddComponent<MeshRenderer>().sharedMaterials = mm; return go; };
                q.left = put(L); q.right = put(R); q.blankets = put(B); q.umbrella = put(U); var at = pose(g.LinePd(c)); q.root.transform.SetPositionAndRotation(at.position, at.rotation); teams.Add(q);
            }
        }
        public void Clear() { foreach (var q in teams) Destroy(q.root); teams.Clear(); foreach (var o in mine) if (o != null) Destroy(o); mine.Clear(); suits.Clear(); }
        void Update()
        {
            bool on = g != null && g.control == RaceLogic.Control.Waiting; if (!on) { if (teams.Count > 0) Clear(); return; } if (teams.Count == 0) Make();
            rain = g.wx != null && g.wx.on && g.wx.meanRain > (rain ? 0.04f : 0.08f); float off = Mathf.Clamp01((15f - g.waitClock) / 5f); // (back against the wall and the garages, then gone)
            foreach (var q in teams) { bool here = off < 1f && !q.c.retired; if (q.left.activeSelf != here) { q.left.SetActive(here); q.right.SetActive(here); } q.left.transform.localPosition = Vector3.left * off * 1.1f; q.right.transform.localPosition = Vector3.right * off * 1.1f; bool b = g.waitClock > 300f, u = rain && g.waitClock > 20f; if (q.blankets.activeSelf != b) q.blankets.SetActive(b); if (q.umbrella.activeSelf != u) q.umbrella.SetActive(u); }
        }
        void OnDestroy() { Clear(); }
    }
}
