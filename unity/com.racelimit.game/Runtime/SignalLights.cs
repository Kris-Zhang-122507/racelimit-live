using System.Collections.Generic;
using UnityEngine;

namespace RaceLimit
{
    // The lights on the safety car and the medical car, as on the real ones: LED panels, each with a glow round it that
    // carries at a distance, and some of their light thrown on the car and the road. Both have the same bar on the roof.
    //   Leading, or the medical car out on the track: orange. On the bar, front and back, and in the wing, the middle ones
    //     flash and the outer ones stay on; the headlamps, the tail lamps and the white ones in the bumper all flash
    //     together, between the bar's flashes; the name is lit on the number plate and SC in the side windows.
    //   MayPass: the same with the green panels flashing instead of the orange ones: cars may go past. Nothing in the race
    //     rules asks for it yet (letting cars through to join the queue behind the leader); set `show` to it when they do.
    //   ComingIn: the safety car's last lap: the orange goes out. Steady: waiting behind the grid. Off: parked.
    // Everything flashes three times a second on one clock, and no more: faster than that can set off photosensitive
    // epilepsy. A setting makes them all steady instead.
    public class SignalLights : MonoBehaviour
    {
        public enum Show { Off, Steady, Leading, MayPass, ComingIn }
        [System.NonSerialized] public Show show = Show.Off;

        enum Kind { Orange, OrangeFlash, Green, Sc, HeadL, HeadR, TailL, TailR, WhiteL, WhiteR, Plate, None }
        class Lamp { public Kind kind; public Transform t; public Vector3 at, facing; public float size; }      // one module: where it is and which way it faces (in its own renderer's space)
        readonly List<Lamp> lamps = new List<Lamp>(); readonly Material[] mats = new Material[(int)Kind.None]; readonly float[] level = new float[(int)Kind.None], shown = new float[(int)Kind.None];
        Mesh glow; Vector3[] v; Color[] col; Material glowMat; MeshRenderer glowRenderer; Light spill, spillFront;

        static Kind KindOf(string n)
        {
            if (n.StartsWith("rl_sc_light_flash")) return Kind.OrangeFlash; if (n.StartsWith("rl_sc_light_green")) return Kind.Green; if (n.StartsWith("rl_sc_light_sc")) return Kind.Sc; if (n.StartsWith("rl_sc_light_plate")) return Kind.Plate;
            if (n.StartsWith("rl_sc_light_white_l")) return Kind.WhiteL; if (n.StartsWith("rl_sc_light_white_r")) return Kind.WhiteR; if (n.StartsWith("rl_sc_light")) return Kind.Orange;
            if (n.StartsWith("rl_sc_head_l")) return Kind.HeadL; if (n.StartsWith("rl_sc_head_r")) return Kind.HeadR; if (n.StartsWith("rl_sc_tail_l")) return Kind.TailL; if (n.StartsWith("rl_sc_tail_r")) return Kind.TailR;
            return Kind.None;
        }

        public const float Rate = 3f;   // flashes a second (don't raise it)
        // on for just under half of each flash, with a short fade; the lamps and the bar take turns
        public static float Flash(float t, bool lamps)
        {
            t = Mathf.Repeat(t * Rate + (lamps ? 0.5f : 0), 1f); return t < 0.45f ? 1 : Mathf.Exp(-(t - 0.45f) / 0.06f);
        }

