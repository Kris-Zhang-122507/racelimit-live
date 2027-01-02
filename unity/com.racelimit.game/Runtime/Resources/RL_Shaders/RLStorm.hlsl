// The sky on a day with weather (RLWeatherSky.cs): clouds that grow from small puffs into dark towers, and the rain under them,
// where RLWeather says they are. Real volumes, walked through step by step along each line of sight ("raymarching"). Two things use it:
// RL_CloudView.shader, for what the camera sees (a part of the picture's points each frame, kept and moved along from one to the next),
// and RL_CloudMap.shader, which fills a small round map of the whole sky piece by piece, for mirrors, puddles and the light. Distances
// in km, the middle of the circuit at 0, 0.
// Written so that it's valid as both HLSL and, with a few names swapped, GLSL (scripts/unity/pbr/preview-page.js).
//   rlCellA[i]: where its middle is now (x, z), its size, how far it has grown   rlCellB[i]: how hard it rains, its seed
//   rlField: how far the air has come past the camera (x, z), how far the clouds have changed, how high the highest reach
//   rlBolt: lightning: where (x, z), how far off, how bright just now
//   rlSky0: cover away from rain, steps, seconds, night   rlSunDir, rlSunCol: the sun's light   rlAmb: the sky's   rlHaze: the far distance
#define RL_CELLS 4
#ifndef RL_LOOP
#define RL_LOOP
#endif
#define RL_BASE 0.85
#define RL_TOP 9.5

float rlH(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
// smooth noise in three dimensions out of one small picture (its second colour is its first, moved along: two heights in one look)
float rlN(float3 x) { float3 p = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f); float2 rg = RL_TEX(rlNoiseMap, (p.xy + float2(37.0, 17.0) * p.z + f.xy + 0.5) / 256.0).yx; return lerp(rg.x, rg.y, f.z); }

