// The sky on a day with weather (RLWeatherSky.cs): clouds that grow from small puffs into dark towers, and the rain under them,
// where RLWeather says they are. Real volumes, walked through step by step along each line of sight ("raymarching"). Two things use it:
// RL_CloudView.shader, for what the camera sees (a part of the picture's points each frame, kept and moved along from one to the next),
// and RL_CloudMap.shader, which fills a small round map of the whole sky piece by piece, for mirrors, puddles and the light. Distances
// in km, the middle of the circuit at 0, 0.
// Written so that it's valid as both HLSL and, with a few names swapped, GLSL (scripts/unity/pbr/preview-page.js).
//   rlCellA[i]: where its middle is now (x, z), its size, how far it has grown   rlCellB[i]: how hard it rains, its seed
//   rlField: how far the air has come past the camera (x, z), how far the clouds have changed, how high the highest reach
//   rlSky0: cover away from rain, steps, seconds, night   rlSunDir, rlSunCol: the sun's light   rlAmb: the sky's   rlHaze: the far distance
#define RL_CELLS 4
#ifndef RL_LOOP
#define RL_LOOP
#endif
#define RL_BASE 0.75
#define RL_TOP 7.4

float rlH(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
// smooth noise in three dimensions out of one small picture (its second colour is its first, moved along: two heights in one look)
float rlN(float3 x) { float3 p = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f); float2 rg = RL_TEX(rlNoiseMap, (p.xy + float2(37.0, 17.0) * p.z + f.xy + 0.5) / 256.0).yx; return lerp(rg.x, rg.y, f.z); }

float rlEdge(float d) { float q = saturate((0.95 - d) / 0.62); return q * q * (2.4 - 1.4 * q); } // (drizzle first, and harder towards the middle)
// at a place: x how much of a rain cloud there is over it, y how hard it rains under it (RLWeather.Cover and .Rain)
float2 rlCell(float2 p)
{
    float most = 0.0, dry = 1.0;
    for (int i = 0; i < RL_CELLS; i++)
    {
        float4 a = rlCellA[i], b = rlCellB[i]; if (a.w < 0.01) continue; float2 q = (p - a.xy) / a.z; float d = length(q); if (d > 2.0) continue;
        float o = d + 0.75 * (rlN(float3(q * 1.7 + b.y, 1.5)) - 0.5) + 0.4 * (rlN(float3(q * 4.6 + b.y, 5.5)) - 0.5); most = max(most, a.w * smoothstep(1.42, 0.85, o)); // (ragged, not round)
        float e = d + 0.3 * (rlN(float3(q * 2.3 + b.y, 3.5)) - 0.5);
        dry *= 1.0 - saturate(b.x * smoothstep(0.25, 0.9, a.w) * rlEdge(e) * (0.5 + rlN(float3(q * a.z * 1.3 + b.y, 7.5))));
    }
    return float2(most, 1.0 - dry);
}
float rlRe(float x, float a, float b) { return saturate((x - a) / (b - a)); }
// how thick the cloud is at p; storm: how much of a rain cloud it belongs to. lod 0 all its detail, 1 only its shape. h: how far up the cloud
float rlThick(float3 p, float storm, float lod, out float h)
{
    float3 P = p + float3(rlField.x, 0.0, rlField.y); h = (p.y - RL_BASE) / 2.0; if (p.y <= RL_BASE || p.y >= RL_TOP) return 0.0;
    // (over tens of kilometres: fields of cloud and gaps between them, some taller than others; a rain cloud is many towers side by side)
    float2 wide = RL_TEX3(rlShapeMap, float3(P.x, 9.0, P.z) / 31.0).xy, heap = RL_TEX3(rlShapeMap, float3(P.x + p.y * 0.25, 3.0 + rlField.z * 2.0 + p.y * 0.8, P.z) / 13.0).xy; float big = smoothstep(0.12, 0.9, storm);
    float low = lerp(1.05 + 0.18 * wide.y, RL_BASE + 0.2 * (1.0 - heap.y), big), up = storm * storm * (0.35 + 1.05 * smoothstep(0.25, 0.8, heap.x)), tall = lerp(0.55 + 1.9 * smoothstep(0.35, 0.95, wide.y), (RL_TOP - RL_BASE) * min(1.0, up) * (0.9 + 0.2 * heap.y), big);
    h = (p.y - low) / max(0.3, tall); if (h <= 0.0 || h >= 1.0) return 0.0;
    float cover = lerp(saturate(rlSky0.x * 1.15 + (wide.x - 0.58) * 0.75), 1.0, smoothstep(0.0, 0.85, storm));
    float2 n = RL_TEX3(rlShapeMap, float3(P.x + p.y * 0.35, p.y * 1.15, P.z) / 4.8 + float3(0.0, -rlField.z, 0.0)).xy;
    float form = smoothstep(0.0, lerp(0.09, 0.02, big), h) * (1.0 - smoothstep(lerp(0.25, 0.3, big), 1.0, h)), d = rlRe((n.x * 0.78 + n.y * 0.22) * form, 1.0 - cover * lerp(0.86, 0.9, big), 1.0) * (1.25 + 2.2 * big); // (flat underneath, rounded on top)
    if (d <= 0.0 || lod > 0.5) return saturate(d * 0.9);
    float e = RL_TEX3(rlDetailMap, P * 0.95 + float3(0.0, -rlField.z * 5.0, rlField.z * 2.0)).x * 0.7 + RL_TEX3(rlDetailMap, P * 2.9 + float3(rlField.z * 6.0, 0.0, 0.0)).x * 0.3; e = lerp(e, 1.0 - e, saturate(h * 7.0)); // (wisps hang from the underside; the tops are cauliflowers)
    return rlRe(d, e * lerp(0.62, 0.9, big), 1.0);
}
float rlHG(float c, float g) { float k = 1.0 + g * g - 2.0 * g * c; return (1.0 - g * g) / (12.566 * k * sqrt(k)); }

