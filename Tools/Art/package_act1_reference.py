from pathlib import Path
import json,csv,shutil,hashlib,zipfile,math,html
from PIL import Image,ImageDraw,ImageFont,ImageOps

ROOT=Path(__file__).resolve().parents[2]
TITLE='第一幕_林晚独自生活_美术参考_2026-12-01'
OUT=ROOT/'Art/Deliveries'/TITLE
REVIEW=ROOT/'Art/Reviews/第一幕_独自生活_2026-11-24'
RES=ROOT/'GameDemo/Wanxi/Assets/Resources'
STUDIO=RES/'StudioLife';QA=ROOT/'GameDemo/QA-StudioLife/1600x900'
for d in ['00_预览总览','01_完整原图','02_人物道具单件参考','03_UI与章节标题','04_第一幕实机截图','05_来源与说明','06_参考字体']:(OUT/d).mkdir(parents=True,exist_ok=True)
INK='#624E42';MUTED='#9B8170';PAPER='#FAF0E2';WHITE='#FFFDFA'
fontpath=Path('C:/Windows/Fonts/msyh.ttc')
def font(size,bold=False):return ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc' if bold else str(fontpath),size)
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
records=[]
def original(source,rel,label,kind,origin):
    target=OUT/rel;target.parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(source,target)
    assert digest(source)==digest(target)
    size=Image.open(target).size if target.suffix.lower() in ['.png','.jpg','.jpeg'] else ('','')
    records.append({'文件':str(Path(rel)),'名称':label,'类别':kind,'来源类型':origin,'处理':'原字节复制',
      '源路径':str(source.relative_to(ROOT)),'宽':size[0],'高':size[1],'SHA256':digest(target)})
    return target
def derived(im,rel,label,source,process):
    target=OUT/rel;target.parent.mkdir(parents=True,exist_ok=True);im.save(target)
    records.append({'文件':str(Path(rel)),'名称':label,'类别':'裁切参考图','来源类型':'从现有原图导出','处理':process,
      '源路径':str(source.relative_to(ROOT)),'宽':im.width,'高':im.height,'SHA256':digest(target)})
    return target

artnames={
 '00-six-shots-review':('00_六镜构图总览','六镜构图草案'),
 '01-room-background':('01_房间背景','场景背景'),
 '02-desktop-background':('02_桌面背景','场景背景'),
 '03-lin-seated':('03_林晚_坐姿工作','人物原图'),
 '04-lin-window':('04_林晚_转头望窗','人物原图'),
 '05-lin-door':('05_林晚_望向门口','人物原图'),
 '06-desk-chair-layers':('06_桌椅图集','分层道具图集'),
 '07-interactive-props':('07_互动道具图集','互动道具图集'),
 '08-book-and-hands':('08_画册与手部图集','分层道具图集')}
full=[]
for key,(name,kind) in artnames.items():
    source=REVIEW/(key+'.png') if key.startswith('00') else STUDIO/(key+'.png')
    if not key.startswith('00'):
        assert digest(source)==digest(REVIEW/(key+'.png')),'Runtime source changed; review separately'
    path=original(source,'01_完整原图/'+name+'.png',name,kind,'现有AI辅助生成稿；团队美术参考')
    full.append((path,name,kind))

cn={'room':'房间背景','surface':'桌面背景','lin-work':'林晚_坐姿工作','lin-window':'林晚_转头望窗',
 'lin-door':'林晚_望向门口','desk':'桌子前景','chair':'椅子','lamp-off':'台灯_关闭','lamp-on':'台灯_开启',
 'note':'便签','brush':'画笔','tape':'胶带','cup':'画具杯','book-open':'画册_打开','book-closed':'画册_合上',
 'hand-brush':'执笔的手','hands-close':'合上画册的双手'}
