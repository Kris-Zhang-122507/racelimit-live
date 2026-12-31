// Rubber left on the road by a sliding slick tyre (RLSkids): it darkens whatever is under it, so it is right by day, by
// night and in the shade without any light of its own. u across the mark, v along it in metres, colour.a how strong.
// A slick has no tread: the mark is one smooth band, a touch darker at its edges, grainy because it sits on the stones' tops.
Shader "RaceLimit/Skid"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-60" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend Zero SrcColor  ZWrite Off  Cull Off  Lighting Off  Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float far : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; o.far = saturate(1.25 - o.pos.w / 320); return o; }
            float hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float grain(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
            half4 frag(v2f i) : SV_Target
            {
                float u = abs(i.uv.x * 2 - 1), band = (1 - smoothstep(0.86, 1, u)) * (0.8 + 0.2 * smoothstep(0.5, 0.85, u));
                float g = grain(float2(i.uv.x * 26, i.uv.y * 72)); float slow = 0.94 + 0.06 * sin(i.uv.x * 23 + 1);
                float a = i.color.a * band * slow * (0.62 + 0.76 * g) * i.far;
                half k = 1 - 0.72 * saturate(a); return half4(k, k, k, 1);
            }
            ENDCG
        }
    }
}
