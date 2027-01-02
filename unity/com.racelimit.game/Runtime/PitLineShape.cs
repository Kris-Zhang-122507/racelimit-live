using UnityEngine;

namespace RaceLimit
{
    // The crew round a car that waits in the pit lane under a red flag: two at each side, blankets round the tyres to keep them warm, and an
    // umbrella over the driver if it rains. In the car's own directions: x to its right, y up, z ahead; 0 is the ground under its middle. Plain
    // lists of triangles, as MarshalShape (whose people these are, in their team's colours), so scripts/unity/racelogic can draw it.
    public static class PitLineShape
    {
        const float FRONT = 1.72f, REAR = -1.68f, OUT = 0.8f;
        // side: 1 the right of the car, -1 the left
        public static void Crew(MarshalShape.Part[] P, int side)
        {
            MarshalShape.Man(P, new Vector3(side * 1.72f, 0, FRONT - 0.25f), new Vector3(-side, 0, 0.35f).normalized, 0);
            MarshalShape.Man(P, new Vector3(side * 1.78f, 0, REAR + 0.45f), new Vector3(-side, 0, -0.25f).normalized, 0);
            // the wheel guns on their stand
            MarshalShape.Box(P[MarshalShape.DARK], new Vector3(side * 1.95f, 0.2f, 0.1f), Vector3.right, Vector3.up, Vector3.forward, 0.34f, 0.4f, 0.5f); MarshalShape.Box(P[MarshalShape.STEEL], new Vector3(side * 1.95f, 0.45f, 0.1f), Vector3.right, Vector3.up, Vector3.forward, 0.1f, 0.1f, 0.34f);
        }
        // a padded ring round each tyre, in the team's colour with a dark band
        public static void Blankets(MarshalShape.Part[] P)
        {
            foreach (float z in new[] { FRONT, REAR }) foreach (int s in new[] { -1, 1 })
            {
                float w = z > 0 ? 0.35f : 0.44f, r = 0.385f; const int N = 14; Vector3 c = new Vector3(s * OUT, 0.355f, z);
                for (int k = 0; k < N; k++)
                {
                    float a = (k + 0.5f) * Mathf.PI * 2 / N, l = 2 * r * Mathf.Tan(Mathf.PI / N) * 1.03f; Vector3 o = new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)), t = new Vector3(0, Mathf.Cos(a), -Mathf.Sin(a)); if (o.y < -0.8f) continue;
                    MarshalShape.Box(P[MarshalShape.ORANGE], c + o * r, Vector3.right, t, o, w, l, 0.05f); MarshalShape.Box(P[MarshalShape.DARK], c + o * (r + 0.004f), Vector3.right, t, o, 0.09f, l, 0.05f);
                }
                // (its control box and lead)
                MarshalShape.Box(P[MarshalShape.DARK], new Vector3(s * (OUT + 0.38f), 0.07f, z), Vector3.right, Vector3.up, Vector3.forward, 0.2f, 0.14f, 0.26f);
            }
        }
        public static void Umbrella(MarshalShape.Part[] P)
        {
            Vector3 top = new Vector3(0.12f, 2.25f, 0.1f); MarshalShape.Box(P[MarshalShape.STEEL], new Vector3(0.62f, 1.55f, 0.1f), new Vector3(0.82f, 0.57f, 0), new Vector3(-0.57f, 0.82f, 0), Vector3.forward, 0.025f, 1.5f, 0.025f); const int N = 10;
            for (int k = 0; k < N; k++) { float a = k * Mathf.PI * 2 / N, b = (k + 1) * Mathf.PI * 2 / N; Vector3 p = top + new Vector3(Mathf.Cos(a) * 0.95f, -0.34f, Mathf.Sin(a) * 0.95f), q = top + new Vector3(Mathf.Cos(b) * 0.95f, -0.34f, Mathf.Sin(b) * 0.95f); MarshalShape.Tri(P[k % 2 == 0 ? MarshalShape.ORANGE : MarshalShape.WHITE], top, p, q); }
        }
    }
}
