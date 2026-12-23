// (for the mirrors)
namespace UnityEngine.Rendering
{
    public struct ScriptableRenderContext { }
    public static class RenderPipelineManager { public static event System.Action<ScriptableRenderContext, Camera> beginCameraRendering { add { } remove { } } public static event System.Action<ScriptableRenderContext, Camera> endCameraRendering { add { } remove { } } }
}
namespace UnityEngine.Rendering.Universal { public enum CameraOverrideOption { Off, On, UsePipelineSettings } }
