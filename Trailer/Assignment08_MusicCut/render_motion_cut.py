"""Render the 90-second Wanxi PV, including original gameplay and paper animation."""
import argparse
from dataclasses import dataclass
from functools import lru_cache
from io import BytesIO
from math import hypot, sin
from pathlib import Path
import subprocess
from uuid import uuid4

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont, ImageOps

from render_preview import FFMPEG, HERE, PROJECT


W, H, FPS = 1280, 720, 30
PAPER = "#f1e4d0"
IVORY = "#fffaec"
INK = "#4f3b36"
ROSE = "#a45848"
SLATE = "#697980"
Frame = Image.Image


@dataclass(frozen=True)
class Shot:
    end: float
    design: str
    detail: str = ""
    transition: str = ""


TIMELINE = [
    Shot(2.4, "draw", "window"),
    Shot(5.4, "scene", "room", "page"),
    Shot(7.7, "scene", "pencil"),
    Shot(10.4, "scene", "handoff"),
    Shot(12.7, "collage", "box", "strip"),
    Shot(15.9, "portrait", "lin", "page"),
    Shot(19.1, "portrait", "xia", "page"),
    Shot(21.9, "collage", "meeting", "strip"),
    Shot(25, "scene", "doorway"),
    Shot(31.4, "gameplay", "82.4"),
    Shot(34.2, "scene", "shop", "page"),
    Shot(36.9, "collage", "flowers"),
    Shot(45.8, "gameplay", "92.0"),
    Shot(50.3, "gameplay", "102.5"),
    Shot(53.5, "collage", "rooftop", "page"),
    Shot(56.6, "draw", "chair"),
    Shot(59.1, "scene", "postcard"),
    Shot(61.8, "scene", "schedule", "strip"),
    Shot(64.8, "collage", "schedule"),
    Shot(68.1, "scene", "space", "page"),
    Shot(71.2, "collage", "distance"),
    Shot(73.7, "scene", "sketch"),
    Shot(76.6, "draw", "sketch"),
    Shot(79.5, "scene", "gallery", "page"),
    Shot(82.2, "collage", "memory"),
    Shot(85, "scene", "latch", "strip"),
    Shot(90, "title", "", "page"),
]


# Crop positions are tuned to the objects and faces in the approved drawings.
# Coordinates are relative to the original image.
SCENES = {
    "room": (1, .46, .52, 1.00, 1.10),
    "pencil": (1, .32, .76, 1.43, 1.65),
    "handoff": (2, .52, .53, 1.00, 1.15),
    "doorway": (3, .57, .34, 1.00, 1.03),
    "shop": (4, .53, .45, 1.00, 1.12),
    "postcard": (5, .53, .60, 1.14, 1.32),
    "schedule": (6, .52, .69, 1.04, 1.18),
    "space": (7, .50, .54, 1.02, 1.00),
    "sketch": (8, .58, .53, 1.10, 1.22),
    "gallery": (9, .50, .66, 1.00, 1.04),
    "latch": (9, .50, .78, 1.31, 1.65),
}


def smooth(value):
    value = min(1.0, max(0.0, value))
    return value * value * (3 - 2 * value)


def arrival(seconds, delay=0, duration=.55):
    return smooth((seconds - delay) / duration)


@lru_cache
def art(number):
    path = next((HERE / "定稿分镜").glob(f"{number:02}_*.png"))
    with Image.open(path) as image:
        return image.convert("RGB")


@lru_cache
def font(size):
    path = PROJECT / "GameDemo/Wanxi/Assets/Resources/Fonts/LXGWWenKaiLite-Regular.ttf"
    return ImageFont.truetype(str(path), size)


def camera(image, width, height, x, y, zoom=1.0):
    scale = max(width / image.width, height / image.height) * zoom
    view_w, view_h = width / scale, height / scale
    left = max(0, min(image.width - view_w, x * image.width - view_w / 2))
    top = max(0, min(image.height - view_h, y * image.height - view_h / 2))
    return image.transform((width, height), Image.Transform.EXTENT,
                           (left, top, left + view_w, top + view_h), Image.Resampling.BICUBIC)


def scene(name, progress):
    number, x, y, distance, final_distance = SCENES[name]
    zoom = distance + (final_distance - distance) * smooth(progress)
    return camera(art(number), W, H, x + .015 * (progress - .5), y, zoom)


