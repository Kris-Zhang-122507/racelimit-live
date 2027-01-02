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

namespace Unity.Profiling
{
    public struct ProfilerCategory { public static ProfilerCategory Render, Memory; }
    public struct ProfilerRecorder { public static ProfilerRecorder StartNew(ProfilerCategory c, string n, int cap = 1) { return default(ProfilerRecorder); } public long LastValue { get { return 0; } } public bool Valid { get { return false; } } public void Dispose() { } }
}
namespace UnityEngine
{
    public struct FrameTiming { public double cpuFrameTime, cpuMainThreadFrameTime, cpuRenderThreadFrameTime, gpuFrameTime; }
    public static class FrameTimingManager { public static void CaptureFrameTimings() { } public static uint GetLatestTimings(uint n, FrameTiming[] t) { return 0; } }
}

namespace UnityEngine
{
    public enum FindObjectsSortMode { None }
    public struct RefreshRate { public double value { get { return 60; } } } public struct Resolution { public int width, height; public RefreshRate refreshRateRatio; }
    public static class ScreenCapture { public static void CaptureScreenshot(string f) { } }
    public static class SystemInfo { public static bool supports3DTextures; public static int supportedRenderTargetCount; public static bool SupportsRenderTextureFormat(RenderTextureFormat f) { return true; } public static string operatingSystem, processorType, graphicsDeviceName, graphicsDeviceType; public static int processorCount, graphicsMemorySize, systemMemorySize; }
}
