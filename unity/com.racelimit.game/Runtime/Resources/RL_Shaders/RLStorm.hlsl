// The sky on a day with weather (RLWeatherSky.cs): clouds that grow from small puffs into dark towers, and the rain under them,
// where RLWeather says they are. Real volumes, walked through step by step along each line of sight ("raymarching"). It is never done
// for the whole picture at once: RL_CloudMap.shader fills a round map of the sky piece by piece over a second or so, and the sky
// and the wet road read that. Distances in km, the middle of the circuit at 0, 0.
// Written so that it's valid as both HLSL and, with a few names swapped, GLSL (scripts/unity/pbr/preview-page.js).
//   rlCellA[i]: where its middle is now (x, z), its size, how far it has grown   rlCellB[i]: how hard it rains, its seed
//   rlSky0: cover away from rain, steps, seconds, night   rlSunDir, rlSunCol: the sun's light   rlAmb: the sky's   rlHaze: the far distance
#define RL_CELLS 4
#ifndef RL_LOOP
#define RL_LOOP
#endif
#define RL_BASE 1.05
#define RL_TALL 3.9

float rlH(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
// smooth noise in three dimensions out of one small picture (its second colour is its first, moved along: two heights in one look)
float rlN(float3 x) { float3 p = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f); float2 rg = RL_TEX(rlNoiseMap, (p.xy + float2(37.0, 17.0) * p.z + f.xy + 0.5) / 256.0).yx; return lerp(rg.x, rg.y, f.z); }

// at a place: x how much of a rain cloud there is over it, y how hard it rains under it (RLWeather.Cover and .Rain)
float2 rlCell(float2 p)
{
    float most = 0.0, dry = 1.0;
    for (int i = 0; i < RL_CELLS; i++)
    {
        float4 a = rlCellA[i], b = rlCellB[i]; if (a.w < 0.01) continue; float2 q = (p - a.xy) / a.z; float d = length(q); if (d > 2.0) continue;
        most = max(most, a.w * smoothstep(1.9, 0.85, d)); float e = d + 0.3 * (rlN(float3(q * 2.3 + b.y, 3.5)) - 0.5);
        dry *= 1.0 - saturate(b.x * smoothstep(0.25, 0.9, a.w) * smoothstep(0.95, 0.5, e) * (0.5 + rlN(float3(q * a.z * 1.3 + b.y, 7.5))));
    }
    return float2(most, 1.0 - dry);
}
// how thick the cloud is at p; storm: how much of a rain cloud it belongs to. lod 0 all its detail, 1 only its shape
float rlThick(float3 p, float storm, float lod)
{
    float top = lerp(0.75, RL_TALL, storm * storm), h = (p.y - RL_BASE) / top; if (h <= 0.0 || h >= 1.0) return 0.0;
    float3 q = p + float3(rlSky0.z * 0.0035, -rlSky0.z * 0.0016, 0.0); // (they boil slowly)
    float n = rlN(q * 0.62) * 0.5 + rlN(q * 1.55 + 11.3) * 0.28 + rlN(q * 3.5 + 5.1) * 0.15;
    if (lod < 0.5) n += (0.5 - abs(rlN(q * 8.3) - 0.5)) * 0.2 + (0.5 - abs(rlN(q * 19.0 + 3.0) - 0.5)) * 0.09; else n += 0.08;
    float cover = lerp(rlSky0.x, 1.12, storm), round_ = smoothstep(0.0, 0.1, h) * (1.0 - smoothstep(0.3, 1.0, h)); // (flat underneath, rounded on top)
    return saturate((n - lerp(0.78, 0.2, cover) - (1.0 - round_) * lerp(0.34, 0.42, storm)) * 5.5);
}
float rlHG(float c, float g) { float k = 1.0 + g * g - 2.0 * g * c; return (1.0 - g * g) / (12.566 * k * sqrt(k)); }

