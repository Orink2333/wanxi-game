Shader "Wanxi/LogoWriting" {
 Properties { _MainTex("Original logo",2D)="white"{} _Timing("Stroke timing",2D)="white"{} _Progress("Pen progress",Range(0,1))=1 }
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 sampler2D _MainTex,_Timing;float _Progress;
 v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
 fixed4 frag(v i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv);float paper=min(c.r,min(c.g,c.b));float alpha=1-smoothstep(.91,.985,paper);float2 t=(i.uv-float2(.33,.31))/float2(.31,.36);float time=tex2D(_Timing,t).r;float ink=smoothstep(time-.004,time+.004,_Progress);c.a*=alpha*ink;c*=i.color;return c;}
 ENDCG}
 }
}
