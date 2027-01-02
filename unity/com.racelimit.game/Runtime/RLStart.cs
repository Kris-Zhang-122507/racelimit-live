using UnityEngine;

namespace RaceLimit
{
    // The start gantry's lights and the message screen beside them, following the race: green to send the cars off on the
    // formation lap, the five reds one after another and all out together for the start, and on the screen what race control
    // has to say: the countdown, the formation lap, the laps, the safety car, yellow flags, the chequered flag. In practice
    // the screen says the track is open. The lights on the picture's edge (RaceDirector) show the same. Nothing flashes.
    public class RLStart : MonoBehaviour
    {
        readonly Material[] red = new Material[5]; Material green, amber, face; readonly StartBoard board = new StartBoard(); Texture2D tex; RaceDirector dir; string shown = ""; int lit = -1; bool gOn, aOn, night;

        public static void Build(TrackInfo track, bool night)
        {
            if (track.model == null || track.N < 30) return; RLStart s = null;
            foreach (var r in track.model.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial; if (m == null || !m.name.StartsWith("rl_start_")) continue; string n = m.name;
                if (s == null) { s = new GameObject("RL_Start").AddComponent<RLStart>(); s.night = night; s.gameObject.layer = r.gameObject.layer; }
                if (n.StartsWith("rl_start_screen")) { s.Screen(r, track); continue; }
                Material mine; int k = n.Length > 13 ? n[13] - '0' : -1;
                if (n.StartsWith("rl_start_red_") && k >= 0 && k < 5) mine = s.red[k] ?? (s.red[k] = new Material(m) { name = n }); else if (n.StartsWith("rl_start_green")) mine = s.green ?? (s.green = new Material(m) { name = n }); else if (n.StartsWith("rl_start_amber")) mine = s.amber ?? (s.amber = new Material(m) { name = n }); else continue;
                r.sharedMaterial = mine;
            }
        }

        // the board's own picture goes on a new face just in front of the model's, facing back up the grid (worked out from the
        // track, so it never depends on how the circuit's file was packed)
        void Screen(Renderer r, TrackInfo track)
        {
            Bounds b = r.bounds; Vector3 f = track.forward[8], right = Vector3.Cross(Vector3.up, f).normalized * 1.75f, up = Vector3.up * 0.875f, c = b.center - f * 0.012f; r.enabled = false;
            var m = new Mesh { name = "RL_StartScreen" }; m.vertices = new[] { c - right - up, c - right + up, c + right + up, c + right - up }; m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }; m.normals = new[] { -f, -f, -f, -f }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateBounds();
            var go = new GameObject("Start screen"); go.layer = r.gameObject.layer; go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            tex = new Texture2D(StartBoard.W, StartBoard.H, TextureFormat.RGBA32, true) { name = "RL_StartScreen", anisoLevel = 8, wrapMode = TextureWrapMode.Clamp };
            var sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Texture"); face = new Material(sh) { name = "RL_StartScreen" }; foreach (var p in new[] { "_BaseMap", "_MainTex" }) if (face.HasProperty(p)) face.SetTexture(p, tex); if (face.HasProperty("_BaseColor")) face.SetColor("_BaseColor", Color.white * (night ? 1.1f : 1.7f)); mr.sharedMaterial = face;
        }

        static void Glow(Material m, Color c, bool on)
        {
            if (m == null) return; m.EnableKeyword("_EMISSION"); m.EnableKeyword("_EMISSIVE"); foreach (var p in new[] { "emissiveFactor", "_EmissionColor" }) if (m.HasProperty(p)) m.SetColor(p, on ? c : Color.black);
        }

        void Say(string a, string b, Color32 ca, Color32 cb, bool fill = false)
        {
            string key = a + "|" + b + "|" + fill + ca.r + ca.g; if (tex == null || key == shown) return; shown = key; board.Draw(a, b, ca, cb, fill); tex.SetPixels32(board.px); tex.Apply(true);
        }

