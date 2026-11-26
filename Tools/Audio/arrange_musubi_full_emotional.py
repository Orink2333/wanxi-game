"""
arrange_musubi_full_emotional.py
《晚熙》主题音乐完整版 (3分30秒 6阶段情感曲线完整编配)

【6 阶段情感叙事曲线】：
Phase 1 (00:00 - 00:34, 小节 0..14)  : 只要钢琴 (Piano Solo) — 温柔的日常步调与心事自白
Phase 2 (00:34 - 01:00, 小节 15..26) : 弦乐加入 (Strings Join) — 花店初遇，大提琴与柔和弦乐温润承托
Phase 3 (01:00 - 01:41, 小节 27..44) : 激烈的小提琴钢琴合奏 (Passionate Ensemble Climax) — 情感爆发，奔涌的高潮
Phase 4 (01:41 - 02:17, 小节 45..60) : 变回只有钢琴，但偏向悲伤 (Solo Piano, Sad / Melancholic) — 孤独记忆，微风落泪，沉思留白
Phase 5 (02:17 - 02:48, 小节 61..74) : 也是只有钢琴，但更开心了 (Solo Piano, Playful / Hopeful) — 乌云散开，重拾希望，轻盈跃动的笑声
Phase 6 (02:48 - 03:31, 小节 75..93) : 回到和弦乐合奏，温暖情感 (Warm Grand Ensemble & Outro) — 相守相依，天鹅绒般的大团圆，安详定格
"""

from pathlib import Path
import sys, json, math
ROOT = Path(__file__).resolve().parent
for d in ['instrument_packages', 'packages', 'transcribe_packages']:
    sys.path.insert(0, str(ROOT / d))

import numpy as np
import soundfile as sf
import pretty_midi
import tinysoundfont
from scipy.signal import butter, sosfilt

OUT = ROOT.parents[1] / 'Audio/Production/晚熙_钢琴小提琴配乐'
OUT.mkdir(parents=True, exist_ok=True)

SR = 44100
BPM = 107.0
BEAT = 60.0 / BPM               # ~0.5607 s
BAR = BEAT * 4                  # ~2.2430 s
SIXTEENTH = BEAT / 4            # ~0.1402 s
TOTAL_BARS = 94
TOTAL_SEC = TOTAL_BARS * BAR    # ~210.84 s (3分31秒)
N = int(SR * TOTAL_SEC)

PROGRAMS = {
    'Piano_Bass': 0,           # 钢琴低音轨
    'Piano_Comp': 0,           # 钢琴伴奏轨
    'Piano_Melody': 0,         # 钢琴主旋律轨
    'Violin_Lead': 40,         # 小提琴主旋律
    'Viola_Warmth': 41,        # 中提琴温润共鸣
    'Cello': 42,               # 大提琴对位线条
    'Strings_Pad': 49,         # 柔和弦乐合奏 (Slow Strings)
    'Glockenspiel': 9,         # 八音盒/钟琴童话微光
    'Pizzicato': 45            # 轻盈拨弦跳动
}

PANNING = {
    'Piano_Bass': 58,
    'Piano_Comp': 68,
    'Piano_Melody': 64,
    'Violin_Lead': 44,
    'Viola_Warmth': 52,
    'Cello': 76,
    'Strings_Pad': 64,
    'Glockenspiel': 82,
    'Pizzicato': 36
}

tracks = {k: [] for k in PROGRAMS.keys()}

def add_note(track, start, end, pitch, vel):
    if start >= TOTAL_SEC - 0.2:
        return
    end = min(TOTAL_SEC - 0.05, end)
    if end > start + 0.03:
        tracks[track].append([float(start), float(end), int(pitch), int(np.clip(vel, 1, 120))])

# 和弦库定义
CHORDS = {
    # D 大调明亮/温暖系
    'Gmaj7':   {'bass': 43, 'root': 55, 'notes': [55, 59, 62, 66, 71]},  # G2, G3-B3-D4-F#4-B4
    'F#m7':    {'bass': 42, 'root': 54, 'notes': [54, 57, 61, 64, 69]},  # F#2, F#3-A3-C#4-E4-A4
    'Em7':     {'bass': 40, 'root': 52, 'notes': [52, 55, 59, 62, 67]},  # E2, E3-G3-B3-D4-G4
    'Bm7':     {'bass': 47, 'root': 59, 'notes': [47, 54, 57, 62, 66]},  # B2, B2-F#3-A3-D4-F#4
    'A7sus4':  {'bass': 45, 'root': 57, 'notes': [45, 52, 57, 62, 64]},  # A2, A2-E3-A3-D4-E4
    'A7':      {'bass': 45, 'root': 57, 'notes': [45, 52, 57, 61, 64]},  # A2, A2-E3-A3-C#4-E4
    'Dmaj7':   {'bass': 38, 'root': 50, 'notes': [38, 50, 57, 61, 66]},  # D2, D3-A3-C#4-F#4
    'D/F#':    {'bass': 42, 'root': 54, 'notes': [42, 50, 57, 62, 66]},  # F#2, D3-A3-D4-F#4
    'Gmaj7/D': {'bass': 38, 'root': 55, 'notes': [38, 55, 59, 62, 66]},  # D2, G3-B3-D4-F#4
    'Dmaj9':   {'bass': 38, 'root': 50, 'notes': [38, 50, 57, 61, 64, 66]},
    'D':       {'bass': 38, 'root': 50, 'notes': [38, 50, 57, 62, 66]},
    'A':       {'bass': 45, 'root': 57, 'notes': [45, 57, 61, 64, 69]},
    'G':       {'bass': 43, 'root': 55, 'notes': [43, 55, 59, 62, 67]},
    # 悲伤/小调叙事系 (Phase 4 专用)
    'Bm':      {'bass': 47, 'root': 59, 'notes': [47, 54, 59, 62, 66]},  # B2, B2-F#3-B3-D4-F#4
    'Bm/A':    {'bass': 45, 'root': 59, 'notes': [45, 54, 57, 62, 66]},  # A2, A2-F#3-A3-D4-F#4
    'Gmaj7_sad':{'bass': 43, 'root': 55, 'notes': [43, 50, 55, 59, 66]}, # G2, G2-D3-G3-B3-F#4
    'F#7_sad': {'bass': 42, 'root': 54, 'notes': [42, 48, 54, 58, 64]},  # F#2, F#2-C3-F#3-A#3-E4 (悲戚副属和弦)
    'Em9_sad': {'bass': 40, 'root': 52, 'notes': [40, 47, 52, 55, 62, 66]}, # E2, E2-B2-E3-G3-D4-F#4
    'A7b9_sad':{'bass': 45, 'root': 57, 'notes': [45, 52, 57, 61, 64, 67]}, # A2, A2-E3-A3-C#4-E4-G4
}

# 全曲 94 小节和弦结构规划
MEASURE_CHORDS = []

# Phase 1 (0..14): 只有钢琴，温暖自白
MEASURE_CHORDS += ['Gmaj7', 'F#m7', 'Em7', 'A7sus4'] # 0..3 Intro
MEASURE_CHORDS += ['Dmaj7', 'Gmaj7', 'F#m7', 'Bm7', 'Em7', 'A7', 'Dmaj7'] # 4..10 Verse A
MEASURE_CHORDS += ['Gmaj7', 'F#m7', 'Em7', 'A7sus4'] # 11..14 Pre-chorus

