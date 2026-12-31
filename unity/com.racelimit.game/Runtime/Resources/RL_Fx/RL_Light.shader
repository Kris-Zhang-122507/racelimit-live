// The light effects (RLLights): added on top of the picture, no light of their own. One quad each, by kind (uv2.x):
//   0  the glow round a lamp: a small bright heart and a wide soft halo, turned to the camera, growing a little far away
//   1  star spikes, as a television camera's lens gives a lamp: six fine rays
//   2  a beam: the lit air under a floodlight, a faint cone along the way it points (NORMAL)
//   3  a soft disc, 4 a ring, 5 a wide glare, 6 the sun's spikes: the ghosts of the sun in the lens, already placed by RLLights
// _Tv: 1 seen through a camera, 0 through the driver's eyes (no spikes, softer glow, fainter beams).
Shader "RaceLimit/Light"
{
    Properties { _Tv ("TV", Float) = 1  _Up ("Strength", Float) = 1  [Enum(UnityEngine.Rendering.CompareFunction)] _ZT ("Depth", Float) = 4 }
    SubShader
    {
        Tags { "Queue" = "Transparent+60" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One  ZWrite Off  ZTest [_ZT]  Cull Off  Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Tv, _Up;
            struct appdata { float4 vertex : POSITION; float3 aim : NORMAL; float2 uv : TEXCOORD0; float2 kind : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float kind : TEXCOORD1; float3 col : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o; o.uv = v.uv; o.kind = v.kind.x; float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz; float k = _Up;
                if (v.kind.x < 2.5)
                {
                    float3 to = _WorldSpaceCameraPos - p, aim = normalize(v.aim); float d = max(length(to), 0.01), size = v.kind.y; to /= d; float seen = smoothstep(-0.08, 0.5, dot(aim, to));
                    if (v.kind.x < 1.5)
                    {
                        float r = v.kind.x < 0.5 ? size * (1.0 + d * 0.013) : size * (1.8 + d * 0.036) * _Tv;
                        k *= seen * (v.kind.x < 0.5 ? lerp(0.9, 1, _Tv) / (1 + d / 420) : 0.85 * _Tv / (1 + d / 330));
                        float3 right = normalize(cross(float3(0, 1, 0), to) + float3(1e-5, 0, 0)), up = cross(to, right); p += to * min(1.2, d * 0.3) + (right * v.uv.x + up * v.uv.y) * r;
                    }
                    else
                    {
                        float3 side = normalize(cross(aim, to) + float3(1e-5, 0, 0)); float t = v.uv.y; k *= lerp(0.5, 1, _Tv) * saturate((d - 9) / 26) * (1 - pow(abs(dot(aim, to)), 6)) / (1 + d / 500);
                        p += aim * (19 * size * t) + side * (v.uv.x * lerp(1.3, 9.0, t) * size);
                    }
                }
                o.col = v.color.rgb * k; o.pos = mul(UNITY_MATRIX_VP, float4(p, 1)); return o;
            }
            float ray(float2 p, float2 ax, float len) { float a = abs(dot(p, ax)) / len, s = abs(dot(p, float2(-ax.y, ax.x))); return exp(-s * 105 * (0.55 + a)) * pow(saturate(1 - a), 2.6); }
            half4 frag(v2f i) : SV_Target
            {
                float g = 0, l = length(i.uv), q = saturate(1 - l);
                if (i.kind < 0.5) g = q * q * q * 0.34 + pow(q, 11) * 1.25;
                else if (i.kind < 1.5 || i.kind > 5.5) g = ray(i.uv, float2(0, 1), 1) + ray(i.uv, float2(0.866, 0.5), 0.74) + ray(i.uv, float2(0.866, -0.5), 0.74);
                else if (i.kind < 2.5) { float x = i.uv.x, t = i.uv.y; g = (exp(-x * x * 5) - 0.0067) * pow(saturate(1 - t), 2.1) * smoothstep(0, 0.06, t) * 0.085; }
                else if (i.kind < 3.5) g = smoothstep(1, 0.86, l) * (0.55 + 0.45 * l);
                else if (i.kind < 4.5) g = smoothstep(1, 0.93, l) * smoothstep(0.78, 0.93, l);
                else g = q * q * 0.5 + pow(q, 5) * 0.8;
                return half4(i.col * g, 0);
            }
            ENDCG
        }
    }
}
