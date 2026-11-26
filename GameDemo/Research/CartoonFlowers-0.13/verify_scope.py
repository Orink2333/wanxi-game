from pathlib import Path
from zipfile import ZipFile
import hashlib
import json

research = Path(__file__).resolve().parent
root = research.parents[1]
prefix = 'Wanxi-GameDemo/Wanxi/'
checked, changes = 0, []
with ZipFile(root / 'Wanxi-Florist-0.12-UnityProject.zip') as archive:
    for name in archive.namelist():
        if not name.startswith(prefix):
            continue
        relative = name[len(prefix):]
        protected = (relative.startswith(('Assets/Resources/HomeLayout/', 'Assets/Resources/Music/',
                     'Assets/Resources/Chapter02Layers/', 'Assets/Resources/FloristPolish/',
                     'Assets/StreamingAssets/NotebookFilms/')) or
                     relative.startswith('Assets/Resources/StoryboardTeam/') and relative.endswith('.png') or
                     relative in ['Assets/Shell/Runtime/OpeningSequence.cs', 'Assets/Shell/Runtime/HomeDesk.cs',
                     'Assets/Shell/Runtime/DeskClock.cs', 'Assets/Shell/Runtime/GameShell.cs',
                     'Assets/Shell/Runtime/LayeredPrologue.cs', 'Assets/Shell/Runtime/LayeredAftermath.cs',
                     'Assets/Shell/Runtime/StoryboardChapter.cs', 'Assets/Shell/Runtime/StoryboardFlorist.cs',
                     'Assets/Shell/Runtime/BouquetState.cs', 'Assets/Shell/Runtime/BouquetView.cs',
                     'Assets/Shell/Runtime/NotebookMovie.cs', 'Assets/Shell/Runtime/NotebookFoley.cs',
                     'Assets/Flower/Runtime/WanxiMusic.cs'])
        if not protected:
            continue
        checked += 1
        path = root / 'Wanxi' / relative
        if not path.exists() or path.read_bytes() != archive.read(name):
            changes.append(relative)
assert not changes, changes
assets = json.loads((research / 'installed-art.json').read_text(encoding='utf-8'))
assert len(assets) == 16
for asset in assets:
    assert Path(asset['runtime']).read_bytes() == Path(asset['generated']).read_bytes(), asset['id']
summary = dict(version='0.13.0', protected_files_checked=checked, unexpected_changes=changes,
               generated_assets_copied_unchanged=len(assets),
               preserved='Original character artwork, old flower and reaction originals, 0.12 interface, chapter animation and gameplay, homepage, clock, music and settings films.',
               output_sha256={a['id']: a['sha256'] for a in assets})
(research / 'scope-verification.json').write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps({k:v for k,v in summary.items() if k != 'output_sha256'}, ensure_ascii=False))
