# X-PICKER-TO-HOME (profile picker preview cross-fades into the Home billboard)
Measured 1.3/T5.c3 with `scripts/video_frames.py` (data: `X-PICKER-TO-HOME.json`, units/frames: README). ONE instance (the loop shows it once): fits are diagnostic-grade.

## What moves
- Nothing translates or scales: the Home billboard (rounded frame y ~144..) is already in place on the first changed frame.
- Cross-fade in place: f121 pure picker, f122 first mixed frame, f128 pure Home (f126 repeats f125, source stall). Picker list, Netflix wordmark and "Ginny & Georgia" art fade OUT, S.W.A.T. billboard (image, logo, meta, buttons) fades IN: BillboardImageFade, BillboardLogoFade, PickerFadeOut.
- The top bar (red N at right, tabs) fades in with the cross-fade but faster: TopBarFade.
- Delay: the key press is not visible; delays are vs the first moving component (BillboardLogoFade/BillboardImageFade start within 1 ms, i.e. f121 on the fitted clock).

## Probes (spec units) and why
- `--at 1000,240,8` BillboardImageFade: foliage patch of the new billboard image (dark picker -> green), progress 0 = f120 colour, 1 = last frame. The billboard video plays, so f128+ is not a still: range ends at f132 (colour constant 128-132).
- `--at 370,460,15,5` BillboardLogoFade: S.W.A.T. logo (white text on dark); `--at 292,240,6` PickerFadeOut: purple avatar patch (picker colour -> billboard colour behind it); `--at 1832,72,3` TopBarFade: red N logo (picker has no N there, bg #19191C so no `--from-colour`).
- All on `trace 120-132`; first moving frame 122 for all. `--nodup` (1 repeat dropped for TopBarFade, PickerFadeOut).

## Result (fit = D + bezier, 1 instance, `--nodup`)
- BillboardImageFade: delay 1 ms, D 242 ms, `cubic-bezier(0.64,1.34,1.00,0.45)`, RMS 0.002 / max 0.004, n 13; 50/90/98 % at 73/240/242 ms.
- BillboardLogoFade: delay 0, D 244, `cubic-bezier(0.44,1.22,0.95,0.52)`, RMS 0.018 / max 0.038, n 13; 61/239/244.
- PickerFadeOut: delay 28, D 254, `cubic-bezier(0.00,0.90,0.69,0.64)`, RMS 0.006 / max 0.015, n 12; 32/225/250.
- TopBarFade: delay 34, D 133, `cubic-bezier(0.09,0.54,0.99,0.88)`, RMS 0.008 / max 0.027, n 12; 44/120/132.
Reading: five free curve parameters on 5-6 moving samples: the beziers are overfitted (reference curves refit 0.04-0.07 RMS, ease best); do not copy the exact shapes. All three content fades are fast-start / slow-tail (half done in ~30-70 ms, 90 % by ~230 ms): ease-out.

## Implement this
Cross-fade Picker <-> Home in place, ~250 ms, ease-out (reach 50/90 % at ~60/235 ms); top bar fades in over ~130 ms, starting ~1 frame after the cross-fade. Nothing moves; Home billboard sits at its final place from the first frame. Current app: see `S-PICKER` / `S-HOME-BILLBOARD` boxes for rest layout.

## Reproduce
```
PY=python
$PY scripts/video_frames.py trace 120-132 --at 1000,240,8 --json bb.json
$PY scripts/video_frames.py trace 120-132 --at 1832,72,3 --json tb.json   # also 370,460,15,5 and 292,240,6
$PY scripts/video_frames.py fit --in bb.json --name BillboardImageFade --nodup --json fr_bb.json
$PY scripts/video_frames.py fit --in tb.json --name TopBarFade --nodup --ref fr_bb.json --json fr_tb.json
```