# Phase 2 (15..26): 弦乐加入，温润承托
MEASURE_CHORDS += ['Gmaj7', 'F#m7', 'Bm7', 'D/F#', 'Gmaj7', 'A7sus4', 'Bm7', 'A7'] # 15..22 Gentle Chorus
MEASURE_CHORDS += ['Dmaj7', 'Gmaj7/D', 'Dmaj9', 'A7sus4'] # 23..26 Transition to Climax

# Phase 3 (27..44): 激烈的小提琴钢琴合奏 (Passionate Peak!)
MEASURE_CHORDS += ['Dmaj7', 'Gmaj7', 'F#m7', 'Bm7', 'Em7', 'A7', 'Bm7', 'D/F#'] # 27..34 Verse B Driving
MEASURE_CHORDS += ['Gmaj7', 'F#m7', 'Bm7', 'D/F#', 'Gmaj7', 'A7', 'Bm7', 'A7'] # 35..42 Grand Climax Chorus
MEASURE_CHORDS += ['Em7', 'A7'] # 43..44 Climax Hold & Sudden Break

# Phase 4 (45..60): 变回只有钢琴，但偏向悲伤 (Solo Piano Sad)
MEASURE_CHORDS += ['Bm', 'Bm/A', 'Gmaj7_sad', 'F#7_sad'] # 45..48 孤单记忆
MEASURE_CHORDS += ['Em9_sad', 'F#m7', 'Bm', 'Bm/A']       # 49..52 脆弱叹息
MEASURE_CHORDS += ['Gmaj7_sad', 'F#7_sad', 'Em9_sad', 'Bm'] # 53..56 泪眼凝视
MEASURE_CHORDS += ['Em7', 'A7b9_sad', 'Bm', 'A7sus4']    # 57..60 情绪回转，准备迎接微光

# Phase 5 (61..74): 也是只有钢琴，但更开心了 (Solo Piano Playful & Bright)
MEASURE_CHORDS += ['D', 'G', 'A', 'D']      # 61..64 阳光洒下，欢快的微风
MEASURE_CHORDS += ['G', 'F#m7', 'Bm7', 'Em7', 'A7', 'D'] # 65..70 灵动笑颜，轻盈对答
MEASURE_CHORDS += ['Gmaj7', 'A7', 'Bm7', 'A7sus4']       # 71..74 满怀期待，蓄力推向终章

# Phase 6 (75..93): 回到和弦乐合奏，温暖情感与大团圆 (Grand Warm Ensemble & Outro)
MEASURE_CHORDS += ['Gmaj7', 'F#m7', 'Bm7', 'D/F#']       # 75..78 暖光相拥
MEASURE_CHORDS += ['Gmaj7', 'A7', 'Bm7', 'D']            # 79..82 永恒守护
MEASURE_CHORDS += ['Gmaj7', 'F#m7', 'Em7', 'A7']         # 83..86 深情铭记
MEASURE_CHORDS += ['Dmaj7', 'Gmaj7/D', 'Dmaj7', 'Gmaj7/D', 'Dmaj9', 'Dmaj9', 'D'] # 87..93 柔和尾声淡出

print(f'Total measures planned: {len(MEASURE_CHORDS)} (Expected: {TOTAL_BARS})')

