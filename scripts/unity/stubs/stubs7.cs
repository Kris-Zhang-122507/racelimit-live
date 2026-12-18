// (more of Unity's API, for the compile check only: trees, grass, LOD groups, instanced drawing)
using System; using System.Collections.Generic;
namespace UnityEngine
{
    public struct Plane { }
    public static class GeometryUtility { public static void CalculateFrustumPlanes(Camera c, Plane[] p) { } public static bool TestPlanesAABB(Plane[] p, Bounds b) { return true; } }
    public struct LOD { public LOD(float h, Renderer[] r) { } }
    public class LODGroup : Component { public void SetLODs(LOD[] l) { } public void RecalculateBounds() { } }
    public enum MaterialGlobalIlluminationFlags { None, RealtimeEmissive }
    public static class GraphicsX { }
}
namespace UnityEngine
{
    public static class ColorX { }
}
namespace UnityEngine.Rendering.Universal
{
    public class ScriptableRendererFeature : UnityEngine.ScriptableObject { public void SetActive(bool a) { } }
    public class ScriptableRendererData : UnityEngine.ScriptableObject { public System.Collections.Generic.List<ScriptableRendererFeature> rendererFeatures = new System.Collections.Generic.List<ScriptableRendererFeature>(); }
    public class UniversalRenderPipelineAsset : UnityEngine.Rendering.RenderPipelineAsset { }
}
