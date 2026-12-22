"""Netflix TV UI reference video: scene cuts, focus moves, frame extraction.
Needs ffmpeg/ffprobe on PATH. Frame numbers are 1-based (frame 1 = t 0.0 s).
"""
import argparse, bisect, json, math, re, subprocess, sys
from pathlib import Path

import os
VIDEO = Path(os.environ.get("UI_VIDEO", "ui-reference.mp4"))  # set UI_VIDEO to the reference video path
CACHE = Path(__file__).resolve().parent.parent / ".cache" / "ui-frames"
FPS = 25.0
W, H = 64, 36  # low-res gray frames for the focus-move analysis


def run(cmd):
    return subprocess.run(cmd, capture_output=True, check=True)


def cuts():
    p = subprocess.run(["ffmpeg", "-i", str(VIDEO), "-vf", "select='gt(scene,0.3)',showinfo",
                        "-f", "null", "-"], capture_output=True, text=True)
    out = []
    for m in re.finditer(r"n:\s*\d+.*?pts_time:([\d.]+)", p.stderr):
        t = float(m.group(1))
        out.append((int(round(t * FPS)) + 1, t))
    return out


def diffs():
    raw = run(["ffmpeg", "-i", str(VIDEO), "-vf", f"scale={W}:{H},format=gray",
               "-f", "rawvideo", "-"]).stdout
    n = W * H
    fr = [raw[i:i + n] for i in range(0, len(raw) - n + 1, n)]
    return [0.0] + [sum(abs(a - b) for a, b in zip(fr[i - 1], fr[i])) / n for i in range(1, len(fr))]


def compute():
    f = CACHE / "scenes.json"
    if f.exists():
        return json.loads(f.read_text())
    c = cuts()
    d = diffs()
    CACHE.mkdir(parents=True, exist_ok=True)
    data = {"cuts": c, "diffs": d}
    f.write_text(json.dumps(data))
    return data


def cmd_scenes(a):
    data = compute()
    d = data["diffs"]
    cuts_f = [c[0] for c in data["cuts"]]
    bounds = [1] + cuts_f + [len(d) + 1]
    print(f"{len(cuts_f)} cuts (1-based frame, seconds)")
    for i in range(len(bounds) - 1):
        s, e = bounds[i], bounds[i + 1] - 1
        t0 = (s - 1) / FPS
        print(f"scene {i + 1}: frames {s}-{e} ({t0:.2f}-{e / FPS:.2f}s)")
        # focus moves: local peaks above threshold, min 5 frames apart, skipping the cut frame
        last = -99
        for f in range(s + 1, e + 1):
            v = d[f - 1]
            if v >= a.peak and v >= d[f - 2] and (f >= len(d) or v >= d[f]) and f - last >= 5:
                print(f"  move frame {f} t={(f - 1) / FPS:.2f}s diff={v:.2f}")
                last = f


def cmd_extract(a):
    if a.frames:
        fs = [int(x) for x in a.frames.split(",")]
    elif a.range:
        lo, hi = (int(x) for x in a.range.split("-"))
        fs = list(range(lo, hi + 1, a.step))
    else:
        sys.exit("give --frames or --range")
    CACHE.mkdir(parents=True, exist_ok=True)
    for f in fs:
        out = CACHE / f"f{f:04d}.png"
        if out.exists():
            continue
        run(["ffmpeg", "-y", "-ss", f"{(f - 1) / FPS:.4f}", "-i", str(VIDEO), "-frames:v", "1",
             "-vf", "scale=1920:1080:flags=lanczos", str(out)])
        print("wrote", out)


# ---- trace / fit: per-frame measurements and bezier fitting (spec units, 1 src px = 3 units) ----
SW, SH = 640, 360
REPO = Path(__file__).resolve().parent.parent
REFS = {"linear": (0.0, 0.0, 1.0, 1.0), "ease": (0.25, 0.1, 0.25, 1.0),
        "ease-out": (0.0, 0.0, 0.58, 1.0), "ease-in-out": (0.42, 0.0, 0.58, 1.0)}
REST = 0.03  # progress within REST of 0 or 1 = at rest
DUP = 0.006  # mid-move steps smaller than this are repeated (stale) frames: the codec leaves them near-identical
STARTS = list(REFS.values()) + [(0.0, 0.9, 0.2, 1.0), (0.1, 0.7, 0.3, 1.0), (0.3, 0.0, 0.7, 1.0)]  # fit starts


