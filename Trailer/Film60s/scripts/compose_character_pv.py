from pathlib import Path
import json,csv,shutil,hashlib,zipfile,math
from PIL import Image,ImageDraw,ImageFont,ImageOps
from reportlab.pdfgen import canvas
from reportlab.lib.utils import ImageReader

ROOT=Path(__file__).resolve().parents[1];PROJECT=ROOT.parents[1]
OUT=ROOT/'V03_人物转场优先'
RES=PROJECT/'GameDemo/Wanxi/Assets/Resources'
QA=PROJECT/'GameDemo/QA-StudioLife/1600x900'
V2=ROOT/'V02_60秒原曲版'
for p in [OUT,OUT/'图板',OUT/'分镜关键帧',OUT/'素材',OUT/'分析',OUT/'output/pdf']:
    p.mkdir(parents=True,exist_ok=True)
INK='#374652';MUTED='#778184';PAPER='#F6F1E7';WHITE='#FFFEFA';LINE='#D8D4C9'
COLORS={'实机待录':'#5F8278','人物展示':'#AC6F7C','转场预留':'#A17F48','开场片名':'#6B7691'}
fonts={}
def font(n,b=False):
    if (n,b) not in fonts:fonts[n,b]=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc' if b else 'C:/Windows/Fonts/msyh.ttc',n)
    return fonts[n,b]
def text(d,xy,s,n=32,c=INK,b=False):d.text(xy,s,font=font(n,b),fill=c)
def wrap(d,xy,s,w,n=29,c=INK,maxlines=2):
    lines=[];line=''
    for char in s:
        if d.textlength(line+char,font=font(n))>w:lines.append(line);line=char
        else:line+=char
    if line:lines.append(line)
    if len(lines)>maxlines:raise ValueError('Text overflow: '+s)
    for i,line in enumerate(lines):text(d,(xy[0],xy[1]+i*n*1.4),line,n,c)
def tag(d,x,y,s,c,w=500,n=26):
    box=font(n).getbbox(s);h=max(48,box[3]-box[1]+20)
    d.rounded_rectangle((x,y,x+w,y+h),radius=8,fill=c)
    text(d,(x+14,y+(h-box[3]+box[1])/2-box[1]),s,n,WHITE)
def tc(t):
    f=round(t*30);m,f=divmod(f,1800);s,f=divmod(f,30);return f'{m:02}:{s:02}:{f:02}'
def short(t):return f'{int(t)//60:02}:{t%60:04.1f}'

sources={};images={}
def source(path,category):
    path=Path(path);dest=OUT/'素材'/category/path.name;dest.parent.mkdir(exist_ok=True)
    digest=hashlib.sha256(path.read_bytes()).hexdigest()
    if not dest.exists():shutil.copy2(path,dest)
    assert hashlib.sha256(dest.read_bytes()).hexdigest()==digest
    sources[str(dest.relative_to(OUT))]={'source':str(path.relative_to(PROJECT)),'sha256':digest,'bytes':path.stat().st_size}
    return dest
layers=RES/'Chapter02Layers'
front=source(layers/'front.png','团队人物原画')
hug=source(layers/'hug.png','团队人物原画')
heart=source(layers/'heart.png','团队人物原画')
catalog=source(layers/'catalog.json','团队人物原画')
entries={x['id']:x for x in json.loads(catalog.read_text(encoding='utf-8-sig'))['entries']}
linphoto=source(PROJECT/'GameDemo/Wanxi/Assets/ArtLibrary/black-photo.png','团队照片原画')
xiaphoto=source(PROJECT/'GameDemo/Wanxi/Assets/ArtLibrary/red-photo.png','团队照片原画')
flower=source(RES/'CartoonFlowers/flower-alstroemeria.png','花材')
flower_catalog=source(RES/'CartoonFlowers/catalog.json','花材')
flower_entries={x['id']:x for x in json.loads(flower_catalog.read_text(encoding='utf-8-sig'))['entries']}
logo=source(RES/'GameArt/logo.jpg','团队原画')
desk=source(RES/'HomeLayout/desk-layout.png','团队原画')

def imread(p):
    key=str(p)
    if key not in images:images[key]=Image.open(p).convert('RGBA')
    return images[key].copy()
