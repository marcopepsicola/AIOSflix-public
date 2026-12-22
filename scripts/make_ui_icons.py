# Writes the UI icons (RGBA PNG, anti-aliased, one colour per icon) to src/AIOSflix.Tv/res/ui/: search.png 30x30 (magnifier),
# caret.png 12x8 (down caret), and the T4 player icons: back_arrow 48, play/pause/back10/fwd10/audio_subs/next_ep/versions 44,
# check 28 (white) and spinner 96 (Accent red arc); the title page rating icons thumb_down / thumb_up 30x39 and thumbs_love 36x39
# (outline #AEAEAE, plus a filled white *_on variant each). Pure Python (zlib + struct), no Pillow. Run from the repo root.
import math, os, struct, zlib

OUT = "src/AIOSflix.Tv/res/ui"
SS = 4  # supersampling per axis


def seg_dist(px, py, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy)))
    return math.hypot(px - (ax + t * dx), py - (ay + t * dy))


def png(path, w, h, inside, color=(255, 255, 255)):
    rows = []
    for y in range(h):
        row = bytearray([0])
        for x in range(w):
            hit = sum(inside(x + (i + 0.5) / SS, y + (j + 0.5) / SS) for i in range(SS) for j in range(SS))
            row += bytes([color[0], color[1], color[2], round(255 * hit / (SS * SS))])
        rows.append(bytes(row))

    def chunk(tag, data):
        c = struct.pack(">I", len(data)) + tag + data
        return c + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    data = (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(b"".join(rows), 9)) + chunk(b"IEND", b""))
    with open(path, "wb") as f:
        f.write(data)


def magnifier(x, y):
    ring = 7.5 <= math.hypot(x - 12.5, y - 12.5) <= 10.5
    handle = seg_dist(x, y, 19.8, 19.8, 27.0, 27.0) <= 1.8
    return ring or handle


def caret(x, y):
    return min(seg_dist(x, y, 1.3, 1.5, 6.0, 6.2), seg_dist(x, y, 6.0, 6.2, 10.7, 1.5)) <= 1.1


def in_tri(x, y, a, b, c):
    def sg(p, q, r):
        return (p[0] - r[0]) * (q[1] - r[1]) - (q[0] - r[0]) * (p[1] - r[1])
    p = (x, y)
    d1, d2, d3 = sg(p, a, b), sg(p, b, c), sg(p, c, a)
    return not ((d1 < 0 or d2 < 0 or d3 < 0) and (d1 > 0 or d2 > 0 or d3 > 0))


def rr_sdf(x, y, cx, cy, hw, hh, r):
    qx, qy = abs(x - cx) - (hw - r), abs(y - cy) - (hh - r)
    return math.hypot(max(qx, 0), max(qy, 0)) + min(max(qx, qy), 0) - r


def back_arrow(x, y):
    return (seg_dist(x, y, 9, 24, 40, 24) <= 2.6 or seg_dist(x, y, 9, 24, 23, 10) <= 2.6
            or seg_dist(x, y, 9, 24, 23, 38) <= 2.6)


def play(x, y):
    return in_tri(x, y, (12, 7), (12, 37), (36, 22))


def pause(x, y):
    return 11 <= x <= 19 and 8 <= y <= 36 or 25 <= x <= 33 and 8 <= y <= 36


def ring_arrow(x, y):
    """Counter-clockwise circular arrow: 315 degree arc (centre 22,25 r 15) with the head at the top end."""
    cx, cy = 22, 25
    d = math.hypot(x - cx, y - cy)
    a = math.degrees(math.atan2(y - cy, x - cx)) % 360
    arc = abs(d - 15) <= 1.4 and (a >= 270 or a <= 225)
    return arc or in_tri(x, y, (14, 10), (23, 3), (23, 17))


def ten(x, y):
    one = seg_dist(x, y, 18.6, 20, 18.6, 30) <= 0.9 or seg_dist(x, y, 16.4, 21.8, 18.6, 20) <= 0.9
    u, v = (x - 26.2) / 3.0, (y - 25) / 5.0
    return one or abs(math.hypot(u, v) - 1) <= 0.2


def back10(x, y):
    return ring_arrow(x, y) or ten(x, y)


def fwd10(x, y):
    return ring_arrow(44 - x, y) or ten(x, y)