@lru_cache
def sheet(color=PAPER):
    frame = Image.new("RGB", (W, H), color)
    draw = ImageDraw.Draw(frame)
    draw.line((48, 0, 48, H), fill="#cdb39c", width=1)
    draw.line((W - 48, 0, W - 48, H), fill="#cdb39c", width=1)
    return frame


def paste_center(frame, element, x, y):
    location = (round(x - element.width / 2), round(y - element.height / 2))
    frame.paste(element, location, element.getchannel("A"))


@lru_cache(maxsize=48)
def print_image(number, width, height, anchor_x, anchor_y, zoom):
    border = 13
    double = 2 * border
    card = Image.new("RGBA", (width + double + 20, height + double + 34))
    shadow = Image.new("RGBA", card.size)
    ImageDraw.Draw(shadow).rectangle((10, 15, card.width - 4, card.height - 4),
                                    fill=(73, 52, 42, 90))
    card.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(6)))
    ImageDraw.Draw(card).rectangle((4, 4, width + double + 3, height + double + 13), fill=IVORY)
    card.paste(camera(art(number), width, height, anchor_x, anchor_y, zoom), (4 + border, 4 + border))
    return card


def print_layer(frame, number, width, height, x, y, angle, anchor=(.5, .5, 1.0)):
    card = print_image(number, width, height, *anchor)
    card = card.rotate(angle, resample=Image.Resampling.BICUBIC, expand=True)
    paste_center(frame, card, x, y)


def tape(frame, x, y, angle, color="#d5ae86"):
    piece = Image.new("RGBA", (124, 32))
    ImageDraw.Draw(piece).polygon([(2, 1), (122, 0), (120, 31), (0, 30)],
                                 fill=(*bytes.fromhex(color[1:]), 205))
    paste_center(frame, piece.rotate(angle, Image.Resampling.BICUBIC, expand=True), x, y)


@lru_cache(maxsize=2)
def portrait_asset(portrait_path, character):
    with Image.open(portrait_path) as source:
        image = source.convert("RGBA")
    mid = image.width // 2
    area = (0, 0, mid, image.height) if character == "lin" else (mid, 0, image.width, image.height)
    figure = image.crop(area)
    figure = figure.crop(figure.getchannel("A").getbbox())
    figure = ImageOps.contain(figure, (525, 610), Image.Resampling.LANCZOS)
    outlined = Image.new("RGBA", (figure.width + 24, figure.height + 24))
    outlined.alpha_composite(figure, (12, 9))
    mask = outlined.getchannel("A").filter(ImageFilter.MaxFilter(13))
    paper = Image.new("RGBA", outlined.size, IVORY)
    paper.putalpha(mask)
    paper.alpha_composite(outlined)
    return paper


def portrait(character, seconds, progress, portrait_path):
    is_lin = character == "lin"
    tint = SLATE if is_lin else ROSE
    paper = "#e4e7e2" if is_lin else "#eee0d1"
    frame = sheet(paper).copy()
    direction = 1 if is_lin else -1
    fx, tx = (348, 868) if is_lin else (938, 407)
    slide = 1 - arrival(seconds, 0, .66)
    print_layer(frame, 1 if is_lin else 4, 592, 328,
                tx - direction * (75 * slide + 16 * progress), 357, 6 * direction,
                (.31, .53, 1.08) if is_lin else (.55, .48, 1.13))
    draw = ImageDraw.Draw(frame)
    lx = tx + direction * 81
    draw.rectangle((lx - 294, 142, lx + 234, 272), fill=IVORY)
    reveal = arrival(seconds, .16, .55)
    draw.line((lx - 237, 253, lx - 237 + 400 * reveal, 253), fill=tint, width=3)
    draw.text((lx - 17, 194), "林晚" if is_lin else "夏熙", font=font(78), anchor="mm", fill=INK)
    if portrait_path:
        figure = portrait_asset(portrait_path, character)
        paste_center(frame, figure, fx - direction * 170 * slide + direction * 12 * progress,
                     410 + 30 * slide - 10 * progress)
    else:
        print_layer(frame, 1 if is_lin else 3, 400, 495, fx, 385, 4 * direction,
                    (.38, .48, 1.20) if is_lin else (.84, .44, 1.20))
    return frame