        public void Build()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null) continue; var k = KindOf(r.sharedMaterial.name); if (k == Kind.None) continue; int i = (int)k;
                if (mats[i] == null) { mats[i] = new Material(r.sharedMaterial); mats[i].EnableKeyword("_EMISSION"); shown[i] = -1; }
                r.sharedMaterial = mats[i]; if (k == Kind.Sc || k == Kind.Plate) continue;    // (all the lamps of a kind share one, so they go on and off together)
                // (a line of light along a lamp is left to its own brightness; the modules and the round lamps get a glow)
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; var b = mf.sharedMesh.bounds; Vector3 s = b.size; float w = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
                bool lamp = k == Kind.HeadL || k == Kind.HeadR || k == Kind.TailL || k == Kind.TailR; if (lamp && w > 0.12f && !(k == Kind.TailL || k == Kind.TailR)) continue;
                Vector3 at = r.transform.TransformPoint(b.center), local = transform.InverseTransformPoint(at);
                lamps.Add(new Lamp { kind = k, t = r.transform, at = b.center, facing = local.z > -0.35f ? Vector3.forward : Vector3.back, size = lamp ? 0.6f : Mathf.Clamp(w * 3.4f, 0.26f, 0.5f) });
            }
            var sh = Resources.Load<Shader>("RL_Fx/RL_Glow"); if (sh == null || !sh.isSupported || lamps.Count == 0) return;
            glowMat = new Material(sh); var go = new GameObject("Lamp glow"); go.transform.SetParent(transform, false); go.layer = gameObject.layer;
            glow = new Mesh { name = "RL_LampGlow" }; glow.MarkDynamic(); v = new Vector3[lamps.Count * 4]; col = new Color[lamps.Count * 4]; var uv = new Vector2[lamps.Count * 4]; var tri = new int[lamps.Count * 6];
            for (int i = 0; i < lamps.Count; i++) { int q = i * 4, e = i * 6; uv[q] = new Vector2(0, 0); uv[q + 1] = new Vector2(1, 0); uv[q + 2] = new Vector2(1, 1); uv[q + 3] = new Vector2(0, 1); tri[e] = q; tri[e + 1] = q + 1; tri[e + 2] = q + 2; tri[e + 3] = q; tri[e + 4] = q + 2; tri[e + 5] = q + 3; }
            glow.vertices = v; glow.uv = uv; glow.colors = col; glow.triangles = tri; glow.bounds = new Bounds(new Vector3(0, 1, 0), Vector3.one * 12f);
            go.AddComponent<MeshFilter>().sharedMesh = glow; glowRenderer = go.AddComponent<MeshRenderer>(); glowRenderer.sharedMaterial = glowMat; glowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; glowRenderer.receiveShadows = false;
            if (RaceSettings.Graphics > 0) { spill = Spill(new Vector3(0, 1.35f, -2.9f)); spillFront = Spill(new Vector3(0, 0.4f, 4.6f)); }
        }
        Light Spill(Vector3 at) { var go = new GameObject("Lamp light"); go.transform.SetParent(transform, false); go.transform.localPosition = at; var l = go.AddComponent<Light>(); l.type = LightType.Point; l.range = 8f; l.shadows = LightShadows.None; l.intensity = 0; l.color = new Color(1f, 0.55f, 0.12f); return l; }

        static readonly Color OrangeC = new Color(1f, 0.42f, 0.02f), WhiteC = new Color(0.86f, 0.93f, 1f), RedC = new Color(1f, 0.05f, 0.06f), GreenC = new Color(0.03f, 1f, 0.28f);

        void LateUpdate()
        {
            bool flash = RaceSettings.SafetyCarFlash, pass = show == Show.MayPass, busy = show == Show.Leading || pass; float bar = flash ? Flash(Time.time, false) : 1, lamp = flash ? Mathf.Max(0.05f, Flash(Time.time, true)) : 1;
            level[(int)Kind.Orange] = busy || show == Show.Steady ? 1 : 0; level[(int)Kind.OrangeFlash] = pass ? 0 : busy ? bar : show == Show.Steady ? 0.8f : 0; level[(int)Kind.Green] = pass ? bar : 0;
            level[(int)Kind.Sc] = busy ? 1 : 0; level[(int)Kind.Plate] = busy ? 1 : show == Show.Off ? 0 : 0.5f; level[(int)Kind.WhiteL] = level[(int)Kind.WhiteR] = busy ? lamp : 0;
            level[(int)Kind.HeadL] = level[(int)Kind.HeadR] = level[(int)Kind.TailL] = level[(int)Kind.TailR] = busy ? lamp : 0.3f;
            for (int i = 0; i < mats.Length; i++) if (mats[i] != null && Mathf.Abs(level[i] - shown[i]) > 0.01f) { shown[i] = level[i]; Paint(mats[i], (Kind)i, level[i]); }
            if (glow != null) Glow();
            if (spill != null) { float o = Mathf.Max(level[(int)Kind.OrangeFlash], level[(int)Kind.Green]) * 0.7f + level[(int)Kind.Orange] * 0.3f; spill.color = pass ? new Color(0.35f, 1f, 0.5f) : new Color(1f, 0.55f, 0.12f); spill.intensity = (pass ? 1.8f : 3.2f) * o; spill.enabled = o > 0.02f; }
            if (spillFront != null) { spillFront.color = WhiteC; spillFront.intensity = 0.6f * level[(int)Kind.WhiteL]; spillFront.enabled = level[(int)Kind.WhiteL] > 0.02f; }
        }

        static void Paint(Material m, Kind k, float on)
        {
            Color c, e;
            if (k == Kind.HeadL || k == Kind.HeadR) { c = Color.white * Mathf.Lerp(0.45f, 1f, on); e = WhiteC * (6.5f * on); }
            else if (k == Kind.TailL || k == Kind.TailR) { c = new Color(0.48f, 0.024f, 0.043f); e = RedC * (5f * on); }
            else if (k == Kind.WhiteL || k == Kind.WhiteR) { c = Color.white * Mathf.Lerp(0.32f, 1f, on); e = WhiteC * (9f * on); }
            else if (k == Kind.Green) { c = Color.Lerp(new Color(0.05f, 0.13f, 0.08f), new Color(0.35f, 1f, 0.55f), on); e = GreenC * (7f * on); }
            else if (k == Kind.Sc || k == Kind.Plate) { c = Color.white; e = Color.white * (2.4f * on); }
            else { c = Color.Lerp(new Color(0.24f, 0.15f, 0.05f), new Color(1f, 0.62f, 0.10f), on); e = OrangeC * (8f * on); }
            c.a = 1;
            foreach (var n in new[] { "_BaseColor", "_Color", "baseColorFactor" }) if (m.HasProperty(n)) m.SetColor(n, c);
            foreach (var n in new[] { "_EmissionColor", "emissiveFactor" }) if (m.HasProperty(n)) m.SetColor(n, e);
        }

        // a soft spot over each lamp, turned to the camera; seen from the front of the lamp only, and a little bigger far away
        void Glow()
        {
            var cam = Camera.main; if (cam == null) { glowRenderer.enabled = false; return; }
            Vector3 cp = cam.transform.position; bool any = false; var root = glowRenderer.transform;
            for (int i = 0; i < lamps.Count; i++)
            {
                var l = lamps[i]; int q = i * 4; float on = level[(int)l.kind]; bool head = l.kind == Kind.HeadL || l.kind == Kind.HeadR, tail = l.kind == Kind.TailL || l.kind == Kind.TailR; if (head || tail) on = Mathf.Max(0, on - 0.3f) * 1.3f;
                Vector3 p = l.t.TransformPoint(l.at), to = cp - p; float d = to.magnitude, f = Mathf.Clamp01(Vector3.Dot(to / Mathf.Max(0.01f, d), transform.TransformDirection(l.facing)) * 1.6f - 0.15f), k = on * f;
                if (k < 0.01f) { v[q] = v[q + 1] = v[q + 2] = v[q + 3] = Vector3.zero; continue; }
                any = true; Vector3 dir = to / d, right = Vector3.Cross(Vector3.up, dir).normalized, up = Vector3.Cross(dir, right); float s = (l.size + Mathf.Min(1.6f, d * 0.0055f)) * (0.75f + 0.25f * on); p += dir * 0.05f;
                right *= s; up *= s; v[q] = root.InverseTransformPoint(p - right - up); v[q + 1] = root.InverseTransformPoint(p + right - up); v[q + 2] = root.InverseTransformPoint(p + right + up); v[q + 3] = root.InverseTransformPoint(p - right + up);
                var c = (tail ? RedC * 0.7f : head || l.kind == Kind.WhiteL || l.kind == Kind.WhiteR ? WhiteC : l.kind == Kind.Green ? GreenC * 0.8f : OrangeC) * (0.75f * k); c.a = 1; col[q] = col[q + 1] = col[q + 2] = col[q + 3] = c;
            }
            glowRenderer.enabled = any; if (!any) return; glow.vertices = v; glow.colors = col; glow.bounds = new Bounds(new Vector3(0, 1, 0), Vector3.one * 12f);
        }
    }
}
