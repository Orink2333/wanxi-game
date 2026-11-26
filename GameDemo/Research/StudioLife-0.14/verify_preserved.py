from pathlib import Path
from zipfile import ZipFile
import hashlib,json
root=Path(__file__).resolve().parents[2]
old=root/'Wanxi-CartoonFlowers-0.13-UnityProject.zip'
prefix='Wanxi-GameDemo/Wanxi/'
folders=('Assets/Resources/Chapter02Layers/','Assets/Resources/StoryboardTeam/',
         'Assets/Resources/FloristPolish/','Assets/Resources/CartoonFlowers/',
         'Assets/Resources/HomeLayout/','Assets/Resources/Music/','Assets/Resources/Sounds/',
         'Assets/StreamingAssets/NotebookFilms/')
scripts=['StoryboardChapter.cs','StoryboardFlorist.cs','LayeredPrologue.cs','LayeredAftermath.cs',
         'BouquetState.cs','BouquetView.cs','ChapterOpening.cs','HomeDesk.cs','OpeningSequence.cs',
         'DeskClock.cs','NotebookMovie.cs','NotebookCategoryTurn.cs','NotebookFoley.cs']
count=0;changed=[]
with ZipFile(old) as z:
    for name in z.namelist():
        if not name.startswith(prefix):continue
        rel=name[len(prefix):]
        if not(rel.startswith(folders) or rel in ['Assets/Shell/Runtime/'+s for s in scripts]):continue
        p=root/'Wanxi'/rel
        if not p.is_file() or hashlib.sha256(p.read_bytes()).digest()!=hashlib.sha256(z.read(name)).digest():changed.append(rel)
        count+=1
report=dict(protected_files=count,changed=changed,source_archive=old.name)
(Path(__file__).parent/'preserved-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
assert not changed,changed
print(json.dumps(report))
