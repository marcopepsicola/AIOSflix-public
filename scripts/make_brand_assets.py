# Writes AIOSflix's own brand art to src/AIOSflix.Tv/res/ui/: wordmark.png (red "AIOSFLIX", 420x110, shown at 210x55;
# ffmpeg drawtext with the bundled Inter Bold, fontfile= always), mark.png (red stylised "A", 68x112, shown at 34x56; pure
# Python PNG per cookbook C0004) and avatar-1..8.png (256x256 flat geometric art). No Pillow. Run from the repo root;
# a rerun rebuilds everything.
import math, os, struct, subprocess, zlib

OUT = "src/AIOSflix.Tv/res/ui"
FONT = "src/AIOSflix.Tv/res/fonts/Inter-Bold.ttf"
RED = (0xE5, 0x09, 0x14)
SS = 4


def write_png(path, w, h, pixel):
    """pixel(x, y) -> (r, g, b, a) for the pixel centre; supersampled SSxSS, colours averaged premultiplied."""
    rows = []
    for y in range(h):
        row = bytearray([0])
        for x in range(w):
            r = g = b = a = 0
            for j in range(SS):
                for i in range(SS):
                    pr, pg, pb, pa = pixel(x + (i + 0.5) / SS, y + (j + 0.5) / SS)
                    r += pr * pa; g += pg * pa; b += pb * pa; a += pa
            n = SS * SS
            if a == 0:
                row += bytes([0, 0, 0, 0])
            else:
                row += bytes([round(r / a), round(g / a), round(b / a), round(a / n)])
        rows.append(bytes(row))

    def chunk(tag, data):
        c = struct.pack(">I", len(data)) + tag + data
        return c + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    data = (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(b"".join(rows), 9)) + chunk(b"IEND", b""))
    with open(path, "wb") as f:
        f.write(data)


def seg_dist(px, py, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy)))
    return math.hypot(px - (ax + t * dx), py - (ay + t * dy))


def in_tri(x, y, a, b, c):
    def sg(p, q, r):
        return (p[0] - r[0]) * (q[1] - r[1]) - (q[0] - r[0]) * (p[1] - r[1])
    p = (x, y)
    d1, d2, d3 = sg(p, a, b), sg(p, b, c), sg(p, c, a)
    return not ((d1 < 0 or d2 < 0 or d3 < 0) and (d1 > 0 or d2 > 0 or d3 > 0))


def wordmark():
    vf = ("format=rgba,drawtext=fontfile=%s:text=AIOSFLIX:fontcolor=0x%02X%02X%02X:fontsize=76:x=(w-text_w)/2:y=(h-text_h)/2"
          % ((FONT,) + RED))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "lavfi", "-i", "color=c=black@0:s=420x110,format=rgba", "-vf", vf,
                    "-frames:v", "1", OUT + "/wordmark.png"], check=True)


def mark_px(x, y):
    """Stylised A: two strokes meeting at the top, a crossbar, flat feet."""
    left = seg_dist(x, y, 8, 104, 34, 8) <= 7.5
    right = seg_dist(x, y, 60, 104, 34, 8) <= 7.5
    bar = 22 <= x <= 46 and 66 <= y <= 78
    return RED + (255,) if left or right or bar else (0, 0, 0, 0)


BG = [(0x1F, 0x6F, 0xEB), (0x2E, 0xA0, 0x6B), (0xF2, 0xA9, 0x00), (0x8E, 0x44, 0xAD),
      (0xE5, 0x4B, 0x6E), (0x17, 0x9C, 0xA8), (0xE6, 0x7E, 0x22), (0x4B, 0x55, 0xC8)]
FG = (255, 255, 255)


def avatar_px(n):
    """Avatar n (0-7): flat colour with one white geometric motif; soft darker ring of the background at the edge."""
    bg = BG[n]
    dark = tuple(int(c * 0.78) for c in bg)

    def shape(x, y):
        cx = cy = 128
        d = math.hypot(x - cx, y - cy)
        if n == 0: return d <= 62                                                # disc
        if n == 1: return 66 <= d <= 92                                          # ring
        if n == 2: return in_tri(x, y, (128, 56), (60, 190), (196, 190))         # triangle
        if n == 3: return abs(x - cx) + abs(y - cy) <= 72                        # diamond
        if n == 4: return (x - 128) ** 2 / 90 ** 2 + (y - 128) ** 2 / 40 ** 2 <= 1 or (x - 128) ** 2 / 40 ** 2 + (y - 128) ** 2 / 90 ** 2 <= 1  # plus of ellipses
        if n == 5: return any(abs(y - yy) <= 11 for yy in (88, 128, 168)) and 56 <= x <= 200  # bars
        if n == 6: return d <= 84 and (x < 124 or (x >= 132 and y < 128))        # split disc
        return (56 <= x <= 118 and 56 <= y <= 118) or (138 <= x <= 200 and 138 <= y <= 200)  # two squares

    def px(x, y):
        edge = math.hypot(x - 128, y - 128)
        base = dark if (n % 2 == 1 and edge > 118) else bg
        return (FG + (255,)) if shape(x, y) else (base + (255,))
    return px


def main():
    os.makedirs(OUT, exist_ok=True)
    wordmark()
    write_png(OUT + "/mark.png", 68, 112, mark_px)
    for n in range(8):
        write_png("%s/avatar-%d.png" % (OUT, n + 1), 256, 256, avatar_px(n))
    print("wrote wordmark.png, mark.png, avatar-1..8.png to " + OUT)


main()