float rlEdge(float d) { float q = saturate((0.95 - d) / 0.62); return q * q * (2.4 - 1.4 * q); } // (drizzle first, and harder towards the middle)
// at a place: x how much of a rain cloud there is over it, y how hard it rains under it (RLWeather.Cover and .Rain), z how far off the nearest is (km), w how near the middle of it, where it's tallest
float4 rlCell(float2 p)
{
    float most = 0.0, dry = 1.0, away = 99.0, core = 0.0;
    for (int i = 0; i < RL_CELLS; i++)
    {
        float4 a = rlCellA[i], b = rlCellB[i]; if (a.w < 0.01) continue; float2 q = (p - a.xy) / a.z; float d = length(q); away = min(away, (d - 1.75) * a.z); if (d > 2.0) continue;
        float o = d + 0.75 * (rlN(float3(q * 1.7 + b.y, 1.5)) - 0.5) + 0.4 * (rlN(float3(q * 4.6 + b.y, 5.5)) - 0.5); most = max(most, a.w * smoothstep(1.42, 0.85, o)); core = max(core, a.w * smoothstep(1.4, 0.15, o)); // (ragged, not round)
        float e = d + 0.3 * (rlN(float3(q * 2.3 + b.y, 3.5)) - 0.5);
        dry *= 1.0 - saturate(b.x * smoothstep(0.25, 0.9, a.w) * rlEdge(e) * (0.5 + rlN(float3(q * a.z * 1.3 + b.y, 7.5))));
    }
    return float4(most, 1.0 - dry, away, core);
}
// What stands over a place: x how far inside a cloud's outline it is (below 0: outside), y where the cloud's flat underside is, z how
// tall it can get, w how much of a rain cloud it is. cell: x and w from rlCell. (Over tens of kilometres fields of cloud and gaps between
// them, in those single heaps, each of them a few round ones grown together; a rain cloud is many towers side by side.)
float4 rlOver(float2 p, float2 cell)
{
    float storm = cell.x;
    float2 P = p + rlField.xy, wide = RL_TEX3(rlShapeMap, float3(P.x, 9.0, P.y) / 47.0).xy, heap = RL_TEX3(rlShapeMap, float3(P.x / 10.5, 0.3 + rlField.z * 0.13, P.y / 10.5)).xy; float big = smoothstep(0.15, 0.9, storm), tower = RL_TEX3(rlShapeMap, float3(P.x / 30.0, 0.6, P.y / 30.0)).x, lump = 0.0; if (big > 0.0) lump = RL_TEX3(rlShapeMap, float3(P.x / 11.0, 0.8 + rlField.z * 0.4, P.y / 7.0)).x - 0.5;
    float c = heap.x * 0.5 + heap.y * 0.5 + (wide.x - 0.5) * 0.34 - lerp(0.83, 0.34, saturate(rlSky0.x)); c = lerp(c, 0.2 + (heap.x - 0.5) * 0.3 + (heap.y - 0.5) * 0.3, big) + smoothstep(0.0, 0.5, storm) * 0.1 * (1.0 - big);
    return float4(c, lerp(1.45 + 0.12 * (wide.y - 0.5), 1.2 - 0.16 * lump, big), lerp(0.45 + 1.5 * saturate(wide.y * 1.5 - 0.4), 1.1 + cell.y * (3.6 + 3.6 * smoothstep(0.2, 0.9, tower)), big), big);
}
// How far inside the cloud p is, in km (below 0: about how far away it is): a heap with a flat underside, all of it round heads with
// smaller ones on them. lod 0: all of them, 1: only the big ones. o: rlOver there
float rlInside(float3 p, float4 o, float lod)
{
    float y = p.y - o.y, h = y / o.z, top = h * h * lerp(0.3, 0.3 * h * h, o.w), f = (o.x - top) * lerp(2.1, 2.6, o.w); if (f < -1.2 - o.w) return f + 0.45 + o.w;
    // (the air higher up is ahead of the wind below: clouds lean; and what's inside them wells up)
    float3 P = p + float3(rlField.x, -rlField.z * 5.0, rlField.y) - float3(rlWind.x, 0.0, rlWind.y) * max(0.0, y) * 0.3; float up = saturate(y * 2.2 + 0.1);
    float2 a = RL_TEX3(rlShapeMap, float3(P.x, P.y * 1.25, P.z) / 7.4).xy; f += ((a.y - 0.54) * 0.5 + (a.x - 0.5) * 0.45) * lerp(0.35, 1.0, up) * (1.0 + 0.5 * o.w); if (o.w > 0.05) { float2 g = RL_TEX3(rlShapeMap, P.zyx / 17.0).xy; f += ((g.y - 0.5) * 1.5 + (g.x - 0.5) * 0.9) * o.w * saturate(y * 0.9); } if (lod > 0.5 || f < -0.35) return f;
    // (heads on heads, each size rounder on top than below, and shreds where the edge dries up)
    float b = RL_TEX3(rlDetailMap, P / 1.55 + a.x * 0.1).x; f += (b - 0.52) * 0.36 * (0.25 + 0.75 * up); if (f < -0.16 || f > 0.42) return f;
    float2 e = RL_TEX3(rlShapeMap, P.yzx / 1.5 + b * 0.06).xy; float k = RL_TEX3(rlDetailMap, P.zxy / 0.52 + e.x * 0.12).x; return f + (e.x - 0.5) * 0.17 * (1.2 - 0.6 * up) + (k - 0.5) * 0.13 * (0.4 + 0.6 * up);
}
// how ragged the underside of a rain cloud is at p: wisps and shreds of every size, drawn out by the wind (km up or down)
float rlRag(float3 p, float4 o, float far)
{
    if (p.y > o.y + 0.5) return 0.0; float3 P = p + float3(rlField.x, -rlField.z * 3.0, rlField.y); float a = RL_TEX3(rlShapeMap, float3(P.x / 3.6, P.y / 2.2, P.z / 2.5)).x - 0.5, b = RL_TEX3(rlShapeMap, float3(P.z / 0.95 + a * 0.3, P.y / 0.7, P.x / 1.3)).x - 0.5, c = 0.0; if (far < 9.0) c = RL_TEX3(rlShapeMap, float3(P.x / 0.37 + b * 0.4, P.y / 0.3, P.z / 0.29)).x - 0.5;
    return lerp(0.34, 1.0, o.w) * (a * 0.42 + b * 0.24 + c * 0.1);
}
float rlDense(float f, float3 p, float4 o, float rag) { return smoothstep(0.0, 0.2, f) * smoothstep(0.0, 0.16 + 0.12 * o.w, p.y - o.y - rag); }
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
        // (rlInside also says how far off the next cloud is: long steps through clear air, short ones in cloud)
        float t1 = min(far, rlField.w / dir.y), n = rlSky0.y, fine = 64.0 / n, t = t0, by = 0.0, was = t0, cap = 2.5;
        RL_LOOP for (int i = 0; i < 160; i++)
        {
            if (float(i) >= n * 1.4 || through < 0.02 || t >= t1) break; float s = t + by * (jit - 0.5); float3 p = dir * s; float4 c = rlCell(p.xz), o = rlOver(p.xz, c.xw); float small = fine * (0.028 + 0.0062 * s), f = rlInside(p, o, step(20.0, s)), rag = f > 0.0 ? rlRag(p, o, s) : 0.0, d = rlDense(f, p, o, rag), low = o.y - 0.3 * o.w - p.y;
            if (f > 0.0 && s - was > small * 1.7) { cap = (s - was) * 0.36; t = was; by = 0.0; continue; } // (landed too deep in: again from the last clear place, with shorter steps)
            if (f < 0.0) { was = s; by = clamp(-f * lerp(0.75, 0.6, o.w), small, max(small, min(cap, clamp(c.z, 0.35, 2.5)))); cap = max(cap * 1.7, small); } else by = small * (1.0 + 2.5 * (1.0 - through)); t += by; if (f > 0.0) was = t; if (f > 0.0 && low > 0.0) { t += min(low * 0.8 / dir.y, 1.5); was = t; } // (still under it: straight up to where it starts)
            if (d < 0.01) continue;
            // how much cloud there is between here and the sun
            float od = 0.0, u = 0.05; for (int j = 0; j < 5; j++) { float3 w = p + rlSunDir.xyz * u; float4 ow = o; if (j > 2) ow = rlOver(w.xz, c.xw); od += rlDense(rlInside(w, ow, step(1.5, float(j))), w, ow, rag) * u * 1.1; u *= 2.3; }
            float lumpy = (1.2 - o.y) * -6.0, roof = o.y + o.z * sqrt(saturate(o.x / 0.3)), above = max(0.0, roof - p.y); od += 0.07 * above * o.w; float deep = exp(-max(f, 0.0) * 5.0), h = saturate((p.y - o.y) / 1.1);
            float a = 1.0 - exp(-24.0 * d * by), x = od * 20.0;
            float3 sunlit = rlSunCol.rgb * (exp(-x) * ph0 + 0.5 * exp(-x * 0.3) * ph1 + lerp(0.24, 0.15, o.w) * exp(-x * 0.085) * ph2) * 0.55;
            float3 glow = sunlit * lerp(1.0, 0.72 + 0.28 * (1.0 - deep), saturate(0.7 - cs)) + rlAmb.rgb * (0.1 + lerp(0.62, 0.5, o.w) * exp(-above * lerp(1.5, 0.6, o.w))) * (0.45 + 0.55 * deep) + rlHaze.rgb * 0.1 * (1.0 - h) * (1.0 - 0.7 * o.w) + night * float3(0.05, 0.043, 0.036) * (1.0 - h) * 0.9;
            glow *= 1.0 - (1.0 - o.w) * 0.42 * saturate(above * 1.4) * (1.0 - smoothstep(0.0, 0.75, p.y - o.y)); // (flat grey under the thick parts, lighter towards the rim)
            glow *= 1.0 + lerp(0.5, 1.0, o.w) * (1.0 - smoothstep(0.1, 0.6, p.y - o.y)) * clamp(rag * 2.6 - lumpy * 0.9, -0.5, 0.6); // (light comes up into the hollows; the shreds that hang down are darker)
            glow = lerp(glow, rlHaze.rgb, 1.0 - exp(-max(0.0, s - 3.0) * (lerp(0.036, 0.026, o.w) + 0.05 * smoothstep(0.5, 1.0, rlSky0.x + rlHaze.w))));
            light += through * a * glow; offs += through * a * s; seen += through * a; through *= 1.0 - a;
        }
    }
    off = seen > 0.01 ? offs / seen : min(far, 1.6 / dir.y);
    // the rain between here and the cloud: grey curtains under it, hanging a little to leeward
    float r1 = min(t0, 26.0), wet = 0.0, step_ = r1 / 16.0;
    RL_LOOP for (int m = 0; m < 16; m++) { float s = (float(m) + jit) * step_; float3 p = dir * s; float4 c = rlCell(p.xz + rlWind.xy * (RL_BASE - p.y) * 0.5); if (c.y < 0.01) continue; float str = 0.25 + 1.5 * rlN(float3(p.x * 2.6, p.y * 0.3, p.z * 2.6)) * rlN(float3(p.x * 0.9 + 5.0, 2.0, p.z * 0.9)) * 2.0; wet += c.y * str * step_ * smoothstep(0.0, 5.0, s); } // (right above you it hardly hides the cloud)
    float veil = 1.0 - exp(-wet * 0.75); float3 grey = lerp(rlAmb.rgb * 0.36, rlHaze.rgb, 0.26) * lerp(1.0, 0.82, veil); light = light * (1.0 - veil) + grey * veil; through *= 1.0 - veil;
    return float4(light, 1.0 - through);
}
// thin ice cloud, far above the rest, drawn out by the wind: how much of it there is along dir
float rlHigh(float3 dir) { float2 q = dir.xz * (9.0 / max(dir.y, 0.05)) + float2(rlField.x, rlField.y) * 1.6; float v = RL_TEX3(rlShapeMap, float3(q.x / 62.0, 4.0 + rlField.z * 0.3, q.y / 19.0)).x * 0.7 + RL_TEX3(rlShapeMap, float3(q.x / 17.0, 11.0, q.y / 5.5)).y * 0.3; return smoothstep(0.56, 1.0, v) * smoothstep(0.08, 0.5, dir.y) * 0.34; }
// the clear sky behind it
float3 rlClearSky(float3 dir, float open)
{ // (open: how much of it no cloud hides)
    float up = saturate(dir.y), cs = saturate(dot(dir, rlSunDir.xyz)); float3 c = lerp(rlHaze.rgb, rlZenith.rgb, 1.0 - exp(-up * 3.6)); if (open > 0.01) c = lerp(c, rlSunCol.rgb * 0.34 + rlAmb.rgb * 0.55, rlHigh(dir) * (1.0 - rlSky0.w));
    return c + rlSunCol.rgb * (pow(cs, 9.0) * 0.045 + pow(cs, 80.0) * 0.16 + smoothstep(0.99990, 0.99996, cs) * 26.0 * open * open * open * open) * (1.0 - rlSky0.w);
}
// lightning: the cloud round it lit from inside (put on after the rest, which takes a few frames to follow)
float3 rlFlash(float3 dir, float4 k) { if (rlBolt.w < 0.001) return float3(0.0, 0.0, 0.0); float c = saturate(dot(dir, normalize(float3(rlBolt.x, 2.2, rlBolt.y)))), n = rlBolt.z; return rlBolt.w * float3(0.85, 0.9, 1.12) * (k.rgb * k.rgb * 2.4 + 0.1 * k.a) * (3.2 * pow(c, 26.0 + n * 9.0) + 0.5 * pow(c, 3.0) / (1.0 + 0.2 * n)); }
// where a direction is on the round map, and back: the horizon round its edge, with most of the room
float2 rlToMap(float3 d) { float e = asin(saturate(d.y)) / 1.5708, r = 1.0 - pow(e, 0.6); float l = max(1e-5, length(d.xz)); return 0.5 + 0.5 * r * 0.985 * d.xz / l; }
float3 rlFromMap(float2 uv) { float2 q = (uv - 0.5) / (0.5 * 0.985); float r = min(1.0, length(q)), e = pow(1.0 - r, 1.0 / 0.6) * 1.5708; float2 w = q / max(1e-5, length(q)); return float3(w.x * cos(e), sin(e), w.y * cos(e)); }
