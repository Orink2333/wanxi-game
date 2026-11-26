Shader "Wanxi/ClothForeground" {
 Properties { _MainTex("Original cover cloth",2D)="white"{} _Arrival("Arrival seconds",Float)=2 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   sampler2D _MainTex;float _Arrival;
   v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
   fixed4 frag(v i):SV_Target {
    fixed4 c=tex2D(_MainTex,i.uv);float2 p=float2(i.uv.x,1-i.uv.y)*float2(1670,941);
    float zone=step(1144,p.x)*step(p.x,1242)*step(675,p.y)*step(p.y,813);
    float cloth=smoothstep(.085,.125,c.r-c.g)*smoothstep(.025,.055,c.b-c.g);
    c.a=zone*cloth*smoothstep(.22,.70,_Arrival);return c*i.color;
   }
   ENDCG
  }
 }
}
