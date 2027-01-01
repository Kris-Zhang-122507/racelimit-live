// Falling rain: streaks in a box round the camera that wraps about, so there's always rain where you look. Each is as long as a drop
// moves while the shutter is open, against a car at speed they come nearly level. vertex: 0 to 1 in the box, uv: across and along, color.r: which
Shader "RaceLimit/Rain"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha  ZWrite Off  Cull Off  Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 rlDrop, rlDropV, rlDropC; // (where the rain has got to, how it falls seen from the camera (m/s), its light; rlDropC.a how much of it)
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float a : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; const float3 BOX = float3(18, 12, 18); float3 cam = _WorldSpaceCameraPos, p = (frac(v.vertex.xyz + (rlDrop.xyz - cam) / BOX) - 0.5) * BOX; // (from the camera)
                float speed = length(rlDropV.xyz), len = clamp(speed * 0.011, 0.07, 0.8); float3 along = rlDropV.xyz / max(speed, 0.1), side = cross(along, p); side /= max(length(side), 0.001); float d = length(p);
                p += along * (v.uv.y - 0.5) * len + side * (v.uv.x - 0.5) * (0.005 + d * 0.0014);
                o.pos = mul(UNITY_MATRIX_VP, float4(cam + p, 1)); o.uv = v.uv; o.a = saturate((rlDropC.a - v.color.r) * 12) * saturate((d - 0.7) / 1.2) * saturate((9 - d) / 3) * (0.2 + 0.26 * saturate(1 - speed / 90)); return o;
            }
            half4 frag(v2f i) : SV_Target { float x = 1 - abs(i.uv.x * 2 - 1), y = i.uv.y * (1 - i.uv.y) * 4; float a = i.a * x * y; return half4(rlDropC.rgb * a, a * 0.55); }
            ENDCG
        }
    }
    Fallback Off
}
