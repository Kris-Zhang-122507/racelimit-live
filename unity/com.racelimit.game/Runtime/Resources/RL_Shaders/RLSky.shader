// The circuit's photographed sky with a layer of moving cloud in front (RLSky.cs; Settings → Graphics → Ultra). The photo is laid
// out as in Unity's own Skybox/Panoramic (the whole sphere, latitude and longitude), which the other settings use.
Shader "RaceLimit/Sky"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Sky", 2D) = "grey" {}
        _Exposure ("Brightness", Float) = 1
        _Rotation ("Turned by", Range(0, 360)) = 0
        _SunDir ("Towards the sun", Vector) = (0, 1, 0, 0)
        _SunLight ("Sun's light", Vector) = (1, 1, 1, 0)
        _SkyLight ("Sky's light", Vector) = (0.4, 0.45, 0.5, 0)
        _Cover ("Moving cloud", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "RLClouds.hlsl"
            sampler2D _MainTex; float _Exposure, _Rotation, _Cover; float4 _SunDir, _SunLight, _SkyLight;
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir); float turn = _Rotation / 360.0;
                float2 uv = float2(0.5 - atan2(d.z, d.x) / (2.0 * UNITY_PI) + turn, 1.0 - acos(clamp(d.y, -1.0, 1.0)) / UNITY_PI);
                float3 c = tex2Dlod(_MainTex, float4(frac(uv.x), uv.y, 0, 0)).rgb * _Exposure;
                float4 k = rlClouds(d, normalize(_SunDir.xyz), _SunLight.rgb, _SkyLight.rgb, _Cover, _Time.y);
                return float4(c * (1.0 - k.a) + k.rgb, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
