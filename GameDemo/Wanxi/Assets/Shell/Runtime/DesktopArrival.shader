Shader "Wanxi/DesktopArrival" {
 Properties {
 _Headphones("Headset under Xia",2D)="black"{}

 _TitleOnly("Only draw logo",Float)=0
 _Owners("Desk object ownership",2D)="black"{}
 _LinLift("Lin photo lift",Range(0,1))=0
 _XiaLift("Xia photo lift",Range(0,1))=0
 _MainTex("Exact supplied homepage",2D)="white"{} _Timing("Independent object and pen timing",2D)="black"{} _NotebookPlate("Desk without notebook",2D)="white"{} _Lifted("Lift amounts",Vector)=(0,0,0,0) _Paper("Opening colour",Color)=(.988,.914,.886,1) _TimeIn("Object arrival",Float)=-1 _PenProgress("Pen progress",Range(0,1))=0}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "DeskLiftPlate.cginc"
 struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 sampler2D _MainTex,_Timing,_NotebookPlate;fixed4 _Paper;float _TimeIn,_PenProgress;float4 _Lifted;
 sampler2D _Owners;
 float _LinLift, _XiaLift, _TitleOnly;
 v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
 fixed4 frag(v i):SV_Target {
    fixed4 c=tex2D(_MainTex,i.uv);float4 timing=tex2D(_Timing,i.uv);
    float arrival=smoothstep(timing.r,timing.r+timing.g,_TimeIn);
    float blue=timing.a*smoothstep(.015,.065,c.b-c.r)*smoothstep(.025,.08,c.g-c.r)*(1-smoothstep(.45,.8,c.r));
    float pen=smoothstep(timing.b-.004,timing.b+.004,_PenProgress)*step(.001,_PenProgress);
    if (_TitleOnly>.5) {
        // The cream mascot fills must cover the stylus, just like the original painting.
        float2 mark=float2(i.uv.x,1-i.uv.y)*float2(1840,1035);
        float mascot=(mark.x>633 && mark.x<757 && mark.y>405 && mark.y<546) ||
                      (mark.x>1018 && mark.x<1146 && mark.y>282 && mark.y<425);
        float fill=mascot*(1-smoothstep(.015,.065,distance(c.rgb,float3(.953,.949,.871))));
        return fixed4(c.rgb,max(blue*pen,fill*step(.99,_PenProgress)))*i.color;
    }
    float2 p=float2(i.uv.x*1840,(1-i.uv.y)*1035);
    if (_Lifted.x > 0) {
        float edge=min(520-p.y*.26-p.x,366+p.x*.017-p.y);
        c=lerp(c,tex2D(_NotebookPlate,i.uv),smoothstep(-5,5,edge)*_Lifted.x);
    }
    if (_Lifted.y > 0 || _LinLift > 0 || _XiaLift > 0) {
        float owner = floor(tex2D(_Owners, i.uv).a * 255 + .5);
        float removal = _Lifted.y * WatchFootprint(p);
        if (owner == 2) removal = _LinLift;
        c = lerp(c, _Paper, removal);
        float photo = owner == 9 ? 1 : PhotoShadow(p);
        c = lerp(c, BehindPhoto(p, _Paper), photo * _XiaLift);
    }
    float lily=max(_Lifted.z,_Lifted.w);
    if (lily > 0) {
        float tabletEdge=797-p.x*.178-p.y;
        float rightSide=650-clamp(p.y-640,0,250)*.06-p.x;
        float onTablet=min(tabletEdge,rightSide);
        float light=tex2D(_MainTex,float2(.234+(p.x-390)/6000,.43+(p.y-705)/3600)).r;
        float3 tablet=float3(.441,.336,.455)+(light-.441)*.34;
        tablet=lerp(float3(.316,.234,.352),tablet,smoothstep(0,18,onTablet));
        fixed4 empty=lerp(_Paper,fixed4(tablet,1),smoothstep(-1,1,onTablet));
        c=lerp(c,empty,lily*LilyFootprint(p));
    }
    return lerp(_Paper,c,max(arrival,blue*pen))*i.color;
 }
 ENDCG}
 }
}
