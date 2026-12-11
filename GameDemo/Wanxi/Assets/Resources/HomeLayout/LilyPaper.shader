Shader "Wanxi/LilyPaper" {
    Properties {
        _MainTex ("Desktop painting", 2D) = "white" {}
        _PaperOrigin ("Top left", Vector) = (0,0,0,0)
        _PaperRight ("Top edge", Vector) = (0,0,0,0)
        _PaperDown ("Left edge", Vector) = (0,0,0,0)
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Attributes { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varyings { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            float4 _PaperOrigin, _PaperRight, _PaperDown;

            Varyings vert(Attributes input) {
                Varyings output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float notch(float2 pixel, float2 center, float radius) {
                float2 relative = pixel - center;
                float circle = length(relative) - radius;
                float opening = max(abs(relative.x + relative.y * .28) - radius * .55, relative.y);
                return min(circle, opening);
            }

            fixed4 frag(Varyings input) : SV_Target {
                float2 pixel = _PaperOrigin.xy + input.uv.x * _PaperRight.xy + input.uv.y * _PaperDown.xy;
                float cut = notch(pixel, float2(368.5, 679), 11);
                cut = min(cut, notch(pixel, float2(411.5, 689), 11));
                cut = min(cut, notch(pixel, float2(459.5, 699.5), 10.5));
                cut = min(cut, notch(pixel, float2(506.5, 711), 9));
                cut = min(cut, notch(pixel, float2(555, 721.5), 11.5));
                cut = min(cut, notch(pixel, float2(611, 734.5), 10.5));

                // Continue the paper grain along the sheet where the desk image crops the lower edge.
                float cropped = max(pixel.y - 1033.5, 0);
                float2 samplePixel = pixel - cropped * _PaperDown.xy / _PaperDown.y;
                fixed4 paper = tex2D(_MainTex, float2(samplePixel.x / 1840, 1 - samplePixel.y / 1035));
                float rim = smoothstep(.988, 1, input.uv.y) * smoothstep(0, 2, cropped);
                paper.rgb *= 1 - .17 * rim;
                paper.a = smoothstep(-.55, .65, cut);
                return paper * input.color;
            }
            ENDCG
        }
    }
}
