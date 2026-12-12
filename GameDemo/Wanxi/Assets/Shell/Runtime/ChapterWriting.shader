Shader "Wanxi/ChapterWriting" {
 Properties {_MainTex("Supplied chapter lettering",2D)="white"{} _Timing("Pen timing",2D)="white"{} _Progress("Writing",Range(0,1))=0 _RevealNewDigit("Reveal custom digits",Float)=0}
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
  Pass {CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   sampler2D _MainTex,_Timing;float _Progress,_RevealNewDigit;
   v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
   fixed4 frag(v i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv);float white=min(c.r,min(c.g,c.b));float t=tex2D(_Timing,i.uv).r;if(_RevealNewDigit>.5 && i.uv.y<.518) t=lerp(.79,.975,saturate((.51-i.uv.y)/.089));c.a*=(1-smoothstep(.91,.985,white))*smoothstep(t-.004,t+.004,_Progress);return c*i.color;}
   ENDCG}
 }
}
