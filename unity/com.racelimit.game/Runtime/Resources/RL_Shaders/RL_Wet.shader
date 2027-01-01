// The water on the road (RLWetRoad.cs): laid over the road's own surface. uv: metres along the lap / its length, metres off the racing line.
Shader "RaceLimit/Wet road"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-70" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha  ZWrite Off  Lighting Off  Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "RLStormUnity.hlsl"
            #include "RLWetFilm.hlsl"
            sampler2D rlWetMap; float rlRain, rlClock;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 at : TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.at = mul(unity_ObjectToWorld, v.vertex).xyz; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 w = tex2Dlod(rlWetMap, float4(i.uv.x, 0.5, 0, 0)).rgb; float water = lerp(w.g, w.r, smoothstep(0.9, 2.6, abs(i.uv.y))); if (water < 0.012) discard;
                float3 e = _WorldSpaceCameraPos - i.at; float d = length(e); float4 c = rlFilm(i.at.xz, water, w.b, e / d, d, rlClock);
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                c *= saturate(i.fogCoord.x);
                #endif
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
