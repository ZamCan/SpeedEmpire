Shader "SpeedEmpire/Road"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Asphalt", 2D) = "white" {}
        _TextureScale ("Texture tiles per meter", Float) = 0.33
        _Glossiness ("Smoothness", Range(0,1)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        float _TextureScale;
        half _Glossiness;
        struct Input
        {
            float3 worldPos;
        };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 asphalt = tex2D(_MainTex, IN.worldPos.xz * _TextureScale) * _Color;
            o.Albedo = asphalt.rgb;
            o.Smoothness = _Glossiness;
            o.Alpha = asphalt.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
