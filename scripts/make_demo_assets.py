# Writes original demo art (ffmpeg lavfi gradients + drawtext, no third-party images) to src/AIOSflix.Tv/res/demo/img/:
# <id>.png poster 342x513, <id>-bg.png backdrop 1280x720 for every meta in metas/*.json, avatar-<profileId>.png 256x256,
# <id>-logo.png title art 600x200 (transparent, bold text; Inter Bold) for every meta that has a "logo" field.
# Palette-reduced (48 colours, no dither) so PNGs stay ~15 KB and the .tpk stays small. Run from the repo root.
import glob, json, os, random, subprocess

demo = "src/AIOSflix.Tv/res/demo"
img = demo + "/img"
FONT = "C\\:/Windows/Fonts/arial.ttf"
LOGOFONT = "src/AIOSflix.Tv/res/fonts/Inter-Bold.ttf"  # bundled OFL font, relative path (no drive colon in the filter)
os.makedirs(img, exist_ok=True)

def colors(key):
    r = random.Random(key)
    def c():
        return "0x%02x%02x%02x" % (r.randint(20, 140), r.randint(20, 140), r.randint(20, 140))
    return c(), c(), r.randint(1, 9999)

def esc(t):
    return t.replace("\\", "\\\\").replace(":", "\\:").replace("'", "\\'")

def render(path, w, h, key, texts):
    c0, c1, seed = colors(key)
    draw = "".join(
        ",drawtext=fontfile='%s':text='%s':fontcolor=white:fontsize=%d:x=%s:y=%s:shadowcolor=black:shadowx=2:shadowy=2"
        % (FONT, esc(t), size, x, y) for t, size, x, y in texts)
    vf = ("gradients=s=%dx%d:c0=%s:c1=%s:seed=%d:speed=0:r=1:d=1,format=rgb24,split[a][b];"
          "[a]palettegen=max_colors=48[p];[b][p]paletteuse=dither=none%s" % (w, h, c0, c1, seed, draw))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "lavfi", "-i", vf, "-frames:v", "1", path], check=True)

metas = []
for f in sorted(glob.glob(demo + "/metas/*.json")):
    metas += json.load(open(f, encoding="utf-8"))["metas"]
for m in metas:
    words = m["name"].split()
    l1, l2 = " ".join(words[:2]), " ".join(words[2:])
    render("%s/%s.png" % (img, m["id"]), 342, 513, m["id"],
           [(l1, 34, "(w-text_w)/2", "h-110"), (l2, 34, "(w-text_w)/2", "h-66")])
    render("%s/%s-bg.png" % (img, m["id"]), 1280, 720, m["id"] + "bg",
           [(m["name"], 72, "60", "h-160")])
def render_logo(path, text):
    """Transparent 600x200 title art: the name in 1-2 lines, white bold, left aligned, with a soft shadow."""
    words = text.split()
    h = (len(words) + 1) // 2
    lines = [" ".join(words[:h]), " ".join(words[h:])] if len(words) > 1 else [text]
    draw = ",".join(
        "drawtext=fontfile=%s:text='%s':fontcolor=white:fontsize=72:x=4:y=%d:shadowcolor=black:shadowx=3:shadowy=3"
        % (LOGOFONT, esc(t), 8 + i * 90) for i, t in enumerate(lines))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "lavfi", "-i", "color=c=black@0.0:s=600x200,format=rgba",
                    "-vf", draw, "-frames:v", "1", path], check=True)

for m in metas:
    if m.get("logo"):
        render_logo("%s/%s-logo.png" % (img, m["id"]), m["name"])
for p in json.load(open(demo + "/profiles.json", encoding="utf-8")):
    render("%s/avatar-%s.png" % (img, p["id"]), 256, 256, p["id"],
           [(p["label"][:1], 140, "(w-text_w)/2", "(h-text_h)/2")])
print("wrote", len(metas), "posters/backdrops")
