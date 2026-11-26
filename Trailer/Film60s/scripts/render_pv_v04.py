from pathlib import Path
from functools import lru_cache
import math,json,sys,csv,hashlib
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageOps,ImageFilter,ImageChops

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'V04_动效成片'; RES=ROOT.parents[1]/'GameDemo/Wanxi/Assets/Resources'
QA=ROOT.parents[1]/'GameDemo/QA-StudioLife/1600x900'
W,H,FPS=1280,720,30
OUT.mkdir(exist_ok=True); (OUT/'frames').mkdir(exist_ok=True);(OUT/'预览帧').mkdir(exist_ok=True)
INK='#414956';PLUM='#8b617e';ROSE='#c98691';SAGE='#96aa91';PAPER='#faf1e6'
R=Image.Resampling
rand=np.random.default_rng(1840)
grain=rand.normal(0,.8,(H,W,1))
base=np.array([250,241,230]).reshape(1,1,3)+grain
BG=Image.fromarray(np.uint8(np.clip(base,0,255)),'RGB').convert('RGBA')
CAT={x['id']:x for x in json.loads((RES/'Chapter02Layers/catalog.json').read_text(encoding='utf-8-sig'))['entries']}
FCAT={x['id']:x for x in json.loads((RES/'FloristPolish/catalog.json').read_text(encoding='utf-8-sig'))['entries']}
SOURCES={}

def read(path,key=None,cat=None,white=False):
    path=Path(path);SOURCES[str(path.relative_to(ROOT.parents[1]))]=hashlib.sha256(path.read_bytes()).hexdigest()
    im=Image.open(path).convert('RGBA')
    if key:
        e=cat[key];im=im.crop((e['x'],e['y'],e['x']+e['w'],e['y']+e['h']))
    if white:
        a=np.asarray(im).copy();rgb=a[:,:,:3].astype(float)
        alpha=np.clip((250-rgb.min(axis=2))/18,0,1)
        a[:,:,3]=np.uint8(alpha*255);im=Image.fromarray(a,'RGBA')
    bbox=im.getchannel('A').getbbox()
    if bbox:im=im.crop(bbox)
    im.thumbnail((1500,1300),R.LANCZOS)
    return im

art={
 'lin':read(RES/'Chapter02Layers/front.png','front-lin',CAT),
 'xia':read(RES/'Chapter02Layers/front.png','front-xia',CAT),
 'hug':read(RES/'Chapter02Layers/hug.png','hug',CAT),
 'heart':read(RES/'Chapter02Layers/heart.png','heart',CAT),
 'flower':read(RES/'CartoonFlowers/flower-alstroemeria.png'),
 'linphoto':read(ROOT.parents[1]/'GameDemo/Wanxi/Assets/ArtLibrary/black-photo.png'),
 'xiaphoto':read(ROOT.parents[1]/'GameDemo/Wanxi/Assets/ArtLibrary/red-photo.png'),
 'logo':read(RES/'GameArt/logo.jpg',white=True),
 'desk':read(RES/'HomeLayout/desk-layout.png'),
}
# A foreground flower uses the original upper blossom, with no new illustration.
art['bloom']=art['flower'].crop((0,0,int(art['flower'].width*.72),int(art['flower'].height*.49)))
screens={}
for name in ['08a-relationship-question.png','08b-independent-card-turns.png','08c-card-turn-front.png',
 '08d-hugging-answer.png','10-shot06-eight-flowers.png','10a-shelf-hover-meaning.png',
 '11-inspection-alstroemeria.png','13-arrangement-before.png','14-arrangement-packed.png',
 '15-checkout-wrapped.png','16-leaving-held-bouquet.png']:
    screens[name]=ImageOps.fit(read(QA/name),(W,H),R.LANCZOS)

def clamp(v):return min(1,max(0,v))
def ease(v):v=clamp(v);return v*v*(3-2*v)
def out(v):return 1-(1-clamp(v))**3
def lerp(a,b,v):return a+(b-a)*v

@lru_cache(150)
def font(n,b=False):
    return ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc' if b else 'C:/Windows/Fonts/msyh.ttc',int(n))

def txt(im,s,xy,size=28,fill=INK,alpha=1,bold=False,anchor=None):
    layer=Image.new('RGBA',(W,H));d=ImageDraw.Draw(layer)
    d.text(xy,s,font=font(size,bold),fill=fill,anchor=anchor,stroke_width=0)
    if alpha<1:layer.putalpha(layer.getchannel('A').point(lambda x:int(x*clamp(alpha))))
    im.alpha_composite(layer)

