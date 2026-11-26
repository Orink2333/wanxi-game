Shader "Wanxi/DeskBookExtract" {
 Properties { [PerRendererData] _MainTex("Original homepage",2D)="white"{} _Cutout("Notebook only alpha",2D)="black"{} _Atlas("Approved notebook",2D)="white"{} _Cover("Cover UV",Vector)=(0,0,1,1) _Rings("Rings UV",Vector)=(0,0,1,1) _RingHeight("Rings height",Float)=678 _Morph("One-surface artwork transition",Range(0,1))=0 }
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
 #include "UnityCG.cginc"
 #include "UnityUI.cginc"
 struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;float2 target:TEXCOORD1;fixed4 color:COLOR;};struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float2 target:TEXCOORD2;fixed4 color:COLOR;float4 local:TEXCOORD1;};
 sampler2D _MainTex,_Cutout,_Atlas;float4 _ClipRect,_Cover,_Rings;float _Morph,_RingHeight;
 v vert(a i){v o;o.local=i.vertex;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.target=i.target;o.color=i.color;return o;}
 float4 Part(float2 uv,float4 rect){float inside=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);float4 c=tex2D(_Atlas,rect.xy+saturate(uv)*rect.zw);c.a=smoothstep(.935,.975,c.a)*inside;c.rgb*=c.a;return c;}
 float4 Over(float4 under,float4 top){return top+under*(1-top.a);}
 fixed4 frag(v i):SV_Target {
  float4 source=tex2D(_MainTex,i.uv);source.a*=smoothstep(.08,.92,tex2D(_Cutout,i.uv).a)*step(0,i.uv.x)*step(i.uv.x,1)*step(0,i.uv.y)*step(i.uv.y,1);source.rgb*=source.a;
  float2 paperPoint=float2(lerp(-400,280,i.target.x),lerp(-373,373,i.target.y));
  float4 target=Part(float2((paperPoint.x+280)/560,paperPoint.y/(560/.75)+.5),_Cover);
  target=Over(target,Part(float2((paperPoint.x+250)/528,paperPoint.y/746+.5),_Cover));
  target=Over(target,Part(float2((paperPoint.x+338)/120,paperPoint.y/_RingHeight+.5),_Rings));
  float4 c=lerp(source,target,_Morph);c.rgb/=max(c.a,.0001);c*=i.color;
 #ifdef UNITY_UI_CLIP_RECT
 c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
 #endif
 return c;
 }
 ENDCG }
 }
}