// the sky's cloud and rain along `dir` (up from the circuit): light in rgb, how much of what's behind it hides in a
float4 rlStorm(float3 dir, float jit)
{
    dir.y = max(dir.y, 0.012); float far = 34.0, t0 = RL_BASE / dir.y, through = 1.0; float3 light = float3(0.0, 0.0, 0.0); float cs = dot(dir, rlSunDir.xyz), night = rlSky0.w;
    float phase = (rlHG(cs, 0.62) * 0.75 + rlHG(cs, -0.25) * 0.55 + 0.035) * 6.2;
    if (t0 < far)
    {
        float t1 = min(far, (RL_BASE + RL_TALL) / dir.y), n = rlSky0.y, k = pow(t1 / t0, 1.0 / n), t = t0, seen = 0.0;
        RL_LOOP for (int i = 0; i < 72; i++)
        {
            if (float(i) >= n || through < 0.015) break; float ta = t; t *= k; float s = lerp(ta, t, 0.15 + 0.7 * jit); float3 p = dir * s; float2 c = rlCell(p.xz); float d = rlThick(p, c.x, step(13.0, s));
            if (d < 0.004) continue;
            // how much cloud there is between here and the sun
            float od = 0.0, u = 0.07; for (int j = 0; j < 5; j++) { float3 w = p + rlSunDir.xyz * u; od += rlThick(w, c.x, 1.0) * u * 0.9; u *= 2.05; }
            float h = saturate((p.y - RL_BASE) / lerp(0.75, RL_TALL, c.x * c.x)), sigma = 11.0 * d, a = 1.0 - exp(-sigma * (t - ta));
            float sunlit = max(exp(-od * 13.0), 0.24 * exp(-od * 2.0)) * (1.0 - 0.55 * exp(-d * 9.0)); // (light that has bounced about inside reaches further)
            float under = lerp(1.0, 0.3, c.x * smoothstep(0.75, 0.05, h)) * (0.62 + 0.76 * rlN(float3(p.x * 1.15, 9.0, p.z * 1.15) + p * 0.9)); // (a rain cloud is dark underneath: nothing gets down through it)
            float3 glow = rlSunCol.rgb * sunlit * phase + rlAmb.rgb * (0.34 + 0.6 * h) * under + night * float3(0.05, 0.043, 0.036) * (1.0 - h) * 0.9;
            float away = 1.0 - exp(-max(0.0, s - 3.0) * 0.062); glow = lerp(glow, rlHaze.rgb, away);
            light += through * a * glow; through *= 1.0 - a;
        }
    }
    // the rain between here and the cloud: grey curtains under it, hanging a little to leeward
    float r1 = min(t0, 26.0), wet = 0.0, step_ = r1 / 16.0;
    RL_LOOP for (int m = 0; m < 16; m++) { float s = (float(m) + jit) * step_; float3 p = dir * s; float2 c = rlCell(p.xz + rlWind.xy * (RL_BASE - p.y) * 0.5); if (c.y < 0.01) continue; float str = 0.25 + 1.5 * rlN(float3(p.x * 2.6, p.y * 0.3, p.z * 2.6)) * rlN(float3(p.x * 0.9 + 5.0, 2.0, p.z * 0.9)) * 2.0; wet += c.y * str * step_; }
    float veil = 1.0 - exp(-wet * 0.52); float3 grey = lerp(rlAmb.rgb * 0.38, rlHaze.rgb, 0.3) * lerp(1.0, 0.82, veil); light = light * (1.0 - veil) + grey * veil; through *= 1.0 - veil;
    return float4(light, 1.0 - through);
}
// the clear sky behind it
float3 rlClearSky(float3 dir, float open)
{ // (open: how much of it no cloud hides)
    float up = saturate(dir.y), cs = saturate(dot(dir, rlSunDir.xyz)); float3 c = lerp(rlHaze.rgb, rlZenith.rgb, 1.0 - exp(-up * 3.6));
    return c + rlSunCol.rgb * (pow(cs, 9.0) * 0.045 + pow(cs, 80.0) * 0.16 + smoothstep(0.99990, 0.99996, cs) * 26.0 * open * open * open * open) * (1.0 - rlSky0.w);
}
// where a direction is on the round map, and back: the horizon round its edge, with most of the room
float2 rlToMap(float3 d) { float e = asin(saturate(d.y)) / 1.5708, r = 1.0 - pow(e, 0.6); float l = max(1e-5, length(d.xz)); return 0.5 + 0.5 * r * 0.985 * d.xz / l; }
float3 rlFromMap(float2 uv) { float2 q = (uv - 0.5) / (0.5 * 0.985); float r = min(1.0, length(q)), e = pow(1.0 - r, 1.0 / 0.6) * 1.5708; float2 w = q / max(1e-5, length(q)); return float3(w.x * cos(e), sin(e), w.y * cos(e)); }
