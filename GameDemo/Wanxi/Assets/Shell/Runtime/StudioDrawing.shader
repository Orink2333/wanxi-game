Shader "Wanxi/StudioDrawing" {
 Properties { [PerRendererData] _MainTex("Window study",2D)="white"{} _Reveal("Local pencil mask",2D)="black"{} _ArtRect("Art UV",Vector)=(.075,.26,.19,.47) }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float4 local:TEXCOORD1;};
   sampler2D _MainTex,_Reveal;float4 _ArtRect,_ClipRect;
   v vert(a i){v o;o.local=i.vertex;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
   fixed4 frag(v i):SV_Target {fixed4 c=tex2D(_MainTex,_ArtRect.xy+i.uv*_ArtRect.zw);float reveal=tex2D(_Reveal,i.uv).r;
    float edge=smoothstep(0,.07,min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y)));
    float3 paper=tex2D(_MainTex,float2(.82,_ArtRect.y+i.uv.y*_ArtRect.w)).rgb;
    c.rgb=lerp(c.rgb,max(c.rgb,paper),edge*(1-reveal)*.85);
    c*=i.color;
    #ifdef UNITY_UI_CLIP_RECT
    c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
    #endif
    return c;
   }
  ENDCG }
 }
}