def collage(name, seconds, progress):
    a = 1 - arrival(seconds, 0, .6)
    b = 1 - arrival(seconds, .22, .7)
    frame = sheet("#e7ddcf" if name in ("distance", "memory") else PAPER).copy()
    if name == "box":
        print_layer(frame, 3, 601, 332, 460 - 170*a, 360 + 28*a, 8, (.43, .46, 1.0))
        print_layer(frame, 2, 675, 300, 744 + 310*b - 25*progress, 430 + 43*b, -10, (.52, .60, 1.34))
        tape(frame, 725 + 310*b - 25*progress, 263 + 43*b, -12)
    elif name == "meeting":
        print_layer(frame, 1, 610, 390, 414 - 300*a, 335 + 26*a, 8, (.33, .53, 1.05))
        print_layer(frame, 3, 606, 390, 894 + 300*b, 389 + 33*b, -7, (.68, .47, 1.04))
        tape(frame, 909 + 300*b, 170 + 33*b, -12)
    elif name == "flowers":
        print_layer(frame, 4, 702, 395, 634 + 160*a, 352, 7 - 3*progress, (.53, .47, 1.00))
        print_layer(frame, 4, 415, 264, 884 + 320*b, 503 + 56*b, -11, (.51, .70, 1.88))
        tape(frame, 878 + 320*b, 359 + 56*b, -12, "#84928a")
    elif name == "rooftop":
        print_layer(frame, 5, 882, 474, 645 + 190*a, 364 + 141*a, -7 + 5*progress, (.50, .49, 1.00))
        tape(frame, 640 + 190*a, 119 + 141*a, -5)
    elif name == "schedule":
        print_layer(frame, 6, 580, 375, 445 - 220*a, 366 + 42*a, 8, (.34, .69, 1.62))
        print_layer(frame, 6, 580, 375, 842 + 255*b - 52*progress, 399 + 48*b, -7, (.61, .76, 1.68))
    elif name == "distance":
        movement = smooth(progress) * 55
        print_layer(frame, 7, 414, 502, 338 - 195*a - movement, 367, 4, (.245, .69, 1.32))
        print_layer(frame, 7, 414, 502, 941 + 195*b + movement, 367, -4, (.77, .69, 1.32))
        draw = ImageDraw.Draw(frame)
        width = 115 + movement
        draw.line((W/2 - width/2, 365, W/2 + width/2, 365), fill="#ae9889", width=2)
    else:
        print_layer(frame, 2, 603, 342, 451 - 220*a, 338 + 15*a, 7, (.48, .59, 1.18))
        print_layer(frame, 9, 603, 342, 848 + 245*b, 399 + 45*b, -6, (.48, .79, 1.21))
        tape(frame, 851 + 245*b, 217 + 45*b, -3, "#84928a")
    return frame


# The same loose lines recur as a window, an empty chair, and a sketchbook.
WINDOW = [[(-124,-126),(124,-126),(124,121),(-124,121),(-124,-126)],
          [(0,-125),(0,119)], [(-123,8),(123,8)], [(-146,133),(143,133)]]
CHAIR = [[(-50,21),(-26,-109),(79,-97),(57,20)],
         [(-75,25),(16,37),(64,17),(-23,3),(-75,25)],
         [(-62,27),(-92,128)], [(11,38),(51,132)], [(46,21),(70,116)], [(5,37),(-30,123)]]


def progressive_lines(frame, lines, x, y, scale, progress):
    transformed = [[(x + a*scale, y + b*scale) for a, b in line] for line in lines]
    lengths = [[hypot(c-a, d-b) for (a, b), (c, d) in zip(line, line[1:])] for line in transformed]
    remaining = sum(map(sum, lengths)) * progress
    draw = ImageDraw.Draw(frame)
    for line, distances in zip(transformed, lengths):
        for (a,b), (c,d), distance in zip(line, line[1:], distances):
            fraction = min(1, remaining / distance)
            if fraction <= 0:
                return
            draw.line((a, b, a+(c-a)*fraction, b+(d-b)*fraction), fill=INK, width=3)
            remaining -= distance


