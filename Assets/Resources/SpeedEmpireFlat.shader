Shader "SpeedEmpire/Flat"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 vertex : SV_POSITION; UNITY_FOG_COORDS(0) fixed shade : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                UNITY_TRANSFER_FOG(o, o.vertex);
                float3 normal = UnityObjectToWorldNormal(v.normal);
                o.shade = 0.65 + 0.35 * saturate(dot(normal, normalize(float3(0.35, 1, -0.4))));
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 color = fixed4(_Color.rgb * i.shade, _Color.a);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
