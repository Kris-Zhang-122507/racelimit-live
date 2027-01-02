// The lit face of the marshals' light panels (RLPanels.cs). uv: over the face, uv2.x: what it shows (PanelPlan.Show).
Shader "RaceLimit/Light panel"
{
    Properties { _Bright ("Brightness", Float) = 2 _Flash ("Flashes", Float) = 1 }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "RLPanelFace.hlsl"
            float _Bright, _Flash;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 show : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float show : TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.show = v.show.x; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            float4 frag(v2f i) : SV_Target { float2 w = fwidth(i.uv); float4 c = float4(rlPanelFace(i.uv, (int)(i.show + 0.5), _Time.y, max(w.x, w.y), _Flash) * _Bright, 1); UNITY_APPLY_FOG(i.fogCoord, c); return c; }
            ENDCG
        }
    }
    Fallback Off
}
