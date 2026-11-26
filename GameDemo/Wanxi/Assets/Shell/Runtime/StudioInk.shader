Shader "Wanxi/StudioInk" {
 Properties { [PerRendererData] _MainTex("Approved art",2D)="white"{} _Cut("Remove low-alpha matte",Float)=0 _Key("Paper icon key",Float)=0 _Feather("Paper edge",Float)=0 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
  Pass {CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
  #include "UnityCG.cginc"
  #include "UnityUI.cginc"
  struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
  struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float4 local:TEXCOORD1;};
  sampler2D _MainTex;float4 _ClipRect;float _Cut,_Key,_Feather;
  v vert(a i){v o;o.local=i.vertex;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
  fixed4 frag(v i):SV_Target {
   fixed4 c=tex2D(_MainTex,i.uv);
   if(_Cut>.5)c.a=smoothstep(.935,.975,c.a);
   if(_Key>.5)c.a*=1-smoothstep(.45,.68,min(c.r,min(c.g,c.b)));
   if(_Feather>.001){float2 d=min(i.uv,1-i.uv);c.a*=smoothstep(0,_Feather,min(d.x,d.y));}
   c*=i.color;
   #ifdef UNITY_UI_CLIP_RECT
   c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
   #endif
   return c;
  }
  ENDCG}
 }
}
