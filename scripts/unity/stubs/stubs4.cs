using System;
namespace UnityEngine
{
    public class AudioClip : Object { public float length; public static AudioClip Create(string n, int samples, int ch, int rate, bool stream) { return null; } public bool SetData(float[] d, int off) { return true; } }
    public enum AudioRolloffMode { Logarithmic, Linear, Custom }
    public static class AudioSettings { public static int outputSampleRate = 48000; }
    public class AudioSource : Behaviour { public void PlayOneShot(AudioClip c, float v) { } public void GetOutputData(float[] d, int ch) { } public AudioClip clip; public bool loop, playOnAwake, isPlaying, ignoreListenerPause; public float volume, panStereo, spatialBlend, pitch, dopplerLevel, minDistance, maxDistance, time; public int priority; public AudioRolloffMode rolloffMode; public void Play() { } public void Stop() { } }
    public class AudioLowPassFilter : Behaviour { public float cutoffFrequency; }
    public class AsyncOperation { public float progress; public bool allowSceneActivation, isDone; }
}
namespace UnityEngine
{
    public static class GL { public const int QUADS = 7; public static void Begin(int m) { } public static void End() { } public static void LoadOrtho() { } public static void TexCoord2(float x, float y) { } public static void Vertex3(float x, float y, float z) { } public static void PushMatrix() { } public static void PopMatrix() { } public static void LoadPixelMatrix(float l, float r, float b, float t) { } public static void Clear(bool d, bool c, Color col) { } }
    public static class Random { public static float Range(float a, float b) { return a; } public static int Range(int a, int b) { return a; } public static float value; }
}