# =========================================================================
# 1. 钢琴声部全曲编排 (Bass & Comping)
# =========================================================================
for bar_idx, chord_name in enumerate(MEASURE_CHORDS):
    t_bar = bar_idx * BAR
    ch = CHORDS[chord_name]
    bass_pitch = ch['bass']
    chord_notes = ch['notes']
    
    # 判断当前所处的情感阶段
    if bar_idx < 15:
        phase = 1 # 纯钢琴温柔
    elif bar_idx < 27:
        phase = 2 # 弦乐温润加入
    elif bar_idx < 45:
        phase = 3 # 激情合奏
    elif bar_idx < 61:
        phase = 4 # 纯钢琴悲伤
    elif bar_idx < 75:
        phase = 5 # 纯钢琴开心灵动
    else:
        phase = 6 # 温暖室内乐大合奏
        
    # --- 左手低音 (Bass) ---
    if phase == 1:
        # Phase 1: 只要钢琴，舒适 R&B 律动
        b_vel = 58 if bar_idx < 11 else (62 if bar_idx == 14 else 48)
        add_note('Piano_Bass', t_bar, t_bar + BEAT * 1.8, bass_pitch, b_vel)
        add_note('Piano_Bass', t_bar, t_bar + BEAT * 1.8, bass_pitch + 12, b_vel - 10)
        add_note('Piano_Bass', t_bar + BEAT * 2, t_bar + BEAT * 3.6, bass_pitch + 7, b_vel - 8)
        if bar_idx not in [10, 14]:
            add_note('Piano_Bass', t_bar + BEAT * 3.5, t_bar + BEAT * 3.95, bass_pitch + 2, b_vel - 12)
            
    elif phase == 2:
        # Phase 2: 弦乐温润加入，钢琴伴奏柔和衬托
        b_vel = 62
        add_note('Piano_Bass', t_bar, t_bar + BEAT * 1.8, bass_pitch, b_vel)
        add_note('Piano_Bass', t_bar, t_bar + BEAT * 1.8, bass_pitch + 12, b_vel - 8)
        add_note('Piano_Bass', t_bar + BEAT * 1.5, t_bar + BEAT * 2.2, bass_pitch + 7, b_vel - 6)
        add_note('Piano_Bass', t_bar + BEAT * 2.0, t_bar + BEAT * 3.2, bass_pitch, b_vel - 2)
        add_note('Piano_Bass', t_bar + BEAT * 3.5, t_bar + BEAT * 3.95, bass_pitch + 12, b_vel - 4)

    elif phase == 3:
        # Phase 3: 激烈合奏！强劲的双八度重击与推力
        b_vel = 76
        add_note('Piano_Bass', t_bar, t_bar + BEAT * 1.8, bass_pitch - 12, b_vel + 4)
        add_note('Piano_Bass', t_bar, t_bar + BEAT * 1.8, bass_pitch, b_vel)
        add_note('Piano_Bass', t_bar + BEAT * 1.0, t_bar + BEAT * 1.8, bass_pitch + 7, b_vel - 4)
        add_note('Piano_Bass', t_bar + BEAT * 1.5, t_bar + BEAT * 2.2, bass_pitch + 12, b_vel - 2)
        add_note('Piano_Bass', t_bar + BEAT * 2.0, t_bar + BEAT * 2.8, bass_pitch - 12, b_vel + 2)
        add_note('Piano_Bass', t_bar + BEAT * 2.5, t_bar + BEAT * 3.2, bass_pitch, b_vel)
        add_note('Piano_Bass', t_bar + BEAT * 3.0, t_bar + BEAT * 3.8, bass_pitch + 7, b_vel - 2)
        add_note('Piano_Bass', t_bar + BEAT * 3.5, t_bar + BEAT * 3.95, bass_pitch + 12, b_vel)

    elif phase == 4:
        # Phase 4: 只有钢琴，偏向悲伤。低音深沉、空旷、留白多
        b_vel = 48
        add_note('Piano_Bass', t_bar, t_bar + BAR * 0.9, bass_pitch - 12, b_vel - 4)
        add_note('Piano_Bass', t_bar, t_bar + BAR * 0.9, bass_pitch, b_vel)
        if bar_idx % 2 == 1:
            add_note('Piano_Bass', t_bar + BEAT * 2.0, t_bar + BAR * 0.9, bass_pitch + 7, b_vel - 6)

    elif phase == 5:
        # Phase 5: 只有钢琴，但更开心了！轻快的跳音与弹力步态
        b_vel = 58
        add_note('Piano_Bass', t_bar, t_bar + BEAT * 0.65, bass_pitch, b_vel)
        add_note('Piano_Bass', t_bar + BEAT * 1.0, t_bar + BEAT * 1.65, bass_pitch + 12, b_vel - 8)
        add_note('Piano_Bass', t_bar + BEAT * 2.0, t_bar + BEAT * 2.65, bass_pitch + 7, b_vel - 4)
        add_note('Piano_Bass', t_bar + BEAT * 3.0, t_bar + BEAT * 3.65, bass_pitch + 12, b_vel - 6)
        # 活泼的切分半音走动
        add_note('Piano_Bass', t_bar + BEAT * 3.5, t_bar + BEAT * 3.95, bass_pitch + (1 if bar_idx % 2 == 0 else -1), b_vel - 8)

    elif phase == 6:
        # Phase 6: 终章温暖室内乐大合奏，钢琴如同阳光般宽广荡漾
        b_vel = 66
        add_note('Piano_Bass', t_bar, t_bar + BEAT * 1.8, bass_pitch - 12, b_vel)
        add_note('Piano_Bass', t_bar, t_bar + BEAT * 1.8, bass_pitch, b_vel)
        add_note('Piano_Bass', t_bar + BEAT * 1.5, t_bar + BEAT * 2.2, bass_pitch + 7, b_vel - 6)
        add_note('Piano_Bass', t_bar + BEAT * 2.0, t_bar + BEAT * 3.2, bass_pitch, b_vel - 2)
        add_note('Piano_Bass', t_bar + BEAT * 3.5, t_bar + BEAT * 3.95, bass_pitch + 12, b_vel - 4)

    # --- 右手伴奏 (Comping) ---
    if phase == 1:
        # Phase 1: 细腻柔和切分
        c_vel = 48
        for idx, p in enumerate(chord_notes[1:4]):
            add_note('Piano_Comp', t_bar + idx * 0.025, t_bar + BEAT * 1.2, p, c_vel - idx * 2)
        t_sync = t_bar + BEAT * 1.5
        for p in chord_notes[2:5]:
            add_note('Piano_Comp', t_sync, t_sync + BEAT * 0.65, p, c_vel + 4)
        add_note('Piano_Comp', t_bar + BEAT * 2.5, t_bar + BEAT * 3.2, chord_notes[1], c_vel - 8)
        for p in chord_notes[1:3]:
            add_note('Piano_Comp', t_bar + BEAT * 3.0, t_bar + BEAT * 3.7, p, c_vel - 4)

    elif phase == 2:
        # Phase 2: 16分音符连绵琶音，温润舒展
        c_vel = 56
        pattern = [1, 2, 3, 4, 2, 3, 4, 3, 1, 2, 3, 4, 3, 2, 1, 2]
        for step, note_idx in enumerate(pattern):
            t_step = t_bar + step * SIXTEENTH
            p = chord_notes[min(note_idx, len(chord_notes)-1)]
            v = (c_vel + 4) if step in [4, 12] else (c_vel - 6)
            add_note('Piano_Comp', t_step, t_step + SIXTEENTH * 2.2, p, v)

    elif phase == 3:
        # Phase 3: 激烈合奏！高速双手琶音浪潮 + 强劲反拍切分
        c_vel = 68
        for step in range(16):
            t_step = t_bar + step * SIXTEENTH
            p = chord_notes[(step % (len(chord_notes)-1)) + 1]
            is_accent = (step in [4, 6, 12, 14]) # 极具动力的反拍重音
            v = (c_vel + 10) if is_accent else (c_vel - 4)
            add_note('Piano_Comp', t_step, t_step + SIXTEENTH * 2.5, p, v)

    elif phase == 4:
        # Phase 4: 悲伤钢琴独奏。如水滴般散落的琶音，音符孤立脆弱
        c_vel = 44
        for idx, p in enumerate(chord_notes[1:4]):
            t_on = t_bar + BEAT * (idx * 0.9)
            add_note('Piano_Comp', t_on, t_on + BEAT * 1.8, p, c_vel - idx * 3)

    elif phase == 5:
        # Phase 5: 欢快开心的钢琴！轻快活泼的断奏 (Staccato) 与摇摆节奏
        c_vel = 56
        # 1拍半，2拍，3拍半，4拍欢快弹跳
        for beat_pos in [0.5, 1.5, 2.5, 3.5]:
            t_hit = t_bar + beat_pos * BEAT
            for p in chord_notes[2:5]:
                add_note('Piano_Comp', t_hit, t_hit + BEAT * 0.35, p, c_vel + 2)

    elif phase == 6:
        # Phase 6: 终章温暖大合奏，如金色波浪般的分解和弦
        c_vel = 60
        pattern = [1, 2, 3, 4, 3, 2, 1, 2, 3, 4, 3, 2, 1, 2, 3, 4]
        for step, note_idx in enumerate(pattern):
            t_step = t_bar + step * SIXTEENTH
            p = chord_notes[min(note_idx, len(chord_notes)-1)]
            add_note('Piano_Comp', t_step, t_step + SIXTEENTH * 2.2, p, c_vel - 4)

# =========================================================================
# 2. 旋律线编排 (Melodic Design across 6 Phases)
# =========================================================================

# --- Phase 1 (00:00 - 00:34): 只有钢琴，诉说自白 ---
# Intro (0..3)
intro_mel = [
    (0.0*BAR + BEAT*1.0, 0.45, 74, 58), (0.0*BAR + BEAT*2.0, 0.45, 78, 62), (0.0*BAR + BEAT*3.0, 0.85, 81, 64),
    (1.0*BAR + BEAT*0.5, 0.40, 78, 60), (1.0*BAR + BEAT*1.5, 0.50, 76, 58), (1.0*BAR + BEAT*2.5, 0.90, 74, 62),
    (2.0*BAR + BEAT*1.0, 0.45, 71, 56), (2.0*BAR + BEAT*2.0, 0.45, 74, 58), (2.0*BAR + BEAT*3.0, 0.85, 76, 60),
    (3.0*BAR + BEAT*1.0, 0.50, 78, 62), (3.0*BAR + BEAT*2.0, 0.50, 76, 60), (3.0*BAR + BEAT*3.0, 1.20, 74, 64),
]
for t, d, p, v in intro_mel: add_note('Piano_Melody', t, t+d, p, v)

# Verse A (4..10)
verse_mel = [
    (4.0*BAR + BEAT*1.0, 0.28, 76, 62), (4.0*BAR + BEAT*1.5, 0.35, 78, 65), (4.0*BAR + BEAT*2.5, 0.30, 76, 60), (4.0*BAR + BEAT*3.0, 0.50, 75, 58),
    (5.0*BAR + BEAT*0.5, 0.25, 74, 58), (5.0*BAR + BEAT*1.0, 0.35, 76, 62), (5.0*BAR + BEAT*1.75, 0.45, 78, 66), (5.0*BAR + BEAT*2.5, 0.25, 74, 60), (5.0*BAR + BEAT*3.0, 0.35, 71, 58), (5.0*BAR + BEAT*3.5, 0.65, 74, 62),
    (6.0*BAR + BEAT*1.0, 0.30, 79, 62), (6.0*BAR + BEAT*1.75, 0.40, 74, 60), (6.0*BAR + BEAT*2.75, 0.30, 76, 62), (6.0*BAR + BEAT*3.25, 0.45, 78, 65),
    (7.0*BAR + BEAT*0.0, 0.35, 76, 60), (7.0*BAR + BEAT*1.0, 0.90, 76, 62), (7.0*BAR + BEAT*2.75, 0.40, 74, 60), (7.0*BAR + BEAT*3.5, 0.80, 74, 58),
    (8.0*BAR + BEAT*1.0, 0.30, 76, 60), (8.0*BAR + BEAT*1.5, 0.35, 78, 64), (8.0*BAR + BEAT*2.25, 0.35, 76, 60), (8.0*BAR + BEAT*3.0, 0.35, 76, 62), (8.0*BAR + BEAT*3.5, 0.45, 78, 66),
    (9.0*BAR + BEAT*0.75, 0.35, 71, 58), (9.0*BAR + BEAT*1.75, 0.30, 78, 64), (9.0*BAR + BEAT*2.25, 0.35, 79, 65), (9.0*BAR + BEAT*2.75, 0.40, 81, 68), (9.0*BAR + BEAT*3.5, 0.85, 74, 66),
    (10.0*BAR + BEAT*1.0, 0.35, 81, 66), (10.0*BAR + BEAT*1.5, 0.45, 83, 70), (10.0*BAR + BEAT*2.5, 0.40, 81, 68), (10.0*BAR + BEAT*3.25, 0.70, 78, 64),
]
for t, d, p, v in verse_mel: add_note('Piano_Melody', t, t+d, p, v)