// the sky's cloud and rain along `dir` (up from the circuit): light in rgb, how much of what's behind it hides in a; off: how far away it is, on average
float4 rlStorm(float3 dir, float jit, out float off)
{
    float offs = 0.0, seen = 0.0;
    dir.y = max(dir.y, 0.012); float far = 42.0, t0 = RL_BASE / dir.y, through = 1.0; float3 light = float3(0.0, 0.0, 0.0); float cs = dot(dir, rlSunDir.xyz), night = rlSky0.w;
    // (light goes through a cloud many times over: each bounce softer, and less fussy about which way it goes)
    float ph0 = (rlHG(cs, 0.72) * 0.55 + rlHG(cs, -0.18) * 0.6) * 9.0, ph1 = (rlHG(cs, 0.4) * 0.6 + rlHG(cs, -0.1) * 0.5) * 9.0, ph2 = 0.72;
    if (t0 < far)
    {
        // (long steps through clear air; where one lands in cloud, back, and on with short ones)
        float t1 = min(far, rlField.w / dir.y), n = rlSky0.y, k = pow(t1 / t0, 0.95 / n) - 1.0, t = t0 + min(t0 * k, 0.24) * 5.0 * jit, empty = 9.0;
        RL_LOOP for (int i = 0; i < 128; i++)
        {
            if (float(i) >= n || through < 0.025 || t >= t1) break; bool long_ = empty > 3.5; float ta = t, by = min(t * k, 0.24) * (long_ ? 5.0 : 1.0 + 2.0 * (1.0 - through)), s = long_ ? t : t + by * jit; t += by; float3 p = dir * s; float2 c = rlCell(p.xz); float h; float d = rlThick(p, c.x, long_ ? 1.0 : step(22.0, s), h);
            if (long_) { if (d > 0.0) { empty = -2.0; t = max(t0, ta - by); } continue; }
            if (d < 0.003) { empty += 1.0; continue; } empty = min(empty, 0.0);
            // how much cloud there is between here and the sun, and right overhead
            float od = 0.0, u = 0.045, hh; for (int j = 0; j < 5; j++) { float3 w = p + rlSunDir.xyz * u; od += rlThick(w, c.x, step(2.5, float(j)), hh) * u * 1.15; u *= 2.15; }
            float above = rlThick(p + float3(0.0, 0.35, 0.0), c.x, 1.0, hh) * 0.5 + rlThick(p + float3(0.0, 1.1, 0.0), c.x, 1.0, hh) * (0.5 + 1.6 * c.x);
            float heap = RL_TEX3(rlShapeMap, float3(p.x + rlField.x, 3.0 + rlField.z * 2.0, p.z + rlField.y) / 13.0).x * 0.6 + RL_TEX3(rlShapeMap, float3(p.x + rlField.x, 1.0 + rlField.z * 6.0, p.z + rlField.y) / 4.1).x * 0.4, under = lerp(1.0, lerp(1.9, 0.5, smoothstep(0.38, 0.72, heap)), c.x * (1.0 - smoothstep(0.0, 0.3, h))); // (the underside of a rain cloud: darkest where it's tallest)
            float sigma = 26.0 * d, a = 1.0 - exp(-sigma * (t - ta)), x = od * 24.0, sugar = lerp(1.0, 1.0 - exp(-d * 9.0 - 0.18), 0.75 * saturate(0.6 - 0.5 * cs));
            float3 sunlit = rlSunCol.rgb * (exp(-x) * ph0 + 0.5 * exp(-x * 0.32) * ph1 + 0.26 * exp(-x * 0.09) * ph2) * 0.5 * sugar;
            float3 glow = sunlit + rlAmb.rgb * (0.3 + 0.75 * saturate(h)) * lerp(1.0, 0.3, saturate(above * 1.5) * (0.6 + 0.4 * c.x)) * under + night * float3(0.05, 0.043, 0.036) * (1.0 - h) * 0.9;
            float away = 1.0 - exp(-max(0.0, s - 2.0) * 0.036); glow = lerp(glow, rlHaze.rgb, away);
            light += through * a * glow; offs += through * a * s; seen += through * a; through *= 1.0 - a;
        }
    }
    off = seen > 0.01 ? offs / seen : min(far, 1.6 / dir.y);
    // the rain between here and the cloud: grey curtains under it, hanging a little to leeward
    float r1 = min(t0, 26.0), wet = 0.0, step_ = r1 / 16.0;
    RL_LOOP for (int m = 0; m < 16; m++) { float s = (float(m) + jit) * step_; float3 p = dir * s; float2 c = rlCell(p.xz + rlWind.xy * (RL_BASE - p.y) * 0.5); if (c.y < 0.01) continue; float str = 0.25 + 1.5 * rlN(float3(p.x * 2.6, p.y * 0.3, p.z * 2.6)) * rlN(float3(p.x * 0.9 + 5.0, 2.0, p.z * 0.9)) * 2.0; wet += c.y * str * step_; }
    float veil = 1.0 - exp(-wet * 0.36); float3 grey = lerp(rlAmb.rgb * 0.38, rlHaze.rgb, 0.3) * lerp(1.0, 0.82, veil); light = light * (1.0 - veil) + grey * veil; through *= 1.0 - veil;
    return float4(light, 1.0 - through);
}
// thin ice cloud, far above the rest, drawn out by the wind: how much of it there is along dir
float rlHigh(float3 dir) { float2 q = dir.xz * (9.0 / max(dir.y, 0.05)) + float2(rlField.x, rlField.y) * 1.6; float v = RL_TEX3(rlShapeMap, float3(q.x / 62.0, 4.0 + rlField.z * 0.3, q.y / 19.0)).x * 0.7 + RL_TEX3(rlShapeMap, float3(q.x / 17.0, 11.0, q.y / 5.5)).y * 0.3; return smoothstep(0.52, 0.95, v) * smoothstep(0.03, 0.3, dir.y) * 0.5; }
// the clear sky behind it
float3 rlClearSky(float3 dir, float open)
{ // (open: how much of it no cloud hides)
    float up = saturate(dir.y), cs = saturate(dot(dir, rlSunDir.xyz)); float3 c = lerp(rlHaze.rgb, rlZenith.rgb, 1.0 - exp(-up * 3.6)); if (open > 0.01) c = lerp(c, rlSunCol.rgb * 0.34 + rlAmb.rgb * 0.55, rlHigh(dir) * (1.0 - rlSky0.w));
    return c + rlSunCol.rgb * (pow(cs, 9.0) * 0.045 + pow(cs, 80.0) * 0.16 + smoothstep(0.99990, 0.99996, cs) * 26.0 * open * open * open * open) * (1.0 - rlSky0.w);
}
// where a direction is on the round map, and back: the horizon round its edge, with most of the room
float2 rlToMap(float3 d) { float e = asin(saturate(d.y)) / 1.5708, r = 1.0 - pow(e, 0.6); float l = max(1e-5, length(d.xz)); return 0.5 + 0.5 * r * 0.985 * d.xz / l; }
float3 rlFromMap(float2 uv) { float2 q = (uv - 0.5) / (0.5 * 0.985); float r = min(1.0, length(q)), e = pow(1.0 - r, 1.0 / 0.6) * 1.5708; float2 w = q / max(1e-5, length(q)); return float3(w.x * cos(e), sin(e), w.y * cos(e)); }
