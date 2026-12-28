Shader "SpeedEmpire/HarborSkyline"
{
    Properties
    {
        _MainTex ("Waterfront skyline", 2D) = "white" {}
        _EdgeColor ("Distant haze", Color) = (0.12, 0.18, 0.29, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _EdgeColor;
            struct SkyVertex { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            SkyVertex vert(appdata_base vertex)
            {
                SkyVertex output;
                output.position = UnityObjectToClipPos(vertex.vertex);
                output.uv = vertex.texcoord.xy;
                return output;
            }

            fixed4 frag(SkyVertex input) : SV_Target
            {
                float2 edge = min(input.uv, 1.0 - input.uv);
                half visibility = smoothstep(0.0, 0.16, edge.x) * smoothstep(0.0, 0.18, edge.y);
                fixed3 city = tex2D(_MainTex, input.uv).rgb;
                return fixed4(lerp(_EdgeColor.rgb, city, 0.86 * visibility), 1.0);
            }
            ENDCG
        }
    }
}
