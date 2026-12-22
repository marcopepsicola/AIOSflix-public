# X-ROW-FOCUS-MOVE (focus moves one card right in a Home row)
Measured 1.3/T5.c1 from the reference video with `scripts/video_frames.py` (data: `X-ROW-FOCUS-MOVE.json`, units/frames: README).

## What moves
- The focused card frame (outline x 64..972, y 198..711) never moves or resizes: identical on all 16 frames of all 6 moves
  (col 500 top 198 / bottom 711; row 450 outline 972). Only its content changes.
- Old card content (image, title art, meta, synopsis) disappears within one frame (gone by the first moving frame).
- The posters strip slides left by one poster pitch (1320 -> 992 for the patch tracked, ~328 units): StripSlide.
- New card image, title art, meta line and synopsis fade in from black: CardFade, TitleArtFade, MetaFade, SynopsisFade.
- Meta + synopsis text block also slides left ~50 units (starts at x ~122, rests at 72): MetaSlide (measured on the meta line).

## Instances (clean = rest before and after, no cut, no next move inside the window)
First moving frame p: 385, 482, 590, 775, 1259, 1532 (Romantic Favorites x3, Bingeworthy x1, We Think You'll Love These, TV Comedies).
Strip window p-3..p+12; fades/slide p..p+12. Other `scenes` peaks were rejected: f1272-f1358 is a held key (moves overlap, never at
rest), f681/881/968/1085/1155/1455 are row-to-row scrolls, the rest are not horizontal strip moves (screened with `trace --shift`).

## Probes (spec units) and why
- StripSlide `--shift 1320,250,240,400,450`: block match of the second poster's body (first-frame patch) over +-450 units, sub-pixel.
  Edge rule (`--row`) was tried first: poster edges sit in dark image content and the tracker jumped to content edges (1050 / 972).
- CardFade `--at 600,330,40 --from-colour #000000 --pre0`: mean colour of an 81x81 src-px patch inside the card image, progress 0 = black,
  1 = last frame; `--pre0` adds the synthetic point (p-1, 0) (the incoming image is invisible the frame before).
- TitleArtFade `--at <logo centre,rx,ry> ...`: patch on the logo (per instance, listed in the JSON); logo sits on the image, so this is
  logo+image together: the logo's own opacity cannot be separated (its curve fits as the image's within noise).
- MetaFade `--at 300,744,40,3`, SynopsisFade `--at 560,806,80,15`: patches over the text lines (text mean brightness vs last frame).
- MetaSlide `--shift 72,732,459,24,150 --ref-last`: NCC match of the meta line taken from the last frame (brightness-proof), `--v0 122.7`
  (start value seen on the instances whose first frame is still at the start).

## Result (fit = shared D + bezier, 6 instances pooled, `--nodup`)
Delays are fitted start vs the earliest component (all starts lie within ~1 frame of each other; sub-frame delay is not resolvable).
- StripSlide: delay 23 ms, D 279 ms, `cubic-bezier(0.07,0.61,0.00,1.01)`, RMS 0.024 / max 0.19 (7.9 / 63 units), n 92; 50/90/98 % at 18/100/179 ms.
- CardFade: delay 0, D 197 ms, `cubic-bezier(1.00,1.49,0.92,0.71)`, RMS 0.030 / max 0.13, n 81; 71/146/196 ms.
- TitleArtFade: delay 23, D 196 ms, `cubic-bezier(0.00,0.58,0.00,0.26)`, RMS 0.038 / max 0.19, n 81; 43/171/193 ms.
- MetaFade: delay 8, D 307 ms, `cubic-bezier(0.00,0.37,0.59,0.91)`, RMS 0.033 / max 0.13, n 79; 77/231/286 ms.
- SynopsisFade: delay 7, D 311 ms, `cubic-bezier(0.00,0.71,0.95,1.02)`, RMS 0.030 / max 0.14, n 79; 57/221/283 ms.
- MetaSlide: delay 41, D 252 ms, `cubic-bezier(0.00,0.40,0.00,0.88)`, RMS 0.024 / max 0.11 (1.2 / 5.4 units), n 75; 17/139/219 ms.
Reading: every component is fast-start / slow-tail (half done in < 80 ms, 90 % in 100-230 ms, done by ~200-300 ms). The fade curves are
weakly determined: the first real sample is already 0.2-0.5 and the fitted shapes are odd (x1=1 with y1>1 for CardFade is a degenerate
corner), the best reference curve (ease-out/ease) is only 0.003-0.015 RMS worse (CardFade ease-out 0.033 vs 0.030, SynopsisFade ease 0.045 vs 0.030). Use the reach times, not the exact
bezier, when implementing: ~ease-out 200 ms for strip, card image and title art; ~ease-out 300 ms for meta and synopsis, slide ~250 ms.
Current app: HomeRow EaseOut, HomeSlideMs 200 / RowSlideMs 300 (close for the strip; fades are the new part).

## Video timing (resampling evidence)
- Not blended: for each mid-move frame, the best blend of its neighbours leaves a residual of 0.4-0.75 of the neighbour difference
  (a 60->25 fps blend would leave ~0). Exact repeats do exist: frames with diff 0.1-0.2 to their predecessor (rel. residual 0.02-0.06):
  f483, f485 (move 482), f594 (590), f1263 (1259): 4 repeated frames in 6 moves, so the source stutters; `--nodup` drops them
  (|step| < 0.006 progress mid-move). Without it the strip fits D 371 ms, `cubic-bezier(1.00,-0.08,0.00,0.78)`, RMS 0.029: worse.
- Residual max 0.1-0.19 is timing noise: at ~0.4 progress per frame a 0.4-frame jitter is 0.16 progress.
- Example stall: move 482 strip progress 0.19, 0.19, 0.87, 0.87 (two repeats).

## Reproduce
```
PY=python
$PY scripts/video_frames.py trace 1256-1271 --shift 1320,250,240,400,450 --json strip_1259.json
$PY scripts/video_frames.py trace 1259-1271 --at 600,330,40 --from-colour "#000000" --pre0 --json card_1259.json
$PY scripts/video_frames.py fit --in strip_1259.json strip_1532.json ... --name StripSlide --nodup --json frag_strip.json
$PY scripts/video_frames.py fit --in card_*.json --name CardFade --nodup --ref frag_strip.json --json frag_card.json
```
Instance lists per component use the same move order; the transition JSON is the fragments' `components` plus the top-level keys.
