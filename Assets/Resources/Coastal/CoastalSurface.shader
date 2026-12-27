Shader "SpeedEmpire/Coastal Surface"
{
 Properties {
  _Color ("Base colour",Color) = (1,1,1,1)
  _MainTex ("Surface colour",2D) = "white" {}
  _Metallic ("Metallic",Range(0,1)) = 0
  _Glossiness ("Smoothness",Range(0,1)) = .35
  _EmissionColor ("Lens illumination",Color) = (0,0,0,1)
  _Grain ("Surface breakup",Range(0,1)) = 0
 }
 SubShader {
  Tags {"RenderType"="Opaque"} LOD 200
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.0
  #pragma multi_compile_instancing
  sampler2D _MainTex; fixed4 _Color, _EmissionColor; half _Metallic, _Glossiness, _Grain;
  struct Input { float3 worldPos; float3 worldNormal; };
  void surf(Input i, inout SurfaceOutputStandard o) {
   half3 n=normalize(i.worldNormal);
   float2 uv=abs(n.y)>.6 ? i.worldPos.xz : (abs(n.x)>.6 ? i.worldPos.zy : i.worldPos.xy);
   half3 grain=tex2D(_MainTex,uv*.34).rgb;
   o.Albedo=_Color.rgb*lerp(half3(1,1,1),grain*1.55,_Grain);
   o.Metallic=_Metallic; o.Smoothness=_Glossiness; o.Occlusion=1; o.Alpha=1;
   half3 eye=normalize(_WorldSpaceCameraPos-i.worldPos);
   half h=reflect(-eye,n).y;
   half3 sky=lerp(half3(.07,.095,.11),half3(.72,.77,.78),smoothstep(-.08,.13,h));
   sky=lerp(sky,half3(.19,.35,.45),smoothstep(.15,.85,h));
   half rim=pow(1-saturate(dot(n,eye)),3);
   o.Emission=_EmissionColor.rgb+sky*(_Glossiness*_Glossiness)*(.10+rim*.44)*lerp(half3(1,1,1),_Color.rgb,.35);
  }
  ENDCG
 }
 FallBack "Diffuse"
}
