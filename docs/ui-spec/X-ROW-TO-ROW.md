# X-ROW-TO-ROW (focus moves to the next row down, or the previous row up, in a Home/Shows page)
Measured 1.3/T5.c2 from the reference video (data: `X-ROW-TO-ROW.json`, units/frames: README). The key press is not visible: delays are vs the scroll.

## What moves
- The whole page scrolls vertically by one row pitch ~797 units (new row heading 935 -> 138; up: old row heading 138 -> 934). Old row leaves (down) with the page, dim; top bar fixed. RowScroll / RowScrollUp.
- Old focus card content (image, meta, synopsis) disappears at once; the new first card is already in place when the scroll lands, its meta and synopsis fade in after the scroll has mostly finished (~180 ms after the scroll starts): MetaFade, SynopsisFade.

## Instances (clean = rest before and after)
- Down: first moving frame 681, 879, 1166, 1454 (Home), 2327, 2370 (Shows page): 6, all start at 935 and end at 138. Up: 2999 only (Home, TV Comedies -> We Think You'll Love These).
- Not row scrolls: f281 is the billboard collapse (X-BILLBOARD-TO-ROWS), f968, f1085, f1155 are horizontal card moves in the Top 10 row (not row scrolls, contrary to the c1 note), f1272-1358 is a held key, f3019-3030 are rapid overlapping scrolls (never at rest).

## Probes and why
- RowScroll/RowScrollUp: vertical NCC block match of the row heading text (`trace --vshift`; `--col` edge tracking lands on content edges). Heading box x 66, y 138, w 240-520 (width of the heading text), R 1000 units; the patch is taken from the last frame (down) or the first (up). Sub-px, 1-NCC 0-10 %.
- MetaFade `--at 300,744,40,3`, SynopsisFade `--at 560,806,80,15` (same patches as X-ROW-FOCUS-MOVE), `--from-colour #000000 --pre0`, window = first frame whose heading is within 30 units of rest .. +14. Early samples sit on text not yet at its final place (misaligned patch): weak.
- Card image not traced: its patch is only the content arriving with the scroll, not a fade.

## Result (fit = shared D + bezier, `--nodup`)
- RowScroll (6): D 253 ms, `cubic-bezier(0.41,0.95,0.32,0.88)`, RMS 0.030 / max 0.165 (23.9 / 131 units), n 119; 50/90/98 % at 55/136/226 ms. Refs: ease 0.032, ease-out 0.035 (curve weakly determined).
- RowScrollUp (1): D 207, `cubic-bezier(0.50,1.21,0.69,0.74)`, RMS 0.004 (one instance, 17 points: overfitted); 50/90/98 % at 50/154/202 ms: same shape as the down scroll.
- MetaFade (6): delay 186 ms, D 426, `cubic-bezier(0.19,0.79,0.00,0.47)`, RMS 0.040 / max 0.22; 55/344/413 ms. SynopsisFade: delay 178, D 390, `cubic-bezier(0.00,0.88,0.00,0.40)`, RMS 0.024 / max 0.079; 12/324/379. Both fits are poor (23-26 repeated mid-move frames dropped, refs 0.07-0.12 worse): use reach only.
- Scroll samples (units from the start, f+0..): 935, 689, 505, 321, 216, 177, 149, 141, 138 (Shows page instances, no stalls): first frame is already 26 % done.

## Implement
Row scroll ~ease-out 250 ms for ~797 units (90 % by ~140 ms, rest by ~230 ms); up the same (~200 ms). New card meta + synopsis fade in starting ~180 ms after the scroll starts, ~90 % at +330 ms. Current app RowSlideMs 300 is close.

## Video timing
Instance 681 stalls (f683-685 identical): `--nodup` dropped 3 frames over the 6 instances.

## Reproduce
```
PY=python
$PY scripts/video_frames.py trace 678-694 --vshift 66,138,370,50,1000 --ref-last --json t681.json
$PY scripts/video_frames.py trace 687-701 --at 300,744,40,3 --from-colour "#000000" --pre0 --json meta_681.json
$PY scripts/video_frames.py fit --in t681.json t879.json ... --name RowScroll --nodup --json frag_scroll.json
```
`--vshift` = `video_frames.shift_trace` on transposed native frames (vertical NCC); RowScrollUp has no `--ref-last` (patch from the first frame). Re-run with the repo command (T5.c5) reproduces all 7 stored traces exactly.
