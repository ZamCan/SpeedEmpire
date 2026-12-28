Shader "SpeedEmpire/Coastal sky" {
 Properties {
  _Horizon("Horizon",Color)=(.78,.79,.75,1)
  _Zenith("Zenith",Color)=(.29,.55,.75,1)
  _SunTint("Sun colour",Color)=(1,.78,.54,1)
  _SunDir("Sun direction",Vector)=(.70,.29,-.65,0)
 }
 SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   half4 _Horizon,_Zenith,_SunTint;float4 _SunDir;
   struct V {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
   V vert(appdata_base i){V o;o.pos=UnityObjectToClipPos(i.vertex);o.dir=i.vertex.xyz;return o;}
   fixed4 frag(V i):SV_Target {
    float3 d=normalize(i.dir);float t=saturate(d.y);float a=saturate(dot(d,normalize(_SunDir.xyz)));
    half3 sky=lerp(_Horizon.rgb,_Zenith.rgb,pow(t,.50));
    sky+=_SunTint.rgb*(.24*pow(a,16)+.71*smoothstep(.9993,.99983,a));return half4(sky,1);
   }
   ENDCG
  }
 }
}
