Shader "Wanxi/DeskInk" {
 Properties { [PerRendererData] _MainTex("Art",2D)="white"{} _Sketch("Sketch",Float)=0 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct data {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct output {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float4 local:TEXCOORD1;};
   sampler2D _MainTex;float _Sketch;float4 _ClipRect;
   output vert(data i){output o;o.local=i.vertex;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
   fixed4 frag(output i):SV_Target {
    fixed4 c=tex2D(_MainTex,i.uv);
    if(_Sketch>.5){
     c.a=smoothstep(.015,.185,1-c.r);
     c.rgb=float3(.25,.13,.09);
    }else{
     if(i.uv.x>430./2276. && i.uv.x<500./2276. && i.uv.y<1.-330./1280.)discard;
     float3 desk=tex2D(_MainTex,float2(.27,.82)).rgb;
     c.a*=smoothstep(.015,.12,distance(desk,c.rgb));
    }
    #ifdef UNITY_UI_CLIP_RECT
    c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
    #endif
    return c*i.color;
   }
  ENDCG }
 }
}
