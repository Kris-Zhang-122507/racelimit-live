using UnityEngine;
using System.Collections.Generic;

namespace RaceLimit
{
    // Real bumps (displacement) for the gravel traps, on Settings → Graphics → Ultra: the flat bed cut into small triangles
    // and pushed up and down into ripples and hollows of a few centimetres, once, as the circuit loads. Its edges stay where
    // they were, so it still meets the kerbs and the grass, and the car drives on the flat one, as before.
    public static class RLRelief
    {
        const int MOST = 900000; // (triangles, for the whole circuit)

        public static Mesh Gravel(Mesh flat, Transform tf, ref int used)
        {
            var src = flat.vertices; var tri = flat.triangles; if (tri.Length < 3 || used >= MOST) return null;
            // corners that lie on the same spot are one corner here (each strip of the model has its own)
            var at = new Dictionary<long, int>(); var pos = new List<Vector3>(); var idx = new List<int>(tri.Length);
            for (int i = 0; i < tri.Length; i++)
            {
                Vector3 w = tf.TransformPoint(src[tri[i]]); long k = Key(w); int j; if (!at.TryGetValue(k, out j)) { j = pos.Count; at[k] = j; pos.Add(w); } idx.Add(j);
            }
            // cut every triangle in four until the longest side is under 0.7 m (or there would be too many)
            for (int pass = 0; pass < 5; pass++)
            {
                float longest = 0; for (int i = 0; i + 2 < idx.Count; i += 3) longest = Mathf.Max(longest, Mathf.Max((pos[idx[i]] - pos[idx[i + 1]]).sqrMagnitude, Mathf.Max((pos[idx[i + 1]] - pos[idx[i + 2]]).sqrMagnitude, (pos[idx[i + 2]] - pos[idx[i]]).sqrMagnitude)));
                if (longest < 0.7f * 0.7f || used + idx.Count / 3 * 4 > MOST) break;
                var mid = new Dictionary<long, int>(); var next = new List<int>(idx.Count * 4);
                for (int i = 0; i + 2 < idx.Count; i += 3)
                {
                    int a = idx[i], b = idx[i + 1], c = idx[i + 2]; if (a == b || b == c || c == a) continue;
                    int ab = Mid(a, b, mid, pos), bc = Mid(b, c, mid, pos), ca = Mid(c, a, mid, pos);
                    next.Add(a); next.Add(ab); next.Add(ca); next.Add(ab); next.Add(b); next.Add(bc); next.Add(ca); next.Add(bc); next.Add(c); next.Add(ab); next.Add(bc); next.Add(ca);
                }
                idx = next;
            }
            // sides that belong to only one triangle are the bed's edge: they and their ends stay put
            var sides = new Dictionary<long, int>(); for (int i = 0; i + 2 < idx.Count; i += 3) for (int e = 0; e < 3; e++) { long k = Pair(idx[i + e], idx[i + (e + 1) % 3]); int n; sides.TryGetValue(k, out n); sides[k] = n + 1; }
            var edge = new bool[pos.Count]; foreach (var s in sides) if (s.Value == 1) { edge[(int)(s.Key >> 32)] = true; edge[(int)(s.Key & 0xffffffff)] = true; }
            var v = new Vector3[pos.Count]; var uv = new Vector2[pos.Count];
            for (int i = 0; i < v.Length; i++) { Vector3 w = pos[i]; if (!edge[i]) w.y += Height(w.x, w.z); v[i] = tf.InverseTransformPoint(w); uv[i] = new Vector2(w.x / 20f, w.z / 20f); }
            used += idx.Count / 3;
            var m = new Mesh { name = flat.name + " (relief)", indexFormat = v.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.vertices = v; m.uv = uv; m.triangles = idx.ToArray(); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        // metres up or down: raked ripples, uneven, with hollows and heaps
        public static float Height(float x, float z)
        {
            float wob = Mathf.PerlinNoise(x * 0.13f + 40f, z * 0.13f + 40f) * 5f, ripple = Mathf.Sin((x * 0.8f + z * 0.6f) * 2.6f + wob) * 0.035f * Mathf.PerlinNoise(x * 0.09f + 9f, z * 0.09f + 70f);
            return ripple + (Mathf.PerlinNoise(x * 0.42f + 300f, z * 0.42f + 300f) - 0.5f) * 0.17f + (Mathf.PerlinNoise(x * 1.1f + 80f, z * 1.1f + 20f) - 0.5f) * 0.08f;
        }

        static long Key(Vector3 p) { long x = Mathf.RoundToInt(p.x * 50f) + 1000000, y = Mathf.RoundToInt(p.y * 20f) + 10000, z = Mathf.RoundToInt(p.z * 50f) + 1000000; return (x << 42) | (z << 20) | y; }
        static long Pair(int a, int b) { return a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; }
        static int Mid(int a, int b, Dictionary<long, int> mid, List<Vector3> pos) { long k = Pair(a, b); int m; if (mid.TryGetValue(k, out m)) return m; m = pos.Count; pos.Add((pos[a] + pos[b]) * 0.5f); mid[k] = m; return m; }
    }
}
