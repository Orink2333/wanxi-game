from pathlib import Path
import hashlib,json
root=Path(__file__).resolve().parents[2]
manifest=json.loads((Path(__file__).parent/'preserved-manifest.json').read_text(encoding='utf-8'))
changed=[]
for record in manifest['files']:
    p=root/'Wanxi'/record['path']
    if not p.exists() or hashlib.sha256(p.read_bytes()).hexdigest()!=record['sha256']:changed.append(record['path'])
title=root/'Wanxi/Assets/Resources/GameArt/chapter_1.jpg'
original=root.parent/'桌面排版工作台/美术资产_最终版_2026-11-07/附加资产_Logo_章节_UI/chapter_1.jpg'
exact=hashlib.sha256(title.read_bytes()).digest()==hashlib.sha256(original.read_bytes()).digest()
report=dict(baseline=manifest['baseline'],protected_files=len(manifest['files']),changed=changed,exact_team_title=exact)
(Path(__file__).parent/'preserved-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
assert not changed and exact,report
print(json.dumps(report))
