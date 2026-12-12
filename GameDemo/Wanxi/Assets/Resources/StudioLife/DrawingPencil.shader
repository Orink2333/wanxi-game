Shader "Wanxi/DrawingPencil" {
    Properties {
        [PerRendererData] _MainTex ("Lily board", 2D) = "white" {}
        _Patch ("Show paper instead", Float) = 0
    }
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
            float _Patch;
            Output vert(Input i) {
                Output o;
                o.vertex = UnityObjectToClipPos(i.vertex);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }
            float edge(float2 a, float2 b, float2 p) {
                float2 d = normalize(b-a);
                return d.x*(p.y-a.y)-d.y*(p.x-a.x);
            }
            fixed4 frag(Output i) : SV_Target {
                float2 p = float2(i.uv.x,1-i.uv.y)*float2(1672,941);
                float d = min(edge(float2(1151,591),float2(1194,604),p),
                    edge(float2(1194,604),float2(1387,704),p));
                d = min(d,edge(float2(1387,704),float2(1383,721),p));
                d = min(d,edge(float2(1383,721),float2(1375,725),p));
                d = min(d,edge(float2(1375,725),float2(1184,621),p));
                d = min(d,edge(float2(1184,621),float2(1151,591),p));
                if (_Patch > .5) {
                    // This strip lies fully below the original pencil and its shadow.
                    float2 clean = float2(1145 + (p.x - 1092) * .67, 754 + (p.y - 548) * .28);
                    fixed4 paper = tex2D(_MainTex,float2(clean.x/1672,1-clean.y/941));
                    return fixed4(paper.rgb,smoothstep(-54,-32,d))*i.color;
                }
                fixed4 art = tex2D(_MainTex,i.uv);
                return fixed4(art.rgb,smoothstep(-.8,1.4,d))*i.color;
            }
            ENDCG
        }
    }
}
