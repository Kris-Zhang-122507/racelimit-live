using UnityEngine;
#if RL_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace RaceLimit
{
    // The player's mirrors, showing what's really behind. A small camera in each looks back past the rear wheel and a
    // little outwards, and its picture, turned left for right as in a mirror, goes on the glass. To keep this cheap only
    // one of them is drawn in any frame, without shadows or effects, and with the other cars in their lighter version.
    // Settings → Mirrors: Off, On the car, or Car and screen, which adds a rear-view strip at the top of the screen that
    // works in every camera (RaceHud draws it). Off with Graphics on Low.
    public class RLMirrors : MonoBehaviour
    {
        public static RLMirrors Current;
        public RenderTexture Strip { get { return stripOn ? strip : null; } }

        Camera left, right, rear; RenderTexture lt, rt, strip; Material glassL, glassR; ChaseCamera chase;
        bool stripOn, glassOn; int turn; float bias0;

        public void Setup(ChaseCamera c)
        {
            chase = c; Current = this;
            Vector3 lp, rp; Vector2 ls, rs;
            if (Glass("rl_mirror_l", out lp, out ls)) { lt = Picture(512, 160); glassL = Pane("Mirror L", lp, ls, lt); left = Cam("Mirror camera L", lp, lt, ls); }
            if (Glass("rl_mirror_r", out rp, out rs)) { rt = Picture(512, 160); glassR = Pane("Mirror R", rp, rs, rt); right = Cam("Mirror camera R", rp, rt, rs); }
            strip = Picture(960, 216); rear = Cam("Rear view camera", new Vector3(0, 1.12f, -1.2f), strip, new Vector2(960, 216)); rear.fieldOfView = 17f; rear.transform.localRotation = Quaternion.Euler(3f, 180f, 0);
        }

        static RenderTexture Picture(int w, int h)
        {
            var t = new RenderTexture(w, h, 24) { name = "RL mirror", antiAliasing = 1 };
            // (until it's first drawn, and with the mirrors off: the grey of the sky)
            var was = RenderTexture.active; RenderTexture.active = t; GL.Clear(true, true, new Color(0.42f, 0.47f, 0.53f)); RenderTexture.active = was;
            return t;
        }

        // where the model's own glass is, in the car's space; it's hidden, and a pane with the live picture put in its place
        bool Glass(string material, out Vector3 centre, out Vector2 size)
        {
            centre = Vector3.zero; size = Vector2.zero;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                bool it = false; foreach (var m in r.sharedMaterials) if (m != null && m.name.StartsWith(material)) it = true;
                if (!it) continue;
                var b = r.localBounds; Vector3 lo = Vector3.one * 1e9f, hi = Vector3.one * -1e9f;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = transform.InverseTransformPoint(r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
                r.enabled = false; centre = new Vector3((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z - 0.002f); size = new Vector2(hi.x - lo.x, hi.y - lo.y);
                return size.x > 0.02f && size.y > 0.01f;
            }
            return false;
        }

        Material Pane(string name, Vector3 at, Vector2 size, RenderTexture picture)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.transform.localPosition = at; go.layer = gameObject.layer;
            float w = size.x / 2, h = size.y / 2; var mesh = new Mesh { name = name };
            // (seen from behind: the camera looks back, so its right is the car's left, which a mirror shows on the left)
            // the same rounded outline as the housing round it (car.js, mirrorGlass)
            const int N = 48; var v = new Vector3[N + 1]; var uv = new Vector2[N + 1]; var nm = new Vector3[N + 1]; var tri = new int[N * 3]; uv[0] = new Vector2(0.5f, 0.5f); nm[0] = Vector3.back;
            for (int k = 0; k < N; k++)
            {
                float a = -k * Mathf.PI * 2 / N, c = Mathf.Cos(a), s = Mathf.Sin(a), x = Mathf.Sign(c) * Mathf.Sqrt(Mathf.Abs(c)), y = Mathf.Sign(s) * Mathf.Sqrt(Mathf.Abs(s));
                v[k + 1] = new Vector3(x * w, y * h, 0); uv[k + 1] = new Vector2(0.5f - x / 2, 0.5f + y / 2); nm[k + 1] = Vector3.back; tri[k * 3] = 0; tri[k * 3 + 1] = k + 1; tri[k * 3 + 2] = (k + 1) % N + 1;
            }
            mesh.vertices = v; mesh.uv = uv; mesh.normals = nm; mesh.triangles = tri;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Texture");
            var m = new Material(sh) { name = "RL mirror glass" };
            foreach (var p in new[] { "_BaseMap", "_MainTex" }) if (m.HasProperty(p)) m.SetTexture(p, picture);
            // (glass takes a little of the light)
            foreach (var p in new[] { "_BaseColor", "_Color" }) if (m.HasProperty(p)) m.SetColor(p, new Color(0.88f, 0.92f, 0.95f));
            r.sharedMaterial = m; return m;
        }

        Camera Cam(string name, Vector3 at, RenderTexture to, Vector2 shape)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            float side = at.x > 0.01f ? 1 : at.x < -0.01f ? -1 : 0;
            go.transform.localPosition = at + new Vector3(0, 0, -0.03f); go.transform.localRotation = Quaternion.Euler(2.5f, 180f - side * 9f, 0);
            var c = go.AddComponent<Camera>(); c.enabled = false; c.targetTexture = to; c.fieldOfView = 15f; c.aspect = shape.x / Mathf.Max(0.001f, shape.y);
            c.nearClipPlane = 0.25f; c.farClipPlane = 1500f; c.useOcclusionCulling = false; c.allowMSAA = false; c.allowHDR = false; c.depth = -5;
#if RL_URP
            try { var d = c.GetUniversalAdditionalCameraData(); d.renderShadows = false; d.renderPostProcessing = false; d.antialiasing = AntialiasingMode.None; d.requiresColorOption = CameraOverrideOption.Off; d.requiresDepthOption = CameraOverrideOption.Off; } catch { }
#endif
            return c;
        }

        void LateUpdate()
        {
            if (rear == null) return;
            int mode = RaceSettings.Graphics == 0 ? 0 : RaceSettings.Mirrors; bool inside = chase != null && chase.SeesWheel;
            bool lookBack = chase != null && chase.car != null && chase.car.input != null && chase.car.input.lookBack;
            glassOn = mode > 0 && inside && !lookBack; stripOn = mode == 2 && !lookBack;
            // whose turn it is: one camera a frame
            turn++; Camera now = null;
            if (glassOn && stripOn) { int k = turn % 4; now = k == 1 ? left : k == 3 ? right : rear; }
            else if (glassOn) now = turn % 2 == 0 ? left : right;
            else if (stripOn) now = rear;
            if (left != null) left.enabled = now == left && now != null; if (right != null) right.enabled = now == right && now != null; rear.enabled = now == rear;
            RLTrees.behindToo = glassOn || stripOn;
        }

#if RL_URP
        // (a mirror's narrow view makes far-off cars count as near ones: draw their lighter version)
        void OnEnable() { RenderPipelineManager.beginCameraRendering += Before; RenderPipelineManager.endCameraRendering += After; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Before; RenderPipelineManager.endCameraRendering -= After; RLTrees.behindToo = false; }
        bool Mine(Camera c) { return c != null && (c == left || c == right || c == rear); }
        void Before(ScriptableRenderContext x, Camera c) { if (Mine(c)) { bias0 = QualitySettings.lodBias; QualitySettings.lodBias = bias0 * 0.22f; } }
        void After(ScriptableRenderContext x, Camera c) { if (Mine(c) && bias0 > 0) { QualitySettings.lodBias = bias0; bias0 = 0; } }
#else
        void OnDisable() { RLTrees.behindToo = false; }
#endif
        void OnDestroy() { if (Current == this) Current = null; foreach (var c in new[] { left, right, rear }) if (c != null) c.targetTexture = null; /* (or Unity complains that the picture is still in use) */ foreach (var t in new[] { lt, rt, strip }) if (t != null) t.Release(); }
    }
}