def paste(im,p,box,region=None,angle=0,trim=False):
    pic=imread(p)
    if region:
        e=entries[region];pic=pic.crop((e['x'],e['y'],e['x']+e['w'],e['y']+e['h']))
    if trim:
        bbox=pic.getchannel('A').getbbox()
        if bbox:pic=pic.crop(bbox)
    x,y,w,h=box;pic=ImageOps.contain(pic,(int(w),int(h)),Image.Resampling.LANCZOS)
    if angle:pic=pic.rotate(angle,resample=Image.Resampling.BICUBIC,expand=True)
    im.alpha_composite(pic,(int(x+(w-pic.width)/2),int(y+(h-pic.height)/2)))
def petal(im,box):
    pic=imread(flower);e=flower_entries['flower-alstroemeria'];pic=pic.crop((e['x'],e['y'],e['x']+e['w'],e['y']+e['h']))
    x,y,w,h=box;pic=ImageOps.contain(pic,(int(w),int(h)),Image.Resampling.LANCZOS)
    im.alpha_composite(pic,(int(x+(w-pic.width)/2),int(y+(h-pic.height)/2)))
def arrow(d,start,end,c=INK,width=5):
    d.line((*start,*end),fill=c,width=width)
    a=math.atan2(end[1]-start[1],end[0]-start[0]);r=20
    pts=[end,(end[0]-r*math.cos(a-.5),end[1]-r*math.sin(a-.5)),(end[0]-r*math.cos(a+.5),end[1]-r*math.sin(a+.5))]
    d.polygon(pts,fill=c)
def paper(im,box,fill=WHITE):
    x,y,w,h=box;d=ImageDraw.Draw(im)
    d.rounded_rectangle((x+12,y+14,x+w+12,y+h+14),radius=18,fill='#E0D8CA')
    d.rounded_rectangle((x,y,x+w,y+h),radius=18,fill=fill,outline=LINE,width=2)

