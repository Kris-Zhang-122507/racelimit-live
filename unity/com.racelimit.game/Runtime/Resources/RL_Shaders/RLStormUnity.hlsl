// What RLStorm.hlsl needs to run in Unity, and the finished sky out of its two maps (RLWeatherSky.cs keeps them going).
#include "UnityCG.cginc"
#define RL_LOOP [loop]
#define RL_TEX(s, uv) tex2Dlod(s, float4(uv, 0, 0))
sampler2D rlNoiseMap; float4 rlCellA[4], rlCellB[4], rlSky0, rlSunDir, rlSunCol, rlAmb, rlHaze, rlZenith, rlWind;
#include "RLStorm.hlsl"
sampler2D rlMapA, rlMapB; float4 rlShift; float rlMix; // (rlShift: how far the clouds and the camera have moved since each map was made, km)
// the cloud along d now: both maps, each moved on to where its clouds have drifted to
float4 rlClouds2(float3 d)
{
    float up = max(d.y, 0.02); float3 p = d * (RL_BASE / up);
    float3 a = normalize(p + float3(rlShift.x, 0, rlShift.y)), b = normalize(p + float3(rlShift.z, 0, rlShift.w));
    return lerp(RL_TEX(rlMapA, rlToMap(a)), RL_TEX(rlMapB, rlToMap(b)), rlMix);
}
float3 rlWholeSky(float3 d)
{
    d.y = max(d.y, 0.0); float4 k = rlClouds2(d); float3 c = rlClearSky(d, 1 - k.a) * (1 - k.a) + k.rgb; c = lerp(c, rlHaze.rgb, saturate(rlHaze.w * 1.6) * exp(-d.y * 3.0)); return lerp(rlHaze.rgb, c, 1 - exp(-d.y * 26)); // (rlHaze.w: rain round you hides the sky low down as well)
}
