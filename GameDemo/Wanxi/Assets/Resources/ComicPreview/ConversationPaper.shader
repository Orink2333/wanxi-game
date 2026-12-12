Shader "Wanxi/ConversationPaper" {
    Properties { [PerRendererData] _MainTex ("Paper", 2D) = "white" {} }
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
            Output vert(Input i) {
                Output o;
                o.vertex = UnityObjectToClipPos(i.vertex);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }
            fixed4 frag(Output i) : SV_Target {
                float2 q = abs(i.uv - .5) - float2(.455,.30);
                float2 corner = max(q,0) * float2(4.4,1);
                float a = 1 - smoothstep(.18,.20,length(corner));
                float grain = sin(i.uv.y*1200 + i.uv.x*707) * .009;
                return fixed4(i.color.rgb * (1-grain),i.color.a * a);
            }
            ENDCG
        }
    }
}
