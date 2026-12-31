// Drifting cloud for the sky (Settings → Graphics → Ultra): a thin layer of real, three-dimensional cloud, walked through
// step by step along each line of sight ("raymarching"), each step lit by how much cloud lies between it and the sun.
// Written so that it's valid as both HLSL (Unity: RLSky.shader) and, with a few names swapped, GLSL (scripts/unity/pbr/preview-page.js).
float rlHash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float rlNoise(float3 x)
{
    float3 i = floor(x); float3 f = frac(x); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(rlHash(i), rlHash(i + float3(1.0, 0.0, 0.0)), f.x), lerp(rlHash(i + float3(0.0, 1.0, 0.0)), rlHash(i + float3(1.0, 1.0, 0.0)), f.x), f.y),
                lerp(lerp(rlHash(i + float3(0.0, 0.0, 1.0)), rlHash(i + float3(1.0, 0.0, 1.0)), f.x), lerp(rlHash(i + float3(0.0, 1.0, 1.0)), rlHash(i + float3(1.0, 1.0, 1.0)), f.x), f.y), f.z);
}
// how thick the cloud is at a place (km), h: 0 at the layer's foot, 1 at its top
float rlCloud(float3 p, float h, float cover)
{
    float n = rlNoise(p * 0.9) * 0.55 + rlNoise(p * 2.1 + 7.0) * 0.27 + rlNoise(p * 4.7 + 3.0) * 0.13 + rlNoise(p * 10.3) * 0.07;
    float shape = saturate(h * 5.0) * saturate((1.0 - h) * 1.6);
    return saturate((n - (1.0 - cover) * 0.78) * 4.5) * shape;
}
// the cloud along `dir`: its light in rgb, how much of the sky it hides in a
float4 rlClouds(float3 dir, float3 sunDir, float3 sunCol, float3 skyCol, float cover, float time)
{
    if (dir.y < 0.05 || cover < 0.01) return float4(0.0, 0.0, 0.0, 0.0);
    float through = 1.0; float3 light = float3(0.0, 0.0, 0.0); float jitter = rlHash(dir * 913.0); float toSun = pow(saturate(dot(dir, sunDir)), 6.0);
    for (int i = 0; i < 12; i++)
    {
        float h = (float(i) + jitter) / 12.0; float3 p = dir * ((1.5 + 0.55 * h) / dir.y) + float3(time * 0.012, 0.0, time * 0.005);
        float d = rlCloud(p, h, cover); if (d < 0.01) continue;
        float shade = rlCloud(p + sunDir * 0.16, saturate(h + 0.25), cover); float bright = exp(-2.6 * shade) * (0.75 + 1.1 * toSun);
        float a = 1.0 - exp(-d * 0.62); light += through * a * (sunCol * bright * 0.62 + skyCol * (0.55 + 0.45 * h)); through *= 1.0 - a;
        if (through < 0.03) break;
    }
    float away = saturate((dir.y - 0.05) * 7.0); return float4(light * away, (1.0 - through) * away);
}
