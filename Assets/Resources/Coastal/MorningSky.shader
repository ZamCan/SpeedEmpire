Shader "SpeedEmpire/Indian Ocean dawn" {
 SubShader{Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off Pass{CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 V vert(appdata_base v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
 fixed4 frag(V i):SV_Target{float3 d=normalize(i.dir);float t=saturate(d.y);float3 sun=normalize(float3(.70,.29,-.65));float a=saturate(dot(d,sun));
 half3 sky=lerp(half3(.78,.79,.75),half3(.29,.55,.75),pow(t,.50));
 sky+=half3(.32,.16,.045)*pow(a,15)+half3(.68,.52,.30)*smoothstep(.9994,.99985,a);
 return half4(sky,1);}
 ENDCG }}
}