def audio_subs(x, y):
    bubble = abs(rr_sdf(x, y, 22, 19, 17, 12, 4)) <= 1.3
    tail = seg_dist(x, y, 12, 31, 11, 38) <= 1.3 or seg_dist(x, y, 11, 38, 20, 31) <= 1.3
    lines = seg_dist(x, y, 11, 15, 33, 15) <= 1.3 or seg_dist(x, y, 11, 22, 26, 22) <= 1.3
    return bubble or tail or lines


def next_ep(x, y):
    return in_tri(x, y, (8, 9), (8, 35), (29, 22)) or 31 <= x <= 36 and 9 <= y <= 35


def versions(x, y):
    front = rr_sdf(x, y, 18, 26, 12, 12, 3)
    back = rr_sdf(x, y, 26, 18, 12, 12, 3)
    return abs(front) <= 1.4 or (abs(back) <= 1.4 and front > 1.4)


def check(x, y):
    return seg_dist(x, y, 5, 15, 11, 21) <= 1.9 or seg_dist(x, y, 11, 21, 23, 8) <= 1.9


def spinner(x, y):
    """270 degree ring arc (centre 48,48 r 40, stroke 8) with round ends; the gap is the top-right quarter."""
    d = math.hypot(x - 48, y - 48)
    a = math.degrees(math.atan2(y - 48, x - 48)) % 360
    arc = abs(d - 40) <= 4 and a <= 270
    caps = math.hypot(x - 88, y - 48) <= 4 or math.hypot(x - 48, y - 8) <= 4
    return arc or caps


def thumb_up_sdf(x, y):
    """Signed distance (< 0 inside) of a thumbs-up in a 30x39 box: cuff, palm and a thumb capsule (union = min)."""
    cuff = rr_sdf(x, y, 4.5, 28.5, 4.5, 9.5, 1.5)
    palm = rr_sdf(x, y, 19.5, 29.5, 10.5, 8.5, 3.5)
    thumb = seg_dist(x, y, 14.5, 18, 16.5, 5.5) - 4.0
    return min(cuff, palm, thumb)


def thumb_down_sdf(x, y):
    return thumb_up_sdf(x, 39 - y)


def heart_sdf(x, y, cx, cy, h):
    """Heart: a square rotated 45 degrees (point down) plus a circle on each upper edge."""
    k = h * 0.7071
    sq = rr_sdf((x - cx + (y - cy)) * 0.7071 + cx, (y - cy - (x - cx)) * 0.7071 + cy, cx, cy, h, h, 0.0)
    c1 = math.hypot(x - (cx - k), y - (cy - k)) - h
    c2 = math.hypot(x - (cx + k), y - (cy - k)) - h
    return min(sq, c1, c2)


def thumbs_love_sdf(x, y):
    return min(thumb_up_sdf(x, y), heart_sdf(x, y, 31.2, 7.0, 2.8))


def outline(sdf):
    return lambda x, y: abs(sdf(x, y)) <= 1.2


def filled(sdf):
    return lambda x, y: sdf(x, y) <= 0


os.makedirs(OUT, exist_ok=True)
png(OUT + "/search.png", 30, 30, magnifier)
png(OUT + "/caret.png", 12, 8, caret)
png(OUT + "/back_arrow.png", 48, 48, back_arrow)
png(OUT + "/play.png", 44, 44, play)
png(OUT + "/pause.png", 44, 44, pause)
png(OUT + "/back10.png", 44, 44, back10)
png(OUT + "/fwd10.png", 44, 44, fwd10)
png(OUT + "/audio_subs.png", 44, 44, audio_subs)
png(OUT + "/next_ep.png", 44, 44, next_ep)
png(OUT + "/versions.png", 44, 44, versions)
png(OUT + "/check.png", 28, 28, check)
png(OUT + "/spinner.png", 96, 96, spinner, (0xE5, 0x09, 0x14))
GREY, WHITE = (0xAE, 0xAE, 0xAE), (255, 255, 255)  # title page rating icons: outline #AEAEAE, set = filled white
for name, w, sdf in (("thumb_down", 30, thumb_down_sdf), ("thumb_up", 30, thumb_up_sdf), ("thumbs_love", 36, thumbs_love_sdf)):
    png("%s/%s.png" % (OUT, name), w, 39, outline(sdf), GREY)
    png("%s/%s_on.png" % (OUT, name), w, 39, filled(sdf), WHITE)
print("wrote 18 icons to", OUT)