# User request: keep 60 s, reduce gameplay and reserve time for the team's own effects.
raw=[0,2.848,6.4,10,14,18,22,26,30.267,34,40,46,49,51,54,57,60]
bounds=[round(t*30)/30 for t in raw]
definitions=[
 ('桌面展开','开场片名','desk','桌面从纸底逐层显现，镜头轻推向照片。','照片边缘接下一镜；片头包含在60秒内。'),
 ('林晚 / 人物展示','人物展示','lin','用团队手绘林晚人物做大幅展示，姓名缓缓写入。','前景照片与人物以不同速度移动，留停稳时间。'),
 ('夏熙 / 人物展示','人物展示','xia','夏熙人物从另一侧进入，保留表情与衣着细节。','跟前镜同向接力，人物停住后再推进。'),
 ('两个人，同一张纸','人物展示','duo','两个人物同框，分层轻微横移，给关系留白。','原照片叠在纸边，用轻视差连接人物。'),
 ('自制转场 A / 相片遮罩','转场预留','wipe-photo','预留4秒做相片放大、纸边遮满与画面揭开。','素材接力到实机入口；转场完整计入本镜。'),
 ('短实机 / 人物翻转','实机待录','08b-independent-card-turns.png','只录错拍翻转与搂肩落定，保留动作连续性。','约4秒后离开游戏界面，回人物纸面展示。'),
 ('一句话前的距离','人物展示','question','两个人物分开排，已确认的关系提问落在留白中。','音乐轻段放慢横移；纸条文字逐字出现。'),
 ('搂肩 / 表情停留','人物展示','hug','团队搂肩原画放大，留出爱心与表情的呼吸。','以慢推近和轻溶解完成，不用长段录屏。'),
 ('自制转场 B / 花朵擦画','转场预留','wipe-flower','预留约3.7秒，让六出花前景扫过并揭开花架。','花枝轮廓做遮罩，接选花实机，花材保持一致。'),
 ('短实机 / 选花反馈','实机待录','11-inspection-alstroemeria.png','悬停、选择六出花、展示反馈，节奏紧凑。','只留一个完整选择动作，切点跟配乐抬起。'),
 ('短实机 / 包装交互','实机待录','14-arrangement-packed.png','用6秒展示一次拖动、换纸、打包的关键反馈。','动作完成态接纸张遮罩，不展示整段流程。'),
 ('自制转场 C / 纸张合拢','转场预留','wipe-paper','预留3秒做衬纸合拢、色纸层叠与画面揭开。','花枝形状延续到离店花束，衔接前后镜。'),
 ('短实机 / 带花离店','实机待录','16-leaving-held-bouquet.png','只保留2秒人物带同一束花离店的动画落点。','完成即出，转回照片与人物，避免继续铺流程。'),
 ('照片与人物 / 情绪收尾','人物展示','memory','用原照片与团队搂肩原画收束，留3秒安静画面。','照片轻轻停稳，以0.6秒溶解进入片名。'),
 ('Logo / 自制显现','开场片名','logo','现有Logo逐笔或纸面揭示，预留3秒自行制作。','跟随原曲尾段减速，不增加额外片尾时长。'),
 ('晚熙 / 买花章节 Demo','开场片名','end','片名与Demo信息保留3秒，最后渐淡。','在01:00结束；原曲只播放一次。')
]
shots=[];frames={}
for i,(title,kind,key,action,transition) in enumerate(definitions):
    s={'id':f'S{i+1:02}','title':title,'kind':kind,'source_key':key,'start':bounds[i],'end':bounds[i+1],'duration':bounds[i+1]-bounds[i],
       'timecode_in':tc(bounds[i]),'timecode_out':tc(bounds[i+1]),'action':action,'transition':transition,
       'status':'待录实机动画，现有QA截图占位' if kind=='实机待录' else '现有素材排版与后期动效设计，非录屏'}
    s['music_in']=s['timecode_in'];s['music_out']=s['timecode_out']
    s['music_section']='展开' if s['start']<22 else ('轻段' if s['start']<34 else ('抬起' if s['start']<51 else '回落'))
    im=Image.new('RGBA',(1920,1080),'#F8F1E5');d=ImageDraw.Draw(im)
    if kind=='实机待录':
        p=source(QA/key,'实机截帧');paste(im,p,(0,0,1920,1080));s['frame_sources']=[str(p.relative_to(OUT))]
    elif key=='desk':
        paste(im,desk,(0,0,1920,1080));s['frame_sources']=[str(desk.relative_to(OUT))]
    elif key=='lin':
        paper(im,(155,85,750,920));paste(im,front,(240,115,560,855),'front-lin')
        text(d,(1070,350),'林晚',110,INK,True);text(d,(1080,505),'LIN WAN',42,MUTED)
        d.line((1080,590,1690,590),fill=LINE,width=3);paste(im,linphoto,(1440,640,315,330),angle=-5,trim=True)
        s['frame_sources']=[str(front.relative_to(OUT)),str(linphoto.relative_to(OUT))];s['layout_region']='front-lin: existing game catalog viewport'
    elif key=='xia':
        paper(im,(1015,85,750,920));paste(im,front,(1120,115,560,855),'front-xia')
        text(d,(255,350),'夏熙',110,INK,True);text(d,(266,505),'XIA XI',42,MUTED)
        d.line((265,590,870,590),fill=LINE,width=3);paste(im,xiaphoto,(195,640,315,330),angle=5,trim=True)
        s['frame_sources']=[str(front.relative_to(OUT)),str(xiaphoto.relative_to(OUT))];s['layout_region']='front-xia: existing game catalog viewport'
    elif key in ('duo','question'):
        paper(im,(130,95,1660,880));paste(im,front,(280,195,600,720),'front-xia');paste(im,front,(1050,195,600,720),'front-lin')
        if key=='duo':
            paste(im,linphoto,(40,45,270,315),angle=9,trim=True);paste(im,xiaphoto,(1610,45,270,315),angle=-8,trim=True)
        else:
            d.rounded_rectangle((480,75,1440,205),radius=15,fill=WHITE,outline=LINE,width=3)
            text(d,(590,102),'你们是什么关系呀？',64,INK)
        s['frame_sources']=[str(front.relative_to(OUT)),str(linphoto.relative_to(OUT)),str(xiaphoto.relative_to(OUT))]
    elif key=='hug':
        paper(im,(180,90,1560,900));paste(im,hug,(450,130,1010,790),'hug');paste(im,heart,(1420,180,185,190),'heart')
        text(d,(690,925),'其实我们是情侣。',52,INK)
        s['frame_sources']=[str(hug.relative_to(OUT)),str(heart.relative_to(OUT))]
    elif key=='memory':
        paste(im,linphoto,(150,170,490,730),angle=5,trim=True);paste(im,xiaphoto,(1270,150,490,750),angle=-5,trim=True)
        paste(im,hug,(630,250,660,640),'hug');s['frame_sources']=[str(linphoto.relative_to(OUT)),str(xiaphoto.relative_to(OUT)),str(hug.relative_to(OUT))]
    elif key.startswith('wipe-'):
        # A diagrammatic midpoint of the team's reserved compositing interval, not a rendered effect video.
        if key=='wipe-photo':
            paste(im,front,(910,200,750,730),'front-lin');paste(im,xiaphoto,(-100,-130,1190,1340),angle=-8,trim=True)
            d.polygon([(1000,0),(1320,0),(1050,1080),(740,1080)],fill='#EFE4D4')
            arrow(d,(1370,810),(1710,810),COLORS[kind],7)
            steps='相片放大  →  纸边遮满  →  揭开实机'
            s['frame_sources']=[str(front.relative_to(OUT)),str(xiaphoto.relative_to(OUT))]
        elif key=='wipe-flower':
            paste(im,front,(1220,310,520,620),'front-xia');petal(im,(-40,-70,1200,1260))
            d.polygon([(1070,0),(1190,0),(1030,1080),(910,1080)],fill='#F6F1E7')
            arrow(d,(1250,800),(1740,800),COLORS[kind],7);steps='花枝掠过  →  轮廓遮罩  →  揭开花架'
            s['frame_sources']=[str(flower.relative_to(OUT)),str(front.relative_to(OUT))]
        else:
            d.polygon([(90,130),(1060,80),(1400,930),(480,980)],fill='#C8D1B4',outline=LINE,width=3)
            petal(im,(690,90,780,780))
            d.polygon([(1120,140),(1810,90),(1460,1010),(800,940)],fill='#E8D6BD',outline=LINE,width=3)
            arrow(d,(420,720),(750,720),COLORS[kind],7);arrow(d,(1540,740),(1230,740),COLORS[kind],7)
            steps='衬纸合拢  →  遮满画面  →  接离店';s['frame_sources']=[str(flower.relative_to(OUT))]
        d.rounded_rectangle((250,920,1670,1020),radius=14,fill=WHITE)
        text(d,(330,938),steps,40,INK);s['effect_placeholder']=True
    elif key in ('logo','end'):
        # Reuse the already checked exact-logo layout; no redrawn lettering.
        k='S23.png' if key=='logo' else 'S24.png';p=OUT/'分镜关键帧'/('S15.png' if key=='logo' else 'S16.png')
        im=Image.open(p).convert('RGBA');s['frame_sources']=[str(logo.relative_to(OUT))]
    im=im.convert('RGB');p=OUT/'分镜关键帧'/(s['id']+'.png');im.save(p)
    s['keyframe']=str(p.relative_to(OUT));frames[s['id']]=im;shots.append(s)

