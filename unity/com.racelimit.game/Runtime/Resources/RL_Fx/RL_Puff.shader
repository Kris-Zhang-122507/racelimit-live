// Smoke, dust, sparks and broken bits (RLPuffs, RLFx), all in one mesh. uv.z says what a piece is: 0 a soft cloud (its picture in
// uv.xy; uv.w fades it where it meets the ground), 1 a spark (added to the picture), 2 a solid bit. Lit by vertex colour.
Shader "RaceLimit/Puff"
{
    Properties { _MainTex ("Puffs", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha  ZWrite Off  Cull Off  Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            half4 frag(v2f i) : SV_Target
            {
                float cloud = tex2D(_MainTex, i.uv.xy).r * smoothstep(0, 1, saturate(i.uv.w)) * i.color.a;
                float2 d = abs(i.uv.xy); float across = saturate(1 - d.x), streak = across * across * (1 - d.y * d.y) * i.color.a;
                if (i.uv.z < 0.5) return half4(i.color.rgb * cloud, cloud);
                if (i.uv.z < 1.5) return half4(i.color.rgb * streak, 0);
                return half4(i.color.rgb * i.color.a, i.color.a);
            }
            ENDCG
        }
    }
}
