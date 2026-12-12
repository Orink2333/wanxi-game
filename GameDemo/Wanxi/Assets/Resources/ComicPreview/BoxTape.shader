Shader "Wanxi/BoxTape" {
    Properties {
        [PerRendererData] _MainTex ("Box", 2D) = "white" {}
        _Progress ("Tear", Float) = 0
        _Reverse ("Reverse pull", Float) = 0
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
            sampler2D _MainTex;
            float _Progress, _Reverse;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Output vert(Input i) {
                Output o;
                o.vertex=UnityObjectToClipPos(i.vertex);
                o.uv=i.uv;
                o.color=i.color;
                return o;
            }
            float edge(float2 a, float2 b, float2 p) {
                float2 d = normalize(b-a);
                return d.x*(p.y-a.y)-d.y*(p.x-a.x);
            }
            float tapePolygon(float2 p, float2 a, float2 b, float2 c, float2 d) {
                return min(min(edge(a,b,p),edge(b,c,p)),min(edge(c,d,p),edge(d,a,p)));
            }
            fixed4 sampleBox(float2 p) {
                return tex2D(_MainTex,float2(p.x/1672,1-p.y/941));
            }
            fixed4 frag(Output i) : SV_Target {
                float2 p = float2(i.uv.x*1672,(1-i.uv.y)*941);
                float2 a=float2(310,75), b=float2(414,22), c=float2(1253,724), d=float2(1142,792);
                float2 start=(a+b)*.5, finish=(c+d)*.5;
                float2 along=normalize(finish-start), normal=float2(-along.y,along.x);
                float distanceAlong=dot(p-start,along);
                float t=saturate(distanceAlong/length(finish-start));
                float side=dot(p-start,normal);
                float top=tapePolygon(p,a,b,c,d);
                float fold=tapePolygon(p,d,c,float2(1245,785),float2(1136,856));
                float travel=lerp(t,1-t,_Reverse);
                float reveal=step(.001,_Progress)*smoothstep(-.004,.006,_Progress-travel);
                float4 sealedBox=tex2D(_MainTex,i.uv);

                // Offset the entire patch in two dimensions to retain the cardboard grain.
                // Pull the samples inward at each edge to stay on the same box face.
                float safeBack=saturate(1-t*9)*85 - saturate((t-.90)*10)*85;
                float2 safePoint=p+along*safeBack;
                float4 left=sampleBox(safePoint+normal*106);
                float4 right=sampleBox(safePoint-normal*106);
                float4 lid=lerp(right,left,smoothstep(-16,16,side));
                lid.rgb *= lerp(.75,1,smoothstep(.5,2.1,abs(side)));
                float4 face=sampleBox(p+float2(-122,79));
                float rim=edge(a,b,p);
                float foldEdge=edge(c,d,p);
                lid.rgb *= lerp(.50,1,smoothstep(.25,2.5,abs(rim)));
                lid.rgb *= lerp(.68,1,smoothstep(.4,2.5,abs(foldEdge)));
                float topAlpha=smoothstep(-5.5,-1.1,top)*smoothstep(-1.1,.75,rim)*reveal;
                float flapAlpha=smoothstep(-5.0,-1.0,fold)*step(lerp(.925,.001,_Reverse),_Progress);
                return lerp(lerp(sealedBox,lid,topAlpha),face,flapAlpha)*i.color;
            }
            ENDCG
        }
    }
}
