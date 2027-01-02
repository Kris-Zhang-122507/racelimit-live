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
            sampler2D _CameraOpaqueTexture, _CameraDepthTexture; float4 rlSeeFrom; // (the main camera's way; w: how many steps. The mirrors have no such picture)
            #define RL_CLIP(p) mul(UNITY_MATRIX_VP, float4(p, 1))
            #define RL_DEPTH(uv) LinearEyeDepth(tex2Dlod(_CameraDepthTexture, float4(uv, 0, 0)).x)
            #define RL_SCENE(uv) tex2Dlod(_CameraOpaqueTexture, float4(uv, 0, 0)).rgb
            #define RL_OWN static
            #include "RLMirror.hlsl"
            #include "RLWetFilm.hlsl"
            sampler2D rlWetMap; float rlRain, rlClock;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 at : TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.at = mul(unity_ObjectToWorld, v.vertex).xyz; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            float4 frag(v2f i) : SV_Target
            {
                float4 w = tex2Dlod(rlWetMap, float4(i.uv.x, 0.5, 0, 0)); float water = lerp(w.g, w.r, smoothstep(0.9, 2.6, abs(i.uv.y))); if (water < 0.012) discard;
                // (which way up the picture is depends on the graphics card: where this very point lies in it tells)
                float4 c0 = RL_CLIP(i.at); float y = 0.5 + 0.5 * c0.y / c0.w, here = i.pos.y / _ScreenParams.y; float3 ahead = -UNITY_MATRIX_V[2].xyz;
                rlSee = float4(dot(ahead, rlSeeFrom.xyz) > 0.9 ? rlSeeFrom.w : 0, abs(y - here) <= abs(1 - y - here) ? 1 : -1, 1 / _ScreenParams.xy);
                float3 e = _WorldSpaceCameraPos - i.at; float d = length(e); float3 up = normalize(cross(ddy(i.at), ddx(i.at))); if (up.y < 0) up = -up; float4 c = rlFilm(i.at, up, water, w.b, w.a, e / d, d, rlClock);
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
