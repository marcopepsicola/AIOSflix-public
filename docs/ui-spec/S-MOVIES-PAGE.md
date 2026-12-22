# S-MOVIES-PAGE (Movies tab: skeleton, billboard, row peek)
Source: 2025 Netflix TV UI.mp4, units 1920x1080 (floor +-3). Spec: `S-MOVIES-PAGE.json` (group `detail`). Bar = S-TOPBAR, billboard frame = S-HOME-BILLBOARD, skeleton = S-SHOWS-PAGE; only differences measured here.
Frames: skeleton f2610..f2650 (overlays f2630, f2650; billboard fades in f2651-2660); billboard A f2660..f2786 (overlays f2700, f2750; bar enlarged, Movies pill white); search focus starts ~f2771 (pill moves to the search icon while the billboard stays); billboard B glimpsed f2787-f2792 while fading out; f2793+ black then search (S-SEARCH).
Method: `probe` edges, `m.py bbox`, state scan at (250,835).

## Skeleton (f2630, f2650)
Same 6 ghost cards as S-SHOWS-PAGE (x 69 / 398 / 727 / 1055 / 1383 / 1712, top 1001, fill ~#151515, `MoviesSkelCard1..6`), Movies pill white `MoviesTabPillFocus` [881,33,176,75] (left edge 879-882 measured, width from text 96 + 2x40). Nothing else on screen.

## Billboard A (f2700, f2750; no buttons, no synopsis)
- Frame `MoviesFrame` [67,141,1793,771] (right edge 1857-1860, bottom 909-912, radius 32). Ambient: art colours (cyan/blue sky), data-driven.
- Logo `MoviesLogo` [102,579,408,210] "Happy Gilmore" serif (two lines, bottom 789); meta `MoviesMeta` [102,828,435,24] "Comedy . 1996 . 1h 31m . 13+ . [CC]" white 24 px (max #F2FFFF; weight 700 as home); no "SERIES" tag (movie).
- Badge `MoviesBadge` [1608,819,217,57]: dark translucent backing (edge 1608 measured at y 850, top 819 / bottom 876), top-10 icon (pink #FA3A80 sample, x 1626..1650) + "#6 in Movies" text to x 1803, 22 px bold white.
- Row peek: title `MoviesRowTitle` [69,945,480,33] thumbs-up icon (x 69..105) + "We Think You'll Love These" dim, same type as S-HOME-ROW-LOVE; first card `MoviesPeekCard1` [69,1001,310,79], next at 396 (pitch as home).
- The quiet state lasts f2660-2770 (4.4 s); layout identical on f2700 and f2750 (pill, frame, logo, meta, badge boxes sit on both).

## Billboard B (partial)
At f2787-f2792, as the search focus takes over, the billboard shows (dimming to black by f2793): logo moved up, meta + 3-line synopsis "Happy changes his skates for golf clubs to save his grandmother's house. But does he have what it takes to make it on the professional tour?", Play and More Info pills (y 792..876 as home; Play left corner +4 units from the home position at f2787), badge unchanged. At f2789 the whole content is already sliding right (frame left edge 96, logo [126,342,408,210], meta [126,591], synopsis [126,648,690,105]; f2790 left edge 104). Positions are mid-motion, so no boxes are drawn; layout is assumed equal to S-SHOWS-PAGE state B (not proven). Missing: a still B frame for Movies, button focus state, row below the peek.

## Substitutions
Own bar mark/avatar; title text art and badge data-driven; badge icon own glyph; Inter for Netflix Sans.

## Uncertain
Badge backing right edge by symmetry (1825); logo bbox from threshold 215 (+-3, glow excluded); skeleton edges +-3.
