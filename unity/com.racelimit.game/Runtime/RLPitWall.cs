using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The pit wall in a race: each team's own stand (PitWallShape) in place of the plain ones in the circuit's model, with both
    // engineers and the boss at screens that show the real race. They get up and cheer, hold their heads, point, or turn to watch
    // their car stop. Your team holds a board out to you as you come down the straight. Two teams do all this from the garage,
    // and leave a short stand. RaceDirector makes one of these. What's far away isn't drawn, and nobody moves unless you could see it.
    public class RLPitWall : MonoBehaviour
    {
        class Stand
        {
            public int team, end = 1; public PitWallShape.Style style; public Vector3 at, x, z, old; /* (old: where the circuit's plain one was) */ public float wall; public GameObject root, people; public MeshFilter shown; public Material[] own; public readonly Mesh[][] book = new Mesh[5][]; public readonly List<int>[] use = new List<int>[5];
            public PitWallShape.Mood mood; public float since, until; public bool desk; public Stand pair; public bool wasFinished, wasOut; public MeshRenderer draw; public int picture = -1;
        }
        readonly List<Stand> stands = new List<Stand>(); readonly List<Object> mine = new List<Object>(); Material[] common; Material glass; Texture2D picture; PitScreens screens; WheelScreen letters; RaceSession session; RaceLogic g; RaceDirector director; TrackInfo track; int cell; float nextCell; string lastSaid = "";
        // the board
        GameObject board, holder; Texture2D boardPic; float raised; string boardText = ""; Stand mineStand;

        public static RLPitWall Build(RaceDirector d, RaceSession s)
        {
            var t = s.track; if (t == null || t.data == null || t.data.stands == null || t.data.stands.Length < 60) return null; var w = new GameObject("RL_PitWall").AddComponent<RLPitWall>(); w.transform.SetParent(d.transform, false); w.session = s; w.director = d; w.g = d.logic; w.track = t;
            try { w.Make(); } catch (System.Exception e) { Debug.LogWarning("RaceLimit: the pit wall: " + e); } return w;
        }
        Material Mat(Color c, float smooth, Texture2D tex = null) { var m = TrackMaterials.Lit(c, smooth, tex, 0); m.name = "RL_PitWall"; mine.Add(m); return m; }
        void Make()
        {
            var f = Resources.Load<TextAsset>("RL_WheelFont"); letters = new WheelScreen(f != null ? f.bytes : null); screens = new PitScreens(letters); picture = new Texture2D(PitScreens.TW, PitScreens.TH, TextureFormat.RGBA32, true) { name = "RL_PitScreens", anisoLevel = 4, wrapMode = TextureWrapMode.Clamp }; mine.Add(picture);
            common = new Material[MarshalShape.KINDS]; common[MarshalShape.STEEL] = Mat(new Color(0.5f, 0.52f, 0.54f), 0.5f); common[MarshalShape.DARK] = Mat(new Color(0.045f, 0.045f, 0.055f), 0.35f); common[MarshalShape.SKIN] = Mat(new Color(0.72f, 0.5f, 0.38f), 0.25f); common[MarshalShape.WHITE] = Mat(new Color(0.86f, 0.87f, 0.88f), 0.3f);
            glass = common[MarshalShape.FENCE] = Mat(new Color(0.02f, 0.02f, 0.025f), 0.7f); if (glass.HasProperty("_EmissionColor")) { glass.EnableKeyword("_EMISSION"); glass.SetColor("_EmissionColor", Color.white * 1.15f); if (glass.HasProperty("_EmissionMap")) glass.SetTexture("_EmissionMap", picture); }
            var S = track.data.stands; int me = GameData.TeamIndex(RaceSettings.Team);
            for (int t = 0; t < 10 && t < GameData.Teams.Length; t++)
            {
                float wall = S[t * 6 + 4] * 0.01f; if (wall <= 0) continue; float ry = S[t * 6 + 3] * 0.01f; Vector3 at = track.Map(S[t * 6] * 0.01f, S[t * 6 + 1] * 0.01f, S[t * 6 + 2] * 0.01f), to = track.Map(S[t * 6] * 0.01f + Mathf.Sin(ry), S[t * 6 + 1] * 0.01f, S[t * 6 + 2] * 0.01f + Mathf.Cos(ry)) - at; to.y = 0; to = to.normalized;
                var q = new Stand { team = t, style = PitWallShape.Styles[t], at = at, z = to, x = Vector3.Cross(Vector3.up, to), wall = wall, own = Own(t) }; q.end = Vector3.Dot(q.x, track.forward[track.Nearest(at, -1)]) > 0 ? -1 : 1; q.old = at + q.x * (S[t * 6 + 5] * 0.01f); Put(q, P => PitWallShape.Stand(P, q.style, wall), "Stand of " + GameData.Teams[t].name); stands.Add(q); if (t == me) mineStand = q;
                // (in the garage: the desk just inside the door, across the lane from the stand)
                if (q.style.bossInGarage && track.boxes != null && t < track.boxes.Length) { float lane = Vector3.Dot(track.boxes[t] - at, to), door = 6.4f + (lane - 6.4f) / 0.45f; var k = new Stand { team = t, style = q.style, at = at + to * (door + 1.1f) + q.x * 1.9f, z = -to, x = -q.x, desk = true, own = q.own }; k.at.y = track.boxes[t].y; Put(k, P => PitWallShape.GarageDesk(P, 3), "Desk of " + GameData.Teams[t].name); stands.Add(k); q.pair = k; }
            }
            Clear(); MakeBoard(); MapPoints(); for (int c = 0; c < PitWallShape.CELLS; c++) screens.Draw(c, g); picture.SetPixels32(screens.px); picture.Apply(true);
        }
        void Put(Stand q, System.Action<MarshalShape.Part[]> shape, string name)
        {
            List<int> use; var m = Solid(shape, out use); q.root = new GameObject(name); q.root.layer = gameObject.layer; q.root.transform.SetParent(transform, false); q.root.transform.SetPositionAndRotation(q.at, Quaternion.LookRotation(q.z, Vector3.up)); q.root.AddComponent<MeshFilter>().sharedMesh = m; q.root.AddComponent<MeshRenderer>().sharedMaterials = Skins(q, use);
            q.people = new GameObject("People"); q.people.layer = gameObject.layer; q.people.transform.SetParent(q.root.transform, false); q.shown = q.people.AddComponent<MeshFilter>(); q.draw = q.people.AddComponent<MeshRenderer>();
        }
        Material[] Skins(Stand q, List<int> use) { var m = new Material[use.Count]; for (int i = 0; i < m.Length; i++) { int w = use[i]; m[i] = w == MarshalShape.ORANGE ? q.own[0] : w == MarshalShape.ROOF ? q.own[1] : w == MarshalShape.SIGN ? q.own[2] : common[w]; } return m; }
        Mesh Solid(System.Action<MarshalShape.Part[]> shape, out List<int> use)
        {
            var P = MarshalShape.New(); shape(P); var m = new Mesh { name = "RL_PitWall" }; var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); use = new List<int>(); foreach (var q in P) { v.AddRange(q.v); n.AddRange(q.n); u.AddRange(q.uv); } if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); for (int k = 0; k < P.Length; k++) if (P[k].t.Count > 0) use.Add(k); m.subMeshCount = use.Count;
            int o = 0, s = 0; for (int k = 0; k < P.Length; k++) { if (P[k].t.Count > 0) { var t = new List<int>(P[k].t.Count); foreach (int i in P[k].t) t.Add(i + o); m.SetTriangles(t, s++); } o += P[k].v.Count; } m.RecalculateBounds(); mine.Add(m); return m;
        }
        Material[] Own(int ti)
        {
            var t = GameData.Teams[ti]; float lum = t.accent.r * 0.3f + t.accent.g * 0.59f + t.accent.b * 0.11f, l0 = t.body.r * 0.3f + t.body.g * 0.59f + t.body.b * 0.11f; Color ink = Mathf.Abs(lum - l0) > 0.25f ? t.body : lum > 0.5f ? new Color(0.06f, 0.06f, 0.07f) : Color.white; var tex = new Texture2D(512, 64, TextureFormat.RGBA32, true) { name = "RL_TeamName", anisoLevel = 8, wrapMode = TextureWrapMode.Clamp }; tex.SetPixels32(letters.Word(t.name, 512, 64, t.accent, ink)); tex.Apply(true); mine.Add(tex);
            return new[] { Mat(t.body, 0.35f), Mat(t.accent, 0.35f), Mat(Color.white, 0.25f, tex) };
        }
        // ---- the plain stands in the circuit's model, and the fence where the boards go: taken out (each piece of the model is copied once, then changed) ----
        void Clear()
        {
            if (track.model == null) return; var copies = new HashSet<Mesh>();
            foreach (var f in track.model.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<MeshRenderer>(); if (r == null || f.sharedMesh == null || r.sharedMaterial == null || !f.sharedMesh.isReadable) continue; string n = r.sharedMaterial.name; if (n.StartsWith("rl_fence") || n.StartsWith("rl_road") || n.StartsWith("rl_tarmac") || n.StartsWith("rl_grass") || n.StartsWith("rl_conc")) continue; bool clear = r.sharedMaterial.renderQueue >= 2450; var b = r.bounds; b.Expand(8f); var near = new List<Stand>(); foreach (var q in stands) if (!q.desk && b.Contains(q.at + Vector3.up)) near.Add(q); if (near.Count == 0) continue;
                var m = f.sharedMesh; var v = m.vertices; var w = f.transform.localToWorldMatrix; var wp = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) wp[i] = w.MultiplyPoint3x4(v[i]); Mesh own = null;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var t = m.GetTriangles(s); var left = new List<int>(t.Length); for (int k = 0; k < t.Length; k += 3) if (!Gone(near, wp[t[k]], wp[t[k + 1]], wp[t[k + 2]], clear)) { left.Add(t[k]); left.Add(t[k + 1]); left.Add(t[k + 2]); }
                    if (left.Count == t.Length) continue; if (own == null) { own = copies.Contains(m) ? m : Instantiate(m); own.name = m.name; if (copies.Add(own)) mine.Add(own); } own.SetTriangles(left, s);
                }
                if (own != null) f.sharedMesh = own;
            }
        }
        static bool Gone(List<Stand> near, Vector3 a, Vector3 b, Vector3 c, bool clear)
        {
            foreach (var q in near)
            {
                float lo = 99, hi = -99, mid = 0, mx = 0; bool all = true; for (int i = 0; i < 3 && all; i++) { Vector3 d = (i == 0 ? a : i == 1 ? b : c) - (clear ? q.at : q.old); float x = Vector3.Dot(d, q.x), z = Vector3.Dot(d, q.z); if (Mathf.Abs(x) > (clear ? 6.5f : 3.2f) || z < -0.8f || z > 1.5f || d.y < -0.12f || d.y > q.wall + 2.7f) all = false; lo = Mathf.Min(lo, d.y); hi = Mathf.Max(hi, d.y); mid += z / 3f; mx += x / 3f; }
                if (!all) continue; if (clear || hi - lo > 2.3f && mid < -0.1f) { if (Mathf.Abs(mx - PitWallShape.BoardX(q.style, q.end)) < 0.95f && mid < 0 && hi > q.wall + 0.5f) return true; continue; } // (the fence and its posts: only where the board goes out)
                if (hi > 0.25f && (mid > 0.015f || hi > q.wall + 0.03f)) return true;
            }
            return false;
        }

        // ---- the screens ----
        float mx = 1, cx, cy, size = 1; readonly Vector2[] dots = new Vector2[24]; float nextDots;
        Vector2 M(float x, float z) { return new Vector2(0.5f + (mx * x - cx) / size, 0.5f - (z - cy) / size); }
        void MapPoints()
        {
            var d = track.data; mx = track.worldSpace ? -1 : 1; float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; for (int i = 0; i < d.n; i += 10) { x0 = Mathf.Min(x0, mx * d.x[i]); x1 = Mathf.Max(x1, mx * d.x[i]); z0 = Mathf.Min(z0, d.z[i]); z1 = Mathf.Max(z1, d.z[i]); } cx = (x0 + x1) / 2; cy = (z0 + z1) / 2; size = Mathf.Max(1f, Mathf.Max(x1 - x0, z1 - z0));
            var p = new List<Vector2>(); for (int i = 0; i < d.n; i += 12) p.Add(M(d.x[i], d.z[i])); screens.map = p.ToArray(); screens.speed = new float[90]; screens.gas = new float[90]; screens.stop = new float[90]; screens.dotCol = new Color32[g.cars.Count]; screens.dots = new Vector2[g.cars.Count]; Dots();
        }
        void Dots() { int k = 1; foreach (var c in g.cars) { int i = g.IndexAt(c.s), at = c.isPlayer ? 0 : k++; if (at >= screens.dots.Length) continue; screens.dots[at] = M(track.data.x[i], track.data.z[i]); screens.dotCol[at] = GameData.Team(c.team).body; } }

        // ---- the board ----
        void MakeBoard()
        {
            if (mineStand == null) return; List<int> use; var m = Solid(PitWallShape.Board, out use); board = new GameObject("Pit board"); board.layer = gameObject.layer; board.transform.SetParent(mineStand.root.transform, false); boardPic = new Texture2D(PitScreens.BW, PitScreens.BH, TextureFormat.RGBA32, true) { name = "RL_PitBoard", anisoLevel = 8, wrapMode = TextureWrapMode.Clamp }; mine.Add(boardPic); var face = Mat(Color.white, 0.15f, boardPic); if (face.HasProperty("_EmissionColor")) { face.EnableKeyword("_EMISSION"); face.SetColor("_EmissionColor", Color.white * 0.35f); if (face.HasProperty("_EmissionMap")) face.SetTexture("_EmissionMap", boardPic); }
            board.AddComponent<MeshFilter>().sharedMesh = m; var mm = Skins(mineStand, use); for (int i = 0; i < mm.Length; i++) if (use[i] == MarshalShape.SIGN) mm[i] = face; board.AddComponent<MeshRenderer>().sharedMaterials = mm;
            var s = mineStand.style; float x = PitWallShape.BoardX(s, mineStand.end); var h = Solid(P => { MarshalShape.Box(P[MarshalShape.STEEL], new Vector3(x, PitWallShape.DECK / 2, 0.45f), Vector3.right, Vector3.up, Vector3.forward, 0.7f, PitWallShape.DECK, 0.6f); PitWallShape.Person(P, new Vector3(x, 1.3f, 0.5f), PitWallShape.DECK, new Vector3(0, 0, -1), PitWallShape.Holds, 1); }, out use); holder = new GameObject("With the board"); holder.layer = gameObject.layer; holder.transform.SetParent(mineStand.root.transform, false); holder.AddComponent<MeshFilter>().sharedMesh = h; holder.AddComponent<MeshRenderer>().sharedMaterials = Skins(mineStand, use);
        }
        void Board(float dt)
        {
            if (board == null) return; var me = g.player; Vector3 p = session.car.transform.position, d = mineStand.at - p; int i = track.Nearest(mineStand.at, -1); Vector3 run = track.forward[i]; float ahead = Vector3.Dot(d, run); bool coming = ahead > -4f && ahead < 420f && Vector3.Dot(session.car.transform.forward, run) > 0.5f && !session.onPit && g.phase == RaceLogic.Phase.Racing && !me.finished && !me.retired && me.lapsDone > 0;
            raised = Mathf.MoveTowards(raised, coming ? 1 : 0, dt * (coming ? 1.3f : 2f)); bool on = raised > 0.001f; if (board.activeSelf != on) board.SetActive(on); if (!on) { boardText = ""; return; }
            if (boardText == "")
            {
                int pos = g.PositionOf(me); var o = pos > 1 ? g.order[pos - 2] : g.order.Count > 1 ? g.order[1] : null; float gap = o != null ? Mathf.Abs(o.s - me.s) / Mathf.Max(20f, me.v) : 0; string b = o == null || gap > 99f ? "" : (pos > 1 ? "+" : "−") + (gap < 9.95f ? gap.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : Mathf.RoundToInt(gap).ToString()), c = director.radio != null && director.radio.radio != null && director.radio.radio.boxing ? "BOX" : "L" + Mathf.Max(0, g.laps - me.lapsDone);
                boardText = "P" + pos + b + c; boardPic.SetPixels32(screens.Board("P" + pos, b, c)); boardPic.Apply(true);
            }
            // out over the wall, facing the cars that are coming, and a little to the middle of the road
            float k = raised * raised * (3 - 2 * raised); Vector3 look = (-run * 0.95f - mineStand.z * 0.3f).normalized; var rot = Quaternion.LookRotation(look, Vector3.up); board.transform.SetPositionAndRotation(mineStand.at + mineStand.x * PitWallShape.BoardX(mineStand.style, mineStand.end) - mineStand.z * Mathf.Lerp(-0.1f, 0.5f, k) + Vector3.up * (mineStand.wall + Mathf.Lerp(-0.5f, 0.28f, k)), Quaternion.AngleAxis((1f - k) * 70f, mineStand.x) * rot);
        }

        // ---- what they're doing ----
        void Feel(Stand q, PitWallShape.Mood m, float secs) { if (q == null) return; if (q.mood != m) { q.mood = m; q.since = Time.time; } q.until = Time.time + secs; if (q.pair != null) { if (q.pair.mood != m) { q.pair.mood = m; q.pair.since = Time.time; } q.pair.until = q.until; } }
        void Update()
        {
            if (g == null || session == null || session.paused || track == null) return; float dt = Time.deltaTime, now = Time.time; var eye = Camera.main != null ? Camera.main.transform.position : Vector3.zero; bool seen = false;
            // your speed and pedals round the lap
            if (screens.speed != null && track.length > 0) { int b = Mathf.Clamp((int)(track.dist[session.idx] / track.length * 90f), 0, 89); screens.here = b; screens.speed[b] = Mathf.Clamp01(session.car.kmh / 340f); screens.gas[b] = session.car.throttle; screens.stop[b] = session.car.brake; }
            // your own pit wall follows what's said on the radio
            var r = director.radio != null ? director.radio.radio : null; if (r != null && r.now != null && !r.now.driver && r.now.id != lastSaid) { lastSaid = r.now.id; Said(lastSaid); } else if (r != null && r.now == null) lastSaid = "";
            foreach (var c in g.cars)
            {
                Stand q = null; foreach (var s in stands) if (!s.desk && s.team == (c.isPlayer ? GameData.TeamIndex(RaceSettings.Team) : c.teamIdx)) { q = s; break; } if (q == null) continue;
                if (c.finished && !q.wasFinished) { int p = g.PositionOf(c); if (p > 0 && (p <= 3 || p <= 10 && g.cars.Count > 12)) { q.wasFinished = true; Feel(q, PitWallShape.Mood.Cheer, p == 1 ? 25f : p <= 3 ? 16f : 6f); } }
                if (c.retired && !q.wasOut) { q.wasOut = true; Feel(q, PitWallShape.Mood.Sad, 14f); } if ((c.inBox || c.isPlayer && session.inStop) && q.mood == PitWallShape.Mood.Work) Feel(q, PitWallShape.Mood.Watch, 3.5f);
            }
            foreach (var q in stands)
            {
                float d = (q.at - eye).sqrMagnitude; bool on = d < 420f * 420f, close = d < 130f * 130f; if (q.root.activeSelf != on) q.root.SetActive(on); if (!on) continue; if (d < 90f * 90f) seen = true; if (q.people.activeSelf != close) q.people.SetActive(close); if (!close) continue;
                if (now > q.until && q.mood != PitWallShape.Mood.Work) { q.mood = PitWallShape.Mood.Work; q.since = now; } Show(q, d < 55f * 55f && RaceSettings.Graphics > 0);
            }
            // a screen at a time, a few times a second, and only if you could read them
            if (seen && now > nextCell) { nextCell = now + 0.28f; if (cell == 2) Dots(); screens.radio = r; screens.Draw(cell, g); picture.SetPixels32(screens.px); picture.Apply(true); cell = (cell + 1) % PitWallShape.CELLS; }
            Board(dt);
        }
        void Said(string id)
        {
            if (mineStand == null) return; if (id == "win" || id == "podium") Feel(mineStand, PitWallShape.Mood.Cheer, 25f); else if (id == "pos_up" || id == "lead" || id == "fastest" || id == "nice_save") Feel(mineStand, PitWallShape.Mood.Cheer, 3.2f); else if (id == "crash" || id == "retire" || id == "spin" || id == "penalty" || id == "limits3" || id == "pit_missed" || id == "contact_again") Feel(mineStand, PitWallShape.Mood.Sad, 6f); else if (id == "box" || id == "pit_ask" || id.StartsWith("to_") || id == "sc" || id == "yellow" || id == "gap_behind") Feel(mineStand, PitWallShape.Mood.Point, 4f);
        }
        // the picture for now (each made the first time it's wanted, one a frame, and kept)
        static int made;
        void Show(Stand q, bool moving)
        {
            int m = (int)q.mood, n = PitWallShape.Frames[m], k = (int)((Time.time - q.since) * PitWallShape.Rate[m]); if (m == 0) k = moving ? (k + q.team * 5) % n : 0; else if (m == 1) k = k < PitWallShape.RISE ? k : PitWallShape.RISE + (k - PitWallShape.RISE) % (n - PitWallShape.RISE); else k = Mathf.Min(k, n - 1); int id = m * 100 + k; if (q.picture == id) return;
            if (q.book[m] == null) q.book[m] = new Mesh[n]; if (q.book[m][k] == null) { if (made == Time.frameCount && q.picture >= 0) return; made = Time.frameCount; List<int> use; q.book[m][k] = Solid(P => PitWallShape.People(P, q.style, q.mood, k, q.team, q.desk), out use); q.use[m] = use; }
            q.picture = id; q.shown.sharedMesh = q.book[m][k]; q.draw.sharedMaterials = Skins(q, q.use[m]);
        }
        void OnDestroy() { foreach (var o in mine) if (o != null) Destroy(o); mine.Clear(); }
    }
}
