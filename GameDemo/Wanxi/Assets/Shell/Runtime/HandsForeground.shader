Shader "Wanxi/HandsForeground" {
 Properties { [PerRendererData] _MainTex("Matching scene patch",2D)="white"{} }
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
   struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float4 local:TEXCOORD1;};
   sampler2D _MainTex;float4 _MainTex_TexelSize,_ClipRect;
   v vert(a i){v o;o.local=i.vertex;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
   float skin(float3 c){return smoothstep(.045,.075,c.r-c.g)*smoothstep(.025,.055,c.g-c.b)*smoothstep(.60,.78,c.r);}
   fixed4 frag(v i):SV_Target {
    fixed4 c=tex2D(_MainTex,i.uv);float2 d=_MainTex_TexelSize.xy*4;
    float near=max(max(skin(tex2D(_MainTex,i.uv+float2(d.x,0)).rgb),skin(tex2D(_MainTex,i.uv-float2(d.x,0)).rgb)),max(skin(tex2D(_MainTex,i.uv+float2(0,d.y)).rgb),skin(tex2D(_MainTex,i.uv-float2(0,d.y)).rgb)));
    float inkEdge=1-smoothstep(.46,.68,c.r);c*=i.color;c.a*=max(skin(c.rgb),inkEdge*near);
    #ifdef UNITY_UI_CLIP_RECT
    c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
    #endif
    return c;
   }
   ENDCG
  }
 }
}