def drawing(name, seconds, progress):
    if name == "window":
        frame = sheet().copy()
        reveal = arrival(seconds, .72, 1.2)
        x, y, scale = 640 - 230*reveal, 366, 1.20
        progressive_lines(frame, WINDOW, x, y, scale, arrival(seconds, .10, 1.47))
        if reveal:
            print_layer(frame, 1, 555, 357, 1400 - 499*reveal, 367, -8 + 2*reveal, (.24,.48,1.03))
            tape(frame, 1389 - 499*reveal, 170, -6)
    elif name == "chair":
        frame = sheet("#ecded4").copy()
        entry = arrival(seconds, 0, .65)
        print_layer(frame, 5, 560, 365, 387 - 130*(1-entry), 343, 8, (.49,.52,1.04))
        draw = ImageDraw.Draw(frame)
        draw.polygon([(671,126), (1114,166), (1070,620), (639,582)], fill=IVORY)
        progressive_lines(frame, CHAIR, 870, 370, 1.29, arrival(seconds, .30, 1.85))
        tape(frame, 880, 144, -5)
    else:
        frame = sheet().copy()
        entry = arrival(seconds, 0, .75)
        print_layer(frame, 8, 657, 422, 437 - 155*(1-entry), 373, 7, (.64,.54,1.03))
        draw = ImageDraw.Draw(frame)
        draw.polygon([(686,141), (1131,157), (1103,594), (665,569)], fill=IVORY)
        progressive_lines(frame, WINDOW, 895, 367, 1.25, arrival(seconds, .27, 1.65))
        tape(frame, 902, 155, -4)
    return frame


@lru_cache(maxsize=1)
def logo():
    path = PROJECT / "GameDemo/Wanxi/Assets/Resources/GameArt/logo.jpg"
    with Image.open(path) as image:
        rgb = image.convert("RGB")
    bbox = rgb.convert("L").point(lambda value: 255 if value < 210 else 0).getbbox()
    cropped = rgb.crop(bbox)
    cropped = cropped.resize((418, round(418 * cropped.height / cropped.width)), Image.Resampling.LANCZOS)
    return ImageChops.multiply(cropped, Image.new("RGB", cropped.size, PAPER))


