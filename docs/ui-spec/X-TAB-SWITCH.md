# X-TAB-SWITCH (bar focus moves to another tab: pill slide, then page swap, skeleton, billboard fill-in)
Measured 1.3/T5.c2 (data: `X-TAB-SWITCH.json`, README for units/frames). The key presses are not visible. The pill-slide instances pool all clean tab changes; the page part exists for the two changes that show a skeleton (Shows, Movies).

## What moves
- Pill: the white focus pill slides horizontally to the next tab (left edge 543 -> 708 Home -> Shows; 882 Shows -> Movies), tab labels stay. PillSlide.
- ~700 ms after the pill starts (f1994 -> f2012, f2582 -> f2599) the old page is cut to a skeleton in one step: page black, grey bars at the bottom, bar kept. PageOut, SkeletonIn.
- Skeleton is held 52 / 57 frames (2080 / 2280 ms: data wait, not an animation), then three steps: backdrop gradient + badge text (f2064 / f2656), image + title (f2066 / f2658: 80 ms later), poster rows (f2071 / f2663: 200 ms after the image). BackdropFill, ImageFill, RowsFill.

## Instances
Pill: first moving frame 1994 (Home>Shows), 2460 (Shows>Home), 2519 (Home>Shows), 2582 (Shows>Movies); 4 clean. Page: swap f2012, f2599. Not tab swaps: f2327 / f2370 are row scrolls on the Shows page (X-ROW-TO-ROW); f2485 / f2541 are Home rows content re-focus cuts (pill already at rest).
Video timing: in f2010-2074 and f2597-2670 every frame comes twice (f2010=f2011, f2062=f2063, f2064=f2065...): 12.5 fps steps, so every `short` bound here is 80 ms, not 40.

## Probes and why
- PillSlide `--row 54 --from 520 --to 1000 --pick first`: first edge of the pill on a row above the label text (row 69 hits the glyphs inside the pill).
- PageOut `--at 600,330,40`, SkeletonIn `--at 270,1040,15,3`: patch colour, old page -> skeleton (first -> last frame).
- BackdropFill / ImageFill `--at 960,450,30` in windows f2062-2065 / f2064-2068 (and +592 for Movies): the gradient and the image are separated in time only; RowsFill `--at 700,1050,12,6`.

## Result (fit = shared D + bezier, `--nodup`)
- PillSlide (4): delay 0, D 397 ms, `cubic-bezier(0.26,0.42,0.38,0.90)`, RMS 0.011 / max 0.037 (1.8 / 6.1 units), n 70; 50/90/98 % at 111/273/358 ms. Refs ease 0.014, ease-out 0.020, linear 0.038. Well determined: ease-like.
- PageOut, SkeletonIn, BackdropFill, ImageFill, RowsFill: `short`, <3 frames, <= 80 ms (one step each); assumed like PillSlide. Delay vs the pill start (mean of the two instances, flip midway between frames): 715 (729 / 700), 715, 2895 (2809 / 2980), 2975, 3175; the backdrop wait differs per instance (skeleton hold 2080 / 2280 ms), so its delays vary by 171 ms.
Top-level `values`: PageSwapAfterPillStartMs 700, BackdropToImageMs 80, ImageToRowsMs 200, SkeletonHoldMs ~2180 (2080 / 2280).

## Implement
Pill: ease (`cubic-bezier(0.25,0.1,0.25,1)`-like) 400 ms, 90 % by 270 ms. Page: instant cut to skeleton ~700 ms after the pill starts, then content as it arrives (backdrop, image 80 ms later, rows 200 ms later); no cross-fade measured (all steps are 1 video step).

## Reproduce
```
PY=python
$PY scripts/video_frames.py trace 1991-2008 --row 54 --from 520 --to 1000 --pick first --json ps_1991.json
$PY scripts/video_frames.py fit --in ps_1991.json ps_2457.json ps_2516.json ps_2579.json --name PillSlide --nodup --json frag.json
$PY scripts/video_frames.py trace 2062-2065 --at 960,450,30 --json bd_2064.json
```
