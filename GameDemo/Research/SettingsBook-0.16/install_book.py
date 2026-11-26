from pathlib import Path
from PIL import Image
import json,hashlib,shutil
root=Path(__file__).resolve().parents[2]
src=Path(r'C:/Users/Administrator/.codex/generated_images/01a1ac59-d1cf-7ce2-864e-7c41b6dbdc41/exec-3cd8bdb8-17ff-421a-b67d-cc12240e3435.png')
dest=root/'Wanxi/Assets/Resources/SettingsBook';dest.mkdir(parents=True,exist_ok=True)
shutil.copy2(src,dest/'book-layers.png')
im=Image.open(src).convert('RGBA');w,h=im.size
boxes={'cover':(40,35,680,855),'paper':(685,35,1300,855),'rings':(1390,30,1630,745),
       'tab-display':(1310,750,1465,850),'tab-audio':(1465,750,1585,850),'tab-reading':(1585,750,1740,850)}
entries=[]
for id,box in boxes.items():
    b=im.getchannel('A').crop(box).point(lambda a:255 if a>=242 else 0).getbbox()
    assert b,id
    x0=max(box[0],box[0]+b[0]-2);y0=max(box[1],box[1]+b[1]-2)
    x1=min(box[2],box[0]+b[2]+2);y1=min(box[3],box[1]+b[3]+2)
    entries.append(dict(id=id,x=x0/w,y=1-y1/h,w=(x1-x0)/w,h=(y1-y0)/h,aspect=(x1-x0)/(y1-y0)))
(dest/'catalog.json').write_text(json.dumps(dict(entries=entries),indent=2),encoding='utf-8')
(Path(__file__).parent/'art-record.json').write_text(json.dumps(dict(approved_review='设置书本_封面与内页_待审核.png',approval='User approved in conversation',sha256=hashlib.sha256(src.read_bytes()).hexdigest(),size=[w,h],parts=entries),ensure_ascii=False,indent=2),encoding='utf-8')
print('Installed approved-design atlas unchanged:',len(entries),'independent layers')
