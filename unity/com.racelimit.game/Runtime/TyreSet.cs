using UnityEngine;

namespace RaceLimit
{
    // How warm the four tyres are, and their flat spots (Settings → Driving → Tyre temperatures: off, light, realistic).
    //
    // Each tyre has a skin and a body. Work heats the skin: sliding in corners, pulling away, braking, most of all a locked or
    // spinning wheel. Air cools it, rain cools it a lot, and heat soaks slowly into the body underneath. Grip depends on both:
    //  - cold (out of the pits, behind the safety car): it slides until a few corners have warmed it. Weaving really helps
    //  - in its range: all the grip there is
    //  - too hot (a long slide, following closely, wheelspin): it goes greasy. The skin cools in one straight; the body doesn't
    // Each compound has its own range. Locking a wheel, or sliding sideways in a spin, wears one place flat: the car shakes
    // with each turn of that wheel, a little grip goes, and only new tyres cure it.
    public class TyreSet
    {
        public static readonly string[] Names = { "Off", "Light", "Realistic" };
        public int mode; public readonly float[] skin = new float[4], body = new float[4], flat = new float[4]; // (°C; front left, front right, rear left, rear right)
        // where each works best: soft, medium, hard, intermediate, full wet
        public static readonly float[] Low = { 73, 77, 82, 48, 38 }, High = { 106, 113, 121, 82, 70 };
        public const float BLANKET = 70f; public float air = 24f, road = 38f;
        public TyreSet() { New(BLANKET); }
        public void New(float t) { for (int k = 0; k < 4; k++) { skin[k] = body[k] = t; flat[k] = 0; } }
        public float Temp(int k) { return 0.45f * skin[k] + 0.55f * body[k]; }

        // one step. work: the heat from sliding (W), load: N on the tyre, u: m/s, slide: how far past its limit it's sliding (0–1), locked
        public void Step(int k, float dt, bool rear, float work, float load, float u, float wet, bool locked, bool sideways)
        {
            if (mode == 0) return; float skinC = rear ? 6200f : 5000f, bodyC = rear ? 15500f : 12500f;  // (J to warm it one degree)
            float roll = 0.0055f * load * u, heat = Mathf.Min(work, 260000f) * (rear ? 0.96f : 1.08f), cool = (38f + 2.1f * u) * (rear ? 1.22f : 1f), rain = wet * (60f + 7f * Mathf.Min(u, 60f));
            float q = heat + roll * 0.5f - cool * (skin[k] - air) - 26f * (skin[k] - road) - rain * (skin[k] - 20f), x = 330f * (skin[k] - body[k]);
            skin[k] = Mathf.Clamp(skin[k] + (q - x) / skinC * dt, 10f, 230f); body[k] = Mathf.Clamp(body[k] + (x + roll * 0.5f - 22f * (body[k] - air)) / bodyC * dt, 10f, 170f);
            // rubbing one place: a lock-up does it, and a slide with the wheel nearly stopped; less on a wet road
            if ((locked || sideways) && u > 9f) flat[k] = Mathf.Min(1f, flat[k] + dt * (locked ? 0.42f : 0.16f) * Mathf.Clamp01(u / 55f) * (1f - 0.75f * Mathf.Clamp01(wet * 2f)) * (mode == 1 ? 0.55f : 1f));
        }
        // what's left of the grip: 1 in the range
        public static float Curve(float t, int compound, int mode)
        {
            if (mode == 0) return 1f; int c = Mathf.Clamp(compound, 0, 4); float cold = Mathf.Clamp01((Low[c] - t) / 45f), hot = Mathf.Clamp01((t - High[c]) / 42f);
            return 1f - (mode == 1 ? 0.06f : 0.17f) * Mathf.Pow(cold, 1.25f) - (mode == 1 ? 0.05f : 0.14f) * Mathf.Pow(hot, 1.2f);
        }
        public float Grip(int k, int compound) { return mode == 0 ? 1f : Curve(Temp(k), compound, mode) * (1f - (mode == 1 ? 0.02f : 0.05f) * flat[k]); }
        // wear: a tyre that's far too hot goes off quicker
        public float Wear(int compound) { if (mode == 0) return 1f; float m = 0; for (int k = 0; k < 4; k++) m += Mathf.Clamp01((Temp(k) - High[Mathf.Clamp(compound, 0, 4)]) / 30f) / 4f; return 1f + (mode == 1 ? 0.5f : 1.3f) * m; }
        // against the range: under 0 cold (-1: 40 degrees or more), 0 to 1 too hot; 0 in it
        public float State(int k, int compound) { int c = Mathf.Clamp(compound, 0, 4); float t = Temp(k); return t < Low[c] ? -Mathf.Clamp01((Low[c] - t) / 40f) : Mathf.Clamp01((t - High[c]) / 30f); }
        public float State(int compound) { float s = 0; for (int k = 0; k < 4; k++) s += State(k, compound) / 4f; return s; }
        public float WorstFlat { get { return Mathf.Max(Mathf.Max(flat[0], flat[1]), Mathf.Max(flat[2], flat[3])); } }
        public float Shake { get { return mode == 0 ? 0 : WorstFlat * (mode == 1 ? 0.5f : 1f); } }
    }
}
