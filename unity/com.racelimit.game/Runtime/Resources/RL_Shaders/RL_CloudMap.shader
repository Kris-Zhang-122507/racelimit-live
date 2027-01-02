// Fills a piece of the round map of the sky with cloud and rain (RLStorm.hlsl). RLWeatherSky.cs draws a few small squares of it
// each frame, so real three-dimensional cloud costs next to nothing at any setting.
Shader "RaceLimit/Cloud map"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "RLStormUnity.hlsl"
            float rlTurn;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float2 q = (i.uv - 0.5) * 2; if (dot(q, q) > 1.02) return float4(0, 0, 0, 0);
                float off; return rlStorm(rlFromMap(i.uv), frac(rlH(i.uv * 2311.0) + rlTurn), off);
            }
            ENDCG
        }
    }
    Fallback Off
}
