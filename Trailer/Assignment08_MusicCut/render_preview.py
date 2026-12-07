"""Render the locked trailer timeline from the storyboard, original score, and demo capture."""
import csv
import subprocess
import sys
from uuid import uuid4
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageOps


HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
WORK = HERE / 'Work'
PICTURES = HERE / '新版分镜'
FPS = 30
WIDTH, HEIGHT = 1280, 720
FFMPEG = next((PROJECT / 'Tools/Video/packages/imageio_ffmpeg/binaries').glob('ffmpeg*.exe'))
PREVIEW = HERE / '晚熙_PV_配乐重剪预览.mp4'
FINAL_PICTURES = HERE / '定稿分镜'
PAPER = '0xf6eddf'


def run(*arguments):
    subprocess.run([str(FFMPEG), '-hide_banner', '-loglevel', 'error', '-y', *map(str, arguments)], check=True)


def title_card():
    path = WORK / 'title.png'
    canvas = Image.new('RGB', (WIDTH, HEIGHT), '#fbf4e9')
    logo = Image.open(PROJECT / 'GameDemo/Wanxi/Assets/Resources/GameArt/logo.jpg').convert('RGB')
    ink = logo.convert('L').point(lambda x: 255 if x < 210 else 0)
    box = ink.getbbox()
    logo = logo.crop(box)
    logo.thumbnail((540, 290), Image.Resampling.LANCZOS)
    canvas.paste(ImageChops.multiply(logo, Image.new('RGB', logo.size, '#fbf4e9')),
                 ((WIDTH - logo.width) // 2, 130))
    draw = ImageDraw.Draw(canvas)
    hand = PROJECT / 'GameDemo/Wanxi/Assets/Resources/Fonts/LXGWWenKaiLite-Regular.ttf'
    draw.text((WIDTH // 2, 482), '晚 熙', font=ImageFont.truetype(str(hand), 65), fill='#584953', anchor='mm')
    draw.text((WIDTH // 2, 565), '叙事游戏预告', font=ImageFont.truetype(str(hand), 25), fill='#75636a', anchor='mm')
    canvas.save(path)
    return path


def final_title_card():
    path = WORK / 'title-final.png'
    paper = '#f6eddf'
    canvas = Image.new('RGB', (WIDTH, HEIGHT), paper)
    logo_path = PROJECT / 'GameDemo/Wanxi/Assets/Resources/GameArt/logo.jpg'
    with Image.open(logo_path) as source:
        logo = source.convert('RGB')
    ink = logo.convert('L').point(lambda x: 255 if x < 210 else 0)
    logo = logo.crop(ink.getbbox())
    logo.thumbnail((680, 435), Image.Resampling.LANCZOS)
    canvas.paste(ImageChops.multiply(logo, Image.new('RGB', logo.size, paper)),
                 ((WIDTH - logo.width) // 2, (HEIGHT - logo.height) // 2 - 70))
    hand = PROJECT / 'GameDemo/Wanxi/Assets/Resources/Fonts/LXGWWenKaiLite-Regular.ttf'
    draw = ImageDraw.Draw(canvas)
    draw.text((WIDTH // 2, 760), '晚熙', font=ImageFont.truetype(str(hand), 83),
              fill='#574c49', anchor='mm')
    canvas.save(path)
    return path


def full_frame(source, name, center):
    path = WORK / name
    with Image.open(source) as image:
        ImageOps.fit(image.convert('RGB'), (WIDTH * 2, HEIGHT * 2),
                     Image.Resampling.LANCZOS, centering=center).save(path)
    return path


def paper_transition(start, end):
    into = {0: 0.85, 29: 0.24, 59.5: 0.31, 134: 0.64}
    out = {29: 0.24, 59.5: 0.16, 134: 0.52, 142: 1.04}
    filters = ''
    if start in into:
        filters += f',fade=t=in:d={into[start]}:color={PAPER}'
    if end in out:
        filters += f',fade=t=out:st={end-start-out[end]}:d={out[end]}:color={PAPER}'
    return filters


def matte(image, name):
    with Image.open(image) as source:
        art = ImageOps.contain(source.convert('RGB'), (1920, 1080), Image.Resampling.LANCZOS)
    canvas = Image.new('RGB', (1920, 1080), '#eee3d1')
    canvas.paste(art, ((1920-art.width)//2, (1080-art.height)//2))
    path = WORK / name
    canvas.save(path)
    return path


def render(rows, soundtrack, recording, final=False):
    x264 = ['-c:v', 'libx264', '-preset', 'fast', '-crf', '19', '-pix_fmt', 'yuv420p']
    if final:
        x264 += ['-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709']
    segments = []
    game_seconds = 0
    for index, row in enumerate(rows):
        start, end = (float(row[key]) for key in ('开始秒', '结束秒'))
        frames = round(end * FPS) - round(start * FPS)
        shot, motion = row['素材'], row['处理']
        target = WORK / f'cut{index:02}.mp4'
        segments.append(target)
        transitions = paper_transition(start, end) if final else ''
        if shot.startswith('game@'):
            game_seconds += end-start
            source_time = shot.split('@')[1]
            run('-ss', source_time, '-i', recording, '-an', '-vf',
                f'fps={FPS},scale={WIDTH}:{HEIGHT},setsar=1{transitions}',
                '-frames:v', frames, *x264, target)
        elif shot == 'title':
            title = final_title_card() if final else title_card()
            vf = f'setsar=1{transitions}' if final else (
                f'fade=t=in:d=0.8:color=0xfbf4e9,fade=t=out:st={end-start-1.3}:d=1.3:color=0xfbf4e9,setsar=1')
            if final:
                vf = 'scale=out_color_matrix=bt709,format=yuv420p,' + vf
            run('-loop', '1', '-framerate', FPS, '-i', title, '-an', '-vf', vf,
                '-frames:v', frames, *x264, target)
        else:
            source = next(PICTURES.glob(shot+'_*'))
            zoom_start, zoom_end, anchor_x, anchor_y = {
                'room': (1.01, 1.08, .42, .5), 'push': (1.03, 1.15, .49, .54),
                'chair': (1.05, 1.15, .75, .62), 'flower': (1.05, 1.16, .51, .7),
                'detail': (1.31, 1.45, .58, .71), 'sketch': (1.21, 1.05, .53, .53),
                'gallery': (1.04, 1.14, .53, .39),
            }[motion]
            if final:
                source = next(FINAL_PICTURES.glob(shot+'_*'), source)
                center = {'01': (.34, .5), '03': (.5, .46), '07': (.5, .57),
                          '09': (.5, .64)}.get(shot, (.5, .5))
                path = full_frame(source, f'frame{index:02}.png', center)
            else:
                path = matte(source, f'matte{index:02}.png')
            phase = f'(on/{frames-1})'
            smooth = f'{phase}*{phase}*(3-2*{phase})'
            zoom = f'{zoom_start}+({zoom_end-zoom_start})*{smooth}'
            vf = (f"zoompan=z='{zoom}':x='(iw-iw/zoom)*{anchor_x}':y='(ih-ih/zoom)*{anchor_y}'"
                  f':d={frames}:s={WIDTH}x{HEIGHT}:fps={FPS},setsar=1')
            if final:
                vf = 'scale=out_color_matrix=bt709,format=yuv444p,' + vf + transitions
            elif index == 0:
                vf += ',fade=t=in:d=0.85:color=0xeee3d1'
            if not final and start in (59.5, 92):
                vf += ',fade=t=in:d=0.32:color=0xf3ebe0'
            if not final and end == 134:
                vf += f',fade=t=out:st={end-start-.5}:d=0.5:color=0xfbf4e9'
            run('-i', path, '-an', '-vf', vf, '-frames:v', frames, *x264, target)
        print(f'{start:5.1f}–{end:5.1f}  {shot}', flush=True)
    concat = WORK / 'concat.txt'
    concat.write_text(''.join(f"file '{p.name}'\n" for p in segments), encoding='utf-8')
    resources = PROJECT / 'GameDemo/Wanxi/Assets/Resources/Sounds'
    duration = float(rows[-1]['结束秒'])
    # Main score is one continuous track. Accent sounds use existing game audio.
    mix = ('[1:a]volume=1,afade=t=out:st=140.8:d=1.2[bg];'
           '[2:a]asplit=2[p1][p2];[p1]atrim=0:2.5,volume=0.13,adelay=1150:all=1[pencil1];'
           '[p2]atrim=0:3.2,volume=0.16,adelay=92850:all=1[pencil2];'
           '[3:a]volume=0.12,adelay=59120:all=1[paper];'
           '[bg][pencil1][pencil2][paper]amix=inputs=4:duration=first:normalize=0,alimiter=limit=0.97[a]')
    if final:
        mix = mix.replace('st=140.8:d=1.2', 'st=139.8:d=2.2').replace(
            'alimiter=limit=0.97[a]', 'volume=-2dB,alimiter=limit=0.89:level=0:latency=1[a]')
    encoded = WORK / 'output.mp4'
    run('-f', 'concat', '-safe', 0, '-i', concat, '-i', soundtrack,
        '-i', resources/'PencilWriting.wav', '-i', resources/'PageTurn.wav',
        '-filter_complex', mix, '-map', '0:v:0', '-map', '[a]', '-c:v', 'copy',
        '-c:a', 'aac', '-b:a', '320k' if final else '256k', '-t', duration, '-movflags', '+faststart', encoded)
    destination = HERE / '晚熙_PV_最终版.mp4' if final else PREVIEW
    encoded.replace(destination)
    print(f'{destination.name}: {duration}s, real gameplay: {game_seconds}s', flush=True)


if __name__ == '__main__':
    final = '--final' in sys.argv[3:]
    if final:
        WIDTH, HEIGHT = 1920, 1080
    WORK.mkdir(exist_ok=True)
    WORK = WORK / f'render-{uuid4().hex[:8]}'
    WORK.mkdir()
    with (HERE/'剪辑表.csv').open(encoding='utf-8-sig', newline='') as file:
        timeline = list(csv.DictReader(file))
    assert all(float(a['结束秒']) == float(b['开始秒']) for a, b in zip(timeline, timeline[1:]))
    render(timeline, Path(sys.argv[1]), Path(sys.argv[2]), final)
