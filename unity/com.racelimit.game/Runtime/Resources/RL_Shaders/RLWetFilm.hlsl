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
// at: where (m), water: 0 dry … 1, eye: from the road to the eye, dist: how far off. Light in rgb, how much it hides in a
float4 rlFilm(float2 at, float water, float rain, float3 eye, float dist, float time)
{
    float n = rlV(at * 0.27) * 0.56 + rlV(at * 1.1 + 7.0) * 0.32 + rlV(at * 3.7) * 0.12, damp = saturate(water * 5.0 - 0.35 + n * 0.5), pool = smoothstep(0.84 - 0.6 * water, 1.16 - 0.6 * water, n + 0.12 * water) * smoothstep(0.1, 0.4, water);
    float near_ = saturate(1.0 - dist / 38.0); float2 r = near_ > 0.0 && rain > 0.02 ? rlRings(at, time, rain) * near_ * (0.1 + 0.25 * pool) : float2(0.0, 0.0);
    float2 grit = (float2(rlV(at * 71.0), rlV(at * 71.0 + 31.0)) - 0.5) * 0.12 * (1.0 - pool) * near_; float3 N = normalize(float3(r.x + grit.x, 1.0, r.y + grit.y)), R = reflect(-eye, N); R.y = max(R.y, 0.004);
    float c = saturate(dot(eye, N)), F = 0.02 + 0.98 * pow(1.0 - c, 5.0); F *= lerp(0.62, 1.0, pool) * damp;
    float3 soft = normalize(R + float3(0.0, (1.0 - pool) * 0.16, 0.0)), sky = rlWholeSky(soft) * lerp(lerp(0.5, 0.26, pool), 1.0, smoothstep(0.015, 0.3, R.y)); // (down near the horizon it's trees and walls it mirrors, not sky)
    float open = 1.0 - rlClouds2(normalize(rlSunDir.xyz)).a, g = saturate(dot(R, rlSunDir.xyz)); sky = min(sky, 3.0) + rlSunCol.rgb * open * (pow(g, 60.0) * 0.5 * (1.0 - pool) + pow(g, 900.0) * 9.0 * pool);
    float dark = damp * (0.34 + 0.14 * pool); return float4(sky * F, 1.0 - (1.0 - dark) * (1.0 - F));
}