def frames_raw(a, b):
    """Raw rgb24 640x360 of frames a..b (1-based); one ffmpeg call for the missing span, per-frame cache
    n<nnnn>.rgb in .cache/ui-frames/ (same files as ui_compare probe)."""
    CACHE.mkdir(parents=True, exist_ok=True)
    paths = {n: CACHE / f"n{n:04d}.rgb" for n in range(a, b + 1)}
    miss = [n for n, p in paths.items() if not p.exists()]
    if miss:
        lo, hi = min(miss), max(miss)
        raw = run(["ffmpeg", "-v", "error", "-ss", f"{(lo - 1) / FPS:.4f}", "-i", str(VIDEO), "-frames:v",
                   str(hi - lo + 1), "-f", "rawvideo", "-pix_fmt", "rgb24", "-"]).stdout
        fs = SW * SH * 3
        if len(raw) != fs * (hi - lo + 1):
            sys.exit(f"frames {lo}-{hi}: got {len(raw)} bytes, expected {fs * (hi - lo + 1)} "
                     f"(native size not {SW}x{SH} or past the end)")
        for n in miss:
            paths[n].write_bytes(raw[(n - lo) * fs:(n - lo + 1) * fs])
    return [paths[n].read_bytes() for n in range(a, b + 1)]


def line_edges(raw, row, pos, lo, hi, thr):
    """Edge positions (units) along a row (y=pos) or col (x=pos): adjacent src px with max channel diff > thr
    (same rule as ui_compare probe)."""
    s = pos // 3
    size = SW if row else SH
    get = (lambda t: raw[(s * SW + t) * 3:(s * SW + t) * 3 + 3]) if row else \
          (lambda t: raw[(t * SW + s) * 3:(t * SW + s) * 3 + 3])
    a = max((lo if lo is not None else 0) // 3, 0)
    b = min((hi if hi is not None else size * 3 - 1) // 3, size - 1)
    out = []
    for t in range(a, b):
        p, q = get(t), get(t + 1)
        if max(abs(p[c] - q[c]) for c in range(3)) > thr:
            out.append((t + 1) * 3)
    return out


def patch_mean(raw, x, y, r, ry=None):
    ry = r if ry is None else ry
    x, y = x // 3, y // 3
    x0, x1, y0, y1 = max(x - r, 0), min(x + r, SW - 1), max(y - ry, 0), min(y + ry, SH - 1)
    n = (x1 - x0 + 1) * (y1 - y0 + 1)
    return [sum(sum(raw[(j * SW + x0) * 3 + c:(j * SW + x1) * 3 + c + 1:3]) for j in range(y0, y1 + 1)) / n
            for c in range(3)]


def shift_trace(raws, box, ref_last=False, dims=None):
    """Horizontal position (units, sub-pixel) of a patch box [x,y,w,h(,R)] (taken from the first frame, or the last
    with ref_last) in every frame: normalised cross-correlation over +-R units (brightness-proof, so fading content
    tracks), parabola refinement. For strips/text whose edges are buried in image content.
    dims = (width, height) of the frames when they are not the native SWxSH (vshift_trace passes transposed ones)."""
    sw, sh = dims or (SW, SH)
    x0, y0, w, h = (v // 3 for v in box[:4])
    rng = (box[4] if len(box) > 4 else 450) // 3
    ys = list(range(y0, min(y0 + h, sh), 1 if h <= 45 else 2))

    def gray(raw):
        return {j: [sum(raw[(j * sw + i) * 3:(j * sw + i) * 3 + 3]) for i in range(sw)] for j in ys}

    def norm(v):
        m = sum(v) / len(v)
        d = [t - m for t in v]
        n = math.sqrt(sum(t * t for t in d))
        return d, n
    ref = gray(raws[-1] if ref_last else raws[0])
    rv = [t for j in ys for t in ref[j][x0:x0 + w]]
    rd, rn = norm(rv)
    out = []
    for raw in raws:
        cur = gray(raw)
        cost = {}
        for d in range(-rng, rng + 1):
            if x0 + d < 0 or x0 + d + w > sw:
                continue
            cv = [t for j in ys for t in cur[j][x0 + d:x0 + d + w]]
            cd, cn = norm(cv)
            cost[d] = 1.0 - (sum(p * q for p, q in zip(rd, cd)) / (rn * cn) if rn > 0 and cn > 0 else 0.0)
        b = min(cost, key=lambda k: (cost[k], abs(k)))
        sub = 0.0
        if b - 1 in cost and b + 1 in cost:
            den = cost[b - 1] - 2 * cost[b] + cost[b + 1]
            if den > 0:
                sub = 0.5 * (cost[b - 1] - cost[b + 1]) / den
        out.append(((x0 + b + sub) * 3, cost[b]))
    return out


def vshift_trace(raws, box, ref_last=False):
    """Vertical position (units, sub-pixel) of a patch box [x,y,w,h(,R)] (R = vertical search range): shift_trace on the
    transposed native frames (same NCC + parabola, same ref rule)."""
    def tr(raw):
        out = bytearray(SW * SH * 3)
        for y in range(SH):
            for x in range(SW):
                out[(x * SH + y) * 3:(x * SH + y) * 3 + 3] = raw[(y * SW + x) * 3:(y * SW + x) * 3 + 3]
        return bytes(out)
    b = list(box)
    return shift_trace([tr(r) for r in raws], [b[1], b[0], b[3], b[2]] + b[4:], ref_last, dims=(SH, SW))


def cmd_trace(a):
    lo_f, hi_f = (int(x) for x in a.range.split("-"))
    raws = frames_raw(lo_f, hi_f)
    fs = list(range(lo_f, hi_f + 1))
    dys = [0] * len(fs)  # --follow: vertical offset of the probe per frame (None = no position for that frame)
    if a.follow:
        pos = {f: p for f, p in json.load(open(a.follow))["trace"]}
        ref = hi_f if a.ref_last else lo_f
        if ref not in pos:
            sys.exit(f"--follow {a.follow}: no position for the reference frame {ref}")
        dys = [pos[f] - pos[ref] if f in pos else None for f in fs]
    if a.vshift:
        res = vshift_trace(raws, [int(t) for t in a.vshift.split(",")], a.ref_last)
        vals = [r[0] for r in res]
        scale, what, probe = 1.0, "edge", f"--vshift {a.vshift}"
        print("match error per frame (1-NCC x100): " + " ".join(f"{r[1] * 100:.0f}" for r in res))
    elif a.shift:
        res = shift_trace(raws, [int(t) for t in a.shift.split(",")], a.ref_last)
        vals = [r[0] for r in res]
        scale, what, probe = 1.0, "edge", f"--shift {a.shift}"
        print("match error per frame (1-NCC x100): " + " ".join(f"{r[1] * 100:.0f}" for r in res))
    elif a.at:
        v = [int(t) for t in a.at.split(",")]
        cols = [None if dy is None else
                patch_mean(r, v[0], int(round(v[1] + dy)), v[2] if len(v) > 2 else 1, v[3] if len(v) > 3 else None)
                for r, dy in zip(raws, dys)]
        ok = [c for c in cols if c]
        c0 = [int(a.from_colour[i:i + 2], 16) for i in (1, 3, 5)] if a.from_colour else ok[0]
        d = [ok[-1][c] - c0[c] for c in range(3)]
        amp2 = sum(t * t for t in d)
        if amp2 == 0:
            sys.exit("first and last frame have the same colour: no progress direction")
        vals = [None if c is None else sum((c[k] - c0[k]) * d[k] for k in range(3)) / amp2 for c in cols]
        scale, what, probe = math.sqrt(amp2), "opacity", f"--at {a.at}" + (f" --from-colour {a.from_colour}" if a.from_colour else "")
    else:
        row = a.row is not None
        if row == (a.col is not None):
            sys.exit("give one of --row y, --col x or --at x,y[,r]")
        pos = a.row if row else a.col
        vals, prev = [], None
        for r, dy in zip(raws, dys):
            if dy is None or not 0 <= pos + dy < (SH if row else SW) * 3:
                vals.append(None)
                continue
            es = line_edges(r, row, int(round(pos + dy)), a.from_, a.to, a.thr)
            if not es:
                vals.append(None)
                continue
            if a.track and (prev is not None or a.start is not None):
                e = min(es, key=lambda t: abs(t - (prev if prev is not None else a.start)))
            else:
                e = es[0] if a.pick == "first" else es[-1]
            prev = e
            vals.append(e)
        scale, what = 1.0, "edge"
        probe = f"--{'row' if row else 'col'} {pos}" + (f" --from {a.from_}" if a.from_ is not None else "") + \
                (f" --to {a.to}" if a.to is not None else "") + f" --thr {a.thr} --pick {a.pick}" + \
                (" --track" if a.track else "") + (f" --start {a.start}" if a.start is not None else "")
    what = a.what or what
    if a.follow:
        probe += f" --follow {Path(a.follow).name}"
    if (a.shift or a.vshift or a.follow) and a.ref_last:
        probe += " --ref-last"
    if a.pre0:
        probe += " --pre0"
    series = [[f, round(v, 4)] for f, v in zip(fs, vals) if v is not None]
    if a.pre0:
        if not (a.at and a.from_colour):
            sys.exit("--pre0 needs --at with --from-colour")
        series.insert(0, [lo_f - 1, 0.0])  # synthetic: the incoming element has opacity 0 the frame before
    for k, (f, v) in enumerate(zip(fs, vals)):
        extra = " #%02X%02X%02X" % tuple(round(c) for c in cols[k]) if a.at and cols[k] else ""
        print(f"f{f} {'-' if v is None else round(v, 3)}{extra}")
    if a.json:
        doc = {"what": what, "probe": probe, "frames": [lo_f, hi_f], "scale": round(scale, 4), "trace": series}
        if a.at and a.from_colour:
            doc["v0"], doc["v1"] = 0.0, 1.0  # zero = the given colour, one = the last frame
        if a.pre0:
            doc["pre0"] = True  # trace[0] is synthetic (frame a-1, 0.0), not measured
        Path(a.json).write_text(json.dumps(doc))
        print("wrote", a.json)


def bez_lut(x1, y1, x2, y2, n=200):
    xs, ys = [], []
    for i in range(n + 1):
        s = i / n
        m = 1 - s
        xs.append(3 * m * m * s * x1 + 3 * m * s * s * x2 + s ** 3)
        ys.append(3 * m * m * s * y1 + 3 * m * s * s * y2 + s ** 3)
    return xs, ys


def bez_at(lut, u):
    if u <= 0:
        return 0.0
    if u >= 1:
        return 1.0
    xs, ys = lut
    i = bisect.bisect_right(xs, u)
    x0, x1 = xs[i - 1], xs[i]
    return ys[i - 1] if x1 == x0 else ys[i - 1] + (ys[i] - ys[i - 1]) * (u - x0) / (x1 - x0)


def prep_instance(tr, scale, v0=None, v1=None, nodup=False):
    """Normalise a (frame, value) series to progress 0..1 by its first and last value (or the given ones)."""
    v0 = tr[0][1] if v0 is None else v0
    v1 = tr[-1][1] if v1 is None else v1
    if v1 == v0:
        sys.exit("instance first and last value are equal: nothing moved (or not at rest)")
    pts = [(f, (v - v0) / (v1 - v0)) for f, v in tr]
    dropped = 0
    if nodup:  # a frame equal to its predecessor mid-move is a stale (repeated) frame: no sample
        keep = [pts[0]]
        for f, p in pts[1:]:
            if REST < p < 1 - REST and abs(p - keep[-1][1]) < DUP:
                dropped += 1
                continue
            keep.append((f, p))
        pts = keep
    mv = [f for f, p in pts if REST < p < 1 - REST]
    lo = max([f for f, p in pts if p <= REST] or [pts[0][0]])
    hi = min([f for f, p in pts if p >= 1 - REST and f > lo] or [pts[-1][0]])
    # t50: first linear crossing of 0.5
    t50 = pts[len(pts) // 2][0]
    for (fa, pa), (fb, pb) in zip(pts, pts[1:]):
        if pa < 0.5 <= pb:
            t50 = fa + (fb - fa) * (0.5 - pa) / (pb - pa)
            break
    return {"pts": pts, "amp": abs(v1 - v0) * scale, "moving": len(mv), "bound": hi - lo, "t50": t50, "dropped": dropped}


def inst_sse(inst, lut, D, t0):
    return sum((bez_at(lut, (f - t0) / D) - p) ** 2 for f, p in inst["pts"])


def best_t0(inst, lut, D):
    """Sub-frame start: coarse grid over (t50-D, t50), then golden-section refinement."""
    lo, hi = inst["t50"] - D, inst["t50"]
    n = max(int((hi - lo) / 0.25), 4)
    g = min((lo + (hi - lo) * i / n for i in range(n + 1)), key=lambda t: inst_sse(inst, lut, D, t))
    a, b = g - (hi - lo) / n, g + (hi - lo) / n
    phi = 0.6180339887
    c, d = b - phi * (b - a), a + phi * (b - a)
    fc, fd = inst_sse(inst, lut, D, c), inst_sse(inst, lut, D, d)
    for _ in range(18):
        if fc < fd:
            b, d, fd = d, c, fc
            c = b - phi * (b - a)
            fc = inst_sse(inst, lut, D, c)
        else:
            a, c, fc = c, d, fd
            d = a + phi * (b - a)
            fd = inst_sse(inst, lut, D, d)
    t = (a + b) / 2
    return t, inst_sse(inst, lut, D, t)


def total_sse(insts, curve, D):
    lut = bez_lut(*curve)
    return sum(best_t0(i, lut, D)[1] for i in insts)


def clamp_params(p):
    D, x1, y1, x2, y2 = p
    q = [min(max(D, 1.5), 40.0), min(max(x1, 0.0), 1.0), min(max(y1, -1.0), 2.0),
         min(max(x2, 0.0), 1.0), min(max(y2, -1.0), 2.0)]
    return q, sum(abs(a - b) for a, b in zip(p, q))


def nelder_mead(fn, x0, steps, iters=220):
    n = len(x0)
    pts = [list(x0)] + [[x0[j] + (steps[j] if j == i else 0) for j in range(n)] for i in range(n)]
    vals = [fn(p) for p in pts]
    for _ in range(iters):
        order = sorted(range(n + 1), key=lambda i: vals[i])
        pts, vals = [pts[i] for i in order], [vals[i] for i in order]
        if abs(vals[-1] - vals[0]) < 1e-9:
            break
        c = [sum(p[j] for p in pts[:-1]) / n for j in range(n)]

        def pt(t):
            return [c[j] + t * (pts[-1][j] - c[j]) for j in range(n)]
        r = pt(-1)
        fr = fn(r)
        if fr < vals[0]:
            e = pt(-2)
            fe = fn(e)
            pts[-1], vals[-1] = (e, fe) if fe < fr else (r, fr)
        elif fr < vals[-2]:
            pts[-1], vals[-1] = r, fr
        else:
            k = pt(-0.5) if fr < vals[-1] else pt(0.5)
            fk = fn(k)
            if fk < min(fr, vals[-1]):
                pts[-1], vals[-1] = k, fk
            else:
                for i in range(1, n + 1):
                    pts[i] = [pts[0][j] + 0.5 * (pts[i][j] - pts[0][j]) for j in range(n)]
                    vals[i] = fn(pts[i])
    b = min(range(n + 1), key=vals.__getitem__)
    return pts[b], vals[b]


def fit_D(insts, curve):
    """Best shared D (frames) for a fixed curve: grid then golden refinement."""
    grid = [1.5 + 0.5 * i for i in range(78)]
    g = min(grid, key=lambda D: total_sse(insts, curve, D))
    a, b = max(g - 0.5, 1.5), g + 0.5
    phi = 0.6180339887
    c, d = b - phi * (b - a), a + phi * (b - a)
    fc, fd = total_sse(insts, curve, c), total_sse(insts, curve, d)
    for _ in range(14):
        if fc < fd:
            b, d, fd = d, c, fc
            c = b - phi * (b - a)
            fc = total_sse(insts, curve, c)
        else:
            a, c, fc = c, d, fd
            d = a + phi * (b - a)
            fd = total_sse(insts, curve, d)
    D = (a + b) / 2
    return D, total_sse(insts, curve, D)


def fit_curve(insts):
    """Shared D + cubic-bezier (x1,x2 in [0,1]), per-instance t0. Fixed starts, Nelder-Mead; deterministic."""
    mvs = sorted(i["moving"] for i in insts)
    D0 = max(mvs[len(mvs) // 2] + 1.0, 2.5)

    def fn(p):
        q, pen = clamp_params(p)
        return total_sse(insts, q[1:], q[0]) + 1e-3 * pen
    best = None
    for start in STARTS:
        x, v = nelder_mead(fn, [D0] + list(start), [1.0, 0.15, 0.2, 0.15, 0.2])
        if best is None or v < best[1]:
            best = (x, v)
    q, _ = clamp_params(best[0])
    return q[0], tuple(q[1:])


def residuals(insts, curve, D):
    lut = bez_lut(*curve)
    t0s, res = [], []
    for i in insts:
        t0, _ = best_t0(i, lut, D)
        t0s.append(t0)
        res.append([(bez_at(lut, (f - t0) / D) - p, i["amp"]) for f, p in i["pts"]])
    return t0s, res


def alpha_str(c):
    return f"AlphaFunction(new Vector2({c[0]:.2f}f, {c[1]:.2f}f), new Vector2({c[2]:.2f}f, {c[3]:.2f}f))"


def curve_str(c):
    return "cubic-bezier(" + ",".join(f"{t:.2f}" for t in c) + ")"


def fit_series(series_list, name="comp", ref_t0=None, v0=None, v1=None, nodup=False):
    """series_list: [{'trace': [[f,v]..], 'scale': s, 'frames': [a,b]}]. Returns the component dict (+ 't0s')."""
    insts = [prep_instance(s["trace"], s.get("scale", 1.0), v0 if v0 is not None else s.get("v0"),
                           v1 if v1 is not None else s.get("v1"), nodup) for s in series_list]
    if nodup:
        print(f"{name}: dropped {sum(i['dropped'] for i in insts)} repeated mid-move frames")
    for k, i in enumerate(insts):
        p = [q for _, q in i["pts"]]
        if len(p) > 2 and (abs(p[1] - p[0]) > 0.08 or abs(p[-1] - p[-2]) > 0.08):
            print(f"warning: instance {k} not at rest at its first/last frames (extend its frame range)")
    comp = {"name": name, "what": series_list[0].get("what", "edge"), "probe": series_list[0].get("probe", ""),
            "fit_args": ("--nodup " if nodup else "") + (f"--v0 {v0} " if v0 is not None else "") + "(see README)",
            "instances": [{"frames": s.get("frames"), "trace": s["trace"]} for s in series_list]}
    med = sorted(i["moving"] for i in insts)[len(insts) // 2]
    if med < 3:
        bound = min(i["bound"] for i in insts) * 1000 / FPS
        comp.update(delay_ms=None, duration_ms=None, curve=None, alpha=None, fit=None, refs=None,
                    short=f"<3 frames, duration <= {bound:.0f} ms")
        print(f"{name}: short: {comp['short']}")
        return comp
    D, c = fit_curve(insts)
    t0s, res = residuals(insts, c, D)
    flat = [r for rr in res for r in rr]
    rms = math.sqrt(sum(e * e for e, _ in flat) / len(flat))
    mx = max(abs(e) for e, _ in flat)
    nrms = math.sqrt(sum((e * a) ** 2 for e, a in flat) / len(flat))
    nmx = max(abs(e) * a for e, a in flat)
    refs = {}
    for rn, rc in REFS.items():
        rD, rs = fit_D(insts, rc)
        refs[rn] = round(math.sqrt(rs / len(flat)), 4)
    unit = "units" if comp["what"] in ("edge", "size") else "rgb"
    delay = 0.0 if ref_t0 is None else sum(t - r for t, r in zip(t0s, ref_t0)) / len(t0s) * 1000 / FPS
    for inst, t0 in zip(comp["instances"], t0s):
        inst["t0"] = round(t0, 3)
    comp.update(delay_ms=round(delay), duration_ms=round(D * 1000 / FPS), curve=curve_str(c), alpha=alpha_str(c),
                fit={"rms": round(rms, 4), "max": round(mx, 4), "units": unit,
                     "rms_native": round(nrms, 2), "max_native": round(nmx, 2), "n": len(flat)},
                refs=refs, short=None)
    xs, ys = bez_lut(*c)
    comp["reach_ms"] = {str(int(q * 100)): round(next((x for x, y in zip(xs, ys) if y >= q), 1.0) * D * 1000 / FPS)
                        for q in (0.5, 0.9, 0.98)}  # ms from the start until 50/90/98 % of the move is done
    comp["t0s"] = t0s
    print(f"{name}: delay {comp['delay_ms']} ms{' (reference)' if ref_t0 is None else ''}, "
          f"D {comp['duration_ms']} ms, {comp['curve']}, {comp['alpha']}")
    print(f"  fit RMS {rms:.4f} max {mx:.4f} (progress), RMS {nrms:.2f} max {nmx:.2f} ({unit}), n {len(flat)}, "
          f"instances {len(insts)}")
    print(f"  reach 50/90/98 %: {comp['reach_ms']['50']}/{comp['reach_ms']['90']}/{comp['reach_ms']['98']} ms from start")
    print("  refs RMS (D refit): " + ", ".join(f"{k} {v}" for k, v in refs.items()))
    return comp


def cmd_fit(a):
    if a.selftest:
        return selftest_fit()
    if not a.inp:
        sys.exit("give --in <trace.json>... or --selftest")
    series = [json.loads(Path(p).read_text()) for p in a.inp]
    ref = None
    if a.ref:
        ref = json.loads(Path(a.ref).read_text()).get("t0s")
        if not ref or len(ref) != len(series):
            sys.exit("--ref needs a fit fragment (fit --json) with one t0 per instance, same count")
    comp = fit_series(series, a.name, ref, a.v0, a.v1, a.nodup)
    if a.json:
        Path(a.json).write_text(json.dumps(comp))
        print("wrote", a.json)


def selftest_fit():
    true = (0.30, 0.0, 0.15, 1.0)
    D_ms, amp = 230, 300.0
    lut = bez_lut(*true)
    Df = D_ms * FPS / 1000
    series = []
    for k, ph in enumerate((0.0, 0.27, 0.55, 0.81)):
        t0 = 4 + ph
        tr = [[f, round(amp * bez_at(lut, (f - t0) / Df) / 3) * 3.0] for f in range(1, 14)]
        series.append({"trace": tr, "scale": 1.0})
    comp = fit_series(series, "selftest")
    D = comp["duration_ms"]
    fc = [float(t) for t in comp["curve"][len("cubic-bezier("):-1].split(",")]
    flut = bez_lut(*fc)
    Dfit = D * FPS / 1000  # compare in time (frames), each curve on its own duration
    # compared in time on each curve's own duration; the start offset is free (a slow start hides t0)
    err = min(math.sqrt(sum((bez_at(flut, (i / 100 * 8 - sh) / Dfit) - bez_at(lut, i / 100 * 8 / Df)) ** 2
                            for i in range(101)) / 101) for sh in [k * 0.02 - 1 for k in range(101)])
    ok1 = abs(D - D_ms) <= 20 and err < 0.03
    print(f"selftest bezier: D {D} ms (true {D_ms}), curve RMS vs true {err:.4f}: {'ok' if ok1 else 'FAIL'}")
    lin = bez_lut(0.0, 0.0, 1.0, 1.0)
    short = [{"trace": [[f, round(amp * bez_at(lin, (f - 3.5) / 2.0) / 3) * 3.0] for f in range(1, 9)], "scale": 1.0}]
    sc = fit_series(short, "selftest-short")
    ok2 = bool(sc["short"]) and sc["curve"] is None
    print(f"selftest short: {sc['short']}: {'ok' if ok2 else 'FAIL'}")
    print("PASS" if ok1 and ok2 else "FAIL")
    return 0 if ok1 and ok2 else 1


_F = r"-?\d+(?:\.\d+)?"
CURVE_RE = rf"cubic-bezier\({_F},{_F},{_F},{_F}\)"
ALPHA_RE = rf"AlphaFunction\(new Vector2\({_F}f, {_F}f\), new Vector2\({_F}f, {_F}f\)\)"
CHECK_COMP = ("name", "what", "probe", "instances", "delay_ms", "duration_ms", "curve", "alpha", "fit", "refs", "short")


def check_x_doc(doc, tid):
    bad = []
    if doc.get("id") != tid:
        bad.append(f"id is {doc.get('id')!r}")
    if not isinstance(doc.get("frame"), int):
        bad.append("frame is not an int")
    for k in ("durations", "values"):
        if not isinstance(doc.get(k), dict):
            bad.append(f"{k} is not an object")
    comps = doc.get("components")
    if not isinstance(comps, list) or not comps:
        return bad + ["components empty or missing"]
    for c in comps:
        n = c.get("name", "?")
        for k in CHECK_COMP:
            if k not in c:
                bad.append(f"component {n}: missing {k}")
        if c.get("what") not in ("edge", "opacity", "size"):
            bad.append(f"component {n}: what must be edge|opacity|size")
        ins = c.get("instances")
        if not isinstance(ins, list) or not ins or not all(
                isinstance(i.get("frames"), list) and len(i["frames"]) == 2 and isinstance(i.get("trace"), list)
                for i in ins):
            bad.append(f"component {n}: instances need frames [a,b] and trace")
        if c.get("short") is None and not isinstance(c.get("fit"), dict):
            bad.append(f"component {n}: fit missing (and not short)")
        if not (isinstance(c.get("alpha"), str) and re.fullmatch(ALPHA_RE, c["alpha"])):
            bad.append(f"component {n}: alpha must be an AlphaFunction(...) string")
        if not (isinstance(c.get("curve"), str) and re.fullmatch(CURVE_RE, c["curve"])):
            bad.append(f"component {n}: curve must be a cubic-bezier(...) string")
        for k in ("delay_ms", "duration_ms"):
            if isinstance(c.get(k), bool) or not isinstance(c.get(k), (int, float)):
                bad.append(f"component {n}: {k} must be a number")
        if isinstance(ins, list):
            for i in ins:
                if isinstance(i.get("trace"), list) and len(i["trace"]) < 2:
                    bad.append(f"component {n}: instance trace needs >= 2 points")
        if c.get("short") is not None:
            if "<=" not in str(c["short"]):
                bad.append(f"component {n}: short must state the bound ('<=')")
            if c.get("assumed") is not True or not isinstance(c.get("assumed_like"), str):
                bad.append(f"component {n}: short needs assumed true and assumed_like")
        elif isinstance(c.get("fit"), dict):
            for k in ("rms", "max"):
                if isinstance(c["fit"].get(k), bool) or not isinstance(c["fit"].get(k), (int, float)):
                    bad.append(f"component {n}: fit.{k} must be a number")
    return bad


def cmd_check_x(a):
    ids = None
    for line in (REPO / "docs" / "ui-spec" / "INDEX.md").read_text(encoding="utf-8").splitlines():
        if line.startswith("Transitions:"):
            ids = re.findall(r"X-[A-Z0-9]+(?:-[A-Z0-9]+)*", line)
    if not ids:
        sys.exit("no 'Transitions:' line in docs/ui-spec/INDEX.md")
    gaps = 0
    for tid in ids:
        p = REPO / "docs" / "ui-spec" / f"{tid}.json"
        if not p.exists():
            print(f"{tid}: missing {p.relative_to(REPO).as_posix()}")
            gaps += 1
            continue
        try:
            bad = check_x_doc(json.loads(p.read_text(encoding="utf-8")), tid)
        except ValueError as e:
            bad = [f"not valid JSON ({e})"]
        for b in bad:
            print(f"{tid}: {b}")
        gaps += 1 if bad else 0
    print(f"check-x: {len(ids)} ids, {gaps} with gaps")
    return 1 if gaps else 0


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    sp = ap.add_subparsers(dest="cmd", required=True)
    s = sp.add_parser("scenes", help="scene cuts and focus-move peaks per scene (cached)")
    s.add_argument("--peak", type=float, default=3.0, help="mean abs diff threshold (0-255)")
    s.set_defaults(fn=cmd_scenes)
    e = sp.add_parser("extract", help="write 1920x1080 PNGs to .cache/ui-frames/f<nnnn>.png")
    e.add_argument("--frames", help="comma list, 1-based frame numbers")
    e.add_argument("--range", help="a-b, 1-based inclusive")
    e.add_argument("--step", type=int, default=1)
    e.set_defaults(fn=cmd_extract)
    t = sp.add_parser("trace", help="per-frame edge position or colour progress over frames a-b (native 640x360)")
    t.add_argument("range", help="a-b, 1-based inclusive")
    t.add_argument("--row", type=int, help="y in spec units: edge positions along this row")
    t.add_argument("--col", type=int, help="x in spec units: edge positions along this column")
    t.add_argument("--from", dest="from_", type=int, help="start of the window along the row/col (units)")
    t.add_argument("--to", type=int, help="end of the window (units)")
    t.add_argument("--thr", type=int, default=24, help="edge threshold, max channel diff (default 24)")
    t.add_argument("--pick", choices=("first", "last"), default="first", help="which edge in the window")
    t.add_argument("--track", action="store_true", help="after the first frame, take the edge nearest the previous")
    t.add_argument("--start", type=int, help="with --track: first-frame edge = the one nearest this position")
    t.add_argument("--shift", help="x,y,w,h[,R]: horizontal position of this patch (units, NCC match "
                                   "within +-R, default 450); for strips whose edges are buried in image content")
    t.add_argument("--ref-last", action="store_true", help="--shift: take the patch from the last frame (fade-ins)")
    t.add_argument("--vshift", help="x,y,w,h[,R]: VERTICAL position of this patch (units, sub-pixel NCC, R = vertical range; "
                   "same output as --shift, honours --ref-last)")
    t.add_argument("--follow", help="pos.json (a --vshift/--shift --json trace) with --at or --row: the probe's y follows it, "
                   "y_f = y + pos_f - pos_ref; ref = the last frame with --ref-last (probe in last-frame coordinates), else the first")
    t.add_argument("--at", help="x,y[,r[,ry]]: mean colour patch (r src px, ry vertical radius, default r); value = progress onto last-minus-first colour")
    t.add_argument("--from-colour", help="--at: #RRGGBB taken as progress 0 (e.g. #000000 for a fade-in from black) "
                                         "instead of the first frame; the series then keeps absolute progress")
    t.add_argument("--pre0", action="store_true",
                   help="--at --from-colour: prepend (a-1, 0.0): the incoming element is invisible the frame before")
    t.add_argument("--what", choices=("edge", "opacity", "size"), help="label stored in --json")
    t.add_argument("--json", help="write the series here")
    t.set_defaults(fn=cmd_trace)
    f = sp.add_parser("fit", help="fit shared duration + cubic-bezier to instance series of one move")
    f.add_argument("--in", dest="inp", nargs="+", help="trace --json files, one per instance of the same move")
    f.add_argument("--name", default="comp")
    f.add_argument("--ref", help="fit --json fragment of the first moving component (same instances): delay vs it")
    f.add_argument("--json", help="write the component here")
    f.add_argument("--v0", type=float, help="true start value for every instance (first frame already moving)")
    f.add_argument("--v1", type=float, help="true end value for every instance (default: last frame)")
    f.add_argument("--nodup", action="store_true", help="drop mid-move frames repeating the previous value")
    f.add_argument("--selftest", action="store_true")
    f.set_defaults(fn=cmd_fit)
    x = sp.add_parser("check-x", help="every Transitions: id in docs/ui-spec/INDEX.md has a valid <id>.json")
    x.set_defaults(fn=cmd_check_x)
    a = ap.parse_args()
    sys.exit(a.fn(a) or 0)
