using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The crews at work round their cars while nobody may drive (PitLineShape): in the pit lane under a red flag, and on the grid when the start is delayed.
    // The tyre blankets come off in time, and they clear out before the cars go. If it rains, every car has a gazebo in its team's colours over it, folded
    // out when they arrive and folded up when they leave, with the team's equipment round it. RaceDirector makes one of these; there's nothing of it the rest of the time.
    public class RLPitLine : MonoBehaviour
    {
        class Team { public RaceLogic.Car c; public GameObject root, left, right, blankets, tent, kit; public float open; }
        readonly List<Team> teams = new List<Team>(); readonly List<Object> mine = new List<Object>(); readonly Dictionary<int, Material[]> suits = new Dictionary<int, Material[]>(); Material[] mats;
        public System.Func<float, Pose> pose; public System.Func<RaceLogic.Car, Pose> slot; RaceLogic g; bool rain, onGrid; static RLPitLine me;

        public static RLPitLine Build(Transform under, RaceLogic g, System.Func<float, Pose> pose, System.Func<RaceLogic.Car, Pose> slot)
        {
            me = new GameObject("RL_PitLine").AddComponent<RLPitLine>(); me.transform.SetParent(under, false); me.g = g; me.pose = pose; me.slot = slot; return me;
        }
        // whether this place is under one of the gazebos (0 to 1): the rain sounds like it there
        public static float Under(Vector3 p)
        {
            if (me == null) return 0; float most = 0; foreach (var q in me.teams) if (q.open > 0.5f) { Vector3 d = q.root.transform.InverseTransformPoint(p); if (Mathf.Abs(d.x) < PitLineShape.WIDE / 2 + 0.2f && Mathf.Abs(d.z) < PitLineShape.LONG / 2 + 0.2f && d.y < PitLineShape.EAVE + 0.3f) most = Mathf.Max(most, q.open); } return most;
        }
        Material Mat(Color c, float smooth) { var m = TrackMaterials.Lit(c, smooth, null, 0); m.name = "RL_PitCrew"; mine.Add(m); return m; }
        void Make()
        {
            mats = new Material[MarshalShape.KINDS]; mats[MarshalShape.STEEL] = Mat(new Color(0.5f, 0.52f, 0.54f), 0.5f); mats[MarshalShape.DARK] = Mat(new Color(0.05f, 0.05f, 0.06f), 0.25f); mats[MarshalShape.SKIN] = Mat(new Color(0.72f, 0.5f, 0.38f), 0.25f); var lit = Mat(new Color(0.1f, 0.2f, 0.28f), 0.7f); if (lit.HasProperty("_EmissionColor")) { lit.EnableKeyword("_EMISSION"); lit.SetColor("_EmissionColor", new Color(0.08f, 0.2f, 0.3f)); } mats[MarshalShape.FENCE] = lit; /* (the screens) */ mats[MarshalShape.WHITE] = Mat(new Color(0.88f, 0.89f, 0.9f), 0.35f);
            int kinds = MarshalShape.KINDS; System.Func<System.Action<MarshalShape.Part[]>, KeyValuePair<Mesh, List<int>>> mesh = f =>
            {
                var P = MarshalShape.New(); f(P); var m = new Mesh { name = "RL_PitCrew" }; var v = new List<Vector3>(); var n = new List<Vector3>(); var use = new List<int>(); foreach (var q in P) { v.AddRange(q.v); n.AddRange(q.n); } m.SetVertices(v); m.SetNormals(n); int o = 0; for (int k = 0; k < kinds; k++) if (P[k].t.Count > 0) use.Add(k); m.subMeshCount = use.Count; int s = 0;
                for (int k = 0; k < kinds; k++) { if (P[k].t.Count > 0) { var t = new List<int>(P[k].t.Count); foreach (int i in P[k].t) t.Add(i + o); m.SetTriangles(t, s++); } o += P[k].v.Count; } m.RecalculateBounds(); mine.Add(m); return new KeyValuePair<Mesh, List<int>>(m, use);
            };
            var L = mesh(P => PitLineShape.Crew(P, -1)); var R = mesh(P => PitLineShape.Crew(P, 1)); var B = mesh(PitLineShape.Blankets); var G = mesh(PitLineShape.Gazebo); var K = mesh(PitLineShape.Kit);
            foreach (var c in g.cars)
            {
                if (c.retired || c.finished) continue; var q = new Team { c = c, root = new GameObject("Crew of " + c.code) }; q.root.transform.SetParent(transform, false); int ti = Mathf.Clamp(c.isPlayer ? GameData.TeamIndex(RaceSettings.Team) : c.teamIdx, 0, GameData.Teams.Length - 1); var own = Own(ti);
                System.Func<KeyValuePair<Mesh, List<int>>, GameObject> put = k => { var go = new GameObject("RL_Crew"); go.transform.SetParent(q.root.transform, false); go.AddComponent<MeshFilter>().sharedMesh = k.Key; var mm = new Material[k.Value.Count]; for (int i = 0; i < mm.Length; i++) { int w = k.Value[i]; mm[i] = w == MarshalShape.ORANGE ? own[0] : w == MarshalShape.ROOF ? own[1] : w == MarshalShape.SIGN ? own[2] : mats[w]; } go.AddComponent<MeshRenderer>().sharedMaterials = mm; return go; };
                q.left = put(L); q.right = put(R); q.blankets = put(B); q.tent = put(G); q.kit = put(K); q.tent.SetActive(false); q.kit.SetActive(false); var at = onGrid ? slot(c) : pose(g.LinePd(c)); q.root.transform.SetPositionAndRotation(at.position, at.rotation); teams.Add(q);
            }
        }
        // a team's colour, its second one, and its name in the two
        Material[] Own(int ti)
        {
            Material[] m; if (suits.TryGetValue(ti, out m)) return m; var t = GameData.Teams[ti]; if (letters == null) { var f = Resources.Load<TextAsset>("RL_WheelFont"); letters = new WheelScreen(f != null ? f.bytes : null); }
            float lum = t.accent.r * 0.3f + t.accent.g * 0.59f + t.accent.b * 0.11f, l0 = t.body.r * 0.3f + t.body.g * 0.59f + t.body.b * 0.11f; Color ink = Mathf.Abs(lum - l0) > 0.25f ? t.body : lum > 0.5f ? new Color(0.06f, 0.06f, 0.07f) : Color.white; var tex = new Texture2D(512, 64, TextureFormat.RGBA32, true) { name = "RL_TeamName", anisoLevel = 8, wrapMode = TextureWrapMode.Clamp }; tex.SetPixels32(letters.Word(t.name, 512, 64, t.accent, ink)); tex.Apply(true); mine.Add(tex);
            var sign = TrackMaterials.Lit(Color.white, 0.2f, tex, 0); sign.name = "RL_TeamName"; mine.Add(sign); return suits[ti] = new[] { Mat(t.body, 0.2f), Mat(t.accent, 0.2f), sign };
        }
        WheelScreen letters;
        public void Clear() { foreach (var q in teams) Destroy(q.root); teams.Clear(); foreach (var o in mine) if (o != null) Destroy(o); mine.Clear(); suits.Clear(); }
        static void Show(GameObject o, bool on) { if (o.activeSelf != on) o.SetActive(on); }
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        void Update()
        {
            bool wait = g != null && g.control == RaceLogic.Control.Waiting, grid = g != null && g.delayed, on = wait || grid; if (!on || teams.Count > 0 && grid != onGrid) { if (teams.Count > 0) Clear(); if (!on) return; } onGrid = grid; if (teams.Count == 0) Make();
            rain = grid || g.wx != null && g.wx.on && g.wx.meanRain > (rain ? 0.04f : 0.08f);
            // when each thing goes: the clock of a red flag (it runs at three times the speed until 15 s), or the last ten seconds of a delay. 1: gone
            float left = grid ? g.clearing < 0 ? 999f : g.clearing : g.waitClock, kitOff = grid ? (9.5f - left) / 2.5f : (48f - left) / 9f, tentOff = grid ? (7.5f - left) / 3.5f : (38f - left) / 14f, crewOff = grid ? (4f - left) / 3f : (15f - left) / 5f; bool warm = left > (grid ? 9f : 300f);
            float ko = Ease(kitOff), co = Ease(crewOff), dt = Time.deltaTime; var eye = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            foreach (var q in teams)
            {
                bool here = !q.c.retired, near = (q.root.transform.position - eye).sqrMagnitude < 190f * 190f; Show(q.left, here && co < 1f); Show(q.right, here && co < 1f); q.left.transform.localPosition = Vector3.left * co * 1.1f; q.right.transform.localPosition = Vector3.right * co * 1.1f; Show(q.blankets, here && warm && near);
                // the gazebo: folded out from a bundle beside the car, and back again
                q.open = Mathf.MoveTowards(q.open, here && rain && tentOff <= 0 ? 1f : here && rain ? 1f - Mathf.Clamp01(tentOff) : 0, dt / (rain ? 1.6f : 2.5f)); float w = Ease(q.open), f = Mathf.Lerp(0.09f, 1f, w); Show(q.tent, q.open > 0.001f); q.tent.transform.localScale = new Vector3(f, Mathf.Lerp(0.82f, 1f, w), f); q.tent.transform.localPosition = new Vector3((1f - w) * 2.25f, 0.12f * Mathf.Sin(w * Mathf.PI), 0);
                Show(q.kit, here && rain && ko < 1f && near); q.kit.transform.localPosition = new Vector3(0, 0, -ko * 0.5f);
            }
        }
        void OnDestroy() { Clear(); if (me == this) me = null; }
    }
}
