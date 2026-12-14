"""Generate the M13 campus sprites and original soundtrack in place."""
from __future__ import annotations

import math
import struct
import wave
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]  # Assets/_Project
ART = ROOT / "Art"
AUDIO = ROOT / "Audio"

# Palette — night campus, never magenta / default-gray
INK = (18, 14, 28, 255)
INK_SOFT = (28, 22, 42, 255)
WALL = (46, 40, 64, 255)
WALL_HI = (62, 54, 86, 255)
ACCENT = (232, 196, 120, 255)
ACCENT_DIM = (168, 132, 72, 255)
CREAM = (240, 228, 200, 255)
SHADOW = (10, 8, 16, 255)
PLAYER_SKIN = (220, 176, 132, 255)
PLAYER_HAIR = (32, 26, 38, 255)
PLAYER_HOODIE = (52, 86, 140, 255)
PLAYER_PANTS = (36, 40, 62, 255)
NPC_SHIRT = (148, 72, 78, 255)
NPC_HAIR = (72, 48, 36, 255)
UI_FILL = (24, 20, 36, 230)
UI_BORDER = (214, 186, 118, 255)
UI_INNER = (48, 40, 64, 255)
TRANSPARENT = (0, 0, 0, 0)

FLOOR = {
    "dorm": ((58, 48, 72, 255), (70, 58, 86, 255)),
    "hallway": ((48, 46, 58, 255), (58, 56, 70, 255)),
    "library": ((64, 46, 38, 255), (78, 56, 44, 255)),
    "lab": ((38, 54, 60, 255), (46, 66, 72, 255)),
    "canteen": ((70, 54, 40, 255), (84, 64, 46, 255)),
    "secret": ((36, 26, 44, 255), (48, 32, 58, 255)),
}


def new_img(w: int, h: int, fill=TRANSPARENT) -> Image.Image:
    return Image.new("RGBA", (w, h), fill)


def px(im: Image.Image, x: int, y: int, c) -> None:
    if 0 <= x < im.width and 0 <= y < im.height:
        im.putpixel((x, y), c)


def rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1):
        for x in range(x0, x1):
            px(im, x, y, c)


def hline(im, x0, x1, y, c):
    for x in range(x0, x1):
        px(im, x, y, c)


def vline(im, x, y0, y1, c):
    for y in range(y0, y1):
        px(im, x, y, c)


