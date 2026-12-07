"""Create a shareable storyboard sheet from the nine clean-color panels."""
import sys
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

from PIL import Image, ImageDraw, ImageFont, ImageOps


HERE = Path(__file__).resolve().parent
CAPTIONS = [
    ('清晨的出租屋', '00:00–00:08'), ('递过画笔盒', '00:08–00:19'), ('留出一把椅子', '00:19–00:29'),
    ('一起包花', '00:35.5–00:44'), ('天台明信片', '00:59.5–01:14'), ('重叠的日程', '01:14–01:23'),
    ('椅子之间', '01:23–01:32'), ('继续画下去', '01:32–01:50'), ('展台上的旧盒', '01:50–02:14'),
]


def font(size, bold=False):
    filename = 'msyhbd.ttc' if bold else 'msyh.ttc'
    return ImageFont.truetype('C:/Windows/Fonts/' + filename, size)


def main(final=False):
    files = sorted((HERE / ('定稿分镜' if final else '新版分镜')).glob('*.png'))
    assert len(files) == len(CAPTIONS)
    canvas = Image.new('RGB', (2120, 1555), '#f6eddf' if final else '#f6f7fa')
    draw = ImageDraw.Draw(canvas)
    draw.text((44, 33), '晚熙  /  作业 08', font=font(25, True), fill='#a55f5c')
    title = '《晚熙》PV 定稿分镜' if final else '物件串起关系 · 配乐重剪'
    draw.text((44, 73), title, font=font(52, True), fill='#293749')
    video_type = '1080p 最终版' if final else '剪辑预览'
    draw.text((46, 151), f'2:22 {video_type}  /  非 Q 版角色插画  /  实机 22 秒', font=font(24), fill='#56677c')
    for i, (image_file, (title, time)) in enumerate(zip(files, CAPTIONS)):
        x, y = 44 + i % 3 * 682, 207 + i // 3 * 429
        draw.rectangle((x, y, x + 656, y + 407), fill='#ffffff')
        draw.rectangle((x, y, x + 656, y + 369), fill='#ece1d4' if final else '#e5eaf0')
        with Image.open(image_file) as opened:
            im = ImageOps.contain(opened, (656, 369), Image.Resampling.LANCZOS)
        canvas.paste(im, (x + (656-im.width)//2, y + (369-im.height)//2))
        draw.text((x+12, y+373), f'{i+1:02d}   {title}', font=font(21, True), fill='#293749')
        draw.text((x+644, y+374), time, anchor='ra', font=font(20), fill='#56677c')
    draw.text((44, 1504), '实机  00:29–00:35.5 选花反馈  /  00:44–00:59.5 包装与离店', font=font(22), fill='#56677c')
    board = HERE / ('晚熙_PV_定稿分镜.jpg' if final else '晚熙_新版分镜总览.jpg')
    canvas.save(board, quality=94)
    if final:
        return
    with ZipFile(HERE / '晚熙_新版分镜与剪辑表.zip', 'w', ZIP_DEFLATED) as archive:
        for path in [board, HERE/'剪辑表.csv', HERE/'剪辑说明.txt', *files]:
            archive.write(path, path.relative_to(HERE))
    with ZipFile(HERE / '晚熙_新版分镜与剪辑表.zip') as archive:
        assert archive.testzip() is None


if __name__ == '__main__':
    main('--final' in sys.argv[1:])
