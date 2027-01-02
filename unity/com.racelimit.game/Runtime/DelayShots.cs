using UnityEngine;

namespace RaceLimit
{
    // The television pictures while a start is delayed: five shots round the front of the grid, one after another. Nothing Unity draws
    // in here, so scripts/unity/racelogic can film them as well. RLBroadcast points the camera.
    public static class DelayShots
    {
        public const float EACH = 6.5f; public const int COUNT = 5;
        // t: seconds since the delay began. P(s, lat, up): a place s metres past the line, lat metres left of the middle, up metres off the road
        public static void At(float t, float half, System.Func<float, float, float, Vector3> P, out Vector3 eye, out Vector3 look, out float fov)
        {
            int k = Mathf.FloorToInt(t / EACH) % COUNT; float q = t / EACH - Mathf.Floor(t / EACH), go = t * MarshalShape.WALK / 3f; // (they walk on as they sweep)
            switch (k)
            {
                case 0: eye = P(27f + go, half * 0.25f - 1.6f * q, 0.75f); look = P(go + 6f, 0.3f, 1.25f); fov = 27f; break;                                                             // low, from in front of them, the grid behind
                case 1: eye = P(go + 12.2f, -half - 0.2f + 0.5f * q, 0.6f); look = P(go + 7.9f, -half + 2.3f, 0.8f); fov = 40f; break;                                                   // right beside the last one
                case 2: eye = P(46f, -half * 0.5f, 6f + 2.2f * q); look = P(-16f, 0, 0); fov = 36f; break;                                                                               // from a crane
                case 3: eye = P(go - 1.5f, half * 0.45f - 0.8f * q, 1.55f); look = P(go + 24f, -half * 0.25f, 1.1f); fov = 38f; break;                                                     // from behind, down the straight
                default: eye = P(26f, half * 0.3f, 1.7f); look = P(-14f, -1f, Mathf.Lerp(17f, 2.5f, Mathf.SmoothStep(0, 1, Mathf.Clamp01(q * 1.35f - 0.15f)))); fov = 52f; break;             // the sky, then down to the cars
            }
        }
    }
}