def sprite(im,key,cx,cy,w,h,angle=0,opacity=1,shadow=False):
    src=art[key] if isinstance(key,str) else key
    pic=ImageOps.contain(src,(max(1,int(w)),max(1,int(h))),R.BICUBIC)
    if angle:pic=pic.rotate(angle,R.BICUBIC,expand=True)
    if opacity<1:pic.putalpha(pic.getchannel('A').point(lambda a:int(a*clamp(opacity))))
    x,y=round(cx-pic.width/2),round(cy-pic.height/2)
    if shadow:
        sh=Image.new('RGBA',pic.size,(80,58,71,0));sh.putalpha(pic.getchannel('A').point(lambda a:int(a*.14)))
        sh=sh.filter(ImageFilter.GaussianBlur(5));im.alpha_composite(sh,(x+5,y+9))
    im.alpha_composite(pic,(x,y))

def card(im,box,color='#fffcf6',angle=0):
    x,y,w,h=map(int,box)
    p=Image.new('RGBA',(w+48,h+48));d=ImageDraw.Draw(p)
    d.rounded_rectangle((24,28,w+24,h+28),radius=8,fill='#6a51621b')
    p=p.filter(ImageFilter.GaussianBlur(6));d=ImageDraw.Draw(p)
    # Slightly irregular corners keep the paper effect tactile.
    d.polygon([(16,15),(w+16,13),(w+18,h+15),(14,h+18)],fill=color)
    if angle:p=p.rotate(angle,R.BICUBIC,expand=True)
    im.alpha_composite(p,(x-16-(p.width-w-48)//2,y-16-(p.height-h-48)//2))

def dash(im,a,b,t=1,color=ROSE,width=2):
    d=ImageDraw.Draw(im);x,y=a;xx,yy=b
    d.line((x,y,lerp(x,xx,ease(t)),lerp(y,yy,ease(t))),fill=color,width=width)

def stars(im,t,opacity=1):
    layer=Image.new('RGBA',(W,H));d=ImageDraw.Draw(layer)
    for i,(x,y) in enumerate([(113,145),(1100,142),(1184,519),(167,590),(1015,613)]):
        a=clamp((t-i*.17)/.7)*opacity
        r=(6+2*math.sin(t*1.3+i))*a;c=(178,139,148,int(150*a))
        d.line((x-r,y,x+r,y),fill=c,width=2);d.line((x,y-r,x,y+r),fill=c,width=2)
    im.alpha_composite(layer)

def sprigs(im,t,side=0,alpha=.8):
    for i in range(3):
        x=(-35+i*48) if side==0 else (W+35-i*48)
        y=H+80-i*36+math.sin(t*.65+i)*14
        sprite(im,'flower',x,y,190,350,angle=(-24+i*13)*(1 if side==0 else -1),opacity=alpha)

def floating_blooms(im,t,n=5,alpha=.26):
    for i in range(n):
        x=(i*283+t*(14+i*4))%(W+160)-80
        y=90+(i*131)%(H-150)+25*math.sin(t*.65+i)
        sprite(im,'bloom',x,y,90+i%2*34,90+i%2*34,angle=t*5+i*41,opacity=alpha)

def bg(t,ornaments=True):
    im=BG.copy()
    if ornaments:
        d=ImageDraw.Draw(im)
        d.ellipse((-190,-210,370,330),outline='#e9d8ce',width=1)
        d.arc((1010,440,1460,890),170,340,fill='#dfc9c8',width=1)
        stars(im,t)
    return im

def game(t,names):
    # These are honest screenshot references, never claimed to be a recording.
    p=clamp(t/(len(names)-.15));idx=min(len(names)-1,int(p*len(names)))
    segment=t/(3/len(names)) if False else 0
    # Crossfade only at clearly visible editorial cuts; no invented interaction.
    im=screens[names[idx]].copy()
    card(im,(36,24,370,46),'#fffcf3')
    txt(im,'实机待补录 · 当前为截图示意',(55,33),21,INK,bold=True)
    return im

def scene(i,t,duration):
    p=clamp(t/duration);im=bg(t)
    if i==0:
        desk=ImageOps.fit(art['desk'],(W+60,H+34),R.LANCZOS)
        im.alpha_composite(desk,(-30+int(p*16),-17+int(p*7)))
        # Original logo is placed on a soft paper strip as the desk opens.
        card(im,(445,250,390,210),'#fff8ee')
        sprite(im,'logo',640,340,320,150,opacity=ease(t/.7))
        txt(im,'买花章节  /  概念宣传片',(640,428),18,alpha=ease((t-.5)/.7),anchor='mm')
    elif i in (1,2):
        lin=i==1;enter=out(t/.9);drift=math.sin(t*.7)*5
        x=365 if lin else 920
        card(im,(x-215,74,430,570),'#fffaf3',angle=lerp(-3 if lin else 3,-1 if lin else 1,enter))
        sprite(im,'lin' if lin else 'xia',x+lerp(-100 if lin else 100,0,enter),379+drift,375,475,opacity=enter,shadow=True)
        tx=815 if lin else 280
        txt(im,'林晚' if lin else '夏熙',(tx,255),78,alpha=ease((t-.3)/.7),bold=True,anchor='mm')
        txt(im,'LIN WAN' if lin else 'XIA XI',(tx,331),20,PLUM,alpha=ease((t-.6)/.7),anchor='mm')
        dash(im,(tx-120,370),(tx+120,370),(t-.65)/1.1)
        sprite(im,'linphoto' if lin else 'xiaphoto',tx+50,530+lerp(65,0,enter),195,215,angle=-5 if lin else 5,opacity=enter,shadow=True)
        sprigs(im,t,0 if lin else 1,.63)
    elif i==3:
        card(im,(200,80,880,545),'#fffaf3')
        enter=out(t/.8)
        sprite(im,'xia',440+lerp(-100,0,enter),385,330,450,angle=lerp(4,0,enter),shadow=True)
        sprite(im,'lin',840+lerp(100,0,enter),385,330,450,angle=lerp(-4,0,enter),shadow=True)
        sprite(im,'linphoto',150,165,180,205,angle=10-p*3,shadow=True)
        sprite(im,'xiaphoto',1130,563,190,218,angle=-10+p*3,shadow=True)
        dash(im,(565,370),(715,370),(t-.6)/1.5,PLUM,2)
        sprite(im,'heart',640,340,55*(1+.06*math.sin(t*3)),60,opacity=ease((t-.8)/.6))
    elif i==4:
        # A moving contact sheet of their original photographs; paper fills the frame at the cut.
        floating_blooms(im,t,5,.16)
        q=out(t/1.2)
        sprite(im,'linphoto',lerp(280,470,q),370,355,540,angle=lerp(15,-7,q),shadow=True)
        sprite(im,'xiaphoto',lerp(1000,790,q),370,355,540,angle=lerp(-15,7,q),shadow=True)
        dash(im,(115,610),(1165,610),t/2.7,'#cbb0af',1)
        if t>2.25:
            z=ease((t-2.25)/(duration-2.25));sprite(im,'linphoto',470-z*130,370,355*(1+z*7),540*(1+z*7),angle=-7+z*7,shadow=True)
    elif i==5:return game(t/duration*2.8,['08b-independent-card-turns.png','08c-card-turn-front.png','08d-hugging-answer.png'])
    elif i==6:
        sprite(im,'xia',350+10*math.sin(t),445,310,410,shadow=True)
        sprite(im,'lin',930-10*math.sin(t),445,310,410,shadow=True)
        card(im,(320,100,640,110),'#fffcf6',angle=1)
        s='你们是什么关系呀？';n=min(len(s),int(max(0,t-.2)*6))
        txt(im,s[:n],(640,153),38,anchor='mm')
        sprigs(im,t,0,.5);sprigs(im,t,1,.5)
    elif i==7:
        card(im,(230,65,820,570),'#fffcf5',angle=.8*math.sin(t*.5))
        q=out(t/.9);scale=1+p*.035
        sprite(im,'hug',640,340+lerp(50,0,q),660*scale,505*scale,opacity=q,shadow=True)
        pulse=1+.06*math.sin(max(0,t-.5)*3)
        sprite(im,'heart',1000,168,95*pulse,100*pulse,opacity=ease((t-.4)/.6))
        txt(im,'其实我们是情侣。',(640,625),33,alpha=ease((t-.9)/1.0),anchor='mm')
        floating_blooms(im,t,4,.12)
    elif i==8:
        # Foreground blossom wipes and a radial paper rosette, built from original six-petal flowers.
        q=ease(t/duration);c=ImageDraw.Draw(im)
        for k in range(7):
            a=k*2*math.pi/7+t*.18;r=190+40*math.sin(t*.8)
            sprite(im,'bloom',640+math.cos(a)*r,360+math.sin(a)*r,260,260,angle=-math.degrees(a)+t*5,opacity=.85)
        sprite(im,'flower',640,410,280,480,angle=-5+10*q,shadow=True)
        sprite(im,'flower',lerp(-280,1530,q),360,800,1100,angle=-30+q*60,opacity=.97)
        sprite(im,'flower',lerp(-900,820,q),440,650,960,angle=20-q*30,opacity=.92)
    elif i==9:return game(t/duration*2.8,['10-shot06-eight-flowers.png','10a-shelf-hover-meaning.png','11-inspection-alstroemeria.png'])
    elif i==10:return game(t/duration*2.7,['13-arrangement-before.png','14-arrangement-packed.png','15-checkout-wrapped.png'])
    elif i==11:
        # Folded-colour paper wings close around the flower, then unfold into the next scene.
        q=out(t/1.1);f=ease((t-.5)/3.2);d=ImageDraw.Draw(im)
        for k in range(3):
            off=k*40
            pts=[(lerp(-600,260+off,q),H+50),(lerp(-300,465+off,q),140-off),(640,620),(640,H+80)]
            d.polygon(pts,fill=['#dfc9c6','#c0cdb5','#e6d4ad'][k])
        sprite(im,'flower',640,355,300+f*95,530+f*110,angle=lerp(-12,3,f),shadow=True)
        # Closing paper has an animated hinge, rather than a flat dissolving card.
        fold=math.sin(clamp((t-.5)/3.3)*math.pi/2)
        d=ImageDraw.Draw(im)
        x=lerp(1290,825,fold)
        d.polygon([(x,230),(x+360,80),(780,700),(500,700)],fill='#e7d1c8')
        d.line((x,230,780,700),fill='#c1a29d',width=2)
        if t>4:
            progress=ease((t-4)/(duration-4));x=lerp(-W,W,progress)
            d.polygon([(x-260,-50),(x+150,-50),(x+750,H+50),(x-150,H+50)],fill='#f4e4d4')
        floating_blooms(im,t,4,.18)
    elif i==12:return game(t/duration*2.0,['16-leaving-held-bouquet.png'])
    elif i==13:
        floating_blooms(im,t,6,.14)
        q=out(t/.9)
        sprite(im,'linphoto',270,340,300,440,angle=lerp(16,-5,q),opacity=q,shadow=True)
        sprite(im,'xiaphoto',1010,340,300,440,angle=lerp(-16,5,q),opacity=q,shadow=True)
        sprite(im,'hug',640,420,430,370,shadow=True)
        dash(im,(80,650),(1200,650),t/2.2,'#dbc7be',1)
    elif i in (14,15):
        floating_blooms(im,t+i*.3,5,.13)
        sprigs(im,t,0,.7);sprigs(im,t,1,.7)
        sprite(im,'logo',640,315,550,310,opacity=ease(t/.8) if i==14 else 1)
        if i==14:
            # Irregular paper edge travels across the logo as an ink-on-paper reveal.
            xx=int(lerp(330,960,ease(t/1.8)))
            patch=BG.crop((max(0,xx),170,W,480));im.alpha_composite(patch,(max(0,xx),170))
            dash(im,(470,530),(810,530),(t-.6)/1.9,ROSE,2)
        else:
            txt(im,'晚 熙',(640,505),43,INK,anchor='mm')
            txt(im,'买花章节 Demo',(640,571),23,PLUM,alpha=ease(t/.6),anchor='mm')
            txt(im,'DUSK  /  NIGHT',(640,620),13,'#9b8c8d',alpha=ease(t/.7),anchor='mm')
    return im

# Boundaries are snapped to 30fps. 13 seconds are explicitly marked capture placeholders.
bounds=[0,2.848,6.4,10,14.272,18,21,24,30.267,34.267,38.267,42.267,48.544,50.544,54,57,60]
bounds=[round(x*FPS) for x in bounds]
names=['桌面与片名','林晚','夏熙','两个人同框','相片推进遮罩','实机翻转占位','关系提问','搂肩与回答',
 '六出花擦画','实机选花占位','实机包装占位','花束纸张翻折','实机离店占位','照片回忆','Logo纸面显现','片名收尾']
gameidx={5,9,10,12}
transitions={1:'paper',2:'paper',3:'paper',4:'dissolve',5:'paper',6:'dissolve',7:'paper',8:'flower',9:'paper',10:'paper',11:'paper',12:'paper',13:'dissolve',14:'dissolve',15:'dissolve'}

def frame(n):
    i=min(len(names)-1,next((k for k in range(len(names)) if bounds[k]<=n<bounds[k+1]),15))
    t=(n-bounds[i])/FPS;dur=(bounds[i+1]-bounds[i])/FPS
    im=scene(i,t,dur)
    if i and t<.6:
        q=ease(t/.6);prev=scene(i-1,(bounds[i]-bounds[i-1])/FPS-.033,(bounds[i]-bounds[i-1])/FPS)
        if transitions[i]=='dissolve':im=Image.blend(prev,im,q)
        else:
            # Jagged paper-edge mask with a narrow shaded crease.
            mask=Image.new('L',(W,H));d=ImageDraw.Draw(mask);x=-80+(W+160)*q
            pts=[(0,0),(x,0)]+[(x+9*math.sin(y*.05)+y*.11,y) for y in range(0,H+20,16)]+[(0,H)]
            d.polygon(pts,fill=255);im=Image.composite(im,prev,mask)
            if .02<q<.98:
                d=ImageDraw.Draw(im);d.line([(x+9*math.sin(y*.05)+y*.11,y) for y in range(0,H+20,10)],fill='#d5c1b2',width=2)
    # Reserve a short paper-coloured fade, entirely inside the original 60s.
    if n<16:im=Image.blend(BG,im,ease(n/16))
    if n>1782:im=Image.blend(im,BG,ease((n-1782)/17))
    return im.convert('RGB')

def save_docs():
    shots=[]
    for i,name in enumerate(names):
        shots.append({'镜头':i+1,'内容':name,'入点秒':bounds[i]/FPS,'出点秒':bounds[i+1]/FPS,'时长秒':(bounds[i+1]-bounds[i])/FPS,'类型':'截图示意，实机待录' if i in gameidx else '素材合成与动效'})
    (OUT/'镜头表.json').write_text(json.dumps(shots,ensure_ascii=False,indent=2),encoding='utf-8')
    with (OUT/'镜头表.csv').open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(shots[0]));w.writeheader();w.writerows(shots)
    (OUT/'素材校验.json').write_text(json.dumps(SOURCES,ensure_ascii=False,indent=2),encoding='utf-8')
    checks={'version':'V04','duration_seconds':60,'frames':1800,'fps':30,'size':[W,H],
       'music':'WanxiOriginalV2.mp3','source_music_seconds':60.037,'music_loops':1,'music_time_stretch':False,
       'gameplay_placeholder_seconds':sum(bounds[i+1]-bounds[i] for i in gameidx)/FPS,
       'compositing_seconds':sum(bounds[i+1]-bounds[i] for i in range(16) if i not in gameidx)/FPS,
       'gameplay_status':'Not a new runtime capture. All four slots continuously labelled screenshot placeholders.'}
    (OUT/'交付核对.json').write_text(json.dumps(checks,ensure_ascii=False,indent=2),encoding='utf-8')

if __name__=='__main__':
    mode=sys.argv[1] if len(sys.argv)>1 else 'samples'
    if mode=='samples':
        times=[1.9,4.8,8.4,12.5,16.0,19.8,22.8,27.0,32.6,36.4,40.3,45.5,49.6,52.5,55.8,58.4]
        sheet=Image.new('RGB',(1280,4*210+70),PAPER);d=ImageDraw.Draw(sheet)
        d.text((20,12),'晚熙 · V04 动效成片预览 / 60秒 / 实机占位13秒',font=font(23,True),fill=INK)
        for k,t in enumerate(times):
            fr=frame(round(t*FPS));fr.save(OUT/'预览帧'/f'{k+1:02}_{t:.1f}s.jpg',quality=93)
            x=k%4*320;y=60+k//4*210;sheet.paste(fr.resize((320,180),R.LANCZOS),(x,y))
            d.text((x+8,y+183),f'{t:04.1f}s  {names[k]}',font=font(14),fill=INK)
        sheet.save(OUT/'预览联系表.jpg',quality=94)
        for n in range(60):frame(n).save(OUT/'frames'/f'{n:05}.jpg',quality=92,subsampling=0)
    else:
        for n in range(1800):
            dest=OUT/'frames'/f'{n:05}.jpg'
            if not dest.exists():frame(n).save(dest,quality=92,subsampling=0)
            if n%150==0:print(f'RENDER {n}/1800',flush=True)
    save_docs();print('RENDER_COMPLETE '+mode,flush=True)
