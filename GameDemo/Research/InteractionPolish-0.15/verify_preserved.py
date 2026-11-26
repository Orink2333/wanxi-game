from pathlib import Path
from zipfile import ZipFile
import hashlib,json
root=Path(__file__).resolve().parents[2]
archive=root/'Wanxi-StudioLife-0.14-UnityProject.zip'
prefix='Wanxi-GameDemo/Wanxi/'
folders=('Assets/Resources/Chapter02Layers/','Assets/Resources/StoryboardTeam/',
         'Assets/Resources/FloristPolish/','Assets/Resources/CartoonFlowers/',
         'Assets/Resources/HomeLayout/','Assets/Resources/Music/','Assets/Resources/Sounds/')
scripts=['StoryboardChapter.cs','StoryboardFlorist.cs','LayeredPrologue.cs','LayeredAftermath.cs',
         'BouquetState.cs','BouquetView.cs','ChapterOpening.cs','HomeDesk.cs','OpeningSequence.cs',
         'DeskClock.cs','NotebookCategoryTurn.cs','NotebookFoley.cs','GameShell.cs']
checked=0;changed=[]
with ZipFile(archive) as z:
    for name in z.namelist():
        if not name.startswith(prefix):continue
        rel=name[len(prefix):]
        if not(rel.startswith(folders) or rel in ['Assets/Shell/Runtime/'+s for s in scripts]):continue
        p=root/'Wanxi'/rel
        if not p.is_file() or hashlib.sha256(p.read_bytes()).digest()!=hashlib.sha256(z.read(name)).digest():changed.append(rel)
        checked+=1
title=root/'Wanxi/Assets/Resources/GameArt/chapter_1.jpg'
original=root.parent/'桌面排版工作台/美术资产_最终版_2026-11-07/附加资产_Logo_章节_UI/chapter_1.jpg'
exact_title=hashlib.sha256(title.read_bytes()).digest()==hashlib.sha256(original.read_bytes()).digest()
report=dict(baseline=archive.name,protected_files=checked,changed=changed,exact_team_title=exact_title,
            intentional_changes=['first-act title and interactions','live notebook motion replacing old video player'])
(Path(__file__).parent/'preserved-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
assert not changed and exact_title,report
print(json.dumps(report,ensure_ascii=False))
