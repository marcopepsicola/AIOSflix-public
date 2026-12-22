"""Compare TV captures with the Netflix reference video frames, and check Theme.cs against docs/ui-spec.
Needs ffmpeg on PATH. Frames: scripts/video_frames.py (called as a subprocess; it has no import guard).
Score = mean absolute difference over the 1920x1080 grey image, 0-255. Default threshold THRESHOLD (see below).
Subcommands: side, overlay, batch, check-theme, probe, selftest. Spec format: docs/ui-spec/README.md.
"""
import argparse, json, re, shutil, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
FRAMES = ROOT / ".cache" / "ui-frames"
OUT = ROOT / ".cache" / "ui-compare"
SPECS = ROOT / "docs" / "ui-spec"
THEME = ROOT / "src" / "AIOSflix.Tv" / "Ui" / "Theme.cs"
FONT = "'C\\:/Windows/Fonts/arial.ttf'"
# Fixed default: a x3 upscale of the same frame scores ~1 (resampling noise), the same shifted 6 px
# scores ~7x that (0.99 vs 7.35 on f300); 2.5 sits between them (selftest prints both and asserts the margin).
THRESHOLD = 2.5


def ff(args):
    return subprocess.run(["ffmpeg", "-y", "-v", "error"] + args, capture_output=True, check=True)


def frame_png(n):
    """Reference frame n (1-based) as 1920x1080 PNG; rebuilt through video_frames.py when missing."""
    p = FRAMES / f"f{n:04d}.png"
    if not p.exists():
        subprocess.run([sys.executable, str(ROOT / "scripts" / "video_frames.py"), "extract",
                        "--frames", str(n)], check=True, capture_output=True)
    if not p.exists():
        sys.exit(f"frame {n} missing after video_frames.py extract")
    return p


def load_spec(spec_id, spec_dir):
    f = Path(spec_dir) / f"{spec_id}.json"
    if not f.exists():
        sys.exit(f"unknown spec id {spec_id}: no {f}")
    return json.loads(f.read_text(encoding="utf-8"))


def score_fine(cap, ref):
    """Mean abs difference (0-255) of capture vs reference, both scaled to 1920x1080 grey; raw 8-bit difference summed here."""
    g = "scale=1920:1080,format=gray"
    raw = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(cap), "-i", str(ref), "-filter_complex",
         f"[0]{g}[a];[1]{g}[b];[a][b]blend=all_mode=difference",
         "-frames:v", "1", "-f", "rawvideo", "-pix_fmt", "gray", "-"],
        capture_output=True, check=True).stdout
    return sum(raw) / len(raw)


def side(cap, frame, out, name, threshold):
    ref = frame_png(frame)
    out.mkdir(parents=True, exist_ok=True)
    s = out / f"side-{name}.png"
    d = out / f"diff-{name}.png"
    g = "scale=1920:1080"
    ff(["-i", str(cap), "-i", str(ref), "-filter_complex", f"[0]{g}[a];[1]{g}[b];[a][b]hstack",
        "-frames:v", "1", str(s)])
    ff(["-i", str(cap), "-i", str(ref), "-filter_complex",
        f"[0]{g}[a];[1]{g}[b];[a][b]blend=all_mode=difference", "-frames:v", "1", str(d)])
    sc = score_fine(cap, ref)
    flag = sc > threshold
    print(f"{name}: frame {frame} score {sc:.3f} threshold {threshold} {'FLAG' if flag else 'ok'} -> {s} {d}")
    return flag


def esc(t):
    return re.sub(r"[^\w .-]", "_", t)


def overlay_specs(spec_id, spec_dir):
    """[(id, spec)]: <id>.json if it exists, else every spec whose "group" holds <id> (sorted by file name)."""
    f = Path(spec_dir) / f"{spec_id}.json"
    if f.exists():
        return [(spec_id, json.loads(f.read_text(encoding="utf-8")))]
    found = []
    for p in sorted(Path(spec_dir).glob("*.json")):
        s = json.loads(p.read_text(encoding="utf-8"))
        if spec_id in s.get("group", []):
            found.append((p.stem, s))
    return found


