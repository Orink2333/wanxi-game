float DeskEdge(float2 a,float2 b,float2 p) {
    float2 d=normalize(b-a);
    return d.x*(p.y-a.y)-d.y*(p.x-a.x);
}
float DeskQuad(float2 p,float2 a,float2 b,float2 c,float2 d) {
    return min(min(DeskEdge(a,b,p),DeskEdge(b,c,p)),min(DeskEdge(c,d,p),DeskEdge(d,a,p)));
}
float WatchFootprint(float2 p) {
    float strap=smoothstep(-2,4,DeskQuad(p,float2(1216,511),float2(1334,547),float2(1159,1046),float2(1014,1046)));
    float dial=1-smoothstep(.93,1,length((p-float2(1184,785))/float2(79,94)));
    return max(strap,dial);
}
float LilyFootprint(float2 p) {
    return smoothstep(-2,3,DeskQuad(p,float2(320,647),float2(690,726),float2(590,1096),float2(186,1038)));
}

float WatchCutout(float2 uv) {
    const float3 sections[17] = {
        float3(4,53,130),float3(25,35,146),float3(81,35,156),float3(120,48,145),
        float3(280,49,139),float3(334,45,144),float3(360,25,156),float3(387,13,171),
        float3(415,11,177),float3(511,12,168),float3(537,23,155),float3(553,40,149),
        float3(582,47,142),float3(635,56,140),float3(956,56,143),
        float3(988,67,136),float3(999,84,119)
    };
    float2 p=float2(uv.x*340,(1-uv.y)*1014);
    for (int n=0;n<16;n++) {
        float3 a=sections[n],b=sections[n+1];
        if(p.y<a.x||p.y>b.x)continue;
        float2 side=lerp(a.yz,b.yz,(p.y-a.x)/(b.x-a.x));
        return smoothstep(side.x-1,side.x+1,p.x)*(1-smoothstep(side.y-1,side.y+1,p.x));
    }
    return 0;
}

// Register the original transparent headset with the 1840 x 1035 desk.
sampler2D _Headphones;
fixed4 BehindPhoto(float2 p, fixed4 paper) {
    float2 d = (p - float2(1530.93,126.97)) / .37716;
    float2 src = float2(540,705) + float2(dot(d,float2(.97086,.23963)),dot(d,float2(-.23963,.97086)));
    float2 uv = float2(src.x,1840-src.y) / 1840;
    fixed4 ear = tex2D(_Headphones, saturate(uv));
    return fixed4(lerp(paper.rgb, ear.rgb, ear.a), 1);
}

// The old blue-grey cast shadow extends past the ownership cutout on the right.
float PhotoShadow(float2 p) {
    float width=13+7*smoothstep(540,581,p.y);
    float dist=abs(p.x - (1426+.177*p.y));
    return smoothstep(275,297,p.y)*(1-smoothstep(586,593,p.y))*(1-smoothstep(width,width+4,dist));
}