# Pre-chorus (11..14)
prechorus_mel = [
    (11.0*BAR + BEAT*1.0, 1.10, 76, 62), (11.0*BAR + BEAT*3.0, 0.35, 79, 64), (11.0*BAR + BEAT*3.5, 0.45, 81, 68),
    (12.0*BAR + BEAT*0.5, 0.35, 79, 64), (12.0*BAR + BEAT*1.0, 0.45, 81, 67), (12.0*BAR + BEAT*2.0, 0.55, 78, 68), (12.0*BAR + BEAT*3.0, 0.40, 83, 70), (12.0*BAR + BEAT*3.5, 0.70, 81, 68),
    (13.0*BAR + BEAT*1.0, 0.35, 78, 64), (13.0*BAR + BEAT*1.5, 0.35, 79, 66), (13.0*BAR + BEAT*2.0, 0.45, 81, 68), (13.0*BAR + BEAT*3.0, 1.20, 76, 66),
    (14.0*BAR + BEAT*1.0, 0.40, 79, 68), (14.0*BAR + BEAT*1.75, 0.50, 78, 70), (14.0*BAR + BEAT*2.75, 0.85, 76, 72),
]
for t, d, p, v in prechorus_mel: add_note('Piano_Melody', t, t+d, p, v)

# --- Phase 2 (00:34 - 01:00): 弦乐加入，温润室内乐合奏 ---
# 小提琴温润旋律 (15..22)
phase2_violin = [
    (15.0*BAR + BEAT*0.5, 0.35, 71, 62), (15.0*BAR + BEAT*1.0, 0.45, 74, 64), (15.0*BAR + BEAT*1.75, 0.35, 76, 62), (15.0*BAR + BEAT*2.25, 0.50, 78, 66), (15.0*BAR + BEAT*3.0, 0.70, 74, 64),
    (16.0*BAR + BEAT*0.0, 0.40, 76, 64), (16.0*BAR + BEAT*0.75, 0.50, 73, 65), (16.0*BAR + BEAT*1.5, 0.50, 69, 64), (16.0*BAR + BEAT*2.5, 0.40, 66, 62), (16.0*BAR + BEAT*3.25, 0.85, 69, 66),
    (17.0*BAR + BEAT*1.0, 0.30, 69, 66), (17.0*BAR + BEAT*1.5, 0.35, 71, 68), (17.0*BAR + BEAT*2.0, 0.55, 74, 70), (17.0*BAR + BEAT*3.0, 0.85, 69, 66),
    (18.0*BAR + BEAT*0.25, 0.30, 71, 66), (18.0*BAR + BEAT*0.75, 0.55, 74, 70), (18.0*BAR + BEAT*1.75, 0.75, 69, 66), (18.0*BAR + BEAT*2.75, 0.35, 66, 64), (18.0*BAR + BEAT*3.25, 0.35, 64, 62), (18.0*BAR + BEAT*3.75, 0.45, 62, 64),
    (19.0*BAR + BEAT*1.0, 0.30, 69, 66), (19.0*BAR + BEAT*1.5, 0.35, 71, 68), (19.0*BAR + BEAT*2.0, 0.60, 74, 70), (19.0*BAR + BEAT*3.0, 0.40, 74, 68), (19.0*BAR + BEAT*3.5, 0.60, 71, 66),
    (20.0*BAR + BEAT*0.5, 0.40, 71, 66), (20.0*BAR + BEAT*1.25, 0.45, 74, 68), (20.0*BAR + BEAT*2.0, 0.40, 73, 68), (20.0*BAR + BEAT*2.75, 0.90, 69, 66),
    (21.0*BAR + BEAT*0.5, 0.40, 66, 64), (21.0*BAR + BEAT*1.0, 0.45, 64, 62), (21.0*BAR + BEAT*1.75, 0.35, 66, 64), (21.0*BAR + BEAT*2.25, 0.35, 67, 65), (21.0*BAR + BEAT*2.75, 0.35, 66, 64), (21.0*BAR + BEAT*3.25, 0.40, 64, 62), (21.0*BAR + BEAT*3.75, 0.40, 62, 64),
    (22.0*BAR + BEAT*0.25, 0.35, 67, 65), (22.0*BAR + BEAT*0.75, 0.45, 71, 66), (22.0*BAR + BEAT*1.5, 0.55, 73, 68), (22.0*BAR + BEAT*2.25, 0.45, 76, 70), (22.0*BAR + BEAT*3.0, 0.85, 74, 72),
]
for t, d, p, v in phase2_violin:
    add_note('Violin_Lead', t, t+d+0.1, p, v)
    add_note('Viola_Warmth', t+0.005, t+d+0.1, p if p < 72 else p - 12, v - 8)

# 大提琴对位 (15..26)
for b_i in range(15, 27):
    t_b = b_i * BAR
    ch = CHORDS[MEASURE_CHORDS[b_i]]
    add_note('Cello', t_b, t_b + BEAT*1.8, ch['bass'], 62)
    add_note('Cello', t_b + BEAT*2.0, t_b + BEAT*3.8, ch['bass'] + 12, 58)
    # 柔和弦乐铺底
    for p in ch['notes'][1:4]: add_note('Strings_Pad', t_b, t_b + BAR + 0.1, p, 46)

# --- Phase 3 (01:00 - 01:41): 激烈的小提琴钢琴合奏！激情澎湃的高潮 ---
# 激进铺垫与攀升 (27..34)
phase3_build = [
    (27.0*BAR + BEAT*0.5, 0.4, 74, 70), (27.0*BAR + BEAT*1.5, 0.4, 76, 72), (27.0*BAR + BEAT*2.5, 0.8, 78, 75),
    (28.0*BAR + BEAT*0.5, 0.4, 79, 72), (28.0*BAR + BEAT*1.5, 0.4, 81, 75), (28.0*BAR + BEAT*2.5, 0.8, 83, 78),
    (29.0*BAR + BEAT*0.5, 0.4, 81, 75), (29.0*BAR + BEAT*1.5, 0.4, 78, 74), (29.0*BAR + BEAT*2.5, 0.8, 76, 76),
    (30.0*BAR + BEAT*0.5, 0.4, 74, 74), (30.0*BAR + BEAT*1.5, 0.4, 76, 76), (30.0*BAR + BEAT*2.5, 0.8, 78, 78),
    (31.0*BAR + BEAT*0.5, 0.4, 79, 78), (31.0*BAR + BEAT*1.5, 0.4, 81, 80), (31.0*BAR + BEAT*2.5, 0.8, 83, 82),
    (32.0*BAR + BEAT*0.5, 0.4, 86, 84), (32.0*BAR + BEAT*1.5, 0.4, 85, 82), (32.0*BAR + BEAT*2.5, 0.8, 83, 80),
    (33.0*BAR + BEAT*0.5, 0.4, 81, 80), (33.0*BAR + BEAT*1.5, 0.4, 83, 82), (33.0*BAR + BEAT*2.5, 0.8, 86, 85),
    (34.0*BAR + BEAT*0.5, 0.4, 88, 88), (34.0*BAR + BEAT*1.5, 0.8, 86, 88), (34.0*BAR + BEAT*3.0, 0.8, 83, 85),
]
for t, d, p, v in phase3_build:
    add_note('Violin_Lead', t, t+d+0.1, p, v)
    add_note('Viola_Warmth', t+0.005, t+d+0.1, p - 12, v - 6)

