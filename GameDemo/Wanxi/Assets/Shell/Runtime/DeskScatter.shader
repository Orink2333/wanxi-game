Shader "Wanxi/DeskScatter" {
 Properties {
 _Headphones("Headset under Xia",2D)="black"{}
_MainTex("Team desk",2D)="white"{} _Owners("Object ownership",2D)="black"{} _CleanDesk("Desk without notebook",2D)="white"{} _Progress("Clear progress",Range(0,1))=0 _LiftedId("Lifted object",Float)=1}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "DeskLiftPlate.cginc"
 struct a{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};struct v{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 sampler2D _MainTex,_Owners,_CleanDesk;float _Progress,_LiftedId;float4 _Offsets[14];
 v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
 fixed4 frag(v i):SV_Target {
  fixed4 paper=fixed4(.988235,.913725,.886275,1);fixed4 base=tex2D(_MainTex,i.uv);
  if(_LiftedId>9.5&&_LiftedId<10.5) {
   float2 p=float2(i.uv.x*1840,(1-i.uv.y)*1035);
   base=lerp(base,paper,WatchFootprint(p));
  }
  if(_Progress<=0) {
   if(_LiftedId==9){
    float2 p=float2(i.uv.x*1840,(1-i.uv.y)*1035);
    base=lerp(base,BehindPhoto(p,paper),floor(tex2D(_Owners,i.uv).a*255+.5)==9 ? 1 : PhotoShadow(p));
   }
   return base*i.color;
  }
  if(_Progress>=1)return paper*i.color;
  float owner=floor(tex2D(_Owners,i.uv).a*255+.5);
  fixed4 result=lerp(base,paper,smoothstep(0,.18,_Progress));
  if(owner>.5)result=paper;
  result=lerp(result,paper,PhotoShadow(float2(i.uv.x*1840,(1-i.uv.y)*1035)));
  // The lifted notebook is carried separately; restore its desk footprint immediately.
  if(_LiftedId<1.5&&abs(owner-1)<.5)result=lerp(tex2D(_CleanDesk,i.uv),paper,smoothstep(0,.18,_Progress));
  [unroll]for(int n=0;n<14;n++){
   if(abs((n+1)-_LiftedId)<.5)continue;
   float2 q=i.uv-_Offsets[n].xy;
   float inside=step(0,q.x)*step(q.x,1)*step(0,q.y)*step(q.y,1);
   float id=floor(tex2D(_Owners,q).a*255+.5);
   if(n==3 && inside>.5 && id==9)
    result=BehindPhoto(float2(q.x*1840,(1-q.y)*1035),paper);
   if(inside>.5&&abs(id-(n+1))<.5){
    fixed4 c=tex2D(_MainTex,q);
    // Erase only the printed time; the live clock follows the watch layer above.
    float2 px=float2(q.x*1840,(1-q.y)*1035);float2 d=px-float2(1184,777);
    float2 local=float2(.93969*d.x-.34202*d.y,.34202*d.x+.93969*d.y);
    if(n==3)c=lerp(c,BehindPhoto(px,paper),PhotoShadow(px));
    if(n==9&&abs(local.x)<34&&abs(local.y)<12)c.rgb=fixed3(.415686,.286275,.376471);
    result=c;
   }
  }
  return result*i.color;
 }
 ENDCG}
 }
}
