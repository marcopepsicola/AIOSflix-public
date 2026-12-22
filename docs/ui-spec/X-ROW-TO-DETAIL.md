# X-ROW-TO-DETAIL (OK on the focused card -> full-screen detail)
Measured 1.3/T5.c3 with `scripts/video_frames.py` (data: `X-ROW-TO-DETAIL.json`, units/frames: README). ONE instance (cut f1631, TV Comedies / "Shafted"): fits are diagnostic-grade.

## What moves
- No zoom, no slide of the card into the backdrop. f1630 is still Home, f1631 is a pure black frame (#060606): HomeOff (short, <= 40 ms). The key press is not visible; the black frame is the first change.
- The backdrop (a playing video, different shot than the card art) fades in from black over ~16 frames: BackdropFade (f1631 #060606 -> f1646 #584C3C at patch (1400,540)). A hard cut of the video shot at f1655 changes the picture, so the fit stops at f1646.
- UI content pops in on one frame (f1646 -> f1647): logo, meta, synopsis, cast, icon row, Play/Episodes buttons: LogoAppear (short, <= 40 ms). The focused "Play Episode 1" button then fills from translucent to white over f1647-f1655 (#ABACAA -> #E9EAEA): PlayButtonFade.
- The small icons beside "Episodes & More" and "More Like This" pop on f1654: ListIconsAppear (short, <= 40 ms).
- Layout is final from the first frame of the content (Play button y 612, logo y 148 units); nothing moves.

## Probes (spec units) and why
- BackdropFade `--at 1400,540,150,100 --from-colour "#060606"`, frames 1631-1646: large image patch (averages the video motion), progress 0 = the black frame. The backdrop is video: brightness wiggles +-5 % by content (patch at (700,900) peaks f1647 then falls), so the reach times are +-1 frame.
- PlayButtonFade `--at 400,612,40,3`, frames 1645-1657: interior of the white button (bg-proof: white on white), progress 0 = f1645 (bg), 1 = f1657 (#E9EAEA).
- Shorts: `--at 400,152,20,8` (logo), `--at 120,680,6,3` (list icon), `--at 600,330,40` (Home card, f1629-1633).

## Result (fit = D + bezier, 1 instance, `--nodup`)
Delays vs HomeOff (first change; sub-frame start of a short = midpoint of the one-frame step, +-20 ms).
- BackdropFade: delay 15 ms, D 647 ms, `cubic-bezier(0.54,0.11,0.46,1.01)`, RMS 0.015 / max 0.035, n 16; 50/90/98 % at 310/473/562 ms. ease-in-out refit RMS 0.018 (fits as well as the free bezier; slow start 6 levels in the first 3 frames, then fast): it is an ease-in-out.
- PlayButtonFade: delay 620, D 280, `cubic-bezier(0.00,0.85,0.00,0.68)`, RMS 0.007 / max 0.020, n 12 (1 repeat dropped); 6/191/263. Two-phase look: ~0.16 -> 0.72 in two frames then slow tail; weakly determined.
- HomeOff: 0 (short <= 40 ms). LogoAppear: 640, short <= 40 ms. ListIconsAppear: 920, short <= 40 ms.
Timeline from the black frame (f1631 = 0 ms): backdrop fade 0-650 ms, content pops +640 ms (f1647), Play highlight fills +640..+920 ms, list icons +920 ms.

## Implement this
Home hides instantly (1 frame black); backdrop fades from black ~650 ms ease-in-out (50 % at ~310 ms, 90 % at ~470 ms); ~640 ms after the cut the detail UI appears all at once (no fade); the focused Play button goes from ~70 % to white over ~280 ms (ease-out); the two list icons appear ~280 ms after the content. Back-navigation is in `X-DETAIL-TO-EPISODES` (Back* components).

## Reproduce
```
PY=python
$PY scripts/video_frames.py trace 1631-1646 --at 1400,540,150,100 --from-colour "#060606" --json bd.json
$PY scripts/video_frames.py trace 1645-1657 --at 400,612,40,3 --json play.json
$PY scripts/video_frames.py fit --in bd.json --name BackdropFade --nodup --json fr_bd.json
$PY scripts/video_frames.py fit --in play.json --name PlayButtonFade --nodup --ref fr_bd.json --json fr_play.json
```
