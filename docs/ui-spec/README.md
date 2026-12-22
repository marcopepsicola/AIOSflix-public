# UI spec format
Per screen or transition `<id>.md` (prose) + `<id>.json` (data). `<id>` as in INDEX.md (e.g. `S-PICKER`).
Checked by `scripts/ui_compare.py` (`overlay <id>`, `side`, `batch`, `check-theme`, `probe`, `selftest`).

## Units
- Reference video 640x360 @ 25 fps; spec units are 1920x1080 px: 1 source px = 3 units. Measurement floor +-3 units.
- Frame numbers 1-based (frame n at t=(n-1)/25 s); frames via `scripts/video_frames.py extract`.
- Box `[x,y,w,h]`; colour `"#RRGGBB"` or `"#AARRGGBB"`; durations in ms.
- Curves `cubic-bezier(x1,y1,x2,y2)` = NUI `AlphaFunction(new Vector2(x1,y1), new Vector2(x2,y2))`.

## JSON
- `id`, `frame` (reference frame used by overlay/side/batch), `boxes` {key: [x,y,w,h]}, `colours` {key: "#RRGGBB"},
  `values` {key: int} (px sizes, counts), `durations` {key: ms}, `curves` {key: "cubic-bezier(...)"}.
- `group` [names] (optional): `overlay <name>` uses `<name>.json` if it exists, else every spec whose `group` holds it (file-name order); none = exit 2.
- `overlays` [{`frame`: n, `boxes`: [keys]}] (optional, boxes omitted = all): one `overlay-<id>-f<nnnn>.png` per entry; without it, one image of `frame`.
  Prints `<id>: boxes on >=N frames k/m` and names boxes drawn on fewer than N frames (`--min-frames`, default 2): exit 1. Unknown key = error.
- `check-theme` looks keys up in `boxes`, `colours`, `values`; keys are unique per spec.

## Theme tags
On the constant's line in `src/AIOSflix.Tv/Ui/Theme.cs`: `// spec: <id>.<key>`. The constant (int, int[], 0xRRGGBB) must equal the
spec value; any difference, unknown id or unknown key fails. Untagged constants are not checked.

## Captures
`batch <dir>` pairs `<id>-<n>.png` with the spec's `frame`. Score = mean abs grey difference 0-255; default threshold 2.5
(x3 upscale of the same frame ~1, same shifted 6 px ~7).

## Probe
`probe <frame> [--at x,y[,r]]... [--row y|--col x [--from n --to n]] [--thr 24]` on the native 640x360 frame (1-based; cached `.cache/ui-frames/n<nnnn>.rgb`).
Coordinates in spec units (src px = unit//3). `--at`: mean #RRGGBB over a (2r+1)^2 src-px patch (r default 1). `--row`/`--col`: each transition
where max channel diff of adjacent src px > thr: position in units, colour either side.

## Transitions (`X-*.json`, ids on INDEX.md's "Transitions:" line; checked by `video_frames.py check-x`)
Measured with `scripts/video_frames.py` (`trace`, `fit`); frames 1-based, 25 fps (1 frame = 40 ms), positions in spec units.
- `id`, `frame` (reference frame), `components` [{
  `name`; `what` edge|opacity|size; `probe` (the `trace` args; an instance may carry its own `probe`);
  `instances` [{`frames` [a,b]; `trace` [[frame, value]...] (edge: units; opacity: progress 0..1); `t0` fitted start (frame, sub-frame);
  `move` (first moving frame, optional); `pre0` true when `trace[0]` is the synthetic (a-1, 0.0) point}];
  `delay_ms` vs the transition's first moving element (min over components = 0); `duration_ms` (fitted D);
  `curve` `cubic-bezier(x1,y1,x2,y2)`; `alpha` `AlphaFunction(new Vector2(x1f, y1f), new Vector2(x2f, y2f))`;
  `fit` {`rms`, `max` (progress 0..1), `rms_native`, `max_native`, `units` units|rgb, `n` points};
  `refs` {linear, ease, ease-out, ease-in-out: RMS of that curve refitted (D, t0) to the same points};
  `reach_ms` {50, 90, 98: ms from start to that share of the move, from the fitted curve};
  `short`: null, or `"<3 frames, duration <= N ms"` (move too fast to fit: `fit` null). A short component has the same fields as a
  fitted one: `delay_ms` = flip midway between the last old and first new frame vs the first moving component, `duration_ms` = N,
  `curve`/`alpha` = plain strings of the related measured curve, plus `"assumed": true` and `"assumed_like": "<component>"`}].
- Top level: `durations` {Comp: ms}, `values` {CompMs: ms, CompDelayMs: ms} (Theme tags `// spec: <id>.CompMs`, read by `check-theme`),
  optional `curves` {Comp: cubic-bezier}, `static` (things that did not move), `moves` (instance first frames).
- `trace --vshift x,y,w,h[,R]` = vertical position of a patch (like `--shift`, `--ref-last`); `--follow pos.json` (with `--at`/`--row`) moves the probe's y with that trace, y_f = y + pos_f - pos_ref, ref = last frame with `--ref-last`, else first.
- Workflow: `trace a-b ... --json f.json` per instance of the same move (all starting at rest, same frame order for every component),
  then `fit --in f1.json f2.json ... --name N --nodup [--ref frag.json] --json frag.json`; `--ref` = fragment of the component taken as
  the reference for `delay`. Fit: shared D and bezier (x1,x2 in 0..1), one sub-frame start per instance; pooled instances at different
  phases are the dense sampling. `--nodup` drops mid-move frames repeating the previous value (video stalls). Selftest: `fit --selftest`.

## Example `S-PICKER.json`
```json
{"id": "S-PICKER", "frame": 1,
 "boxes": {"PickerHeading": [190, 122, 210, 30]},
 "colours": {"Accent": "#E50914"},
 "values": {"PickerHeadingSize": 24},
 "durations": {"FocusMove": 250},
 "curves": {"FocusMove": "cubic-bezier(0.25,0.1,0.25,1)"}}
```
