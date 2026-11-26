Shader "Wanxi/DeskWatch" {
 Properties {_MainTex("Source desk",2D)="white"{} _Watch("Team watch",2D)="white"{} _Owners("Owners",2D)="black"{} _Progress("Flight",Range(0,1))=0 _Background("Background",Float)=0}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct a{float4 vertex:POSITION;float2 uv:TEXCOORD0;float2 target:TEXCOORD1;fixed4 color:COLOR;};struct v{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float2 target:TEXCOORD1;fixed4 color:COLOR;};
 sampler2D _MainTex,_Watch,_Owners;float _Progress,_Background;
 v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.target=i.target;o.color=i.color;return o;}
 float side(float2 a,float2 b,float2 p){return (b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);}
 float watchMask(float2 uv){float2 p=float2(uv.x*1840,(1-uv.y)*1035);return step(0,side(float2(1225,535),float2(1319,567),p))*step(0,side(float2(1319,567),float2(1142,1035),p))*step(0,side(float2(1142,1035),float2(1042,1035),p))*step(0,side(float2(1042,1035),float2(1225,535),p));}
 fixed4 frag(v i):SV_Target {
  fixed4 original=tex2D(_MainTex,i.uv);float ownsWatch=watchMask(i.uv);
  if(_Background>.5){if(_Progress>0&&ownsWatch>.5)original.rgb=fixed3(.988235,.913725,.886275);original.rgb*=1-.12*_Progress;return original*i.color;}
  float2 sourceDelta=float2(i.uv.x*1840,(1-i.uv.y)*1035)-float2(1184,777);
  float2 digitLocal=float2(.93969*sourceDelta.x-.34202*sourceDelta.y,.34202*sourceDelta.x+.93969*sourceDelta.y);
  if(abs(digitLocal.x)<34&&abs(digitLocal.y)<12)original.rgb=fixed3(.415686,.286275,.376471);
  float inside=step(0,i.uv.x)*step(i.uv.x,1)*step(0,i.uv.y)*step(i.uv.y,1);original.a=inside*ownsWatch;
  fixed4 watch=tex2D(_Watch,i.target);float2 px=float2(i.target.x*1840,(1-i.target.y)*1035);
  if(px.x>850&&px.x<980&&px.y>397&&px.y<449)watch.rgb=fixed3(.415686,.286275,.376471);
  float t=smoothstep(.015,.26,_Progress);float alpha=lerp(original.a,watch.a,t);
  float3 rgb=lerp(original.rgb*original.a,watch.rgb*watch.a,t)/max(.0001,alpha);
  return fixed4(rgb,alpha)*i.color;
 }
 ENDCG}
 }
}
