# S-HOME-GAMES-ROW: peek row "Games" with BETA tag, spec units 1920x1080
Data: `S-HOME-GAMES-ROW.json` (group `home-rows`). Frames: f1600, f1606 (TV Comedies row focused, Games row peeking), f1620 (card pressed: border gone). The row is only ever seen as the dimmed peek row under "TV Comedies" (cap top 948, posters from 998); no frame has it focused. Method as S-HOME-ROW.md.

## Elements
- Title "Games": ink [72,948,105,24], size 32 (cap 23.5: col 78 f1600 948..972), weight 700, colour `#808080` (the dimmed peek colour; peak sampled #707070 on thin glyphs).
- BETA tag: outlined rounded rect, no fill (inside = page bg #060606), `BetaTag` [194,938,86,40]; gap title end (177) -> tag 17; text pad L 19 / R 17. Border 3 wide (1 src px), radius ~6 (+-3). Border colour shown (peek-dimmed) `#2D141A` (peaks #2B0E1C / #311018 at 230,939 / 270,975); the row is dimmed ~50 % (title #808080), so the full-brightness border is ~`#5A2834` (dark magenta/purple, hue from the shown value; low confidence).
- BETA text: `BetaText` ink [213,951,49,15]; cap 13.5 (col 230: 952.5..966) => size 18; weight 700 (stem ink 0.25 em at that blur, bold; `B` row 957); colour shown `#4F5151`, ~`#9E9E9E` at full brightness; letter-spaced (~2 units).
- Peek posters (shared with S-HOME-ROW): [67,998,312,82], [396,998,311,82], pitch 329; the first Games posters are game art (first one bluish, others dark with a red N chip in the corner - not copied).
- f1620: focus border removed from the focused card (f1620 row 450: no border pixels at x 63-72); BETA/Games unchanged.

## Substitutions
Own AIOSflix tag drawn by us (rounded outline + text "BETA"), no Netflix art; Inter (OFL) for the fonts (R1.3-003); no red N chips on posters (own AIOSflix mark if a chip is wanted).

## Uncertain
Border colour at full brightness (derived from the dimmed pixels, +-0x20) and the dim factor (0.44-0.5); tag radius +-3; BETA weight +-1 step; the exact vertical offset +-3.
