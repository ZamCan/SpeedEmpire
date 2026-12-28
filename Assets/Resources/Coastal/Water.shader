Shader "SpeedEmpire/Ferry water" {
 Properties{_Color("Water",Color)=(.14,.42,.45,1)}
 SubShader{Tags{"RenderType"="Opaque"} Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION;float3 wp:TEXCOORD0;};
 V vert(appdata_base i){V o;o.pos=UnityObjectToClipPos(i.vertex);o.wp=mul(unity_ObjectToWorld,i.vertex).xyz;return o;}
 half4 frag(V i):SV_Target{float2 p=i.wp.xz;float t=_Time.y;
 half ripple=sin(p.x*.91+p.y*.48+t*1.32)*.032+sin(p.y*.73-p.x*.32+t*.81)*.045;
 half3 view=normalize(_WorldSpaceCameraPos-i.wp);
 half facing=saturate(1-view.y);half3 base=lerp(half3(.07,.28,.30),half3(.44,.59,.60),pow(facing,4));
 half bright=pow(saturate(dot(reflect(-normalize(float3(.45,.29,.71)),normalize(float3(ripple,1,-ripple*.55))),view)),84);
 return half4(base+ripple*.35+bright*half3(.84,.60,.32),1);}
 ENDCG
 }}}