totals={k:sum(round(s['duration']*30) for s in shots if s['kind']==k)/30 for k in COLORS}
assert totals['实机待录']==18 and sum(totals.values())==60
analysis=json.loads((ROOT/'分析/配乐结构分析.json').read_text(encoding='utf-8'))
assert 60<=analysis['duration_seconds']

def board(n,subset):
    im=Image.new('RGB',(3600,2546),PAPER);d=ImageDraw.Draw(im)
    text(d,(110,64),'晚熙  /  人物与转场优先',72,INK,True)
    text(d,(112,167),'V03  ·  总长60秒  ·  实机18秒 / 30%  ·  人物与后期42秒 / 70%',34,MUTED)
    text(d,(3000,88),f'图板 {n:02} / 03',36,INK,True);d.line((110,234,3490,234),fill=LINE,width=3)
    for j,s in enumerate(subset):
        x=110+j%3*1148;y=280+j//3*1040;c=COLORS[s['kind']]
        d.rounded_rectangle((x-10,y-8,x+1094,y+991),radius=16,fill=WHITE)
        text(d,(x+12,y+12),s['id'],45,c,True);text(d,(x+145,y+18),short(s['start'])+' - '+short(s['end']),35,INK,True)
        im.paste(frames[s['id']].resize((1084,610),Image.Resampling.LANCZOS),(x,y+80));d.rectangle((x,y+80,x+1084,y+690),outline=LINE,width=2)
        tag(d,x+700,y+14,s['kind'],c,w=355,n=25)
        text(d,(x+12,y+714),s['title'],38,INK,True)
        wrap(d,(x+12,y+776),'动作  '+s['action'],1045,29)
        wrap(d,(x+12,y+868),'转场  '+s['transition'],1045,28,MUTED)
        text(d,(x+12,y+962),'配乐  '+s['music_section']+'  /  '+s['kind'],24,MUTED)
    if n==3:
        cards=[('时长比例',['实机动画：18秒 / 4段','人物、转场与片名：42秒','原曲一遍，片头片尾均计入60秒']),
               ('留给你们做后期',['相片遮罩：4秒','花朵擦画：约3.7秒','衬纸合拢：3秒'])]
        for j,(title,lines) in enumerate(cards):
            x=110+(j+1)*1148;y=1320;d.rounded_rectangle((x,y,x+1084,y+980),radius=16,fill=WHITE)
            text(d,(x+55,y+150),title,47,INK,True)
            for k,line in enumerate(lines):wrap(d,(x+55,y+280+k*125),line,960,34,MUTED)
    d.line((110,2400,3490,2400),fill=LINE,width=2)
    text(d,(112,2430),'粉色：人物展示  /  金色：自制转场预留  /  绿色：实机待录  /  蓝色：开场片名',30,MUTED)
    p=OUT/'图板'/f'分镜图板_{n:02}.png';im.save(p);return p