def draw_png(frame, boxes, p):
    chain = []
    for k, (x, y, w, h) in boxes.items():
        chain.append(f"drawbox=x={x}:y={y}:w={w}:h={h}:color=red@0.9:t=3")
        chain.append(f"drawtext=fontfile={FONT}:text={esc(k)}:x={x}:y={max(y - 24, 0)}:fontsize=20:"
                     f"fontcolor=yellow:box=1:boxcolor=black@0.6")
    ff(["-i", str(frame_png(frame)), "-vf", ",".join(chain) or "null", "-frames:v", "1", str(p)])


def overlay(spec_id, spec_dir, out, min_frames=2):
    """Write overlay PNGs; returns (paths, exit code): 2 = no spec, 1 = a box on fewer than min_frames frames."""
    specs = overlay_specs(spec_id, spec_dir)
    if not specs:
        print(f"no spec {spec_id}.json and no spec in {spec_dir} with group {spec_id}")
        return [], 2
    out.mkdir(parents=True, exist_ok=True)
    paths, rc = [], 0
    for sid, spec in specs:
        boxes = spec.get("boxes", {})
        ovs = spec.get("overlays")
        if not ovs:
            p = out / f"overlay-{sid}.png"
            draw_png(spec["frame"], boxes, p)
            print(p)
            paths.append(p)
            continue
        count = {k: 0 for k in boxes}
        for o in ovs:
            keys = o.get("boxes", list(boxes))
            bad = [k for k in keys if k not in boxes]
            if bad:
                sys.exit(f"{sid}: overlays frame {o['frame']}: unknown box key {', '.join(bad)}")
            for k in keys:
                count[k] += 1
            p = out / f"overlay-{sid}-f{o['frame']:04d}.png"
            draw_png(o["frame"], {k: boxes[k] for k in keys}, p)
            print(p)
            paths.append(p)
        low = [k for k, c in count.items() if c < min_frames]
        print(f"{sid}: boxes on >={min_frames} frames {len(count) - len(low)}/{len(count)}")
        for k in low:
            print(f"  {k}: {count[k]} frame(s)")
        rc = rc or (1 if low else 0)
    return paths, rc


def batch(d, spec_dir, out, threshold):
    flagged = n = 0
    for p in sorted(Path(d).glob("*.png")):
        m = re.fullmatch(r"(.+)-(\d+)", p.stem)
        if not m:
            continue
        spec = load_spec(m.group(1), spec_dir)
        n += 1
        flagged += side(p, spec["frame"], out, p.stem, threshold)
    print(f"batch: {n} compared, {flagged} flagged")
    return 1 if flagged else 0


# ---- probe: native 640x360 source frame, coordinates in spec units (1920x1080, 3 units per src px) ----
SW, SH = 640, 360


def native_rgb(n):
    """Raw rgb24 640x360 of source frame n (1-based), cached in .cache/ui-frames/; rebuilt when missing."""
    p = FRAMES / f"n{n:04d}.rgb"
    if not p.exists():
        import video_frames
        FRAMES.mkdir(parents=True, exist_ok=True)
        ff(["-ss", f"{(n - 1) / video_frames.FPS:.4f}", "-i", str(video_frames.VIDEO), "-frames:v", "1",
            "-f", "rawvideo", "-pix_fmt", "rgb24", str(p)])
    raw = p.read_bytes()
    if len(raw) != SW * SH * 3:
        p.unlink()
        sys.exit(f"frame {n}: native size is not {SW}x{SH} (got {len(raw)} bytes); cache removed")
    return raw


