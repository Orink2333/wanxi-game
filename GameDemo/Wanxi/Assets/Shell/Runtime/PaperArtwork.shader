Shader "Wanxi/PaperArtwork" {
 Properties {
  [PerRendererData] _MainTex("Artwork",2D)="white"{}
  _KeyWhite("Remove white source paper",Float)=0
  _Feather("Soft paper edge",Range(0,.2))=0
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float4 local:TEXCOORD1;float2 edge:TEXCOORD2;};
   sampler2D _MainTex;float _KeyWhite,_Feather;float4 _ClipRect;
   v vert(a i){v o;o.local=i.vertex;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;o.edge=i.uv;return o;}
   fixed4 frag(v i):SV_Target {
    fixed4 c=tex2D(_MainTex,i.uv)*i.color;
    if(_KeyWhite>.5)c.a*=1-smoothstep(.955,.993,min(c.r,min(c.g,c.b)));
    if(_Feather>.001){float2 d=min(i.edge,1-i.edge);float edge=min(d.x,d.y);float irregular=.88+.06*sin(i.edge.x*83)+.06*sin(i.edge.y*69);c.a*=smoothstep(0,_Feather*irregular,edge);}
    #ifdef UNITY_UI_CLIP_RECT
    c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
    #endif
    return c;
   }
   ENDCG
  }
 }
}