pages=[board(i+1,shots[i*6:(i+1)*6]) for i in range(3)]

im=Image.new('RGB',(2400,1780),PAPER);d=ImageDraw.Draw(im)
text(d,(55,35),'晚熙  /  V03 · 人物与转场优先',58,INK,True)
text(d,(58,118),'总长60秒  ·  实机18秒  ·  人物与后期42秒  ·  原创配乐仅播放一次',27,MUTED)
text(d,(58,158),'粉色：人物展示   金色：转场预留   绿色：实机待录   蓝色：开场片名',22,MUTED)
for i,s in enumerate(shots):
    x=55+i%4*585;y=202+i//4*365
    im.paste(frames[s['id']].resize((550,309),Image.Resampling.LANCZOS),(x,y));d.rectangle((x,y,x+550,y+309),outline=COLORS[s['kind']],width=4)
    text(d,(x,y+320),s['id']+' '+s['title'],22,INK,True);text(d,(x+355,y+322),short(s['start'])+'-'+short(s['end']),20,MUTED)
contact=OUT/'图板/16镜头一览.png';im.save(contact)

im=Image.new('RGB',(3600,2000),PAPER);d=ImageDraw.Draw(im)
text(d,(110,75),'晚熙  /  人物与自制转场优先',78,INK,True)
text(d,(112,205),'V03  ·  原曲60.037秒  ·  成片60秒  ·  原曲一遍  ·  不增加片头片尾时长',37,MUTED)
text(d,(112,335),'18 秒实机  /  42 秒人物、转场与片名',65,INK,True)
x0=112;w=3376;y0=500;fine=analysis['energy_250ms'];maximum=max(v['rms'] for v in fine)
d.rounded_rectangle((x0,y0,x0+w,y0+280),radius=14,fill=WHITE)
for v in fine:
    x=x0+v['time']/60*w;a=v['rms']/maximum*120;d.line((x,y0+140-a,x,y0+140+a),fill='#9AADB2',width=4)
for s in shots:
    x1=x0+s['start']/60*w;x2=x0+s['end']/60*w
    d.rectangle((x1,845,x2-4,925),fill=COLORS[s['kind']]);text(d,(x1+9,866),s['id'],25,WHITE)
