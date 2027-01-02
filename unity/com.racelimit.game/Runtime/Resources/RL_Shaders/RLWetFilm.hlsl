// Water on the road, drawn over it: darker where it's damp, a mirror of the sky where it stands in puddles, rings where drops
// land. Valid as HLSL and, with names swapped, GLSL (scripts/unity/pbr/preview-page.js).
float rlV(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return RL_TEX(rlNoiseMap, (i + f + 0.5) / 256.0).x; }
// rings from drops: one drop in each square of a grid, landing again and again
float2 rlRings(float2 p, float time, float rain)
{
    float2 sum = float2(0.0, 0.0);
    for (int k = 0; k < 2; k++)
    {
        float2 q = p * (k == 0 ? 5.0 : 7.7) + float(k) * 13.7, i = floor(q), f = frac(q); float h = rlH(i), t = frac(time * (1.1 + 0.5 * h) + h * 7.0); if (rlH(i + floor(time * (1.1 + 0.5 * h) + h * 7.0)) > rain * 1.3) continue;
        float2 c = f - 0.3 - 0.4 * float2(rlH(i + 3.1), rlH(i + 8.3)); float d = length(c); float w = sin((d - t * 0.5) * 42.0) * smoothstep(0.09, 0.0, abs(d - t * 0.5)) * (1.0 - t); sum += c / max(d, 0.01) * w;
    }
    return sum;
}
// where water stands: in the dips of the road, more of them and wider the more there is. low: 0 the road drains … 1 it lies in a hollow.
// RLWeatherSky.Pool is the same sum, for the car
float rlPool(float2 at, float water, float low)
{
    float n = rlV(at * 0.085) * 0.5 + rlV(at * 0.31 + 7.0) * 0.36 + rlV(at * 1.3 + 3.0) * 0.14, edge = 0.97 - 0.42 * water - 0.2 * low; return smoothstep(edge, edge + 0.11, n) * smoothstep(0.12, 0.45, water);
}
// at3: where (m), up: the way the road faces there, water: 0 dry … 1, eye: from the road to the eye, dist: how far off. Light in rgb, how much it hides in a
float4 rlFilm(float3 at3, float3 up, float water, float rain, float low, float3 eye, float dist, float time)
{
    float2 at = at3.xz; float n = rlV(at * 0.27) * 0.56 + rlV(at * 1.1 + 7.0) * 0.32 + rlV(at * 3.7) * 0.12, damp = saturate(water * 6.0 - 0.3 + n * 0.5), pool = rlPool(at, water, low);
    float near_ = saturate(1.0 - dist / 38.0), fine = saturate(1.0 - dist / 90.0); float2 r = near_ > 0.0 && rain > 0.02 ? rlRings(at, time, rain) * near_ * near_ * (0.035 + 0.25 * pool) : float2(0.0, 0.0);
    // (rain and wind stir the pools; the road's own grain shows through the thinner film)
    float2 stir = (float2(rlV(at * 3.1 + time * 0.9), rlV(at * 3.1 + 19.0 - time * 0.8)) - 0.5) * (0.012 + 0.05 * rain) * fine * pool, grit = (float2(rlV(at * 47.0), rlV(at * 47.0 + 31.0)) - 0.5) * 0.07 * (1.0 - pool) * saturate(1.0 - dist / 13.0);
    float3 N = normalize(up + float3(r.x + grit.x + stir.x, 0.0, r.y + grit.y + stir.y)), R = reflect(-eye, N); float lift = dot(R, up); R = normalize(R + up * (max(lift + (rlV(at * float2(0.7, 0.7) + 11.0) - 0.45) * 0.03 * saturate(dist / 30.0) * (1.0 - 0.6 * pool), 0.006) - lift)); // (the road isn't perfectly flat: far off, what it mirrors wavers)
    float c = saturate(dot(eye, N)), F = 0.02 + 0.98 * pow(1.0 - c, 5.0); F *= lerp(0.5 + 0.28 * saturate(water * 1.6), 1.0, pool) * damp;
    float lost; float4 seen = rlMirror(at3 + up * 0.03, R, up, 0.35 + 0.3 * rlH(floor(at * 40.0)), 1.0 - 0.85 * pool, lost);
    float3 soft = normalize(R + float3(0.0, (1.0 - pool) * 0.13, 0.0)), sky = min(rlWholeSky(float3(soft.x, max(soft.y, 0.004), soft.z)), float3(3.0, 3.0, 3.0)) * lerp(lerp(lerp(0.5, 0.3, pool), 1.0, smoothstep(0.015, 0.3, R.y)), 1.0, lost); // (down near the horizon it's trees and walls it mirrors, not sky, unless it's been seen to be)
    float open = 1.0 - rlClouds2(normalize(rlSunDir.xyz)).a, g = saturate(dot(R, rlSunDir.xyz)); sky += rlSunCol.rgb * open * (pow(g, 60.0) * 0.5 * (1.0 - pool) + pow(g, 900.0) * 9.0 * pool);
    sky = lerp(sky, seen.rgb, seen.a);
    float dark = damp * (0.4 + 0.22 * saturate(water * 2.0) + 0.16 * pool); return float4(sky * F, 1.0 - (1.0 - dark) * (1.0 - F)); // (wet stone is about half as bright as dry)
}
