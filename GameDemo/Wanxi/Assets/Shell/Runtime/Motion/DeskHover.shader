Shader "Wanxi/DeskHover" {
 // Draws only the hovered desk object(s), cut from the team's own painting by the ownership map:
 // the object lifts a few pixels and grows slightly, a warm paper glow rings its silhouette,
 // and a faint shadow stays on its footprint. Everything else is transparent, so the layer sits
 // directly over the home painting and is invisible when nothing is hovered.
 Properties {
  _MainTex("Team desk",2D)="white"{}
  _Owners("Object ownership",2D)="black"{}
  _IdA("Object A",Float)=0 _AmountA("Amount A",Range(0,1))=0 _CenterA("Centre A (uv)",Vector)=(.5,.5,0,0)
  _IdB("Object B",Float)=0 _AmountB("Amount B",Range(0,1))=0 _CenterB("Centre B (uv)",Vector)=(.5,.5,0,0)
  _Lift("Lift (uv)",Vector)=(0,.0045,0,0)
  _Grow("Grow",Float)=.028
  _Motion("Motion on",Float)=1
  _GlowOnly("External artwork lift",Float)=0
  _Glow("Glow colour",Color)=(1,.93,.84,1)
  _GlowStrength("Glow strength",Float)=.55
  _Reach("Glow reach (texels)",Float)=9
  _Shadow("Footprint shadow",Color)=(.36,.22,.2,.16)
 }
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct appdata_hover{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct v2f_hover{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 sampler2D _MainTex,_Owners;float4 _Owners_TexelSize;
 float _IdA,_AmountA,_IdB,_AmountB,_Grow,_Motion,_GlowOnly,_GlowStrength,_Reach;float4 _CenterA,_CenterB,_Lift;fixed4 _Glow,_Shadow;
 v2f_hover vert(appdata_hover i){v2f_hover o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
 float Owner(float2 uv){
  float inside=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
  return inside>.5?floor(tex2Dlod(_Owners,float4(uv,0,0)).a*255+.5):0;
 }
 float Is(float2 uv,float id){return abs(Owner(uv)-id)<.5?1:0;}
 // One hovered object: returns premultiplied-style rgb + coverage in a.
 float4 Layer(float2 uv,float id,float amount,float2 centre,out float solid){
  solid=0;
  if(id<.5||amount<=.001)return float4(0,0,0,0);
  float m=amount*_Motion;
  float scale=1+_Grow*m;
  float2 q=centre+(uv-centre-_Lift.xy*m)/scale;
  if(Is(q,id)>.5){
   if(_GlowOnly>.5)return float4(0,0,0,0);
   solid=1;
   fixed4 c=tex2Dlod(_MainTex,float4(q,0,0));
   c.rgb=lerp(c.rgb,c.rgb*1.035+.012,amount);
   return float4(c.rgb,1);
  }
  // Paper glow: how much of the silhouette lies within reach of this pixel (two rings, 16 taps).
  float2 t=_Owners_TexelSize.xy*_Reach;
  float hits=0;
  [unroll]for(int k=0;k<8;k++){
   float ang=k*.785398;float2 d=float2(cos(ang),sin(ang));
   hits+=Is(q+d*t,id);
   hits+=Is(q+d*t*.45,id)*1.4;
  }
  float glow=saturate(hits/12)*_GlowStrength*amount;
  // Footprint shadow where the lifted object no longer covers its original place.
  float shadow=Is(uv,id)*_Shadow.a*m*(1-_GlowOnly);
  float alpha=max(glow,shadow);
  if(alpha<=.0001)return float4(0,0,0,0);
  float3 rgb=lerp(_Shadow.rgb,_Glow.rgb,glow/(glow+shadow+1e-4));
  return float4(rgb,alpha);
 }
 fixed4 frag(v2f_hover i):SV_Target {
  float solidA,solidB;
  float4 layerA=Layer(i.uv,_IdA,_AmountA,_CenterA.xy,solidA);
  float4 layerB=Layer(i.uv,_IdB,_AmountB,_CenterB.xy,solidB);
  // The more-hovered object wins where both overlap.
  float4 top=_AmountA>=_AmountB?layerA:layerB,under=_AmountA>=_AmountB?layerB:layerA;
  float3 rgb=lerp(under.rgb,top.rgb,top.a);
  float alpha=top.a+under.a*(1-top.a);
  return fixed4(rgb,alpha)*i.color;
 }
 ENDCG}
 }
}
