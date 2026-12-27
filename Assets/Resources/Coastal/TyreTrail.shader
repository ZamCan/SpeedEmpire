Shader "SpeedEmpire/Vehicle traces" {
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct In { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   struct Out { float4 position:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   Out vert(In v) {Out o;o.position=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   fixed4 frag(Out i):SV_Target {fixed4 c=i.color;c.a*=saturate((.5-abs(i.uv.y-.5))*8);return c;}
   ENDCG
  }
 }
}