# 激烈副歌主合奏 (35..44) — 极具张力的激情高歌！
phase3_chorus = [
    # 35 Gmaj7
    (35.0*BAR + BEAT*0.5, 0.35, 79, 82), (35.0*BAR + BEAT*1.0, 0.45, 81, 85), (35.0*BAR + BEAT*1.75, 0.35, 83, 84), (35.0*BAR + BEAT*2.25, 0.50, 86, 88), (35.0*BAR + BEAT*3.0, 0.70, 83, 85),
    # 36 F#m7
    (36.0*BAR + BEAT*0.0, 0.40, 85, 86), (36.0*BAR + BEAT*0.75, 0.50, 81, 85), (36.0*BAR + BEAT*1.5, 0.50, 78, 84), (36.0*BAR + BEAT*2.5, 0.40, 78, 82), (36.0*BAR + BEAT*3.25, 0.85, 81, 86),
    # 37 Bm7: Hook 极点
    (37.0*BAR + BEAT*1.0, 0.30, 81, 88), (37.0*BAR + BEAT*1.5, 0.35, 83, 90), (37.0*BAR + BEAT*2.0, 0.55, 86, 92), (37.0*BAR + BEAT*3.0, 0.85, 81, 88),
    # 38 D/F#
    (38.0*BAR + BEAT*0.25, 0.30, 83, 88), (38.0*BAR + BEAT*0.75, 0.55, 86, 92), (38.0*BAR + BEAT*1.75, 0.75, 81, 88), (38.0*BAR + BEAT*2.75, 0.35, 78, 85), (38.0*BAR + BEAT*3.25, 0.35, 76, 82), (38.0*BAR + BEAT*3.75, 0.45, 74, 85),
    # 39 Gmaj7
    (39.0*BAR + BEAT*1.0, 0.30, 81, 86), (39.0*BAR + BEAT*1.5, 0.35, 83, 88), (39.0*BAR + BEAT*2.0, 0.60, 86, 92), (39.0*BAR + BEAT*3.0, 0.40, 86, 90), (39.0*BAR + BEAT*3.5, 0.60, 83, 88),
    # 40 A7
    (40.0*BAR + BEAT*0.5, 0.40, 83, 88), (40.0*BAR + BEAT*1.25, 0.45, 86, 90), (40.0*BAR + BEAT*2.0, 0.40, 85, 90), (40.0*BAR + BEAT*2.75, 0.90, 81, 88),
    # 41 Bm7
    (41.0*BAR + BEAT*0.5, 0.40, 78, 85), (41.0*BAR + BEAT*1.0, 0.45, 76, 82), (41.0*BAR + BEAT*1.75, 0.35, 78, 85), (41.0*BAR + BEAT*2.25, 0.35, 79, 86), (41.0*BAR + BEAT*2.75, 0.35, 78, 85), (41.0*BAR + BEAT*3.25, 0.40, 76, 82), (41.0*BAR + BEAT*3.75, 0.40, 74, 85),
    # 42 A7
    (42.0*BAR + BEAT*0.25, 0.35, 76, 85), (42.0*BAR + BEAT*0.75, 0.45, 79, 88), (42.0*BAR + BEAT*1.5, 0.55, 81, 90), (42.0*BAR + BEAT*2.25, 0.45, 85, 92), (42.0*BAR + BEAT*3.0, 0.85, 86, 95),
    # 43..44 极峰爆发持音与突弱收住
    (43.0*BAR + BEAT*0.0, 2.0, 88, 96), # E6 爆鸣！
    (43.0*BAR + BEAT*2.5, 1.8, 86, 92), # D6
    (44.0*BAR + BEAT*1.0, 1.5, 81, 85), # A5 戛然而止！
]
for t, d, p, v in phase3_chorus:
    add_note('Violin_Lead', t, t+d+0.1, p, v)
    add_note('Viola_Warmth', t+0.005, t+d+0.1, p - 12, v - 8)
    if p >= 83: add_note('Glockenspiel', t, t+0.8, p, v - 24)

# Phase 3 的大提琴与弦乐全力承托
for b_i in range(27, 44):
    t_b = b_i * BAR
    ch = CHORDS[MEASURE_CHORDS[b_i]]
    # 激情大提琴强奏
    add_note('Cello', t_b, t_b + BEAT*1.8, ch['bass'] - 12, 75)
    add_note('Cello', t_b, t_b + BEAT*1.8, ch['bass'], 75)
    add_note('Cello', t_b + BEAT*2.0, t_b + BEAT*3.8, ch['bass'] + 7, 72)
    # 弦乐 Pad 饱满烘托
    for p in ch['notes'][1:4]: add_note('Strings_Pad', t_b, t_b + BAR + 0.1, p, 58)
    # 拨弦 Pizzicato 心跳律动推进
    for p_offset in [0.0, 1.5, 2.0, 3.5]:
        add_note('Pizzicato', t_b + p_offset*BEAT, t_b + p_offset*BEAT + 0.25, ch['bass'] + 24, 62)