def probe(n, ats, row, col, lo, hi, thr):
    raw = native_rgb(n)

    def px(x, y):
        i = (y * SW + x) * 3
        return raw[i:i + 3]

    def hexc(c):
        return "#%02X%02X%02X" % tuple(c)

    for a in ats:
        v = [int(t) for t in a.split(",")]
        x, y, r = v[0] // 3, v[1] // 3, (v[2] if len(v) > 2 else 1)
        ps = [px(i, j) for j in range(max(y - r, 0), min(y + r, SH - 1) + 1)
              for i in range(max(x - r, 0), min(x + r, SW - 1) + 1)]
        mean = [round(sum(p[c] for p in ps) / len(ps)) for c in range(3)]
        print(f"at {v[0]},{v[1]} r={r}: {hexc(mean)} ({len(ps)} px)")
    total = 0
    for label, pos, size, get in (("row", row, SW, lambda t, s: px(t, s)), ("col", col, SH, lambda t, s: px(s, t))):
        if pos is None:
            continue
        s = pos // 3
        trans = 0
        a = max((lo if lo is not None else 0) // 3, 0)
        b = min((hi if hi is not None else size * 3 - 1) // 3, size - 1)
        for t in range(a, b):
            p, q = get(t, s), get(t + 1, s)
            if max(abs(p[c] - q[c]) for c in range(3)) > thr:
                trans += 1
                print(f"{label} {pos}: at {(t + 1) * 3}: {hexc(p)} -> {hexc(q)}")
        print(f"{label} {pos}: {trans} transitions (thr {thr})")
        total += trans
    return total


# ---- check-theme ----
DECL = re.compile(r"(?:const int|static readonly int\[\])\s+(\w+)\s*=\s*(\{[^}]*\}|-?0x[0-9A-Fa-f]+|-?\d+)")
TAG = re.compile(r"//.*?\bspec:\s*([\w-]+)\.(\w+)")


def parse_val(t):
    t = t.strip()
    if t.startswith("{"):
        return [int(x, 0) for x in t.strip("{} ").split(",") if x.strip()]
    return int(t, 0)


def spec_val(spec, key):
    """(found, value) from boxes / colours / values of a spec."""
    for sec in ("boxes", "colours", "values"):
        if key in spec.get(sec, {}):
            v = spec[sec][key]
            if sec == "colours":
                return True, int(v.lstrip("#"), 16)
            return True, v
    return False, None


def check_theme(theme, spec_dir):
    bad = checked = 0
    for i, line in enumerate(Path(theme).read_text(encoding="utf-8").splitlines(), 1):
        t = TAG.search(line)
        if not t:
            continue
        sid, key = t.groups()
        d = DECL.search(line)
        if not d:
            print(f"{theme}:{i}: spec tag without a constant")
            bad += 1
            continue
        f = Path(spec_dir) / f"{sid}.json"
        if not f.exists():
            print(f"{theme}:{i}: unknown spec id {sid}")
            bad += 1
            continue
        found, want = spec_val(json.loads(f.read_text(encoding="utf-8")), key)
        if not found:
            print(f"{theme}:{i}: unknown key {sid}.{key}")
            bad += 1
            continue
        have = parse_val(d.group(2))
        checked += 1
        if have != want:
            print(f"{theme}:{i}: {d.group(1)} = {have} but {sid}.{key} = {want}")
            bad += 1
    print(f"check-theme: {checked} checked, {bad} problems")
    return 1 if bad else 0


# ---- selftest ----
def selftest():
    tmp = ROOT / ".run" / "1.3" / "t3" / "c1" / "selftest"
    shutil.rmtree(tmp, ignore_errors=True)
    tmp.mkdir(parents=True)
    res = []

    def case(name, ok, info=""):
        res.append(ok)
        print(f"{'PASS' if ok else 'FAIL'} {name} {info}")

    try:
        n = 300
        ref = frame_png(n)
        # source 640x360 (box-downscaled reference), upscaled x3 with a different filter than the reference
        src = tmp / "src.png"
        up = tmp / "up.png"
        sh = tmp / "shift.png"
        ff(["-i", str(ref), "-vf", "scale=640:360:flags=area", str(src)])
        ff(["-i", str(src), "-vf", "scale=1920:1080:flags=bicubic", str(up)])
        ff(["-i", str(up), "-vf", "crop=1914:1080:0:0,pad=1920:1080:6:0", str(sh)])
        s_up, s_sh = score_fine(up, ref), score_fine(sh, ref)
        print(f"scores: upscale {s_up:.3f}  shift6 {s_sh:.3f}  threshold {THRESHOLD}")
        case("side upscale passes", not side(up, n, tmp / "out", "up", THRESHOLD))
        case("side shift6 flagged", side(sh, n, tmp / "out", "shift", THRESHOLD))
        case("margin shift >= 2x upscale and both sides of threshold",
             s_sh >= 2 * s_up and s_up < THRESHOLD < s_sh, f"({s_sh:.3f} vs {s_up:.3f})")
        # temp spec
        sd = tmp / "spec"
        sd.mkdir()
        spec = {"id": "T-SELF", "frame": n, "boxes": {"Box": [100, 100, 300, 200], "Other": [600, 400, 100, 50]},
                "colours": {"Col": "#E50914"}, "values": {"Size": 24}}
        (sd / "T-SELF.json").write_text(json.dumps(spec))
        ps, rc = overlay("T-SELF", sd, tmp / "out")
        case("overlay writes png", rc == 0 and ps[0].exists() and ps[0].stat().st_size > 1000)
        # group lookup, multi-frame overlays, coverage
        g1 = {"id": "T-G1", "frame": n, "group": ["T-GRP"], "boxes": {"A": [100, 100, 300, 200], "B": [600, 400, 100, 50]},
              "overlays": [{"frame": n}, {"frame": n + 10, "boxes": ["A", "B"]}]}
        g2 = {"id": "T-G2", "frame": n, "group": ["T-GRP"], "boxes": {"C": [100, 100, 300, 200], "D": [600, 400, 100, 50]},
              "overlays": [{"frame": n}, {"frame": n + 10, "boxes": ["C"]}]}
        for s in (g1, g2):
            (sd / f"{s['id']}.json").write_text(json.dumps(s))
        ps, rc = overlay("T-GRP", sd, tmp / "out2")
        names = sorted(p.name for p in ps)
        case("group lookup + multi-frame files", rc == 1 and names == [
            f"overlay-T-G1-f{n:04d}.png", f"overlay-T-G1-f{n + 10:04d}.png",
            f"overlay-T-G2-f{n:04d}.png", f"overlay-T-G2-f{n + 10:04d}.png"] and all(p.stat().st_size > 1000 for p in ps),
             f"(rc {rc})")
        case("coverage failure names box on 1 frame", overlay("T-GRP", sd, tmp / "out2", min_frames=1)[1] == 0 and rc == 1)
        case("overlay unknown group exits 2", overlay("NOPE-GRP", sd, tmp / "out2")[1] == 2)
        (sd / "T-BAD.json").write_text(json.dumps({"id": "T-BAD", "frame": n, "boxes": {"A": [1, 1, 2, 2]},
                                                   "overlays": [{"frame": n, "boxes": ["Z"]}]}))
        try:
            overlay("T-BAD", sd, tmp / "out2")
            case("overlay unknown key is an error", False)
        except SystemExit as e:
            case("overlay unknown key is an error", "unknown box key" in str(e.code))
        # probe on the native frame
        import io, contextlib
        with contextlib.redirect_stdout(io.StringIO()) as buf:
            tr = probe(n, ["30,1050"], 600, None, None, None, 24)
        m = re.search(r"at 30,1050 r=1: #([0-9A-F]{6})", buf.getvalue())
        rgb = [int(m.group(1)[i:i + 2], 16) for i in (0, 2, 4)] if m else [255] * 3
        case("probe --at near-black on f300", max(rgb) < 40, f"(#{m.group(1) if m else '?'})")
        case("probe --row 600 has transitions", tr > 0, f"({tr})")
        cap = tmp / "cap"
        cap.mkdir()
        shutil.copy(up, cap / "T-SELF-1.png")
        case("batch ok", batch(cap, sd, tmp / "out", THRESHOLD) == 0)
        shutil.copy(sh, cap / "T-SELF-2.png")
        case("batch flags shifted", batch(cap, sd, tmp / "out", THRESHOLD) != 0)
        # theme copy
        good = ("public static readonly int[] A = { 100, 100, 300, 200 }; // spec: T-SELF.Box\n"
                "public const int Col = 0xE50914; // spec: T-SELF.Col\n"
                "public const int Size = 24; // spec: T-SELF.Size\n")
        (tmp / "Good.cs").write_text(good)
        case("check-theme good", check_theme(tmp / "Good.cs", sd) == 0)
        for nm, bad in (("value", good + "public const int Size2 = 25; // spec: T-SELF.Size\n"),
                        ("box", good + "public static readonly int[] B = { 1, 2, 3, 4 }; // spec: T-SELF.Box\n"),
                        ("id", good + "public const int Z = 1; // spec: NOPE.Size\n"),
                        ("key", good + "public const int Z = 1; // spec: T-SELF.Nope\n")):
            (tmp / "Bad.cs").write_text(bad)
            case(f"check-theme bad {nm}", check_theme(tmp / "Bad.cs", sd) != 0)
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    ok = all(res)
    print(f"selftest: {sum(res)}/{len(res)} {'PASS' if ok else 'FAIL'}")
    return 0 if ok else 1


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    sp = ap.add_subparsers(dest="cmd", required=True)
    for name in ("side", "overlay", "batch", "check-theme", "selftest", "probe"):
        s = sp.add_parser(name)
        if name == "probe":
            s.add_argument("frame", type=int)
            s.add_argument("--at", action="append", default=[], help="x,y[,r] mean colour, spec units")
            s.add_argument("--row", type=int, help="y in spec units")
            s.add_argument("--col", type=int, help="x in spec units")
            s.add_argument("--from", dest="lo", type=int)
            s.add_argument("--to", dest="hi", type=int)
            s.add_argument("--thr", type=int, default=24)
        if name == "overlay":
            s.add_argument("--min-frames", type=int, default=2)
        if name == "side":
            s.add_argument("capture")
            s.add_argument("frame", type=int)
        if name in ("overlay",):
            s.add_argument("spec_id")
        if name == "batch":
            s.add_argument("dir")
        if name in ("side", "batch"):
            s.add_argument("--threshold", type=float, default=THRESHOLD)
        if name in ("side", "overlay", "batch"):
            s.add_argument("--out", default=str(OUT))
        if name in ("overlay", "batch", "check-theme"):
            s.add_argument("--spec-dir", default=str(SPECS))
        if name == "check-theme":
            s.add_argument("--theme", default=str(THEME))
    a = ap.parse_args()
    if a.cmd == "side":
        sys.exit(1 if side(a.capture, a.frame, Path(a.out), Path(a.capture).stem, a.threshold) else 0)
    if a.cmd == "overlay":
        sys.exit(overlay(a.spec_id, a.spec_dir, Path(a.out), a.min_frames)[1])
    elif a.cmd == "probe":
        probe(a.frame, a.at, a.row, a.col, a.lo, a.hi, a.thr)
    elif a.cmd == "batch":
        sys.exit(batch(a.dir, a.spec_dir, Path(a.out), a.threshold))
    elif a.cmd == "check-theme":
        sys.exit(check_theme(a.theme, a.spec_dir))
    elif a.cmd == "selftest":
        sys.exit(selftest())


if __name__ == "__main__":
    main()
