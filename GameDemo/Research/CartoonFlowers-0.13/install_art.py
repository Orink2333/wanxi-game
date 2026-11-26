"""Copy the built-in outputs unchanged and measure alpha for Unity UV metadata."""
from pathlib import Path
import hashlib
import json
import shutil
import numpy as np
from PIL import Image

research = Path(__file__).resolve().parent
root = research.parents[2]
records = json.loads((research / 'generation-records.json').read_text(encoding='utf-8'))
assert len(records) == 16 and len({job['id'] for job in records}) == 16
entries, installed = [], []
for job in records:
    source = Path(job['generated'])
    target = root / job['output']
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, target)
    rgba = np.asarray(Image.open(target).convert('RGBA'))
    height, width = rgba.shape[:2]
    alpha = rgba[:, :, 3]
    crop = job['id'].startswith('flower-')
    if crop:
        assert alpha.min() == 0 and alpha.max() >= 250
        yy, xx = np.where(alpha > 220)
        x, y = max(0, int(xx.min())-3), max(0, int(yy.min())-3)
        right, bottom = min(width, int(xx.max())+4), min(height, int(yy.max())+4)
    else:
        x, y, right, bottom = 0, 0, width, height
        original = Image.open(root / ('GameDemo/Wanxi/Assets/Resources/StoryboardTeam/' + job['id'] + '.png'))
        assert original.size == (width, height), 'Reaction composition must retain its original canvas'
    entries.append(dict(id=job['id'], width=width, height=height, x=x, y=y, w=right-x, h=bottom-y, crop=crop))
    installed.append(dict(id=job['id'], runtime=str(target), generated=str(source), width=width,
                          height=height, sha256=hashlib.sha256(target.read_bytes()).hexdigest(),
                          alpha_min=int(alpha.min()), alpha_max=int(alpha.max())))
    print(job['id'], width, height, 'alpha p25/50/75', np.percentile(alpha[alpha > 0], [25,50,75]).tolist())
(root / 'GameDemo/Wanxi/Assets/Resources/CartoonFlowers/catalog.json').write_text(json.dumps(dict(entries=entries), indent=2), encoding='utf-8')
(research / 'installed-art.json').write_text(json.dumps(installed, ensure_ascii=False, indent=2), encoding='utf-8')
print('Installed sixteen unchanged built-in outputs; no source pixels were modified.')
