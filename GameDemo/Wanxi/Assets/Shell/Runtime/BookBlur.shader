Shader "Wanxi/BookBlur" {
 Properties { _MainTex("Desk",2D)="white"{} _CleanPlate("Reconstructed desk behind book",2D)="white"{} _Cutout("Book silhouette",2D)="black"{} _Direction("Blur direction",Vector)=(1,0,0,0) }
 SubShader { Cull Off ZWrite Off ZTest Always
  Pass { CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex,_CleanPlate,_Cutout;
   fixed4 frag(v2f_img i):SV_Target {float2 p=float2(i.uv.x*1840,(1-i.uv.y)*1035);float right=505-p.y*93/358-p.x;float bottom=max(360+p.x*.019,410-p.x*.165)-p.y;float footprint=smoothstep(-4,12,min(right,bottom));float silhouette=tex2D(_Cutout,i.uv).a;float patch=max(footprint,silhouette);return lerp(tex2D(_MainTex,i.uv),tex2D(_CleanPlate,i.uv),patch);}
  ENDCG }
  Pass { CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _MainTex_TexelSize;float4 _Direction;
   fixed4 frag(v2f_img i):SV_Target {float2 d=_MainTex_TexelSize.xy*_Direction.xy;fixed4 c=tex2D(_MainTex,i.uv)*.227027;c+=(tex2D(_MainTex,i.uv+d*1.384615)+tex2D(_MainTex,i.uv-d*1.384615))*.316216;c+=(tex2D(_MainTex,i.uv+d*3.230769)+tex2D(_MainTex,i.uv-d*3.230769))*.070270;return c;}
  ENDCG }
 }
}
