// GPU mask accumulation adapted from vape/ScratchCard (MIT, Artem Sokolov).
Shader "Wanxi/StudioPencilBrush" {
 Properties { _MainTex("Previous mask",2D)="black"{} _Segment("Previous/current brush UV",Vector)=(0,0,0,0) _Radius("Brush radius",Float)=.09 _Aspect("Paper aspect",Float)=1 }
 SubShader { Cull Off ZWrite Off ZTest Always
  Pass { CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _Segment;float _Radius,_Aspect;
   fixed4 frag(v2f_img i):SV_Target {float2 p=i.uv*float2(_Aspect,1);float2 a=_Segment.xy*float2(_Aspect,1),b=_Segment.zw*float2(_Aspect,1);float2 d=b-a;float t=saturate(dot(p-a,d)/max(.00001,dot(d,d)));float brush=1-smoothstep(_Radius*.72,_Radius,length(p-a-d*t));float value=max(tex2D(_MainTex,i.uv).r,brush);return float4(value,value,value,1);}
  ENDCG }
 }
}
