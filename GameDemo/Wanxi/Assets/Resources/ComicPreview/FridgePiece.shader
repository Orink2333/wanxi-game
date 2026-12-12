Shader "Wanxi/FridgePiece" {
    Properties {
        [PerRendererData] _MainTex ("Original fridge artwork", 2D) = "white" {}
        _Outline ("Draw dashed contour", Float) = 0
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
            float _Outline;
            Fragment vert(Input input) {
                Fragment output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            float ObjectInk(float2 uv) {
                float3 delta = abs(tex2D(_MainTex, uv).rgb - float3(232.0, 220.0, 214.0) / 255.0);
                return smoothstep(.016, .057, max(max(delta.r, delta.g), delta.b));
            }
            fixed4 frag(Fragment input) : SV_Target {
                float2 uv = input.uv;
                if (_Outline > .5) {
                    float2 x = float2(3.5 / 1672, 0);
                    float2 y = float2(0, 3.5 / 941);
                    float dx = ObjectInk(uv + x) - ObjectInk(uv - x);
                    float dy = ObjectInk(uv + y) - ObjectInk(uv - y);
                    float2 artworkPoint = uv * float2(1672,941);
                    float along = abs(dx) > abs(dy) ? artworkPoint.y : artworkPoint.x;
                    return fixed4(input.color.rgb, saturate(abs(dx) + abs(dy)) * step(frac(along / 23), .55) * input.color.a);
                }
                fixed4 art = tex2D(_MainTex, uv);
                art.a *= ObjectInk(uv);
                return art * input.color;
            }
            ENDCG
        }
    }
}