entries=json.loads((STUDIO/'catalog.json').read_text(encoding='utf-8-sig'))['entries']
parts=[]
for e in entries:
    if not e['cut']:continue
    source=STUDIO/(e['file']+'.png');im=Image.open(source).convert('RGBA');w,h=im.size
    x0=round(e['x']*w);x1=round((e['x']+e['w'])*w)
    y0=round((1-e['y']-e['h'])*h);y1=round((1-e['y'])*h)
    assert 0<=x0<x1<=w and 0<=y0<y1<=h
    crop=im.crop((x0,y0,x1,y1))
    assert abs(crop.width/crop.height-e['aspect'])<.025
    path=derived(crop,'02_人物道具单件参考/'+cn[e['id']]+'.png',cn[e['id']],source,
      '仅按运行时UV矩形裁切；保留源像素/纸底/alpha，未复刻实时材质去底')
    parts.append((path,cn[e['id']],'按游戏使用区域导出'))
# The drawing interaction reuses this exact window region of the room texture.
source=STUDIO/'01-room-background.png';im=Image.open(source).convert('RGBA');w,h=im.size
crop=im.crop((round(.075*w),round((1-.26-.47)*h),round((.075+.19)*w),round((1-.26)*h)))
path=derived(crop,'02_人物道具单件参考/小画_窗景底稿参考.png','小画_窗景底稿',source,'按绘画页使用的UV区域裁切；绘画显现为运行时效果')
parts.append((path,'小画_窗景底稿','绘画互动的底稿区域'))

ui=original(STUDIO/'phase1-icons.png','03_UI与章节标题/第一阶段_线稿UI_完整原图.png','第一阶段线稿UI','团队UI原画','团队手绘')
title=original(RES/'GameArt/chapter_1.jpg','03_UI与章节标题/CHAPTER_1_团队原画.jpg','CHAPTER 1','团队章节标题原画','团队手绘')
logo=original(RES/'GameArt/logo.jpg','03_UI与章节标题/Logo_团队原画.jpg','Dusk Night Logo','共用Logo参考','团队手绘')
rects=[(67,190,167,167),(260,207,178,134),(490,183,116,173),(643,182,116,171),(792,180,158,174),
       (69,409,168,133),(282,382,148,171),(466,410,145,130),(632,407,129,137)]
iconnames=['刷新','左箭头','上箭头','下箭头','音符','右箭头','垃圾桶','确认','关闭'];uiitems=[]
im=Image.open(ui).convert('RGBA')
for name,(x,y,w,h) in zip(iconnames,rects):
    p=derived(im.crop((x,y,x+w,y+h)),'03_UI与章节标题/单件图标/'+name+'.png',name,STUDIO/'phase1-icons.png','按游戏图标区域裁切；保留暖纸底，不冒充透明成品')
    uiitems.append((p,name,'第一阶段 · 团队原画切片'))

screens=[]
for source in sorted(QA.glob('studio-*.png')):
    if '-00' in source.name:label='第一幕章节标题'
    elif '-01' in source.name:label='开灯与便签所在的房间'
    elif '-02' in source.name:label='便签与交互提示'
    elif '-03' in source.name:label='整理三件画具'
    elif '-04' in source.name:label='绘画与局部线稿显现'
    elif '-05' in source.name:label='转头望窗与收起画册'
    else:label='敲门与望向门口'
    p=original(source,'04_第一幕实机截图/'+source.name,label,'当前游戏实机截图','现有QA留档截图；非新录制')
    screens.append((p,label,source.stem))
selected=['studio-01b-lamp-on.png','studio-02-note-open.png','studio-03b-tools-placed.png',
          'studio-04b-finished-sketch.png','studio-05-looking-window.png','studio-06-door-knock.png']
selectedshots=[next(x for x in screens if x[0].name==name) for name in selected]

for source,filename in [(STUDIO/'catalog.json','运行切片坐标_catalog.json'),
 (REVIEW/'generation-records.json','原始生成来源记录_历史路径.json'),
 (REVIEW/'审核说明.txt','初稿审核说明_历史状态.txt'),
 (ROOT/'GameDemo/Research/美术分期规则.md','美术分期规则_项目原文.md')]:
    original(source,'05_来源与说明/'+filename,filename,'来源文件','现有项目记录')
