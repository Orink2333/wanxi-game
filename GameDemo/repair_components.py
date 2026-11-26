from pathlib import Path
root=Path(__file__).parent/'Wanxi/Assets/Shell/Runtime'
p=root/'GameShell.cs'
s=p.read_text(encoding='utf-8')
marker='    public sealed class NarrativePage:Page'
if marker in s:
    a=s.index(marker)
    part=s[a:]
    p.write_text(s[:a]+'}\n',encoding='utf-8')
    (root/'NarrativePage.cs').write_text('using System.Collections;\nusing UnityEngine;\nusing UnityScreenNavigator.Runtime.Core.Page;\nusing UnityScreenNavigator.Runtime.Core.Shared;\nnamespace Wanxi.Game {\n'+part,encoding='utf-8')
print('Serializable page script now has matching filename.')
