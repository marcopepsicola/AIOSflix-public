# X-BILLBOARD-TO-ROWS (billboard scrolls up out of view, rows come up, first row card appears)
Measured 1.3/T5.c3 with `scripts/video_frames.py` + a vertical-NCC helper (data: `X-BILLBOARD-TO-ROWS.json`, units/frames: README). 2 instances pooled: Home f281 and Shows page f2150.

## What moves
- The whole page scrolls up 799 units in ~6 frames (row title "Romantic Favorites" y 943 -> 144); the billboard scrolls with it (same offset every frame, +-1 unit) and leaves the screen by f284. PageScroll.
- The billboard image goes dark in ONE frame (f280 lum 102 -> f281 ~8, page bg ~6): BillboardImageOff (short <= 40 ms). Only its pills/text ghost (More Info pill, "We think you'll love this") fade out over 6-8 frames while scrolling away: BillboardFade (progress = fade-out).
- The first row's focused card (Ginny & Georgia) arrives dim and fades in from black (image CardFade ~190 ms), its meta line and synopsis fade in much more slowly (CardMetaFade ~710 ms, CardSynopsisFade ~580 ms, video stalls make the steps visible: f287-290 identical, f294-296, f300-302). Card outline appears on ~f283.
- Card right edge: ~930 on f281 (read by eye, no edge found), then 948/960/966 on f282-284 (card widens ~35 units): too noisy to fit (+-12 units, edge detection fails while the card is dim); not a component.
- Same-in-both: Shows instance starts on f2150 with identical start/end positions (943 -> 144) but a slower, stuttering path (597, 378, 327, 250, 222, 171, 150, 145, 144) = 9 frames vs 7: that is the dense sampling at another phase, the fit pools them.
- The Home move begins at f281 with the first moving sample already 54 % done (512 of 943 -> 144): start is between f280 and f281; fit t0 = 280.0.

## Probes (spec units) and why
- PageScroll: vertical NCC of the row title text ("Romantic Favorites" / "Because you watched..." first 312 units, `x 66,y 144,w 312,h 42`, template from the last frame, search +-1000): edge rules are unusable (card top edge jumps between content edges). Sub-pixel parabola. Same method as `--shift` but vertical (`video_frames.py trace --vshift ... --ref-last`).
- CardFade `--at 600,330,40`, CardMetaFade `--at 300,744,40,3`, CardSynopsisFade `--at 560,806,80,15`: the c1 patches, but with y following the scroll (`--follow rowsL.json --ref-last`: y_f = y + pos_f - pos_last); progress from #000000, `--pre0`. The card is not at rest before f281, so the first real sample (0.53 for the card image) is already mid-fade.
- BillboardFade: luminance of a patch on the More Info pill (440,834,12) following the scroll, `--at 440,834,12 --follow rowsL.json` (ref = first frame; progress onto last-minus-first colour; the stored trace used luminance, equal within 0.002); the pill reaches the top bar at ~f286 (L_end there).
- BillboardImageOff: image patch (1500,780,8) following the scroll; not fitted. The stored trace (0, 0, 0.91, 0.91) is a hand-computed luminance ratio vs f280; `trace 279-282 --at 1500,780,8 --follow rowsL.json` gives 0, -0.005, 1.006, 1.0 (difference 0.096 on f281, 0.09 on f282; both read: gone in one frame). Kept the stored trace.
- Frames: scroll m-3..m+12; card fade m-1(pre0)..m+14; meta/synopsis m-1..m+29; all rest at both ends.

## Result (fit = shared D + bezier, 2 instances pooled, `--nodup`)
Delays vs PageScroll (fitted starts).
- PageScroll: delay 0, D 255 ms, `cubic-bezier(0.06,0.88,0.61,0.94)`, RMS 0.021 / max 0.065 (17 / 52 units), n 32; 50/90/98 % at 30/142/222 ms. refs: ease 0.040, ease-out 0.046.
- CardFade: delay 5, D 184, `cubic-bezier(0.00,0.63,0.00,0.46)`, RMS 0.030 / max 0.112, n 32; 17/150/178.
- CardMetaFade: delay 6, D 712, `cubic-bezier(0.46,0.78,0.23,0.58)`, RMS 0.031 / max 0.122, n 53 (9 repeats dropped); 203/579/687.
- CardSynopsisFade: delay 45, D 578, `cubic-bezier(0.00,0.31,0.00,0.43)`, RMS 0.030 / max 0.088, n 50 (12 dropped); 131/480/561.
- BillboardFade: delay 10, D 261, `cubic-bezier(0.00,0.42,0.00,0.06)`, RMS 0.041 / max 0.093, n 22; 108/235/257 (about linear: linear refit 0.050).
- BillboardImageOff: short, <= 40 ms.
Reading: PageScroll is ease-out (half in 30 ms, 90 % in 142 ms, rest by ~250 ms); max residual 52 units is timing jitter of the Shows instance (stalls). Fades start with a first sample already 0.2-0.5 done, so their beziers are weak: use the reach times.

## Implement this
Rows scroll up ~800 units, ease-out ~250 ms (50 % at 30 ms, 90 % at ~140 ms); billboard moves with them, pills fade linearly ~260 ms, image dims in <= 1 frame. First card image fades in ~190 ms ease-out, card meta ~700 ms and synopsis ~600 ms (much slower than the focus-move text, ~300 ms: this is a fresh row, not a card change). Start all together; synopsis ~45 ms later.

## Reproduce
```
PY=python
# scroll position -> pos json, then per instance m in 281 2150 (the fade traces: probes in the json):
$PY scripts/video_frames.py trace $((m-2))-$((m+29)) --vshift 66,144,312,42,1000 --ref-last --json rowsL.json
$PY scripts/video_frames.py fit --in scroll_281.json scroll_2150.json --name PageScroll --nodup --json fr_scroll.json
$PY scripts/video_frames.py fit --in card_281.json card_2150.json --name CardFade --nodup --ref fr_scroll.json --json fr_card.json
```
Fade traces = colour-progress patches at (600,330,40), (300,744,40,3), (560,806,80,15) with y shifted by the scroll offset, from #000000, frames m..m+14 / m..m+29, `--pre0`.
