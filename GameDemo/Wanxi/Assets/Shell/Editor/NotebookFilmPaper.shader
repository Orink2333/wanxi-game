Shader "Hidden/Wanxi/NotebookFilmPaper" {
 Properties { _MainTex("Original painted notebook",2D)="white"{} _Cover("Cover",Float)=0 _Shadow("Shadow",Float)=0 _Opacity("Opacity",Float)=1 _Binding("Binding only",Float)=0 }
 SubShader {
  Tags {"Queue"="Transparent"} Cull Off ZWrite On ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;float3 normal:NORMAL;fixed4 color:COLOR;};
   struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;fixed4 color:COLOR;};
   sampler2D _MainTex;float _Cover,_Shadow,_Opacity,_Binding;float4 _MainTex_ST;
   v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.normal=UnityObjectToWorldNormal(i.normal);o.color=i.color;return o;}
   fixed4 frag(v i):SV_Target {
    if(_Binding>.5){fixed4 ring=tex2D(_MainTex,i.uv*_MainTex_ST.xy+_MainTex_ST.zw);ring.a=smoothstep(.04,.11,ring.b-ring.g)*(1-smoothstep(.72,.88,ring.r));clip(ring.a-.02);return ring;}
    float2 xy=i.uv*float2(1600,900)-float2(800,450);
    float2 q=abs(xy-float2(-5,8))-float2(580,357);
    float radius=16;float d=length(max(q,0))+min(max(q.x,q.y),0)-radius;
    float edge=1-smoothstep(-.8,1,d);
    if(_Shadow>.5)return fixed4(.31,.23,.30,edge*_Opacity*i.color.a);
    fixed4 c=tex2D(_MainTex,float2(max(i.uv.x,.148),i.uv.y));
    float shade=.78+.22*abs(normalize(i.normal).z);
    c.rgb*=shade*lerp(float3(1,1,1),float3(.97,.85,.90),_Cover);
    c.a=edge*_Opacity;
    return c;
   }
   ENDCG
  }
 }
}
