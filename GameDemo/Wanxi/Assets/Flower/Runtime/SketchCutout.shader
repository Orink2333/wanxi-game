Shader "Wanxi/SketchCutout" {
 Properties {
  [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  _Paper ("Paper", Color) = (0.996,0.890,0.855,1)
 }
 SubShader {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   sampler2D _MainTex; fixed4 _Color; fixed4 _Paper;
   v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color*_Color; return o; }
   fixed4 frag(v2f i):SV_Target {
    fixed4 c=tex2D(_MainTex,i.uv);
    float difference=length(c.rgb-_Paper.rgb);
    c.a*=smoothstep(0.025,0.17,difference);
    return c*i.color;
   }
   ENDCG
  }
 }
}
