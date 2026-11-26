Shader "Wanxi/DeskFocus" {
 Properties { _MainTex("Team desk",2D)="white"{} _CleanDesk("Clean desk",2D)="white"{} _Blurred("Smoothly defocused desk",2D)="white"{} _Clear("Lifted book",Range(0,1))=0 _Focus("Book focus",Range(0,1))=0 _Paper("Desk paper",Color)=(.988,.914,.886,1) }
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
   sampler2D _MainTex,_CleanDesk,_Blurred;float _Focus,_Clear;
   fixed4 frag(v i):SV_Target {fixed4 sharp=lerp(tex2D(_MainTex,i.uv),tex2D(_CleanDesk,i.uv),_Clear);fixed4 c=lerp(sharp,tex2D(_Blurred,i.uv),_Focus);c.rgb*=1-.22*_Focus;return c*i.color;}
  ENDCG }
 }
}