# --- Phase 4 (01:41 - 02:17, 小节 45..60): 变回只有钢琴，但偏向悲伤 ---
# 弦乐全消！纯钢琴小调凄美独白，如夜深独自抚摸旧照片，留白与抽泣感
phase4_sad_piano_melody = [
    # 45 Bm (降下沉思)
    (45.0*BAR + BEAT*1.0, 0.6, 74, 52), # D5
    (45.0*BAR + BEAT*2.0, 0.6, 73, 50), # C#5
    (45.0*BAR + BEAT*3.0, 1.2, 71, 54), # B4
    # 46 Bm/A (孤寂低诉)
    (46.0*BAR + BEAT*1.0, 0.5, 69, 50), # A4
    (46.0*BAR + BEAT*2.0, 0.5, 71, 52), # B4
    (46.0*BAR + BEAT*3.0, 1.2, 74, 55), # D5
    # 47 Gmaj7_sad (悲凉叹息)
    (47.0*BAR + BEAT*0.5, 0.4, 73, 52), # C#5
    (47.0*BAR + BEAT*1.5, 0.6, 71, 50), # B4
    (47.0*BAR + BEAT*2.5, 1.4, 66, 48), # F#4
    # 48 F#7_sad (撕扯之痛，小调副属和弦 A#)
    (48.0*BAR + BEAT*1.0, 0.5, 70, 55), # A#4
    (48.0*BAR + BEAT*2.0, 0.5, 71, 54), # B4
    (48.0*BAR + BEAT*3.0, 1.2, 73, 56), # C#5
    # 49 Em9_sad (回忆碎片)
    (49.0*BAR + BEAT*0.5, 0.4, 74, 52), # D5
    (49.0*BAR + BEAT*1.5, 0.4, 76, 54), # E5
    (49.0*BAR + BEAT*2.5, 1.2, 78, 56), # F#5
    # 50 F#m7
    (50.0*BAR + BEAT*1.0, 0.5, 76, 52), # E5
    (50.0*BAR + BEAT*2.0, 0.5, 74, 50), # D5
    (50.0*BAR + BEAT*3.0, 1.2, 73, 52), # C#5
    # 51 Bm
    (51.0*BAR + BEAT*0.5, 0.5, 71, 52), # B4
    (51.0*BAR + BEAT*1.5, 1.2, 71, 54), # B4
    (51.0*BAR + BEAT*3.0, 0.8, 69, 50), # A4
    # 52 Bm/A
    (52.0*BAR + BEAT*1.0, 1.5, 66, 48), # F#4
    # 53 Gmaj7_sad
    (53.0*BAR + BEAT*1.0, 0.6, 74, 52), # D5
    (53.0*BAR + BEAT*2.0, 0.6, 73, 50), # C#5
    (53.0*BAR + BEAT*3.0, 1.0, 71, 52), # B4
    # 54 F#7_sad
    (54.0*BAR + BEAT*1.0, 0.6, 70, 54), # A#4
    (54.0*BAR + BEAT*2.0, 1.2, 71, 55), # B4
    # 55 Em9_sad
    (55.0*BAR + BEAT*0.5, 0.5, 74, 52), # D5
    (55.0*BAR + BEAT*1.5, 0.5, 76, 54), # E5
    (55.0*BAR + BEAT*2.5, 1.2, 74, 50), # D5
    # 56 Bm
    (56.0*BAR + BEAT*1.0, 1.8, 71, 52), # B4
    # 57..60 (转折与复苏之兆：Em7 -> A7b9 -> Bm -> A7sus4)
    (57.0*BAR + BEAT*1.0, 0.5, 67, 50), # G4
    (57.0*BAR + BEAT*2.0, 0.5, 69, 52), # A4
    (57.0*BAR + BEAT*3.0, 0.8, 71, 54), # B4
    (58.0*BAR + BEAT*1.0, 0.5, 73, 54), # C#5
    (58.0*BAR + BEAT*2.0, 0.5, 74, 56), # D5
    (58.0*BAR + BEAT*3.0, 1.0, 76, 58), # E5
    (59.0*BAR + BEAT*1.0, 1.5, 78, 60), # F#5
    (60.0*BAR + BEAT*0.5, 0.4, 79, 62), # G5
    (60.0*BAR + BEAT*1.5, 0.4, 81, 64), # A5
    (60.0*BAR + BEAT*2.5, 0.8, 83, 66), # B5 (破晓之音！)
]
for t, d, p, v in phase4_sad_piano_melody: add_note('Piano_Melody', t, t+d, p, v)

# --- Phase 5 (02:17 - 02:48, 小节 61..74): 也是只有钢琴，但更开心了！ ---
# 阳光穿透乌云，跳跃轻快的高音小琶音、俏皮切分音与欢快大调旋律
phase5_happy_piano_melody = [
    # 61 D 大调明澈欢快跳跃
    (61.0*BAR + BEAT*0.0, 0.25, 86, 68), # D6
    (61.0*BAR + BEAT*0.5, 0.25, 83, 65), # B5
    (61.0*BAR + BEAT*1.0, 0.45, 81, 68), # A5
    (61.0*BAR + BEAT*2.0, 0.30, 78, 65), # F#5
    (61.0*BAR + BEAT*2.5, 0.30, 81, 68), # A5
    (61.0*BAR + BEAT*3.0, 0.50, 86, 72), # D6
    # 62 G 欢快呼应
    (62.0*BAR + BEAT*0.5, 0.30, 83, 68), # B5
    (62.0*BAR + BEAT*1.0, 0.30, 86, 70), # D6
    (62.0*BAR + BEAT*1.5, 0.45, 88, 74), # E6
    (62.0*BAR + BEAT*2.5, 0.30, 86, 70), # D6
    (62.0*BAR + BEAT*3.0, 0.60, 83, 68), # B5
    # 63 A 俏皮踏步
    (63.0*BAR + BEAT*0.5, 0.30, 81, 68), # A5
    (63.0*BAR + BEAT*1.0, 0.30, 83, 70), # B5
    (63.0*BAR + BEAT*1.5, 0.40, 85, 72), # C#6
    (63.0*BAR + BEAT*2.5, 0.30, 86, 75), # D6
    (63.0*BAR + BEAT*3.0, 0.60, 81, 70), # A5
    # 64 D 甜美定格
    (64.0*BAR + BEAT*0.5, 0.30, 78, 66), # F#5
    (64.0*BAR + BEAT*1.0, 0.30, 81, 68), # A5
    (64.0*BAR + BEAT*1.5, 0.80, 86, 74), # D6
    # 65..70 (活泼相伴的轻快漫步)
    (65.0*BAR + BEAT*0.5, 0.25, 79, 65), (65.0*BAR + BEAT*1.0, 0.35, 81, 68), (65.0*BAR + BEAT*2.0, 0.30, 83, 70), (65.0*BAR + BEAT*2.5, 0.45, 86, 74),
    (66.0*BAR + BEAT*0.5, 0.30, 85, 70), (66.0*BAR + BEAT*1.0, 0.30, 81, 68), (66.0*BAR + BEAT*2.0, 0.30, 78, 66), (66.0*BAR + BEAT*3.0, 0.60, 81, 72),
    (67.0*BAR + BEAT*0.5, 0.30, 83, 70), (67.0*BAR + BEAT*1.0, 0.30, 86, 74), (67.0*BAR + BEAT*2.0, 0.50, 88, 76), (67.0*BAR + BEAT*3.0, 0.50, 86, 74),
    (68.0*BAR + BEAT*0.5, 0.30, 83, 70), (68.0*BAR + BEAT*1.0, 0.30, 81, 68), (68.0*BAR + BEAT*2.0, 0.30, 78, 66), (68.0*BAR + BEAT*3.0, 0.60, 81, 72),
    (69.0*BAR + BEAT*0.5, 0.30, 83, 72), (69.0*BAR + BEAT*1.0, 0.30, 86, 75), (69.0*BAR + BEAT*2.0, 0.50, 88, 78), (69.0*BAR + BEAT*3.0, 0.60, 86, 76),
    (70.0*BAR + BEAT*0.5, 0.40, 86, 75), (70.0*BAR + BEAT*1.5, 0.40, 83, 72), (70.0*BAR + BEAT*2.5, 0.80, 81, 70),
    # 71..74 蓄力迎接终章重聚
    (71.0*BAR + BEAT*0.5, 0.30, 79, 68), (71.0*BAR + BEAT*1.5, 0.40, 81, 72), (71.0*BAR + BEAT*2.5, 0.70, 83, 75),
    (72.0*BAR + BEAT*0.5, 0.30, 81, 72), (72.0*BAR + BEAT*1.5, 0.40, 83, 75), (72.0*BAR + BEAT*2.5, 0.70, 86, 78),
    (73.0*BAR + BEAT*0.5, 0.30, 83, 75), (73.0*BAR + BEAT*1.5, 0.40, 86, 78), (73.0*BAR + BEAT*2.5, 0.80, 88, 82),
    (74.0*BAR + BEAT*0.5, 0.50, 86, 80), (74.0*BAR + BEAT*1.5, 0.50, 85, 82), (74.0*BAR + BEAT*2.5, 1.00, 81, 84), # 准备迎入温暖室内乐弦乐群！
]
for t, d, p, v in phase5_happy_piano_melody: add_note('Piano_Melody', t, t+d, p, v)