def closing(seconds, progress):
    frame = Image.new("RGB", (W, H), PAPER)
    p = arrival(seconds, .22, .94)
    mark = logo()
    pos = ((W - mark.width)//2, round(153 + 30*(1-p)))
    frame.paste(mark, pos, Image.new("L", mark.size, round(255*p)))
    draw = ImageDraw.Draw(frame)
    tone = tuple(round(a + (b-a)*p) for a, b in zip(bytes.fromhex(PAPER[1:]), bytes.fromhex(INK[1:])))
    draw.text((W/2, 492), "晚熙", font=font(68), fill=tone, anchor="mm")
    ink_extent = arrival(seconds, .63, .7) * 113
    draw.line((W/2-ink_extent/2, 544, W/2+ink_extent/2, 544), fill="#b27b6a", width=2)
    return Image.blend(frame, Image.new("RGB", (W, H), PAPER), arrival(seconds, 4.38, .60))


def paper_wipe(before, after, style, progress):
    p = smooth(progress)
    reverse = style == "strip"
    edge = [(-192 + (W + 384)*p + (y/H-.5)*155 + 5*sin(y*.035), y)
            for y in range(0, H+1, 8)]
    if reverse:
        edge = [(W-x, y) for x, y in edge]
    bleed = 16 if reverse else 28
    texture = ImageDraw.Draw(after)
    texture.line(edge, fill="#bd9b80", width=bleed + 7)
    mask = Image.new("L", (W,H))
    side = 0 if reverse else W
    ImageDraw.Draw(mask).polygon([*edge, (side,H), (side,0)], fill=255)
    after.paste(before, mask=mask)
    ImageDraw.Draw(after).line(edge, fill=IVORY, width=bleed)
    return after


def produce_frame(shot, seconds, progress, portrait_path):
    if shot.design == "scene":
        return scene(shot.detail, progress)
    if shot.design == "collage":
        return collage(shot.detail, seconds, progress)
    if shot.design == "portrait":
        return portrait(shot.detail, seconds, progress, portrait_path)
    if shot.design == "draw":
        return drawing(shot.detail, seconds, progress)
    return closing(seconds, progress)


def command(*args):
    return [str(FFMPEG), "-hide_banner", "-loglevel", "error", "-y", *map(str, args)]


def run(*args):
    subprocess.run(command(*args), check=True)


def last_frame(segment, frames):
    raw = subprocess.check_output(command(
        "-ss", (frames-1)/FPS, "-i", segment, "-frames:v", 1,
        "-vf", f"scale={W}:{H}", "-vcodec", "png", "-f", "image2pipe", "-"))
    return Image.open(BytesIO(raw)).convert("RGB")


ENCODE = ("-c:v", "libx264", "-preset", "veryfast", "-crf", 17, "-pix_fmt", "yuv420p",
          "-colorspace", "bt709", "-color_trc", "bt709", "-color_primaries", "bt709")


def render_frames(path, shot, frames, before, portrait_path):
    pipe = subprocess.Popen(command(
        "-f", "rawvideo", "-pixel_format", "rgb24", "-video_size", f"{W}x{H}",
        "-framerate", FPS, "-i", "-", "-an",
        "-vf", "scale=1920:1080:flags=lanczos:out_color_matrix=bt709,setsar=1",
        *ENCODE, path), stdin=subprocess.PIPE)
    with pipe:
        for index in range(frames):
            seconds = index/FPS
            image = produce_frame(shot, seconds, index/max(1, frames-1), portrait_path)
            transition_frames = 11 if shot.transition == "strip" else 16
            if before is not None and shot.transition and index < transition_frames:
                image = paper_wipe(before, image, shot.transition, index/(transition_frames-1))
            pipe.stdin.write(image.tobytes())
        pipe.stdin.close()
        if pipe.wait():
            raise RuntimeError(f"Encoder failed for {path}")
    return image


def soundtrack(work, path, segments):
    sound = PROJECT / "GameDemo/Wanxi/Assets/Resources/Sounds"
    playlist = work / "clips.txt"
    playlist.write_text("".join(f"file '{p.name}'\n" for p in segments), encoding="utf-8")
    page_cues = ["2.4", "12.7", "19.1", "31.4", "50.3", "64.8", "76.6", "85"]
    pencil_cues = [".25", "53.7", "73.85"]
    fx = []
    for track, label, cues, gain, length in [
        (2, "paper", page_cues, .11, .52), (3, "pencil", pencil_cues, .12, 1.44),
    ]:
        split = "".join(f"[{label}{i}in]" for i in range(len(cues)))
        fx.append(f"[{track}:a]asplit={len(cues)}{split}")
        for i, seconds in enumerate(cues):
            fx.append(f"[{label}{i}in]atrim=0:{length},volume={gain},"
                      f"adelay={round(float(seconds)*1000)}:all=1[{label}{i}]")
    accents = "".join(f"[{label}{i}]" for label, cues in (("paper",page_cues),("pencil",pencil_cues))
                      for i in range(len(cues)))
    mix = ("[1:a]asplit=2[head][tail];"
           "[head]atrim=start=0:end=77.2,asetpts=PTS-STARTPTS[opening];"
           "[tail]atrim=start=129.2:end=143,asetpts=PTS-STARTPTS[ending];"
           "[opening][ending]acrossfade=d=1:c1=qsin:c2=qsin,afade=t=out:st=88.7:d=1.3[score];"
           + ";".join(fx) +
           f";[score]{accents}amix=inputs={1+len(page_cues)+len(pencil_cues)}:duration=first:normalize=0,"
           "volume=-2dB,alimiter=limit=0.89:level=0:latency=1[mix]")
    result = work / "motion.mp4"
    run("-f","concat","-safe",0,"-i",playlist,"-i",path,"-i",sound/"PageTurn.wav",
        "-i",sound/"PencilWriting.wav","-filter_complex",mix,"-map","0:v","-map","[mix]",
        "-c:v","copy","-c:a","aac","-b:a","320k","-t",90,"-movflags","+faststart",result)
    result.replace(HERE / "晚熙_PV_纸面动效版.mp4")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("music", type=Path)
    parser.add_argument("capture", type=Path)
    parser.add_argument("--portraits", type=Path)
    parser.add_argument("--test", action="store_true", help="Render the intro and two portrait cards.")
    args = parser.parse_args()
    work = HERE / "Work" / ("motion-" + uuid4().hex[:8])
    work.mkdir(parents=True)
    last = 0
    previous = None
    segments = []
    footage = 0
    for i, shot in enumerate(TIMELINE[:7] if args.test else TIMELINE):
        frames = round(shot.end * FPS) - round(last * FPS)
        path = work / f"cut-{i:02}.mp4"
        if shot.design == "gameplay":
            run("-ss",shot.detail,"-i",args.capture,"-an","-vf","fps=30,scale=1920:1080,setsar=1",
                "-frames:v",frames,*ENCODE,path)
            previous = last_frame(path, frames)
            footage += frames
        else:
            previous = render_frames(path, shot, frames, previous, args.portraits)
        print(f"{last:5.1f}–{shot.end:5.1f} {shot.design} {shot.detail}", flush=True)
        last = shot.end
        segments.append(path)
    if not args.test:
        soundtrack(work, args.music, segments)
        print(f"{len(segments)} shots, {last:.1f} seconds, {footage/FPS:.1f} seconds real gameplay", flush=True)
    print(work, flush=True)


if __name__ == "__main__":
    main()
