// The stars (RLSky.Stars): sharp points on the sky, each a pixel or three across whatever the screen, drawn once the sky is
// there and hidden by anything in front of it. NORMAL is the direction, colour.a how bright.
Shader "RaceLimit/Stars"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-90" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One  ZWrite Off  Cull Off  Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 dir : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 col : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + v.dir * _ProjectionParams.z * 0.97, 1)); float b = v.color.a;
                float px = lerp(1.15, 3.1, saturate(b / 1.6)) * max(1, _ScreenParams.y / 1080); o.pos.xy += v.uv * px * 2 / _ScreenParams.xy * o.pos.w; o.uv = v.uv; o.col = v.color.rgb * b * 1.6; return o;
            }
            half4 frag(v2f i) : SV_Target { float r = dot(i.uv, i.uv); return half4(i.col * saturate(exp(-r * 3.2) - 0.04), 0); }
            ENDCG
        }
    }
}