fontsrc=RES/'Fonts/LXGWWenKaiLite-Regular.ttf'
original(fontsrc,'06_参考字体/LXGWWenKaiLite-Regular.ttf','霞鹜文楷轻便版','游戏参考字体','OFL许可字体')
original(RES/'Fonts/OFL.txt','06_参考字体/OFL.txt','字体许可证','第三方许可','OFL')

def board(filename,heading,subheading,items,columns=3,cellw=690,cellh=470):
    width=columns*cellw+100;rows=math.ceil(len(items)/columns);height=180+rows*cellh+60
    image=Image.new('RGB',(width,height),PAPER);d=ImageDraw.Draw(image)
    d.text((50,34),heading,font=font(47,True),fill=INK)
    d.text((52,105),subheading,font=font(24),fill=MUTED)
    for i,(p,label,detail) in enumerate(items):
        x=50+(i%columns)*cellw;y=180+(i//columns)*cellh
        d.rounded_rectangle((x,y,x+cellw-25,y+cellh-26),radius=12,fill=WHITE)
        pic=Image.open(p).convert('RGBA');pic=ImageOps.contain(pic,(cellw-57,cellh-137),Image.Resampling.LANCZOS)
        # A plain warm background keeps original transparent pencil assets visible.
        image.paste(pic,(x+(cellw-25-pic.width)//2,y+14+(cellh-137-pic.height)//2),pic)
        d.text((x+16,y+cellh-104),label,font=font(28,True),fill=INK)
        d.text((x+16,y+cellh-61),detail[:43],font=font(18),fill=MUTED)
    target=OUT/'00_预览总览'/filename;image.save(target);return target

boards=[board('01_完整原图总览.jpg','晚熙 · 第一幕美术原图','林晚独自生活  /  暖色纸底 · 单色铅笔线  /  原文件均保留',full),
 board('02_人物道具单件总览.jpg','晚熙 · 第一幕人物与道具','以下为现有图集的显示区域裁切参考，保留原像素与纸底',parts,columns=4,cellw=520,cellh=450),
 board('03_UI图标总览.jpg','晚熙 · 第一阶段 UI','团队原画  /  仅裁切供查看  /  暖纸底仍保留',uiitems,columns=3,cellw=520,cellh=360),
 board('04_六个场景实机参考.jpg','晚熙 · 第一幕六景实机参考','现有 0.23 QA 截图  /  观看排版、层次和遮挡关系',selectedshots,columns=2,cellw=960,cellh=650)]

style='''晚熙｜第一幕「林晚独自生活」美术参考包
整理日期：2026-12-01；依据本地最新版 0.23 工程。

范围：第一幕 A01-S01 至 A01-S06。「靠近（第一至三章）」是旧版分幕描述，
本包按当前九幕脑图和现有第一幕章节整理，不混入买花章的水彩素材。

怎么查看：先看 00_预览总览，再打开 01_完整原图。单件参考、UI 和实机图单独分类。
原图 9 张（含六镜构图草案）；第一幕游戏切片在 02；线稿 UI、CHAPTER 1 和共用 Logo 在 03。
04 中收齐现有的 studio-* 第一幕实机截图，包含灯、便签、画具、绘画、望窗和敲门等状态。

画风：暖黄纸面、可可/棕色单色铅笔线。夏熙出现之前保持这一阶段的克制色彩。
林晚的人物参考有坐姿工作、转头望窗、望向门口三种原图；不要换成买花章的淡水彩成稿。
第一阶段 UI 采用团队提供的铅笔线稿原图；章节标题与 Logo 同为团队原画，保留原版。

来源与状态：八张场景/人物/道具 PNG 来自此前内置 image_gen 的已留档生成稿，
本次已逐一与当前游戏 StudioLife 的八张 PNG 核对哈希，内容相同。
六镜总览是历史构图草案，不应视为当前实机逐像素排版。
历史 generation-records.json 和审核说明含旧的文件路径、待审核标签；当前接入情况以本包实机截图为准。

裁切说明：02 依据运行时 catalog 的 UV 区域导出，03 的图标按实际图标区域导出。
这些是方便美术查阅的源像素裁片，不是重新绘制，也没有复刻游戏材质的去底、柔边、光照处理。
请不要把纸底裁片当作已精修透明 PNG。背景、图集完整原文件全部保留在 01。
小画窗景底稿是游戏借用房间背景的区域；实际显现、光晕、文字、按钮和描画蒙版由运行时生成，
没有独立手绘源图的部分以实机截图为参考，不虚构补图。

06 附游戏使用的霞鹜文楷轻便版与 OFL 许可证。团队原画未因本次整理而变更授权。
资产清单.csv 可查每份文件的来源、处理方式、尺寸及 SHA-256。
所有原文件保持字节一致，本次不改动游戏工程。
'''
(OUT/'先看这里.txt').write_text(style,encoding='utf-8-sig')
with (OUT/'资产清单.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=list(records[0]));writer.writeheader();writer.writerows(records)
(OUT/'05_来源与说明/本次整理记录.json').write_text(json.dumps(records,ensure_ascii=False,indent=2),encoding='utf-8')

# Inspectable, local-only gallery; the deliverables remain ordinary files.
sections=[('完整原图',full),('人物与道具单件参考',parts),('第一阶段UI',uiitems),('六个场景实机参考',selectedshots)]
body=''
for section,items in sections:
    body+='<h2>'+html.escape(section)+'</h2><div class="grid">'
    for p,label,detail in items:
        rel=p.relative_to(OUT).as_posix();body+='<figure><a href="'+html.escape(rel,quote=True)+'"><img loading="lazy" src="'+html.escape(rel,quote=True)+'"></a><figcaption>'+html.escape(label)+'<small>'+html.escape(detail)+'</small></figcaption></figure>'
    body+='</div>'
page='<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>晚熙第一幕美术参考</title><style>body{background:#faf0e2;color:#624e42;font:17px "Microsoft YaHei",sans-serif;margin:32px auto;max-width:1400px;padding:0 20px}h1{font-size:32px}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(300px,1fr));gap:20px}figure{background:#fffdfa;margin:0;padding:16px;border-radius:12px}img{width:100%;height:260px;object-fit:contain}small{display:block;color:#9b8170;margin-top:8px}a{color:inherit}p{line-height:1.8}</style><h1>晚熙 · 第一幕「林晚独自生活」</h1><p>暖色纸底 / 单色铅笔线。点击图片可打开完整尺寸。裁片保留原像素与纸底，非精修透明成品。全部第一幕实机状态位于 <a href="04_第一幕实机截图/">实机截图目录</a>。</p>'+body+'</html>'
(OUT/'打开美术参考.html').write_text(page,encoding='utf-8')

archive=OUT.parent/(TITLE+'.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(OUT.rglob('*')):
        if p.is_file():z.write(p,Path(TITLE)/p.relative_to(OUT))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for record in records:
        if record['处理']!='原字节复制':continue
        key=(Path(TITLE)/record['文件']).as_posix()
        assert hashlib.sha256(z.read(key)).hexdigest()==record['SHA256']
for path in OUT.rglob('*'):
    if path.suffix.lower() in ['.jpg','.png']:Image.open(path).verify()
stats={'output':str(OUT),'zip':str(archive),'zip_bytes':archive.stat().st_size,'original_artboards':len(full),
 'runtime_cropped_references':len(parts),'ui_icons':len(uiitems),'runtime_screenshots':len(screens),
 'manifest_entries':len(records),'total_files':len([p for p in OUT.rglob('*') if p.is_file()]),'zip_sha256':digest(archive),'zip_test':'PASS','all_images_verify':'PASS'}
(OUT.parent/(TITLE+'_核对.json')).write_text(json.dumps(stats,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(stats,ensure_ascii=False,indent=2))