for t in [0,10,18,22,30,34,40,46,49,51,60]:
    x=x0+t/60*w;text(d,(min(x,3405),950),f'{t:02d}s',25,MUTED)
items=[('人物展示',f'{totals["人物展示"]:.1f} 秒','独立人物、双人构图、搂肩表情和原照片'),
       ('转场预留',f'{totals["转场预留"]:.1f} 秒','相片遮罩、花朵擦画、衬纸合拢'),
       ('实机待录','18.0 秒','人物翻转4秒、选花6秒、包装6秒、离店2秒'),
       ('开场片名',f'{totals["开场片名"]:.1f} 秒','桌面入口、Logo显现与片尾信息')]
for i,(kind,length,note) in enumerate(items):
    y=1085+i*140;tag(d,112,y,kind,COLORS[kind],w=260,n=31)
    text(d,(445,y+3),length,39,INK,True);text(d,(800,y+8),note,35,MUTED)
text(d,(112,1710),'后期动效镜头使用独立原画排版，不以拉长或改标实机截图代替。',34,INK)
text(d,(112,1800),'实机仍为待录占位；转场关键帧为设计中间态，留给团队自行制作。',31,MUTED)
text(d,(112,1890),'音乐轻段更多留给人物与表情；抬起处穿插玩法，尾段回人物与片名。',31,MUTED)
mp=OUT/'图板/00_时长与后期分配.png';im.save(mp)

music=source(ROOT/'素材/音乐/WanxiOriginalV2.mp3','音乐')
analysis['duration_plan']='V03: 60 seconds, single music pass. Gameplay 18 seconds; characters, reserved effects, opening and title 42 seconds.'
analysis['music_play_count']=1;analysis['editorial_loop_seconds']=None;analysis['proposed_shot_boundaries_per_loop']=None;analysis['proposed_shot_boundaries']=bounds
(OUT/'分析/配乐结构分析.json').write_text(json.dumps(analysis,ensure_ascii=False,indent=2),encoding='utf-8')
plan={'version':'v03','film_duration_seconds':60,'fps':30,'total_frames':1800,'music_original_seconds':analysis['duration_seconds'],'music_play_count':1,
      'music_source':str(music.relative_to(OUT)),'category_seconds':totals,'gameplay_ratio':0.3,'captured_video_files':[],'shots':shots}
