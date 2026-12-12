Shader "Wanxi/TitleWatchTrim" {
    Properties { [PerRendererData] _MainTex ("Transparent watch original", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../Shell/Runtime/DeskLiftPlate.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex;
            Output vert(Input i) {
                Output o;
                o.vertex = UnityObjectToClipPos(i.vertex);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }
            fixed4 frag(Output i) : SV_Target {
                fixed4 watch = tex2D(_MainTex,i.uv);
                watch.a *= WatchCutout(i.uv);
                return watch*i.color;
            }
            ENDCG
        }
    }
}
