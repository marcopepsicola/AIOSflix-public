# X-SEARCH-OPEN-CLOSE (search page opens from the bar; Home returns)
Measured 1.3/T5.c2 (data: `X-SEARCH-OPEN-CLOSE.json`, README for units/frames). One open and one close exist in the video: every component is a single instance (fits overfitted: use the reach times).

## What moves
- OPEN (f2787 first moving): the Movies page (billboard) fades to black: OpenPageFadeOut. ~400 ms after it starts the on-screen keyboard fades in at the left: OpenKeyboardFadeIn. The recommendations heading/grid appear in one step (f2812 skeleton tiles + heading, f2813 posters): OpenResultsFill `short`.
- The pill slid from Movies to the search icon before (f2757-2770, search pill white), the billboard expands for one frame at f2787: not measured (pill tracking collides with the search icon: row 54 hits the ring).
- CLOSE (cut at f2923): the search page is cut to Home, the card image, meta and synopsis fade in from black: CloseCardFade, CloseMetaFade, CloseSynopsisFade (same fade-in as after a row move). Bar pill goes search -> Home at f2900-2909 (14 frames earlier), bar shrinks at f2962 (X-HOME-TO-TOPBAR OUT).

## Probes and why
- OpenPageFadeOut `--at 960,450,30` f2783-2800 (billboard image patch, first -> last = black); OpenKeyboardFadeIn `--at 270,400,25,20` f2795-2810; OpenResultsFill `--at 1100,480,30` f2809-2818.
- Close: `--at 600,330,40` / `300,744,40,3` / `560,806,80,15` `--from-colour #000000 --pre0` f2923-2937 (same patches as X-ROW-FOCUS-MOVE).

## Result (`--nodup`)
- OpenPageFadeOut: delay 0, D 226 ms, `cubic-bezier(0.00,0.32,0.62,0.82)`, RMS 0.008 / max 0.022, n 18; 50/90/98 % at 68/186/217.
- OpenKeyboardFadeIn: delay 404 ms (fitted start vs the page fade), D 286, `cubic-bezier(0.10,0.68,0.17,1.07)`, RMS 0.004; 27/103/160.
- OpenResultsFill: `short`, <3 frames, <= 40 ms; delay 1024 vs the page fade start (flip taken midway between f2812 and f2813), assumed like OpenKeyboardFadeIn.
- CloseCardFade: delay 32 (earliest = 0 shifted), D 349, `cubic-bezier(0.01,0.27,0.22,1.00)`, RMS 0.006 / max 0.014; 53/194/277. CloseMetaFade: delay 20, D 394, `cubic-bezier(0.24,1.00,0.46,0.94)`, RMS 0.006; 59/183/320. CloseSynopsisFade: delay 0, D 205, `cubic-bezier(0.59,0.97,0.69,0.84)`, RMS 0.007; 68/158/198.
Reading: all are ease-out style; single instances with 16 points and 6 free parameters, refs (ease/ease-out) are 0.012-0.03 worse only, so the exact beziers mean little.

## Implement
Open: fade the old page out ~ease-out 230 ms (90 % at ~190 ms), fade the keyboard in ~290 ms starting 400 ms after the page fade starts (90 % at ~100 ms), show results in one step. Close: cut to Home, fade card image/meta/synopsis in ~ease-out 350 ms (90 % by ~190 ms; meta tail to 320 ms).

## Reproduce
```
PY=python
$PY scripts/video_frames.py trace 2783-2800 --at 960,450,30 --json so_page.json
$PY scripts/video_frames.py fit --in so_page.json --name PageFadeOut --nodup --json frag.json
$PY scripts/video_frames.py trace 2923-2937 --at 300,744,40,3 --from-colour "#000000" --pre0 --json sc_meta.json
```
