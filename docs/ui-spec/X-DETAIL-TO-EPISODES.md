# X-DETAIL-TO-EPISODES (focus "Episodes & More" + OK -> Episodes page; and the back move to Home)
Measured 1.3/T5.c3 with `scripts/video_frames.py` (data: `X-DETAIL-TO-EPISODES.json`, units/frames: README). One instance of each direction: fits are diagnostic-grade.

## What moves (forward, f1747-f1774)
There is NO slide: the page changes in steps (the reference app is loading data: the selector shows "Shafted / undefined" on f1763-1764, "Trailers & More" from f1765).
- f1747 -> f1748: detail UI (logo, text, buttons) vanishes in one frame, bright backdrop stays 2 frames: DetailContentOff. f1750: black (BackdropOff). Black f1750-1756.
- f1757: small logo + meta (2025, 6 Episodes, 16+) appear on black: LogoAppear (logo is smaller than on the detail: ~390 vs ~570 units wide).
- f1763: left selector column (Shafted / Trailers) and right panel (banner photo + first episode thumbnail) appear in one frame: PanelAppear. The right panel never moves horizontally (thumb left edge identical f1763-1766).
- f1763-f1780: the banner photo behind the episode list darkens over ~17 frames (#91CAD7 -> #121919): BannerDim (fit).
- f1772: episode list rows 2.. appear (ListRowsAppear); f1774: the episode-1 text block steps up 21 units (210 -> 189), "(40m)" line and Episode labels appear: TextReflow (a one-frame step).

## What moves (back, f1904-f1924, Episodes focused on the detail page -> Home)
- f1904 -> f1905: large red N splash and detail logo vanish: BackSplashOff.
- f1904-f1916: remaining detail content (focused button, text) fades to black over 12 frames: BackDetailFadeOut. A dim Home ghost rises under it (patch 0x0D -> 0x18, f1909-1920).
- f1921 -> f1922: Home snaps from dim to full brightness in ONE frame: BackHomeSnap. f1923 -> f1924: top bar tabs appear in one frame: BackTopBarAppear.

## Probes (spec units) and why
- BannerDim `--at 1800,60,40,8` frames 1763-1783 (banner photo top-right, free of text; two other patches show the same shape, step at f1772 is video stutter: f1770 = f1771 repeated). Progress = bright -> dark.
- BackDetailFadeOut `--at 400,680,25,2` frames 1904-1921 (white "Episodes & More" button interior #DEDEDE -> #0C0C07).
- Shorts: logo `--at 400,152,30,6`; panel `--at 300,378,20,3`; rows `--at 700,800,60,20`; backdrop `--at 1560,300,60,40`; splash `--at 950,540,20,40`; home `--at 500,450,40`; bar `--at 1160,70,20,4`; TextReflow = vertical NCC of the episode-1 text block (1260,190,420,100) over f1771-1777 (`trace 1771-1777 --vshift 1260,190,420,100,100 --ref-last`).
- The Home-ghost rise under BackDetailFadeOut is not fitted (non-monotonic patch: dip then rise).

## Result (fit = D + bezier, 1 instance each, `--nodup`)
Forward delays vs DetailContentOff (f1747.5 clock), back delays vs BackSplashOff; shorts: midpoint of the one-frame step, +-20 ms.
- BannerDim: delay 686 ms, D 551, `cubic-bezier(0.71,0.44,0.31,0.63)`, RMS 0.006 / max 0.016, n 20 (1 repeat dropped); 50/90/98 % at 273/462/534 ms. ease-in-out refit 0.012, linear 0.028: S-shaped.
- BackDetailFadeOut: delay 8, D 476, `cubic-bezier(0.27,0.50,0.00,0.66)`, RMS 0.014 / max 0.032, n 17 (1 dropped); 92/350/448. ease refit 0.037.
- Shorts (all <= 40 ms): DetailContentOff 0, BackdropOff 80, LogoAppear 360, PanelAppear 600, ListRowsAppear 960, TextReflow 1040 (forward); BackHomeSnap 680, BackTopBarAppear 760 (back, vs BackSplashOff).
Forward timeline: UI off at 0, black at +80 ms, logo at +360, panel at +600, banner dims +686..+1240, list rows +960, text reflow +1040.

## Implement this
Forward: no slide. Steps at +0 (UI off), +360 ms (logo), +600 ms (columns + panel), +960 (rows), +1040 (21-unit text step); banner dims ~550 ms ease-in-out. If the app has the data already, show everything at once and keep only the dim. Back: detail content fades to black ~480 ms (ease-out-ish), Home appears at full brightness in one frame ~680 ms after the splash, top bar ~80 ms later.

## Reproduce
```
PY=python
$PY scripts/video_frames.py trace 1763-1783 --at 1800,60,40,8 --json banner.json
$PY scripts/video_frames.py fit --in banner.json --name BannerDim --nodup --json fr_banner.json
$PY scripts/video_frames.py trace 1904-1921 --at 400,680,25,2 --json bfade.json
$PY scripts/video_frames.py fit --in bfade.json --name BackDetailFadeOut --nodup --json fr_bfade.json
```
