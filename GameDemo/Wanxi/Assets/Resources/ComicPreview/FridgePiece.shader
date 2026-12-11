Shader "Wanxi/FridgePiece" {
    Properties {
        [PerRendererData] _MainTex ("Original fridge artwork", 2D) = "white" {}
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Fragment { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            Fragment vert(Input input) {
                Fragment output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            fixed4 frag(Fragment input) : SV_Target {
                fixed4 art = tex2D(_MainTex, input.uv);
                float3 delta = abs(art.rgb - float3(232.0, 220.0, 214.0) / 255.0);
                art.a *= smoothstep(.016, .057, max(max(delta.r, delta.g), delta.b));
                return art * input.color;
            }
            ENDCG
        }
    }
}