# --- Phase 6 (02:48 - 03:31, 小节 75..93): 回到和弦乐合奏，温暖情感的大团圆与终结 ---
# 温润、无刺耳、100% 协和小提琴领衔 (75..86)
phase6_warm_reunion_violin = [
    # 75 Gmaj7 暖意重逢
    (75.0*BAR + BEAT*0.5, 0.35, 71, 68), (75.0*BAR + BEAT*1.0, 0.45, 74, 70), (75.0*BAR + BEAT*1.75, 0.35, 76, 68), (75.0*BAR + BEAT*2.25, 0.50, 78, 72), (75.0*BAR + BEAT*3.0, 0.70, 74, 70),
    # 76 F#m7
    (76.0*BAR + BEAT*0.0, 0.40, 76, 70), (76.0*BAR + BEAT*0.75, 0.50, 73, 70), (76.0*BAR + BEAT*1.5, 0.50, 69, 70), (76.0*BAR + BEAT*2.5, 0.40, 66, 68), (76.0*BAR + BEAT*3.25, 0.85, 69, 72),
    # 77 Bm7: Hook 暖心歌唱
    (77.0*BAR + BEAT*1.0, 0.30, 69, 72), (77.0*BAR + BEAT*1.5, 0.35, 71, 74), (77.0*BAR + BEAT*2.0, 0.55, 74, 78), (77.0*BAR + BEAT*3.0, 0.85, 69, 72),
    # 78 D/F#
    (78.0*BAR + BEAT*0.25, 0.30, 71, 72), (78.0*BAR + BEAT*0.75, 0.55, 74, 76), (78.0*BAR + BEAT*1.75, 0.75, 69, 72), (78.0*BAR + BEAT*2.75, 0.35, 66, 70), (78.0*BAR + BEAT*3.25, 0.35, 64, 68), (78.0*BAR + BEAT*3.75, 0.45, 62, 70),
    # 79 Gmaj7
    (79.0*BAR + BEAT*1.0, 0.30, 69, 72), (79.0*BAR + BEAT*1.5, 0.35, 71, 74), (79.0*BAR + BEAT*2.0, 0.60, 74, 78), (79.0*BAR + BEAT*3.0, 0.40, 74, 76), (79.0*BAR + BEAT*3.5, 0.60, 71, 74),
    # 80 A7
    (80.0*BAR + BEAT*0.5, 0.40, 71, 72), (80.0*BAR + BEAT*1.25, 0.45, 74, 76), (80.0*BAR + BEAT*2.0, 0.40, 73, 76), (80.0*BAR + BEAT*2.75, 0.90, 69, 74),
    # 81 Bm7
    (81.0*BAR + BEAT*0.5, 0.40, 66, 70), (81.0*BAR + BEAT*1.0, 0.45, 64, 68), (81.0*BAR + BEAT*1.75, 0.35, 66, 70), (81.0*BAR + BEAT*2.25, 0.35, 67, 72), (81.0*BAR + BEAT*2.75, 0.35, 66, 70), (81.0*BAR + BEAT*3.25, 0.40, 64, 68), (81.0*BAR + BEAT*3.75, 0.40, 62, 70),
    # 82 D (光芒绽放)
    (82.0*BAR + BEAT*0.25, 0.35, 67, 72), (82.0*BAR + BEAT*0.75, 0.45, 71, 75), (82.0*BAR + BEAT*1.5, 0.55, 73, 78), (82.0*BAR + BEAT*2.25, 0.45, 76, 80), (82.0*BAR + BEAT*3.0, 0.85, 74, 82),
    # 83..86 终章副歌升华
    (83.0*BAR + BEAT*0.5, 0.35, 71, 70), (83.0*BAR + BEAT*1.0, 0.45, 74, 72), (83.0*BAR + BEAT*2.0, 0.60, 78, 76), (83.0*BAR + BEAT*3.0, 0.70, 74, 72),
    (84.0*BAR + BEAT*0.5, 0.40, 76, 72), (84.0*BAR + BEAT*1.5, 0.50, 73, 72), (84.0*BAR + BEAT*2.5, 0.80, 69, 74),
    (85.0*BAR + BEAT*0.5, 0.40, 67, 70), (85.0*BAR + BEAT*1.5, 0.40, 71, 72), (85.0*BAR + BEAT*2.5, 0.80, 74, 76),
    (86.0*BAR + BEAT*0.5, 0.40, 76, 75), (86.0*BAR + BEAT*1.5, 0.50, 73, 76), (86.0*BAR + BEAT*2.5, 1.20, 74, 78), # 饱满解决至 D5！
]
for t, d, p, v in phase6_warm_reunion_violin:
    add_note('Violin_Lead', t, t+d+0.12, p, v)
    add_note('Viola_Warmth', t+0.005, t+d+0.10, p if p < 72 else p - 12, v - 8)
    if p >= 76: add_note('Glockenspiel', t, t+1.2, p, v - 30)

# Phase 6 终章温暖室内乐支持 (75..93)
for b_i in range(75, 87):
    t_b = b_i * BAR
    ch = CHORDS[MEASURE_CHORDS[b_i]]
    # 大提琴深情对位
    add_note('Cello', t_b, t_b + BEAT*1.8, ch['bass'], 68)
    add_note('Cello', t_b + BEAT*2.0, t_b + BEAT*3.8, ch['bass'] + 12, 64)
    # 弦乐合奏垫 (Slow Strings)
    for p in ch['notes'][1:4]: add_note('Strings_Pad', t_b, t_b + BAR + 0.1, p, 52)
    # 拨弦轻盈点缀
    for p_offset in [0.0, 1.5, 2.0, 3.5]:
        add_note('Pizzicato', t_b + p_offset*BEAT, t_b + p_offset*BEAT + 0.25, ch['bass'] + 24, 50)

# 终曲尾声柔和消退 (87..93)
outro_violin = [
    (87.0*BAR + BEAT*0.0, BEAT*1.8, 74, 68), # D5
    (87.0*BAR + BEAT*2.0, BEAT*1.8, 69, 64), # A4
    (88.0*BAR + BEAT*0.0, BEAT*1.5, 66, 60), # F#4
    (88.0*BAR + BEAT*1.5, BEAT*1.2, 64, 58), # E4
    (88.0*BAR + BEAT*2.75, BEAT*2.5, 62, 54),# D4
    (89.0*BAR + BEAT*1.0, BEAT*3.0, 74, 56), # D5
    (90.0*BAR + BEAT*0.0, BEAT*3.5, 69, 50), # A4 (安详消退)
]
for t, d, p, v in outro_violin:
    add_note('Violin_Lead', t, t+d+0.2, p, v)
    add_note('Viola_Warmth', t+0.005, t+d+0.2, p, v - 10)

# 钢琴终结和弦琶音 (91..93)
final_piano = [
    (91.0*BAR + 0.0, 50, 48), # D3
    (91.0*BAR + 0.3, 57, 46), # A3
    (91.0*BAR + 0.6, 62, 46), # D4
    (91.0*BAR + 0.9, 66, 44), # F#4
    (91.0*BAR + 1.2, 69, 44), # A4
    (91.0*BAR + 1.5, 73, 48), # C#5
    (91.0*BAR + 1.8, 76, 50), # E5 (Dmaj9 永恒温暖之音)
    (92.0*BAR + 0.5, 74, 46), # D5
]
for t, p, v in final_piano:
    add_note('Piano_Melody', t, TOTAL_SEC - 0.5, p, v)
    if p >= 73: add_note('Glockenspiel', t, t+1.5, p, 34)

