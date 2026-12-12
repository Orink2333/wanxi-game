Shader "Wanxi/DeskWatch" {
 Properties {_MainTex("Source desk",2D)="white"{} _Watch("Team watch",2D)="white"{} _Owners("Owners",2D)="black"{} _Progress("Flight",Range(0,1))=0 _Background("Background",Float)=0}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "DeskLiftPlate.cginc"
 #pragma target 3.0
 struct a{float4 vertex:POSITION;float2 uv:TEXCOORD0;float2 target:TEXCOORD1;fixed4 color:COLOR;};struct v{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float2 target:TEXCOORD1;fixed4 color:COLOR;};
 sampler2D _MainTex,_Watch,_Owners;float _Progress,_Background;
 v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.target=i.target;o.color=i.color;return o;}
 fixed4 frag(v i):SV_Target {
  float2 pixel=float2(i.target.x*1840,(1-i.target.y)*1035);
  float2 watchUv=float2((pixel.x-820)/340,1-(pixel.y-20)/1014);
  fixed4 art=tex2D(_Watch,watchUv);
  art.a*=WatchCutout(watchUv);
  if(pixel.x>856&&pixel.x<978&&pixel.y>398&&pixel.y<449)art.rgb=fixed3(.415686,.286275,.376471);
  return art*i.color;
 }
 ENDCG}
 }
}
