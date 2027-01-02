using UnityEngine;

namespace RaceLimit
{
    // Engine sound, made as it plays: a C# port of the web game's engine-worklet.js, which is itself a port of the
    // generator in "enginesound" by DasEtwas (MIT licence, https://github.com/DasEtwas/enginesound; see
    // ENGINE-SOUND-LICENSE.txt in public/race), following "Physically informed car engine sound synthesis for virtual
    // and augmented environments" (Baldan, Lachambre, Delle Monache, 2015).
    //
    // Each cylinder makes a pressure signal from its piston and its combustion; valves open and close the ends of short
    // "waveguides" (delay lines that behave like pipes); exhaust pipes feed a collector, a straight pipe and the tailpipe.
    // The pipe lengths are physical, so the resonances stay put while the revs change, like a real engine.
    //
    // RLEngineSound plays it live for the player's car (revs and throttle every sample); the other cars share one loop
    // made by MakeLoop at the start and pitch it by their revs.
    public class RLEngine
    {
        const float MAXAMP = 20f, PI2 = Mathf.PI * 2f, PI4 = Mathf.PI * 4f;

        class Delay { public float[] d; public int p; public Delay(int n) { d = new float[Mathf.Max(1, n)]; } public float Pop() { return d[(p + 1) % d.Length]; } public void Push(float v) { d[p % d.Length] = v; } public void Adv() { p++; if (p >= d.Length * 1000) p -= d.Length * 1000; } }
        static float Damp(float s) { float a = Mathf.Abs(s); return a > MAXAMP ? Mathf.Sign(s) * (-1f / (a - MAXAMP + 1f) + 1f + MAXAMP) : s; }
        class WaveGuide
        {
            public Delay c0, c1; public float alpha, beta, c0o, c1o;
            public WaveGuide(int n, float a, float b) { c0 = new Delay(n); c1 = new Delay(n); alpha = a; beta = b; }
            public void Pop(out float r0, out float r1) { c1o = Damp(c1.Pop()); c0o = Damp(c0.Pop()); r0 = c1o * (1 - Mathf.Abs(alpha)); r1 = c0o * (1 - Mathf.Abs(beta)); }
            public void Push(float x0, float x1) { c0.Push(c1o * alpha + x0); c1.Push(c0o * beta + x1); c0.Adv(); c1.Adv(); }
        }
        class LowPass { float a, last; public LowPass(float freq, float sr) { float w = PI2 / sr * freq; a = w / (w + 1); } public float F(float x) { last += (x - last) * a; return last; } }
        static float ExhaustValve(float c) { return c > 0.75f && c < 1f ? -Mathf.Sin(c * PI4) : 0; }
        static float IntakeValve(float c) { return c > 0f && c < 0.25f ? Mathf.Sin(c * PI4) : 0; }
        static float Piston(float c) { return Mathf.Cos(c * PI4); }
        static float Ignition(float c, float t) { return c > 0.5f && c < t / 2f + 0.5f ? Mathf.Sin(PI2 * ((c - 0.5f) / t)) : 0; }
        static float Frac(float x) { return x - Mathf.Floor(x); }

        // ---- an engine's make-up ----
        public class Spec
        {
            public int cylinders = 6; public int[] firing;
            public float hdr, coll, intake, ign, ignT, pipe, exVol, inVol, vib, noise, blow = 0.2f, rasp = 0.38f;
        }
        // the 2026 V6 (short headers, a sharp fast burn: the raspy note); older V6 hybrids a little deeper; V8 and V10 screaming
        public static Spec For(int era)
        {
            if (era < 2009) return new Spec { cylinders = 10, firing = new[] { 0, 5, 1, 6, 2, 7, 3, 8, 4, 9 }, hdr = 0.00052f, coll = 0.00026f, intake = 0.0004f, ign = 6.8f, ignT = 0.06f, pipe = 0.0007f, exVol = 0.8f, inVol = 0.3f, vib = 0.03f, noise = 0.35f, rasp = 0.46f };
            if (era < 2014) return new Spec { cylinders = 8, firing = new[] { 0, 4, 1, 5, 2, 6, 3, 7 }, hdr = 0.00056f, coll = 0.00028f, intake = 0.00042f, ign = 6.6f, ignT = 0.062f, pipe = 0.00075f, exVol = 0.82f, inVol = 0.3f, vib = 0.035f, noise = 0.38f, rasp = 0.44f };
            if (era < 2026) return new Spec { cylinders = 6, firing = new[] { 0, 3, 1, 4, 2, 5 }, hdr = 0.00095f, coll = 0.00045f, intake = 0.0006f, ign = 5.6f, ignT = 0.11f, pipe = 0.0012f, exVol = 0.8f, inVol = 0.32f, vib = 0.06f, noise = 0.3f };
            return new Spec { cylinders = 6, firing = new[] { 0, 3, 1, 4, 2, 5 }, hdr = 0.00062f, coll = 0.0003f, intake = 0.00046f, ign = 6.5f, ignT = 0.065f, pipe = 0.0008f, exVol = 0.85f, inVol = 0.28f, vib = 0.04f, noise = 0.4f };
        }

