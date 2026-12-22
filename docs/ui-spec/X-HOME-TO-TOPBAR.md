# X-HOME-TO-TOPBAR (focus enters the top bar, bar enlarges; focus leaves it, bar shrinks)
Measured 1.3/T5.c2 (data: `X-HOME-TO-TOPBAR.json`, README for units/frames). The key press is not visible: delay is vs the first moving component.

## What moves
- IN: the tabs spread (My Netflix text 1230 -> 1281, tab gap 72 -> 84), the search icon moves left (icon left edge 558 -> 480), the focused pill jumps to white fill and grows (Home pill left 609 -> 543, right 745 -> ~702; 36..99 -> 33..108 high, S-TOPBAR has the end states). OUT is the reverse.
- Page below does not move or dim on Home (f1960 vs f1975 identical).

## Instances (rest before and after, bar the only motion)
- IN first moving frame: 1967 (Home pill), 2437 (Shows pill), 2858 (search icon pill), 3034 (Home pill, loop tail). OUT: 2115 (Shows), 2798 (search), 2962 (Home). Found by scanning the "My Netflix" left edge over all frames (410 <-> 427 src px).
- Instances where the pill moves between tabs (f1994, f2460, f2519, f2582) are X-TAB-SWITCH, not this.

## Probes and why
- TabsSpread `--row 70 --from 1210 --to 1320 --pick first`: first edge of the "My Netflix" glyphs (clean text edge, 3-unit steps on a 51-unit move).
- SearchIcon `--row 66 --from 440 --to 600 --pick first`: icon left ring edge; not used on the search-pill instances (the icon is the pill there, its geometry differs: 459 vs 480). NCC on the icon (`--shift`) was tried: match error 23-48 % (icon grows 27 -> 36), dropped.
- PillLeft `--row 69 --from 520 --to 640 --track --start 609`: pill edge on the text row; only f1967 gives a clean track (f2962 and f3034 jump on the glyphs inside the pill): 1 instance, 13 points, the fit is overfitted (RMS 0.002).
- PillFill `--at 640,50,1`: grey #2C2C2C <-> white at a patch inside the pill at both states.

## Result (fit = shared D + bezier, `--nodup`)
IN (delays shifted so the earliest = 0):
- TabsSpreadIn (4): delay 22 ms, D 217, `cubic-bezier(0.68,1.29,1.00,0.80)`, RMS 0.025 / max 0.099 (1.3 / 5.0 units), n 51; 50/90/98 % at 67/160/216 ms. Refs ease 0.026 (as good).
- SearchIconIn (3): delay 17, D 193, `cubic-bezier(0.86,1.06,0.00,0.37)`, RMS 0.027 / max 0.10; 72/164/187.
- PillLeftIn (1): delay 0, D 281, `cubic-bezier(0.42,0.30,0.15,0.81)`, RMS 0.002; 90/198/261 (single instance: sub-frame delay and curve not reliable).
- PillFillIn: `short`, <3 frames, <= 40 ms (grey -> white within one frame, f1967 vs f1966; same at f3034). Assumed like PillLeftIn: delay 19 ms (flip midway between the two frames vs the pill start), bound 40.
OUT:
- TabsSpreadOut (3): D 144, `cubic-bezier(0.00,0.54,0.00,0.46)`, RMS 0.037 / max 0.12 (1.9 / 6.0 units), n 39; 18/117/139.
- SearchIconOut (2): delay 2, D 276, `cubic-bezier(0.00,0.06,0.39,0.98)`, RMS 0.019 / max 0.057, n 24; 72/185/239 (2 repeated frames dropped).
- PillFillOut: `short`, <= 40 ms; assumed like TabsSpreadOut, delay 2.
Reading: enlarging takes ~7 frames (f1967 first move, final at f1973); shrinking is ~5 frames for the tabs but the icon takes ~8: not one common curve. Fits are weakly determined (refs ease/ease-out within 0.002-0.012 RMS): use the reach times.

## Implement
Enlarge: fill white at once; spread tabs, move icon and pill ~ease 200-220 ms (90 % by ~160 ms, 98 % by ~215 ms). Shrink: tabs ease-out ~145 ms (90 % by ~115 ms), icon ~ease 275 ms (90 % by ~185 ms), fill back to grey at once.

## Reproduce
```
PY=python
$PY scripts/video_frames.py trace 1964-1976 --row 70 --from 1210 --to 1320 --pick first --json spread_1967.json
$PY scripts/video_frames.py trace 1964-1976 --row 66 --from 440 --to 600 --pick first --json icon_1967.json
$PY scripts/video_frames.py fit --in spread_1967.json spread_2437.json spread_2858.json spread_3034.json --name TabsSpreadIn --nodup --json frag.json
```
