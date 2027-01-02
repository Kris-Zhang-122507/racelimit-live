// What RLStorm.hlsl needs to run in Unity, and the finished sky out of its two maps (RLWeatherSky.cs keeps them going).
#include "UnityCG.cginc"
#define RL_LOOP [loop]
#define RL_TEX(s, uv) tex2Dlod(s, float4(uv, 0, 0))
#define RL_TEX3(s, uvw) tex3Dlod(s, float4(uvw, 0))
sampler2D rlNoiseMap; sampler3D rlShapeMap, rlDetailMap; float4 rlField, rlCellA[4], rlCellB[4], rlSky0, rlSunDir, rlSunCol, rlAmb, rlHaze, rlZenith, rlWind, rlBolt;
#include "RLStorm.hlsl"
#include "RLCloudView.hlsl"
sampler2D rlMapA, rlMapB; float4 rlShift; float rlMix; // (rlShift: how far the clouds and the camera have moved since each map was made, km)
// the cloud along d now: both maps, each moved on to where its clouds have drifted to
float4 rlClouds2(float3 d)
{
    float up = max(d.y, 0.02); float3 p = d * (RL_BASE / up);
    float3 a = normalize(p + float3(rlShift.x, 0, rlShift.y)), b = normalize(p + float3(rlShift.z, 0, rlShift.w));
    return lerp(RL_TEX(rlMapA, rlToMap(a)), RL_TEX(rlMapB, rlToMap(b)), rlMix);
}
float3 rlWithClouds(float3 d, float4 k) { k.rgb += rlFlash(d, k); float3 c = rlClearSky(d, 1 - k.a) * (1 - k.a) + k.rgb; c = lerp(c, rlHaze.rgb, saturate(rlHaze.w * 1.6) * 0.9 * exp(-d.y * 7.0)); return lerp(rlHaze.rgb, c, 1 - exp(-d.y * 26)); } // (rlHaze.w: rain round you hides the sky low down as well)
float3 rlWholeSky(float3 d) { d.y = max(d.y, 0.0); return rlWithClouds(d, rlClouds2(d)); }
// the same with the clouds as the main camera sees them, where it's looking (RL_CloudView.shader): sharp
sampler2D rlViewMap; float4 rlViewX, rlViewY, rlViewZ; // (the camera's right, up and forward; w: how wide and how high it sees, and whether there is such a picture)
float3 rlSkySeen(float3 d)
{
    float2 uv = rlInView(d, rlViewX, rlViewY, rlViewZ), e = min(uv, 1 - uv); d.y = max(d.y, 0.0); float4 k;
    if (rlViewZ.w > 0.5 && min(e.x, e.y) > 0.0) { k = max(0, RL_TEX(rlViewMap, uv)); k.a = min(k.a, 1); } else k = rlClouds2(d);
    return rlWithClouds(d, k);
}