        void Update()
        {
            if (dir == null && Time.frameCount % 30 == 0) dir = FindAnyObjectByType<RaceDirector>(); var g = dir != null ? dir.logic : null;
            int reds = 0; bool go = false, warn = false;
            if (g == null) Say("TRACK", "OPEN", StartBoard.Green, StartBoard.Green);
            else
            {
                switch (g.phase)
                {
                    case RaceLogic.Phase.Grid: if (g.delayed) { warn = true; Say("DELAYED", "START", StartBoard.Amber, StartBoard.White); } else if (g.formation) Say("FORMATION LAP", "IN " + Mathf.Max(1, Mathf.CeilToInt(3.5f - g.phaseT)), StartBoard.Amber, StartBoard.White); else Say("RACE", g.laps + (g.laps == 1 ? " LAP" : " LAPS"), StartBoard.Amber, StartBoard.White); break;
                    case RaceLogic.Phase.Formation: go = g.phaseT < 12f; bool ready = g.gridReady; Say(ready ? "GRID" : g.restarting ? "STANDING" : "FORMATION", ready ? "READY" : g.restarting ? "START" : "LAP", ready ? StartBoard.White : StartBoard.Amber, ready ? StartBoard.White : StartBoard.Amber); break;
                    case RaceLogic.Phase.Lights: reds = g.lightsOn; Say("RACE", g.laps + (g.laps == 1 ? " LAP" : " LAPS"), StartBoard.Amber, StartBoard.White); break;
                    case RaceLogic.Phase.Finished: Say("FINISH", "", StartBoard.White, StartBoard.White); break;
                    default:
                        int lap = 1; foreach (var c in g.cars) lap = Mathf.Max(lap, c.lapsDone + 1); lap = Mathf.Min(lap, g.laps);
                        if (g.control == RaceLogic.Control.Red) { warn = true; Say("RED", "FLAG", StartBoard.Red, StartBoard.Red, true); }
                        else if (g.control == RaceLogic.Control.Waiting) { warn = true; Say("RACE", "SUSPENDED", StartBoard.Red, StartBoard.White); }
                        else if (g.resuming && g.announced) { warn = true; Say(g.standing ? "STANDING" : "ROLLING", "START", StartBoard.Yellow, StartBoard.White); }
                        else if (g.control == RaceLogic.Control.SafetyCar) { warn = true; Say("SAFETY", "CAR", StartBoard.Yellow, StartBoard.Yellow, true); }
                        else if (g.control == RaceLogic.Control.ScIn) { warn = true; Say("SAFETY CAR", "IN THIS LAP", StartBoard.Yellow, StartBoard.White); }
                        else if (g.control == RaceLogic.Control.Restart) { go = true; Say("GREEN", "FLAG", StartBoard.Green, StartBoard.Green); }
                        else if (g.control == RaceLogic.Control.Vsc) { warn = true; Say("VSC", "", StartBoard.Yellow, StartBoard.Yellow, true); }
                        else if (g.control == RaceLogic.Control.VscEnding) { warn = true; Say("VSC", "ENDING", StartBoard.Yellow, StartBoard.White); }
                        else if (lap >= g.laps && g.laps > 1) Say("LAST", "LAP", StartBoard.White, StartBoard.White);
                        else Say("LAP", lap + "/" + g.laps, StartBoard.Amber, StartBoard.White);
                        break;
                }
            }
            if (reds != lit) { lit = reds; for (int k = 0; k < 5; k++) Glow(red[k], new Color(3.6f, 0.03f, 0.02f), k < reds); }
            if (go != gOn) { gOn = go; Glow(green, new Color(0.03f, 3f, 0.3f), go); }
            if (warn != aOn) { aOn = warn; Glow(amber, new Color(3.2f, 1.1f, 0.04f), warn); }
        }

        void OnDestroy() { if (tex != null) Destroy(tex); if (face != null) Destroy(face); foreach (var m in red) if (m != null) Destroy(m); if (green != null) Destroy(green); if (amber != null) Destroy(amber); }
    }
}
