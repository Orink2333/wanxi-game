Shader "Wanxi/DesktopArrival" {
 Properties {_MainTex("Exact supplied homepage",2D)="white"{} _Timing("Independent object and pen timing",2D)="black"{} _Paper("Opening colour",Color)=(.988,.914,.886,1) _TimeIn("Object arrival",Float)=-1 _PenProgress("Pen progress",Range(0,1))=0}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 sampler2D _MainTex,_Timing;fixed4 _Paper;float _TimeIn,_PenProgress;
 v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
 fixed4 frag(v i):SV_Target {
    fixed4 c=tex2D(_MainTex,i.uv);float4 timing=tex2D(_Timing,i.uv);
    float arrival=smoothstep(timing.r,timing.r+timing.g,_TimeIn);
    float blue=timing.a*smoothstep(.015,.065,c.b-c.r)*smoothstep(.025,.08,c.g-c.r)*(1-smoothstep(.45,.8,c.r));
    float pen=smoothstep(timing.b-.004,timing.b+.004,_PenProgress)*step(.001,_PenProgress);
    return lerp(_Paper,c,max(arrival,blue*pen))*i.color;
 }
 ENDCG}
 }
}