(OUT/'镜头清单.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf-8')
columns=['id','title','kind','timecode_in','timecode_out','duration','music_section','action','transition','status','keyframe']
with (OUT/'镜头清单.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=columns,extrasaction='ignore');writer.writeheader();writer.writerows(shots)
(OUT/'素材来源与校验.json').write_text(json.dumps(sources,ensure_ascii=False,indent=2),encoding='utf-8')

pdf=OUT/'output/pdf/晚熙_宣传片分镜_V03_人物转场优先.pdf'
c=canvas.Canvas(str(pdf));c.setTitle('晚熙 · 人物与转场优先分镜 V03')
for p in [mp]+pages:
    wi,he=Image.open(p).size;h=1190.55*he/wi;c.setPageSize((1190.55,h));c.drawImage(ImageReader(str(p)),0,0,width=1190.55,height=h);c.showPage()
c.save()
docs=['# 晚熙宣传片 V03：人物与转场优先','',
'总长60秒，不超过60.037秒原曲。原曲仅播放一次，片头片尾均包含在60秒内。',
'','| 类别 | 时长 | 比例 / 用途 |','| --- | --- | --- |',
f'| 实机 | 18秒 | 30%，仅4段 |',f'| 人物展示 | {totals["人物展示"]:.1f}秒 | 独立人物、双人关系、搂肩表情与照片 |',
f'| 自制转场预留 | {totals["转场预留"]:.1f}秒 | 相片遮罩、花朵擦画、衬纸合拢 |',
f'| 开场与片名 | {totals["开场片名"]:.1f}秒 | 桌面入口、Logo与片尾信息 |',
'','## 查看分镜','',
'[16镜一览](图板/16镜头一览.png) · [时长分配](图板/00_时长与后期分配.png) · [PDF](output/pdf/晚熙_宣传片分镜_V03_人物转场优先.pdf)',
'','## 四处短实机','',
'- 18–22秒：人物翻转，4秒。',
'- 34–40秒：选花与反馈，6秒。',
'- 40–46秒：拖放、换纸与打包，6秒。',
'- 49–51秒：带花离店，2秒。',
'','## 留给团队做后期','',
'- 14–18秒：相片放大、纸边遮满、揭开实机，完整预留4秒。',
'- 约30.27–34秒：六出花前景扫过，用轮廓遮罩接到选花界面，约3.7秒。',
'- 46–49秒：衬纸层叠并合拢遮住画面，接离店花束，3秒。',
'- 2.83–14秒与22–约30.27秒：优先给独立人物、双人立绘与表情停留；51–54秒回原照片和人物。',
'- 54–60秒：预留Logo显现、片名静留和淡出。以上时间全部计入60秒，不延长音乐。',
'','人物展示优先使用已入库的团队手绘正面、搂肩与照片原画。独立人物沿用游戏catalog中front-lin/front-xia的视窗；未重绘角色、未修改原PNG。关键帧只是静态构图，视差、滑入、遮罩等交给后期制作。',
'',
'绿色实机格仍是现有QA截帧占位，本轮没有新录MP4。金色转场格明确标为设计中间态，不是已完成特效；人物展示使用独立原画重新排版，没有把长段实机改标成后期。',
'',
'音乐轻段（约23–34秒）留给人物与搂肩表情，34秒后抬起对应选花、包装；尾段回人物与片名。切点仍需听音核对，0–60秒连续覆盖。',
'',
'三支参考PV仍未能播放核对；本稿转场为项目自制提案。只保留已确认的两句角色对白；花束主线保持六出花及同款衬纸。',
'','## 镜头表','','| 镜头 | 时间 MM:SS:FF | 类型 | 内容 | 后期 / 动作 |','| --- | --- | --- | --- | --- |']
for s in shots:docs.append(f'| {s["id"]} | {s["timecode_in"]} - {s["timecode_out"]} | {s["kind"]} | {s["title"]} | {s["action"]} {s["transition"]} |')
(OUT/'README.md').write_text('\n'.join(docs)+'\n',encoding='utf-8')
assert shots[0]['start']==0 and shots[-1]['end']==60
assert all(abs(a['end']-b['start'])<1e-8 for a,b in zip(shots,shots[1:]))
assert sum(round(s['duration']*30) for s in shots)==1800
(OUT/'交付核对.json').write_text(json.dumps({'music_seconds':analysis['duration_seconds'],'film_seconds':60,'music_play_count':1,'total_frames':1800,'shot_count':16,'gameplay_shot_count':4,'gameplay_seconds':18,'other_seconds':42,'category_seconds':totals,'new_recorded_video_count':0},ensure_ascii=False,indent=2),encoding='utf-8')
(ROOT/'当前版本.md').write_text('# 当前版本：V03，人物与转场优先\n\n60秒，实机18秒，人物及后期42秒。原曲一次，不超过音乐长度。\n\n[查看V03](V03_人物转场优先/README.md)\n',encoding='utf-8')
notice='> **此V02已由[V03：人物与转场优先](../V03_人物转场优先/README.md)替代：实机18秒，其余42秒，总长仍为60秒。**\n\n'
# Superseded V02 files were intentionally removed during latest-only cleanup.
top=(ROOT/'README.md').read_text(encoding='utf-8')
latest='> **当前采用[V03：人物与转场优先](V03_人物转场优先/README.md)：总长60秒，实机18秒，人物与后期42秒。**\n\n'
if not top.startswith(latest):(ROOT/'README.md').write_text(latest+top,encoding='utf-8')
zip_path=PROJECT/'outputs/晚熙_宣传片分镜_V03_人物转场优先.zip'
zip_path.parent.mkdir(parents=True,exist_ok=True)
with zipfile.ZipFile(zip_path,'w',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
    for p in sorted(OUT.rglob('*')):
        if p.is_file():z.write(p,Path(OUT.name)/p.relative_to(OUT))
with zipfile.ZipFile(zip_path) as z:assert z.testzip() is None
print(json.dumps({'shots':16,'duration':60,'category_seconds':totals,'pdf':str(pdf),'zip':str(zip_path)},ensure_ascii=False,indent=2))