        class Cyl { public float crankOffset, ignF, ignT, ign, snd, xtOut, exOpen = -0.012f, exClosed = 0.95f, inOpen = 0.012f, inClosed = 0.8f; public WaveGuide ex, inl, xt; }
        readonly Cyl[] cyl; readonly WaveGuide pipe; readonly WaveGuide[] muff; readonly LowPass inLP, vibLP, flLP, dc, blowLP, rHP;
        readonly Spec P; readonly float sr; float crank, exColl, inColl; uint seed = 22222;
        public float rpm = 4000, load = 0.3f;

        public RLEngine(float sampleRate, Spec spec)
        {
            sr = sampleRate; P = spec;
            System.Func<float, int> n = (s) => Mathf.Max(1, Mathf.RoundToInt(s * sr));
            int nc = P.cylinders; cyl = new Cyl[nc];
            for (int k = 0; k < nc; k++)
            {
                int bank = k % 2;
                cyl[k] = new Cyl
                {
                    crankOffset = (P.firing != null && k < P.firing.Length ? P.firing[k] : k) / (float)nc, ignF = P.ign, ignT = P.ignT, ign = P.ign,
                    ex = new WaveGuide(n(P.hdr + bank * 0.00006f + k * 0.000012f), 0.06f, 0.06f),
                    inl = new WaveGuide(n(P.intake + k * 0.00001f), 0.8f, -0.28f),
                    xt = new WaveGuide(n(P.coll + bank * 0.00008f), 0f, 0.02f),
                };
            }
            pipe = new WaveGuide(n(P.pipe), 0.1f, -0.24f);
            muff = new[] { new WaveGuide(n(0.00022f), 0, 0.05f), new WaveGuide(n(0.00018f), 0, 0.05f), new WaveGuide(n(0.00014f), 0, 0.05f) };
            inLP = new LowPass(9000, sr); vibLP = new LowPass(220, sr); flLP = new LowPass(40, sr); dc = new LowPass(0.5f, sr); blowLP = new LowPass(6000, sr); rHP = new LowPass(1400, sr);
        }
        float Rnd() { uint x = seed; x ^= x << 13; x ^= x >> 17; x ^= x << 5; seed = x; return seed / 2147483648f - 1f; }

        public float Sample()
        {
            int nc = cyl.Length; float inc = rpm / (sr * 120f), prevCrank = crank; crank = Frac(crank + inc);
            float inNoise = inLP.F(Rnd()) * P.noise * (0.4f + 0.6f * load), fl = flLP.F(Rnd()) * 0.008f;
            float lastEx = exColl / nc; exColl = 0; inColl = 0; float vib = 0;
            for (int k = 0; k < nc; k++)
            {
                var c = cyl[k]; float cr = Frac(crank + fl + c.crankOffset);
                if (cr >= 0.5f && Frac(prevCrank + fl + c.crankOffset) < 0.5f)
                {
                    float r = Rnd(); c.ign = c.ignF * (0.12f + 0.88f * load) * (1 + 0.16f * r); // (no two bangs the same; on overrun, misfires and pops)
                    if (load < 0.15f) { float q = (Rnd() + 1) / 2; if (q < 0.25f) c.ign *= 0.2f; else if (q > 0.93f) c.ign = c.ignF * 1.1f; }
                }
                c.snd = Piston(cr) * 1.5f + Ignition(cr, c.ignT) * c.ign;
                float exV = ExhaustValve(Frac(cr + 0.16f)), inV = IntakeValve(Frac(cr + 0.02f));
                c.ex.alpha = c.exClosed + (c.exOpen - c.exClosed) * exV;
                c.inl.alpha = c.inClosed + (c.inOpen - c.inClosed) * inV;
                float ex0, ex1, in0, in1, xt0, xt1; c.ex.Pop(out ex0, out ex1); c.inl.Pop(out in0, out in1); c.xt.Pop(out xt0, out xt1);
                c.xtOut = xt0; c.xt.Push(ex1, lastEx);
                inColl += in1; exColl += xt1; vib += c.snd;
            }
            float sp0, sp1; pipe.Pop(out sp0, out sp1); float m0 = 0, m1 = 0; for (int k = 0; k < muff.Length; k++) { float a, b; muff[k].Pop(out a, out b); m0 += a; m1 += b; }
            float blowN = blowLP.F(Rnd()) * P.blow * (0.25f + 0.75f * load);
            for (int k = 0; k < nc; k++)
            {
                var c = cyl[k]; float cr = Frac(crank + c.crankOffset);
                float intake = inColl / nc + inNoise * IntakeValve(cr), blow = blowN * ExhaustValve(Frac(cr + 0.16f)) * c.ign / c.ignF;
                c.ex.Push((1 - Mathf.Abs(c.ex.alpha)) * (c.snd * 0.5f + blow), c.xtOut); c.inl.Push((1 - Mathf.Abs(c.inl.alpha)) * c.snd * 0.5f, intake);
            }
            pipe.Push(exColl, m0); exColl += sp0;
            for (int k = 0; k < muff.Length; k++) muff[k].Push(sp1 / muff.Length, 0);
            vib = vibLP.F(vib);
            float mixed = inColl * P.inVol + vib * P.vib + m1 * P.exVol;
            mixed -= dc.F(mixed);
            // (the loud pressure waves in a short open exhaust steepen into shocks: high harmonics that follow the revs)
            if (P.rasp > 0) { float d = Tanh(mixed * 2.4f) / 2.4f, hp = d - rHP.F(d), hi = Mathf.Clamp01((rpm - 6000) / 6000); mixed += hp * P.rasp * 3 * (0.4f + 0.6f * load) * (0.6f + 0.6f * hi); }
            return mixed;
        }
        public static float Tanh(float x) { if (x > 9) return 1; if (x < -9) return -1; float e = Mathf.Exp(2 * x); return (e - 1) / (e + 1); }

