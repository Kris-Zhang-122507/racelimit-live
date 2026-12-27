// The glow round a bright lamp: a soft round spot added on top of the picture. Made by SignalLights, coloured by vertex.
Shader "RaceLimit/Glow"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One  ZWrite Off  Cull Off  Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv * 2 - 1; o.color = v.color; return o; }
            half4 frag(v2f i) : SV_Target { float d = saturate(1 - length(i.uv)); float g = d * d * d * 0.55 + pow(d, 9) * 0.9; return half4(i.color.rgb * g, 0); }
            ENDCG
        }
    }
}