def save(im: Image.Image, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    im.save(path, "PNG")
    print("wrote", path)


def make_floor(area, a, b) -> Image.Image:
    im = new_img(16, 16, a)
    highlight = tuple(min(255, channel + 12) for channel in b[:3]) + (255,)
    if area in ("dorm", "library"):
        width = 4 if area == "dorm" else 8
        for x in range(0, 16, width):
            start = (x // width % 2) * 8
            vline(im, x, 0, 16, INK_SOFT)
            vline(im, x + 1, 0, 16, b)
            hline(im, x + 1, x + width, start, INK_SOFT)
            vline(im, x + 2, start + 2, start + 7, highlight)
    elif area == "hallway":
        hline(im, 0, 16, 0, WALL)
        vline(im, 0, 0, 16, WALL)
        for x, y in ((2, 3), (11, 4), (5, 10), (13, 13), (9, 8), (3, 14)):
            px(im, x, y, highlight)
            px(im, x + 1, y, b)
    elif area == "lab":
        for x in (0, 8):
            for y in (0, 8):
                rect(im, x + 1, y + 1, x + 8, y + 8, b)
                hline(im, x + 1, x + 8, y + 1, highlight)
                px(im, x + 6, y + 6, a)
    elif area == "canteen":
        rect(im, 1, 1, 8, 8, b)
        rect(im, 9, 9, 16, 16, b)
        for x, y in ((1, 1), (9, 9), (1, 9), (9, 1)):
            hline(im, x, x + 7, y, highlight)
            px(im, x + 5, y + 4, a)
    else:
        for y in (0, 8):
            hline(im, 0, 16, y, INK_SOFT)
            hline(im, 0, 16, y + 1, b)
            for x in (2, 13):
                px(im, x, y + 3, highlight)
                px(im, x, y + 4, INK)
    return im


def make_wall() -> Image.Image:
    im = new_img(16, 16, WALL)
    hline(im, 0, 16, 0, WALL_HI)
    hline(im, 0, 16, 1, ACCENT_DIM)
    for y in range(3, 16, 4):
        hline(im, 0, 16, y, INK_SOFT)
    vline(im, 7, 0, 16, INK)
    vline(im, 8, 0, 16, WALL_HI)
    return im


def make_carpet() -> Image.Image:
    im = new_img(16, 16, (86, 36, 48, 255))
    for y in range(16):
        for x in range(16):
            if (x + y) % 6 == 0:
                px(im, x, y, (110, 48, 58, 255))
    rect(im, 0, 0, 16, 1, INK)
    rect(im, 0, 15, 16, 16, INK)
    return im


def draw_letter_e(im, ox, oy, c):
    # 5x7 E
    for y in range(7):
        px(im, ox, oy + y, c)
    hline(im, ox, ox + 4, oy, c)
    hline(im, ox, ox + 3, oy + 3, c)
    hline(im, ox, ox + 4, oy + 6, c)


def make_icon_e() -> Image.Image:
    im = new_img(16, 16)
    rect(im, 1, 1, 15, 15, INK)
    rect(im, 2, 2, 14, 14, (48, 40, 70, 255))
    hline(im, 1, 15, 1, ACCENT)
    vline(im, 1, 1, 15, ACCENT)
    hline(im, 1, 15, 14, ACCENT_DIM)
    vline(im, 14, 1, 15, ACCENT_DIM)
    draw_letter_e(im, 5, 4, CREAM)
    return im


def make_frame_9slice() -> Image.Image:
    # 48x48, 8px border for 9-slice
    im = new_img(48, 48)
    rect(im, 0, 0, 48, 48, UI_BORDER)
    rect(im, 2, 2, 46, 46, INK)
    rect(im, 4, 4, 44, 44, UI_INNER)
    rect(im, 8, 8, 40, 40, UI_FILL)
    hline(im, 8, 40, 5, ACCENT_DIM)
    hline(im, 8, 40, 42, INK_SOFT)
    # corner studs
    for cx, cy in ((3, 3), (43, 3), (3, 43), (43, 43)):
        px(im, cx, cy, ACCENT)
    return im


def make_button() -> Image.Image:
    im = new_img(48, 16)
    rect(im, 0, 0, 48, 16, UI_BORDER)
    rect(im, 1, 1, 47, 15, (58, 48, 78, 255))
    hline(im, 1, 47, 1, ACCENT)
    hline(im, 1, 47, 14, ACCENT_DIM)
    hline(im, 3, 45, 12, INK_SOFT)
    return im


def make_panel_header() -> Image.Image:
    im = new_img(64, 12, INK)
    hline(im, 0, 64, 0, ACCENT)
    hline(im, 0, 64, 11, ACCENT_DIM)
    for x in (4, 59):
        px(im, x, 5, CREAM)
        px(im, x, 6, ACCENT_DIM)
    return im


def draw_human(im, ox, oy, facing: str, hoodie, hair, frame: int):
    """16x24 character occupying full canvas; ox,oy usually 0,0."""
    # shadow
    rect(im, ox + 4, oy + 22, ox + 12, oy + 24, (0, 0, 0, 90))

    leg_off = 0 if frame == 0 else (1 if facing in ("down", "up") else 0)
    arm_off = 0 if frame == 0 else 1

    # legs
    if facing in ("down", "up"):
        rect(im, ox + 5, oy + 16, ox + 8, oy + 22 - leg_off, PLAYER_PANTS)
        rect(im, ox + 8, oy + 16, ox + 11, oy + 22 + (leg_off - 1 if frame else 0), PLAYER_PANTS)
        px(im, ox + 5, oy + 21, SHADOW)
        px(im, ox + 10, oy + 21, SHADOW)
    elif facing == "right":
        rect(im, ox + 6, oy + 16, ox + 9, oy + 22, PLAYER_PANTS)
        rect(im, ox + 8 + frame, oy + 17, ox + 11 + frame, oy + 22, PLAYER_PANTS)
    else:
        rect(im, ox + 7, oy + 16, ox + 10, oy + 22, PLAYER_PANTS)
        rect(im, ox + 5 - frame, oy + 17, ox + 8 - frame, oy + 22, PLAYER_PANTS)

    # torso
    rect(im, ox + 4, oy + 9, ox + 12, oy + 17, hoodie)
    hline(im, ox + 5, ox + 11, oy + 10, (hoodie[0] + 20, hoodie[1] + 16, min(255, hoodie[2] + 20), 255))

    # arms
    if facing == "down":
        rect(im, ox + 3, oy + 10 + arm_off, ox + 5, oy + 16 + arm_off, hoodie)
        rect(im, ox + 11, oy + 10 - arm_off, ox + 13, oy + 16 - arm_off, hoodie)
        px(im, ox + 3, oy + 15 + arm_off, PLAYER_SKIN)
        px(im, ox + 12, oy + 15 - arm_off, PLAYER_SKIN)
    elif facing == "up":
        rect(im, ox + 3, oy + 10, ox + 5, oy + 16, hoodie)
        rect(im, ox + 11, oy + 10, ox + 13, oy + 16, hoodie)
    elif facing == "right":
        rect(im, ox + 11, oy + 10, ox + 14 + frame, oy + 16, hoodie)
        px(im, ox + 13 + frame, oy + 15, PLAYER_SKIN)
    else:
        rect(im, ox + 2 - frame, oy + 10, ox + 5, oy + 16, hoodie)
        px(im, ox + 2 - frame, oy + 15, PLAYER_SKIN)

    # Bag straps and pockets distinguish the two silhouettes from above.
    trim = (117, 145, 177, 255) if hoodie == PLAYER_HOODIE else (221, 146, 109, 255)
    if facing == "up":
        rect(im, ox + 5, oy + 11, ox + 11, oy + 16, INK_SOFT)
        hline(im, ox + 6, ox + 10, oy + 12, trim)
    elif facing == "down":
        vline(im, ox + 5, oy + 10, oy + 15, trim)
        vline(im, ox + 10, oy + 10, oy + 15, trim)
        hline(im, ox + 6, ox + 10, oy + 15, INK_SOFT)
    else:
        bag_x = ox + (4 if facing == "right" else 10)
        rect(im, bag_x, oy + 11, bag_x + 2, oy + 16, INK_SOFT)
        px(im, bag_x, oy + 12, trim)

    for x in (6, 9):
        px(im, ox + x, oy + 20, (71, 76, 94, 255))

    # head
    hx, hy = ox + 5, oy + 2
    rect(im, hx, hy, hx + 6, hy + 7, PLAYER_SKIN)
    if facing == "up":
        rect(im, hx, hy, hx + 6, hy + 5, hair)
    else:
        rect(im, hx, hy, hx + 6, hy + 3, hair)
        if facing == "down":
            px(im, hx + 1, hy + 4, INK)  # eyes
            px(im, hx + 4, hy + 4, INK)
            hline(im, hx + 2, hx + 4, hy + 6, (180, 90, 90, 255))
        elif facing == "right":
            px(im, hx + 4, hy + 4, INK)
            rect(im, hx, hy, hx + 2, hy + 6, hair)
        else:
            px(im, hx + 1, hy + 4, INK)
            rect(im, hx + 4, hy, hx + 6, hy + 6, hair)


def make_char(facing, hoodie, hair, frame=0) -> Image.Image:
    im = new_img(16, 24)
    draw_human(im, 0, 0, facing, hoodie, hair, frame)
    return im


def make_char_sheet(hoodie, hair) -> Image.Image:
    # 4 dirs x 2 frames, row-major: down, left, right, up
    sheet = new_img(64, 48)
    dirs = ["down", "left", "right", "up"]
    for i, d in enumerate(dirs):
        for f in range(2):
            ch = make_char(d, hoodie, hair, f)
            sheet.paste(ch, (i * 16, f * 24))
    return sheet


def make_prop_bed() -> Image.Image:
    im = new_img(32, 24, TRANSPARENT)
    rect(im, 2, 8, 30, 22, (70, 58, 90, 255))
    rect(im, 3, 6, 29, 14, (120, 80, 90, 255))
    rect(im, 3, 4, 12, 12, CREAM)
    hline(im, 13, 28, 8, (158, 117, 119, 255))
    for x in (16, 21, 26):
        vline(im, x, 9, 14, (104, 66, 81, 255))
    rect(im, 2, 20, 30, 23, INK)
    hline(im, 4, 28, 20, ACCENT_DIM)
    return im


def make_prop_computer() -> Image.Image:
    im = new_img(16, 16)
    rect(im, 2, 2, 14, 11, INK)
    rect(im, 3, 3, 13, 10, (40, 90, 80, 255))
    px(im, 6, 5, (120, 220, 160, 255))
    px(im, 7, 6, (120, 220, 160, 255))
    rect(im, 5, 11, 11, 13, WALL)
    rect(im, 3, 13, 13, 15, INK_SOFT)
    return im


def make_prop_phone() -> Image.Image:
    im = new_img(16, 16)
    rect(im, 5, 2, 11, 14, INK)
    rect(im, 6, 3, 10, 11, (48, 90, 110, 255))
    hline(im, 6, 10, 12, ACCENT)
    return im


def make_prop_door() -> Image.Image:
    im = new_img(16, 24, (72, 48, 36, 255))
    rect(im, 1, 1, 15, 23, (92, 62, 44, 255))
    vline(im, 8, 1, 23, (60, 38, 28, 255))
    px(im, 12, 12, ACCENT)
    px(im, 11, 12, ACCENT_DIM)
    return im


def make_prop_bookshelf() -> Image.Image:
    im = new_img(16, 24, (62, 42, 30, 255))
    for y in (2, 8, 14, 20):
        hline(im, 1, 15, y, INK)
        for x, c in ((2, (80, 40, 40, 255)), (5, (40, 60, 90, 255)), (8, (90, 70, 40, 255)), (11, (50, 70, 50, 255))):
            rect(im, x, y + 1, x + 3, y + 6, c)
    return im


def make_prop_counter() -> Image.Image:
    im = new_img(32, 16, (90, 70, 48, 255))
    hline(im, 0, 32, 0, CREAM)
    hline(im, 0, 32, 1, ACCENT_DIM)
    rect(im, 0, 10, 32, 16, INK_SOFT)
    return im


def make_prop_loop_record() -> Image.Image:
    im = new_img(16, 16)
    rect(im, 3, 2, 13, 14, INK)
    rect(im, 4, 3, 12, 13, (90, 78, 48, 255))
    for y in range(5, 12, 2):
        hline(im, 5, 11, y, INK_SOFT)
    px(im, 8, 4, (180, 40, 40, 255))
    return im


# ── Audio ──────────────────────────────────────────────────────────────────
def write_wav(path: Path, samples, rate=22050):
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "w") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        frames = b"".join(struct.pack("<h", max(-32767, min(32767, int(s * 32767)))) for s in samples)
        w.writeframes(frames)
    print("wrote", path)


def env(i, n, attack=0.01, release=0.05, rate=22050):
    a = int(attack * rate)
    r = int(release * rate)
    return min(1.0, i / max(1, a), max(0, n - 1 - i) / max(1, r))


def tone(freq, dur, rate=22050, vol=0.25, wave_kind="sine"):
    n = int(dur * rate)
    out = []
    for i in range(n):
        t = i / rate
        if wave_kind == "sine":
            s = math.sin(2 * math.pi * freq * t)
        elif wave_kind == "square":
            s = 1.0 if math.sin(2 * math.pi * freq * t) >= 0 else -1.0
        else:
            s = math.sin(2 * math.pi * freq * t) * 0.7 + 0.3 * math.sin(4 * math.pi * freq * t)
        out.append(s * vol * env(i, n, 0.02, 0.08, rate))
    return out


def noise(dur, rate=22050, vol=0.12, brown=False):
    n = int(dur * rate)
    out = []
    acc = 0.0
    seed = 12345
    for i in range(n):
        seed = (1103515245 * seed + 12345) & 0x7FFFFFFF
        w = (seed / 0x7FFFFFFF) * 2 - 1
        if brown:
            acc = acc * 0.98 + w * 0.02
            s = acc * 8
        else:
            s = w
        out.append(max(-1, min(1, s)) * vol * env(i, n, 0.05, 0.1, rate))
    return out


def mix(*tracks):
    n = max(len(t) for t in tracks)
    out = [0.0] * n
    for t in tracks:
        for i, s in enumerate(t):
            out[i] += s
    m = max(1e-6, max(abs(x) for x in out))
    if m > 1:
        out = [x / m * 0.95 for x in out]
    return out


def place(track, phrase, start, rate=22050):
    offset = round(start * rate)
    for i, value in enumerate(phrase):
        track[(offset + i) % len(track)] += value


def score(tempo, chords, melody, grit):
    beat = 60 / tempo
    track = [0.0] * round(16 * beat * 22050)
    for bar, chord in enumerate(chords):
        start = bar * 4 * beat
        for note in chord:
            freq = 440 * 2 ** ((note - 69) / 12)
            place(track, tone(freq, 4 * beat, vol=0.058), start)
        for count in (0, 2):
            bass = 440 * 2 ** ((chord[0] - 81) / 12)
            place(track, tone(bass, beat * 1.5, vol=0.10), start + count * beat)
    for offset, note in melody:
        freq = 440 * 2 ** ((note - 69) / 12)
        place(track, tone(freq, 0.78 * beat, vol=0.14, wave_kind="soft"), offset * beat)
        place(track, tone(freq, 0.5 * beat, vol=0.035), (offset + 0.75) * beat)
    return mix(track, noise(len(track) / 22050, vol=grit, brown=True))


def heartbeat():
    track = [0.0] * 22050
    place(track, tone(57, 0.15, vol=0.62), 0.03)
    place(track, tone(44, 0.19, vol=0.46), 0.22)
    return track


def whisper():
    track = [0.0] * (6 * 22050)
    for start, length, pitch in ((0.2, 0.6, 205), (1.0, 0.42, 183), (3.3, 0.55, 244), (4.1, 0.76, 171)):
        breath = noise(length, vol=0.42)
        resonance = tone(pitch, length, vol=0.035, wave_kind="soft")
        place(track, mix(breath, resonance), start)
    return track


def main():
    tiles = ART / "Placeholders" / "Tiles"
    chars = ART / "Placeholders" / "Characters"
    ui = ART / "Placeholders" / "UI"
    props = ART / "Placeholders" / "Props"

    for area, cols in FLOOR.items():
        save(make_floor(area, *cols), tiles / f"tile_floor_{area}.png")
    save(make_wall(), tiles / "tile_wall.png")
    save(make_carpet(), tiles / "tile_carpet.png")

    save(make_char_sheet(PLAYER_HOODIE, PLAYER_HAIR), chars / "player_walk_sheet.png")
    save(make_char_sheet(NPC_SHIRT, NPC_HAIR), chars / "npc_walk_sheet.png")
    for d in ("down", "left", "right", "up"):
        save(make_char(d, PLAYER_HOODIE, PLAYER_HAIR, 0), chars / f"player_idle_{d}.png")
    save(make_char("down", NPC_SHIRT, NPC_HAIR, 0), chars / "npc_idle_down.png")

    save(make_icon_e(), ui / "icon_interact_e.png")
    save(make_frame_9slice(), ui / "frame_panel_9slice.png")
    save(make_button(), ui / "frame_button.png")
    save(make_panel_header(), ui / "frame_header.png")

    save(make_prop_bed(), props / "prop_bed.png")
    save(make_prop_computer(), props / "prop_computer.png")
    save(make_prop_phone(), props / "prop_phone.png")
    save(make_prop_door(), props / "prop_door.png")
    save(make_prop_bookshelf(), props / "prop_bookshelf.png")
    save(make_prop_counter(), props / "prop_counter.png")
    save(make_prop_loop_record(), props / "prop_loop_record.png")

    music = AUDIO / "Music"
    amb = AUDIO / "Ambience"
    sfx = AUDIO / "SFX"
    write_wav(music / "bgm_phase1.wav", score(84, [(48, 55, 64), (45, 52, 60), (41, 48, 57), (43, 50, 59)], [(0, 72), (1.5, 76), (3, 74), (4, 72), (6, 69), (8, 69), (10, 72), (12, 71), (14, 67)], 0.015))
    write_wav(music / "bgm_phase2.wav", score(72, [(45, 52, 59), (41, 48, 55), (47, 53, 57), (40, 47, 56)], [(0, 69), (2, 64), (4.5, 67), (8, 65), (10.5, 62), (14, 68)], 0.028))
    write_wav(music / "bgm_phase3.wav", score(100, [(42, 49, 55), (42, 48, 56), (41, 47, 54), (42, 49, 58)], [(0, 66), (0.75, 67), (4, 61), (7.5, 68), (8, 65), (11, 66), (13, 70), (15.5, 61)], 0.065))
    write_wav(music / "bgm_phase4.wav", score(60, [(37, 44, 50), (37, 43, 49), (36, 42, 47), (36, 43, 48)], [(1, 62), (5, 61), (10, 59), (14, 60)], 0.095))
    write_wav(amb / "amb_dorm.wav", mix(noise(8, vol=0.22, brown=True), tone(50, 8, vol=0.08), tone(100, 8, vol=0.026)))
    write_wav(amb / "amb_whisper.wav", whisper())
    write_wav(amb / "amb_heartbeat.wav", heartbeat())
    knock = [0.0] * 11025
    for offset, freq in ((0, 145), (0.15, 127), (0.33, 112)):
        place(knock, mix(tone(freq, 0.105, vol=0.45, wave_kind="soft"), noise(0.07, vol=0.22, brown=True)), offset)
    write_wav(sfx / "sfx_knock.wav", knock)
    phone = [0.0] * 13230
    for offset in (0, 0.28):
        place(phone, mix(tone(880, 0.13, vol=0.25), tone(1175, 0.13, vol=0.13)), offset)
    write_wav(sfx / "sfx_phone.wav", phone)
    computer = [0.0] * 6615
    for offset, freq in ((0, 520), (0.08, 740), (0.16, 988)):
        place(computer, tone(freq, 0.11, vol=0.26, wave_kind="soft"), offset)
    write_wav(sfx / "sfx_computer.wav", computer)
    write_wav(sfx / "sfx_ui_click.wav", noise(0.04, vol=0.2, brown=False))
    write_wav(sfx / "sfx_glitch.wav", mix(noise(0.35, vol=0.18), tone(90, 0.35, vol=0.1, wave_kind="square")))

    readme = ART / "Placeholders" / "README_PLACEHOLDERS.txt"
    readme.write_text(
        """THE DEADLINE RUSH — Pixel Art (Agent D / M13)
====================================================
PPU = 16 for ALL sprites below. Filter Mode = Point, Compression = None, Mip Maps OFF.

Tiles (16x16) .......... Art/Placeholders/Tiles/
  tile_floor_dorm / hallway / library / lab / canteen / secret
  tile_wall.png
  tile_carpet.png

Characters (16x24) ..... Art/Placeholders/Characters/
  player_idle_{down,left,right,up}.png
  npc_idle_down.png
  player_walk_sheet.png  — 64x48, grid 16x24, 4 columns (D,L,R,U) x 2 rows (idle, step)
  npc_walk_sheet.png     — same layout
  Art/Animations/ chứa 8 clip đi bộ lặp, mỗi nhân vật có 4 hướng.

UI ..................... Art/Placeholders/UI/
  icon_interact_e.png    — 16x16, gán vào Interactable prompt "E"
  frame_panel_9slice.png — 48x48, border 8px (Slice)
  frame_button.png       — 48x16
  frame_header.png       — 64x12

Props .................. Art/Placeholders/Props/
  prop_bed, prop_computer, prop_phone, prop_door, prop_bookshelf,
  prop_counter, prop_loop_record

Thay pixel art final: giữ NGUYÊN tên file + PPU để Prefab/Scene không gãy (M13b).
""",
        encoding="utf-8",
    )
    print("done")


if __name__ == "__main__":
    main()
