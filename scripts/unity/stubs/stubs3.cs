using System;
namespace UnityEngine
{
    public enum RenderTextureFormat { ARGBHalf = 2, RHalf } public enum RenderTextureReadWrite { Linear = 1 }
    public struct RenderBuffer { } public class Texture3D : Texture { public Texture3D(int w, int h, int d, TextureFormat f, bool m) { } public TextureWrapMode wrapMode; public FilterMode filterMode; public void SetPixelData<T>(T[] d, int mip, int start = 0) { } public void Apply(bool mips, bool gone) { } }
    public class RenderTexture : Texture { public RenderBuffer colorBuffer, depthBuffer; public FilterMode filterMode; public TextureWrapMode wrapMode; public RenderTexture(int w, int h, int d, RenderTextureFormat f, RenderTextureReadWrite r) { } public bool useMipMap; public bool Create() { return true; } public bool IsCreated() { return true; } public int width, height; public static RenderTexture active; public RenderTexture(int w, int h, int d) { } public int antiAliasing; public void Release() { } }
    public class TerrainData : Object { public int heightmapResolution; public Vector3 size; public void SetHeights(int x, int y, float[,] h) { } public TerrainLayer[] terrainLayers; }
    public class TerrainLayer : Object { public Texture2D diffuseTexture; public Vector2 tileSize; }
    public class Terrain : Behaviour { public static GameObject CreateTerrainGameObject(TerrainData d) { return null; } public Material materialTemplate; public float heightmapPixelError, basemapDistance; }
    public static class Resources { public static void UnloadAsset(Object o) { } public static T Load<T>(string p) where T : Object { return null; } public static T[] LoadAll<T>(string p) where T : Object { return null; } }
    public enum PrimitiveType { Plane, Cube, Cylinder }
    public enum CameraClearFlags { Skybox, SolidColor }
    public enum Space { World, Self }
    [Flags] public enum HideFlags { None = 0, DontSave = 52 }
}
namespace UnityEngine.SceneManagement
{
    public static class SceneManager { public static void LoadScene(string n) { } public static UnityEngine.AsyncOperation LoadSceneAsync(string n) { return null; } public static Scene GetActiveScene() { return new Scene(); } }
    public struct SceneX { }
}
namespace UnityEditor
{
    public class Editor : UnityEngine.ScriptableObject { public UnityEngine.Object target; public virtual void OnInspectorGUI() { } public bool DrawDefaultInspector() { return true; } }
    public class CustomEditor : Attribute { public CustomEditor(Type t) { } }
    public enum MessageType { None, Info, Warning, Error }
    public static class EditorGUILayout { public static void HelpBox(string s, MessageType t) { } public static void BeginHorizontal() { } public static void EndHorizontal() { } public static int Popup(int i, string[] o) { return i; } public static void Space() { } }
    public static class EditorStyles { public static UnityEngine.GUIStyle boldLabel; }
    public static class Handles { public static void Label(UnityEngine.Vector3 p, string s, UnityEngine.GUIStyle st) { } }
    public static class Undo { public static void RecordObject(UnityEngine.Object o, string n) { } }
}
namespace UnityEngine { public static class StaticBatchingUtility { public static void Combine(GameObject g) { } } }
