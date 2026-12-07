"""Lay out the generated shot panels with production labels."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps


FOLDER = Path(__file__).resolve().parent
SHOTS = [
    ('晨光里的画室', '00–07 秒  /  第一幕', '窗光落在画桌上，台灯亮起'),
    ('递过来的画笔盒', '07–12 秒  /  第二幕', '门口近景，盒子从一双手到另一双手'),
    ('留出一把椅子', '12–17 秒  /  第二幕', '收好画笔，桌边腾出第二个位置'),
    ('一起包好一束花', '17–26 秒  /  第三幕', '花束居中，方便接选花与离店镜头'),
    ('明信片上的空椅子', '26–32 秒  /  第四幕', '黄昏天台，笔尖停在纸面上方'),
    ('同一个时间', '32–39 秒  /  第六幕', '两张日程卡叠在同一格'),
    ('椅子之间的距离', '39–45 秒  /  第七幕', '两人坐在画面两侧，中间留空'),
    ('把那一笔画完', '45–53 秒  /  第八幕', '回到窗景小画，接上先前的一笔'),
    ('展台上的画笔盒', '53–57 秒  /  第九幕', '旧物再次出现，停在两人回应前'),
]


def font(size, bold=False):
    return ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc' if bold else 'C:/Windows/Fonts/msyh.ttc', size)


def main():
    if len(sys.argv) != 4:
        raise SystemExit('Provide the three source sheets, in story order.')

    frames = []
    for argument in sys.argv[1:]:
        path, rows = argument.rsplit('|', 1)
        with Image.open(path) as opened:
            sheet = opened.convert('RGB')
            for box in rows.split(';'):
                crop = tuple(map(int, box.split(',')))
                frames.append(sheet.crop(crop))
    if len(frames) != len(SHOTS):
        raise ValueError('Expected nine panel boundaries.')

    files = FOLDER / '单镜图'
    files.mkdir(exist_ok=True)
    background = '#F2E9DC'
    ink = '#382D33'
    subdued = '#6F5A59'
    margin, gap = 62, 25
    width, frame_height, caption_height = 740, 416, 125
    header = 207
    pitch = frame_height + caption_height + 24
    board = Image.new('RGB', (2 * margin + width * 3 + gap * 2, header + 3 * pitch + 53), background)
    draw = ImageDraw.Draw(board)
    draw.text((margin, 35), '晚熙  /  作业 08', font=font(25, True), fill='#9F5952')
    draw.text((margin, 70), '物件串起关系', font=font(65, True), fill=ink)
    draw.text((margin + 2, 159), '方案一  ·  九镜分镜  ·  非 Q 版人物立绘  /  Demo 第三幕色彩参考', font=font(27), fill=subdued)

    for index, (frame, (title, time, action)) in enumerate(zip(frames, SHOTS)):
        frame.save(files / f'{index+1:02d}_{title}.png', optimize=True)
        x = margin + (index % 3) * (width + gap)
        y = header + (index // 3) * pitch
        draw.rectangle((x, y, x + width, y + frame_height + caption_height), fill='#FEF9F1')
        thumb = ImageOps.contain(frame, (width, frame_height), Image.Resampling.LANCZOS)
        draw.rectangle((x, y, x + width, y + frame_height), fill='#E5D6C6')
        board.paste(thumb, (x + (width - thumb.width) // 2, y + (frame_height - thumb.height) // 2))
        draw.text((x + 17, y + frame_height + 13), f'{index+1:02d}', font=font(30, True), fill='#9F5952')
        draw.text((x + 70, y + frame_height + 12), title, font=font(32, True), fill=ink)
        draw.text((x + width - 17, y + frame_height + 20), time, anchor='ra', font=font(21), fill=subdued)
        draw.text((x + 70, y + frame_height + 65), action, font=font(24), fill=subdued)

    draw.text((margin, board.height - 55), '剪辑建议  /  57–60 秒接片名  ·  各镜声音、转场和剧情表编号见《镜头说明》', font=font(23), fill=subdued)
    board.save(FOLDER / '晚熙_方案一_九镜总览.jpg', quality=94, subsampling=0)


if __name__ == '__main__':
    main()
