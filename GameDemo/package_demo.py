from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import hashlib, json
root=Path(__file__).resolve().parent
def tree(z,d,target):
    for p in sorted(d.rglob('*')):
        if p.is_file() and not any('Storyboard-ColorStudy' in part for part in p.parts): z.write(p,str(Path(target)/p.relative_to(d)))
for size in ('1600x900','1280x800'):
    r=json.loads((root/'QA-StudioLife'/size/'runtime-report.json').read_text(encoding='utf-8-sig'))
    assert r['version']=='0.24.0' and r['passed'] and not r['failures'] and len(r['checks'])>=335,size
    for label in ('Focused Polaroid loads the matching independent original PNG lin','Focused Polaroid loads the matching independent original PNG xia','Complete high-resolution Polaroid retains original dimensions and full UV bounds lin','Complete high-resolution Polaroid retains original dimensions and full UV bounds xia','Both protagonist Polaroids have their own home click targets','Photo original position clears without a duplicate portrait lin','Photo original position clears without a duplicate portrait xia','Blank-space click returns the selected Polaroid to its own position lin','Blank-space click returns the selected Polaroid to its own position xia','Reduced motion preserves Polaroid focus','Original notebook and watch artwork each have a polygon click target','Clicking the desk watch starts a focused flight and blocks other home actions','Lifted watch leaves clear desk colour in its original position','Enlarged watch keeps displaying live local system time','Clicking outside the watch returns it and restores home input','Open notebook clears all surrounding desk objects beyond the viewport','Closing the notebook restores every object and plays its return swish','Settings reuses desk textures and GPU blur prepared before the click','Flying notebook stays on one continuously morphing surface before landing','First act has five pages with light and note merged in its opening scene','Lamp and unread note share one page that stays gated until both are complete','Closing the final sketchbook has the same non-blocking visual invitation','Final sketchbook guidance fades out once the book is stored','Wheel never opens the note or skips its unread interaction','Note opens through its click button rather than a drag gesture','Wheel leaves an inspected note open until the player closes it','Lifting book uses a restored desk plate and notebook-only alpha without moving desk fragments','First act starts with separate layers awaiting wheel input','First act uses the flower chapter wheel distance and staggered layer entrances','Reverse wheel rewinds individual first act layers before changing page','Approved notebook flies from the home desk toward the focus position','Forward page rotation keeps both ends of the left binding fixed','Closed notebook flies back to its original desk position','Re-entering the first act always starts from page one with fresh interactions'):
        assert label in r['checks'],(size,label)
    for label in ('First act uses the exact team-drawn CHAPTER 1 artwork','Studio removes persistent written action instructions','Drawing leaves untouched paper completely unrevealed','Released pointer stops drawing immediately','Settings uses real-time page geometry without a VideoPlayer'):
        assert label in r['checks'],(size,label)
    assert 'Studio save round-trip retains light, note, arrangement and first drawing' in r['checks'],size
    assert 'Both chapter entries remain accessible after the studio ends' in r['checks'],size
    for id in ('campanula','freesia','orange-rose','red-rose','lisianthus','alstroemeria','ranunculus','red-tulip'):
        assert 'Cartoon flower and its edited matching character reaction are both active '+id in r['checks'],(size,id)
    assert 'Opening begins with only solid homepage colour' in r['checks'],size
    assert 'Each protagonist turns around her own pivot with staggered timing' in r['checks'],size
    assert 'Wheel packing finishes with all wrapped renderers concealing their lower stems' in r['checks'],size
    assert 'Homepage displays the exact newly supplied composition' in r['checks'],size
    assert 'Each object arrival receives one deliberately low-volume cue' in r['checks'],size
    assert 'Returning home preserves the same music playback session' in r['checks'],size
    assert 'Changing paper reopens the arrangement and restores dragging' in r['checks'],size
assert 'WANXI_COMIC_QA_PASS' in (root/'QA-StudioLife/comic-preview.log').read_text(encoding='utf-8-sig'), 'Run the comic preview validation before packaging.'
assert (root/'Windows/Wanxi.exe').is_file()
play=root/'Wanxi-ComicPreview-0.24-Windows.zip'; source=root/'Wanxi-ComicPreview-0.24-UnityProject.zip'
assert (root/'Windows/Licenses/NotebookCurl/NotebookCurlSurface.cs').exists()
assert (root/'Windows/Wanxi_Data/Managed/Wanxi.NotebookCurl.dll').exists()
with ZipFile(play,'w',ZIP_DEFLATED,compresslevel=7) as z:
    tree(z,root/'Windows','Wanxi-GameDemo/Windows')
    for n in ('README.md','开始试玩.txt'): z.write(root/n,'Wanxi-GameDemo/'+n)
with ZipFile(source,'w',ZIP_DEFLATED,compresslevel=7) as z:
    for n in ('Assets','Packages','ProjectSettings'): tree(z,root/'Wanxi'/n,'Wanxi-GameDemo/Wanxi/'+n)
    for n in ('README.md','开始试玩.txt','Build.ps1','Test.ps1','Package.ps1','package_demo.py'): z.write(root/n,'Wanxi-GameDemo/'+n)
    tree(z,root/'Research','Wanxi-GameDemo/Research'); tree(z,root/'QA-StudioLife','Wanxi-GameDemo/QA-StudioLife')
hashes=[]
for p in (play,source):
    with ZipFile(p) as z:
        assert z.testzip() is None
        if p==source: assert not any('/Library/' in n or '/Builds/' in n for n in z.namelist())
    hashes.append(hashlib.sha256(p.read_bytes()).hexdigest()+'  '+p.name)
    print(p.name,f'{p.stat().st_size/1024/1024:.2f} MiB')
(root/'SHA256SUMS-0.24.txt').write_text('\n'.join(hashes)+'\n',encoding='utf-8')
print('Both archives passed integrity checks.')

