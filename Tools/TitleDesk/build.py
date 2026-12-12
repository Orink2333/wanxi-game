"""Refresh the local editor and export a portable, self-contained HTML file."""
from pathlib import Path
import json, base64, mimetypes

here = Path(__file__).resolve().parent
root = here.parents[1]
art = json.loads((here / "art.json").read_text(encoding="utf8"))
initial = json.loads((root / "GameDemo/Wanxi/Assets/Resources/GameConfig/TitleDesk.json").read_text(encoding="utf8"))
index = here / "index.html"
source = index.read_text(encoding="utf8")
start = source.index("const art=/*ART*/")
end = source.index(";\n", start)
def render():
    inline = lambda ob: json.dumps(ob, separators=(",", ":"), ensure_ascii=False)
    return source[:start] + "const art=/*ART*/" + inline(art) + ", initial=/*LAYOUT*/" + inline(initial) + source[end:]
index.write_bytes(render().encode("utf8"))
for name, item in art.items():
    path = (here / item["src"]).resolve()
    if not path.is_relative_to(root / "GameDemo/Wanxi/Assets"):
        raise ValueError(path)
    raw = path.read_bytes()
    if b"OpenAI" in raw:
        raise ValueError(f"Generated reference in team art list: {path}")
    item["src"] = "data:" + mimetypes.guess_type(path)[0] + ";base64," + base64.b64encode(raw).decode("ascii")
out = root / "GameDemo/Windows/晚熙标题页工作台.html"
out.parent.mkdir(exist_ok=True,parents=True)
out.write_bytes(render().encode("utf8"))
print(out)
