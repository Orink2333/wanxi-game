Shader "Wanxi/FloristSprite" {
 Properties {[PerRendererData] _MainTex("Original generated sprite",2D)="white"{} _Cone("Front paper UV",Vector)=(0,0,0,0) }
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
 #include "UnityCG.cginc"
 #include "UnityUI.cginc"
 struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float4 local:TEXCOORD1;};
 sampler2D _MainTex;float4 _ClipRect, _Cone;
 v vert(a i){v o;o.local=i.vertex;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
 fixed4 frag(v i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv);c.a=smoothstep(.20,.68,c.a);c*=i.color;
 // The painted inside of the wrapper belongs behind the flowers.
 if (_Cone.z > 0) {
    float2 paper=(i.uv-_Cone.xy)/_Cone.zw;
    float side=abs(paper.x*2-1);
    float rim=.715 + .147*side + .017*side*side;
    c.a*=1-smoothstep(rim-.003,rim+.004,paper.y);
 }
 #ifdef UNITY_UI_CLIP_RECT
 c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
 #endif
 return c;}
 ENDCG}
 }
}