        // a seamless loop at one rpm and load (the other cars' engines): a whole number of engine cycles, faded at the join
        public static AudioClip MakeLoop(Spec spec, float rpm, float load, int sampleRate, float seconds = 1.2f)
        {
            var e = new RLEngine(sampleRate, spec) { rpm = rpm, load = load };
            int cyc = Mathf.RoundToInt(sampleRate * 120f / rpm), n = Mathf.Max(1, Mathf.RoundToInt(seconds * sampleRate / cyc)) * cyc, warm = sampleRate / 4, fade = cyc * 2;
            for (int i = 0; i < warm; i++) e.Sample();
            var buf = new float[n + fade];
            for (int i = 0; i < buf.Length; i++) buf[i] = e.Sample();
            for (int i = 0; i < fade; i++) { float t = i / (float)fade; buf[i] = buf[i] * t + buf[n + i] * (1 - t); }
            var data = new float[n]; float peak = 1e-4f; for (int i = 0; i < n; i++) { data[i] = Tanh(buf[i] * 0.9f); peak = Mathf.Max(peak, Mathf.Abs(data[i])); }
            for (int i = 0; i < n; i++) data[i] *= 0.8f / peak;
            var clip = AudioClip.Create("RL_EngineLoop", n, 1, sampleRate, false); clip.SetData(data, 0);
            return clip;
        }
    }

    // The player's engine, live: put on the car; follows its revs and throttle
    [RequireComponent(typeof(AudioSource))]
    public class RLEngineSound : MonoBehaviour
    {
        public RaceCar car; public float gain = 0.55f; public static float Duck = 1f; // (quieter while someone's on the radio)
        RLEngine e; volatile float tRpm = 4000, tLoad = 0.3f, vol = 1; int rate;

        public void Setup(RaceCar c, int era)
        {
            car = c; rate = AudioSettings.outputSampleRate; e = new RLEngine(rate, RLEngine.For(era));
            var a = GetComponent<AudioSource>(); a.playOnAwake = false; a.loop = true; a.spatialBlend = 0f; a.volume = 1f; a.priority = 10; a.Play();
        }
        void Update()
        {
            if (car == null) return;
            tRpm = Mathf.Max(3000f, car.rpm * car.rpmShown);
            float load = car.throttle * (car.pitLimiter ? 0.5f : 1f); if (car.rpm > car.limiterRpm - 100 && car.throttle > 0.5f) load *= 0.6f;
            tLoad = Mathf.Clamp01(load);
            vol = (0.5f + 0.5f * Mathf.Clamp01(car.rpm / 12000f)) * (0.62f + 0.38f * tLoad);
        }
        void OnAudioFilterRead(float[] data, int channels)
        {
            if (e == null) return;
            float r = tRpm, l = tLoad, g = gain * vol * Duck;
            for (int i = 0; i < data.Length; i += channels)
            {
                e.rpm += (r - e.rpm) * 0.002f; e.load += (l - e.load) * 0.004f;   // (glides like a real crank)
                float v = RLEngine.Tanh(e.Sample() * 1.1f) * g;                    // (as the web game: the model through a soft limit, then the volume)
                for (int c = 0; c < channels; c++) data[i + c] = v;
            }
        }
    }
}
