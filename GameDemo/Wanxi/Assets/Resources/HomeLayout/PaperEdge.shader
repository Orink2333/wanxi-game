Shader "Wanxi/PaperEdge" {
    Properties { [PerRendererData] _MainTex ("Transparent original", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex;
            Output vert(Input i) {
                Output o; o.vertex=UnityObjectToClipPos(i.vertex); o.uv=i.uv; o.color=i.color; return o;
            }
            float paperAlpha(float2 uv) {
                float2 inside = step(0,uv) * step(uv,1);
                return tex2D(_MainTex,uv).a*inside.x*inside.y;
            }
            fixed4 frag(Output i) : SV_Target {
                fixed4 paper=tex2D(_MainTex,i.uv);
                float2 d=float2(.0044,.0035);
                float extended=max(max(paperAlpha(i.uv+float2(d.x,0)),paperAlpha(i.uv-float2(d.x,0))),
                    max(paperAlpha(i.uv+float2(0,d.y)),paperAlpha(i.uv-float2(0,d.y))));
                float a=max(paper.a,extended*.87);
                float3 ink=float3(.32,.22,.28);
                float inside=max(0,paper.a-(1-min(min(paperAlpha(i.uv+d*.65),paperAlpha(i.uv-d*.65)),paper.a))*.46);
                return fixed4(lerp(ink,paper.rgb,inside/max(a,.001)),a)*i.color;
            }
            ENDCG
        }
    }
}
