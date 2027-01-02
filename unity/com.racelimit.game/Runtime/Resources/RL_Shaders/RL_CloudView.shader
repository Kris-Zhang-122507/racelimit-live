// The clouds as the camera sees them (RLWeatherSky.cs). The first pass works them out (RLStorm.hlsl) for one in every few points of the
// picture, other ones each frame; the second puts those in with what was found before, moved to where the camera and the wind have
// taken it. So after a few frames every point has its own, several times over, at a fraction of what it would cost at once.
Shader "RaceLimit/Cloud view"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #pragma target 3.0
        #define RL_VIEW
        #include "RLStormUnity.hlsl"
        struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct two { float4 c : SV_Target0; float4 d : SV_Target1; };
            two frag(v2f i) { two o; float off; o.c = rlSome(i.uv, off); o.d = off; return o; }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target { return rlAll(i.uv); }
            ENDCG
        }
    }
    Fallback Off
}
