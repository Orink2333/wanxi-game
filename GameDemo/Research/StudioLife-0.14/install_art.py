from pathlib import Path
import json, shutil, hashlib
from PIL import Image

root = Path(__file__).resolve().parents[2]
source = root.parent / '美术审核/第一幕_独自生活_2026-11-24'
dest = root / 'Wanxi/Assets/Resources/StudioLife'
dest.mkdir(parents=True, exist_ok=True)
files = ['01-room-background', '02-desktop-background', '03-lin-seated', '04-lin-window',
         '05-lin-door', '06-desk-chair-layers', '07-interactive-props', '08-book-and-hands']
entries, records = [], []
def entry(id, file, box=None, cut=False):
    im = Image.open(source / (file+'.png')).convert('RGBA')
    w,h=im.size
    if box is None:
        box=(0,0,w,h)
    x0,y0,x1,y1=box
    if cut:
        alpha=im.getchannel('A').crop(box)
        bound=alpha.point(lambda v: 255 if v >= 242 else 0).getbbox()
        assert bound, id
        x0,y0,x1,y1=(x0+bound[0],y0+bound[1],x0+bound[2],y0+bound[3])
        x0=max(box[0],x0-3);y0=max(box[1],y0-3)
        x1=min(box[2],x1+3);y1=min(box[3],y1+3)
    entries.append(dict(id=id,file=file,x=x0/w,y=1-y1/h,w=(x1-x0)/w,h=(y1-y0)/h,
                        aspect=(x1-x0)/(y1-y0),cut=cut))
for file in files:
    src=source/(file+'.png');target=dest/src.name
    shutil.copy2(src,target)
    records.append(dict(file=file,sha256=hashlib.sha256(target.read_bytes()).hexdigest()))
entry('room',files[0]);entry('surface',files[1])
for id,file in zip(['lin-work','lin-window','lin-door'],files[2:5]):entry(id,file,cut=True)
entry('desk',files[5],(0,0,1024,750),True)
entry('chair',files[5],(0,775,1024,1536),True)
for row,names in enumerate([['lamp-off','lamp-on','note'],['brush','tape','cup']]):
    for col,id in enumerate(names):entry(id,files[6],(col*512,row*512,(col+1)*512,(row+1)*512),True)
w,h=Image.open(source/(files[7]+'.png')).size
for row,names in enumerate([['book-open','book-closed'],['hand-brush','hands-close']]):
    for col,id in enumerate(names):entry(id,files[7],(col*(w//2),0 if row==0 else int(h*.59),(col+1)*(w//2),int(h*.56) if row==0 else h),True)
(dest/'catalog.json').write_text(json.dumps(dict(entries=entries),ensure_ascii=False,indent=2),encoding='utf-8')
(Path(__file__).parent/'installed-art.json').write_text(json.dumps(records,indent=2),encoding='utf-8')
print('Copied 8 approved PNGs unchanged; catalogued',len(entries),'independent views.')