# =========================================================================
# 3. 音频渲染与母带声学合成
# =========================================================================
def ease(t):
    t = np.clip(t, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)

def render_track(name, note_list):
    if not note_list:
        return np.zeros((N, 2), dtype=np.float32)
        
    synth = tinysoundfont.Synth(gain=-4.5, samplerate=SR)
    sf_data = (ROOT / 'soundfonts/GeneralUser-GS.sf2').read_bytes()
    ident = synth.sfload(sf_data)
    
    prog = PROGRAMS[name]
    pan = PANNING[name]
    synth.program_select(0, ident, 0, prog)
    synth.control_change(0, 10, pan)
    
    events = []
    for a, b, p, v in note_list:
        events.append((round(a * SR), 1, p, v))
        events.append((round(b * SR), 0, p, 0))
    events.sort()
    
    wave = np.zeros((N, 2), dtype=np.float32)
    pos = 0
    for sample, action, pitch, vel in events + [(N, 2, 0, 0)]:
        sample = min(sample, N)
        if sample > pos:
            chunk = np.frombuffer(synth.generate_simple(sample - pos), dtype=np.float32).reshape(-1, 2)
            wave[pos:sample] = chunk
            pos = sample
        if action == 1:
            synth.noteon(0, pitch, vel)
        elif action == 0:
            synth.noteoff(0, pitch)
            
    # 包络平滑：消除硬切，赋予弓弦真实呼吸
    if name in ['Violin_Lead', 'Viola_Warmth', 'Cello', 'Strings_Pad']:
        envelope = np.zeros(N, dtype=np.float32)
        for a, b, p, v in note_list:
            lo = max(0, int(a * SR))
            hi = min(N, int((b + 0.40) * SR))
            dur_sec = (hi - lo) / SR
            t = np.arange(hi - lo) / SR
            atk = 0.08 if name != 'Strings_Pad' else 0.35
            rel = 0.35 if name != 'Strings_Pad' else 0.50
            e = np.minimum(ease(t / atk), ease((dur_sec - t) / rel))
            envelope[lo:hi] = np.maximum(envelope[lo:hi], e)
        wave *= envelope[:, None]
        
    # 精密低通滤波，保留醇厚木质温润感，切除刺耳杂音频段
    cutoffs = {
        'Piano_Bass': 3600,
        'Piano_Comp': 5000,
        'Piano_Melody': 6200,
        'Violin_Lead': 3300,    # 温润小提琴低通滤波，确保高潮时也绝无刺耳杂音！
        'Viola_Warmth': 3100,
        'Cello': 2800,
        'Strings_Pad': 3800,
        'Glockenspiel': 6500,
        'Pizzicato': 4200
    }
    cutoff = cutoffs.get(name, 4500)
    wave = sosfilt(butter(2, cutoff, fs=SR, output='sos'), wave, axis=0).astype(np.float32)
    
    # 混音增益
    gains = {
        'Piano_Bass': 0.85,
        'Piano_Comp': 0.78,
        'Piano_Melody': 1.10,
        'Violin_Lead': 0.85,
        'Viola_Warmth': 0.65,
        'Cello': 0.82,
        'Strings_Pad': 0.52,
        'Glockenspiel': 0.42,
        'Pizzicato': 0.55
    }
    wave *= gains.get(name, 1.0)
    
    # 空间立体声延时与温润混响
    dry = wave.copy()
    delays = [(0.038, 0.08), (0.075, 0.06), (0.125, 0.05), (0.195, 0.04), (0.295, 0.03), (0.450, 0.02)]
    for d_time, d_gain in delays:
        k = int(d_time * SR)
        if k < N:
            wave[k:] += dry[:-k, ::-1] * d_gain
            
    print(f'Rendered track: {name:<14} ({len(note_list)} notes)', flush=True)
    return wave

print('Starting rendering FULL EMOTIONAL CURVE version (~3m30s)...', flush=True)
mix = np.zeros((N, 2), dtype=np.float32)
for track_name, notes in tracks.items():
    mix += render_track(track_name, notes)

max_peak = float(abs(mix).max())
if max_peak > 1e-6:
    mix = mix * (0.86 / max_peak)

# 首尾平滑淡入淡出 (前 50ms, 后 3.0s)
fade = np.ones(N, dtype=np.float32)
fade[:int(SR * 0.05)] = ease(np.linspace(0, 1, int(SR * 0.05)))
fade[-int(SR * 3.0):] = ease(np.linspace(1, 0, int(SR * 3.0)))
mix *= fade[:, None]

stem = '晚熙_结び主题曲_完整版_3分30秒'
wav_path = OUT / (stem + '.wav')
mp3_path = OUT / (stem + '.mp3')
mid_path = OUT / (stem + '.mid')

sf.write(wav_path, mix, SR, subtype='PCM_24')
sf.write(mp3_path, mix, SR, format='MP3', bitrate_mode='CONSTANT', compression_level=0)

pm = pretty_midi.PrettyMIDI(initial_tempo=BPM)
for track_name, notes in tracks.items():
    inst = pretty_midi.Instrument(program=PROGRAMS[track_name], name=track_name)
    for a, b, p, v in notes:
        inst.notes.append(pretty_midi.Note(velocity=v, pitch=p, start=a, end=b))
    pm.instruments.append(inst)
pm.write(str(mid_path))

report = {
    'version': '晚熙_结び主题曲_完整版_3分30秒',
    'bpm': BPM,
    'duration_seconds': TOTAL_SEC,
    'total_measures': len(MEASURE_CHORDS),
    'emotional_curve_phases': [
        {'phase': 1, 'time': '00:00 - 00:34', 'name': '第一阶段：只要钢琴', 'description': '纯钢琴独奏，由静谧的 R&B 律动引出，诉说日常与独处的平淡生活'},
        {'phase': 2, 'time': '00:34 - 01:00', 'name': '第二阶段：弦乐加入', 'description': '花店相遇，大提琴与柔和弦乐合奏加入，温润承托钢琴，心绪初动'},
        {'phase': 3, 'time': '01:00 - 01:41', 'name': '第三阶段：激烈的小提琴钢琴合奏', 'description': '情感全面爆发！小提琴与钢琴激情碰撞，高速琶音与宏大管弦合奏推向极峰'},
        {'phase': 4, 'time': '01:41 - 02:17', 'name': '第四阶段：变回只有钢琴，但偏向悲伤', 'description': '弦乐骤停，转入 B 小调悲戚空灵独白，孤独、泪光、回忆与内心脆弱的沉淀'},
        {'phase': 5, 'time': '02:17 - 02:48', 'name': '第五阶段：也是只有钢琴，但更开心了', 'description': '依然只有钢琴，但转入 D 大调欢快断奏与轻盈切分，阳光破云，重拾欢笑与希望'},
        {'phase': 6, 'time': '02:48 - 03:31', 'name': '第六阶段：回到和弦乐合奏，温暖情感', 'description': '终章大团圆！小提琴温润如歌、大提琴与弦乐群全面拥抱，在永恒温暖中柔和定格'}
    ],
    'track_note_counts': {k: len(v) for k, v in tracks.items()},
    'audio_peak': float(abs(mix).max()),
    'audio_rms': float(np.sqrt(np.mean(mix * mix)))
}
(OUT / '晚熙_完整版_3分30秒_核对.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')

print('FULL VERSION RENDER COMPLETE!')
print('WAV:', wav_path)
print('MP3:', mp3_path)
print('MIDI:', mid_path)
