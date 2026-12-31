// Stand-ins for the Universal Render Pipeline's post-processing types and the editor's texture importer (compile checks only)
namespace UnityEngine.Rendering
{
    public enum CompareFunction { Disabled, Never, Less, Equal, LessEqual, Greater, NotEqual, GreaterEqual, Always }
    public class VolumeComponent : ScriptableObject { public bool active; }
    public class VolumeParameter<T> { public T value; public bool overrideState; public void Override(T x) { value = x; overrideState = true; } }
    public class FloatParameter : VolumeParameter<float> { }
    public class MinFloatParameter : VolumeParameter<float> { }
    public class ClampedFloatParameter : VolumeParameter<float> { }
    public class BoolParameter : VolumeParameter<bool> { }
    public class ColorParameter : VolumeParameter<Color> { }
    public class VolumeProfile : ScriptableObject { public T Add<T>(bool overrides = false) where T : VolumeComponent { return null; } }
    public class Volume : MonoBehaviour { public bool isGlobal; public float priority; public VolumeProfile sharedProfile, profile; }
}
namespace UnityEngine.Rendering.Universal
{
    public enum TonemappingMode { None, Neutral, ACES }
    public class TonemappingModeParameter : VolumeParameter<TonemappingMode> { }
    public class Tonemapping : VolumeComponent { public TonemappingModeParameter mode; }
    public class ColorAdjustments : VolumeComponent { public FloatParameter postExposure; public ClampedFloatParameter contrast, saturation, hueShift; public ColorParameter colorFilter; }
    public class Bloom : VolumeComponent { public MinFloatParameter threshold, intensity; public ClampedFloatParameter scatter; public ColorParameter tint; }
    public class Vignette : VolumeComponent { public ColorParameter color; public ClampedFloatParameter intensity, smoothness; public BoolParameter rounded; }
    public enum MotionBlurQuality { Low, Medium, High }
    public class MotionBlurQualityParameter : VolumeParameter<MotionBlurQuality> { }
    public class MotionBlur : VolumeComponent { public ClampedFloatParameter intensity, clamp; public MotionBlurQualityParameter quality; }
    public enum AntialiasingMode { None, FastApproximateAntialiasing, SubpixelMorphologicalAntiAliasing, TemporalAntiAliasing }
    public enum AntialiasingQuality { Low, Medium, High }
    public class UniversalAdditionalCameraData : MonoBehaviour { public bool renderShadows; public CameraOverrideOption requiresColorOption, requiresDepthOption; public bool renderPostProcessing; public AntialiasingMode antialiasing; public AntialiasingQuality antialiasingQuality; }
    public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera c) { return null; } }
}
namespace UnityEditor
{
    public class AssetImporter { }
    public enum TextureImporterType { Default, NormalMap }
    public enum TextureImporterNPOTScale { None, ToNearest }
    public enum TextureImporterCompression { Uncompressed, Compressed, CompressedHQ, CompressedLQ }
    public class TextureImporter : AssetImporter { public UnityEngine.TextureWrapMode wrapModeU, wrapModeV; public bool alphaIsTransparency, mipMapsPreserveCoverage; public float alphaTestReferenceValue; public TextureImporterNPOTScale npotScale; public bool sRGBTexture; public TextureImporterType textureType; public UnityEngine.TextureWrapMode wrapMode; public int anisoLevel, maxTextureSize; public bool mipmapEnabled; public TextureImporterCompression textureCompression; }
    public class AssetPostprocessor { public string assetPath; public AssetImporter assetImporter; }
}

namespace UnityEngine
{
    public enum AnisotropicFiltering { Disable, Enable, ForceEnable }
    public static class DynamicGI { public static void UpdateEnvironment() { } }
    public class ReflectionProbe : Behaviour { public Rendering.ReflectionProbeMode mode; public Rendering.ReflectionProbeRefreshMode refreshMode; public Rendering.ReflectionProbeTimeSlicingMode timeSlicingMode; public int resolution, importance; public Vector3 size; public float farClipPlane; public bool boxProjection; }
}
namespace UnityEngine.Rendering
{
    public enum ReflectionProbeMode { Baked, Realtime, Custom }
    public enum ReflectionProbeRefreshMode { OnAwake, EveryFrame, ViaScripting }
    public enum ReflectionProbeTimeSlicingMode { AllFacesAtOnce, IndividualFaces, NoTimeSlicing }
}
