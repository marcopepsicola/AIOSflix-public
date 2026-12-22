# S-SEARCH (search page: keyboard, genre list, recommendations grid)
Source: 2025 Netflix TV UI.mp4, units 1920x1080 (floor +-3). Spec: `S-SEARCH.json` (group `detail`). Bar = S-TOPBAR (positions below).
Frames: f2793-f2800 black page with the enlarged bar (search pill white); f2805 keyboard only (no list, no grid); f2815 grid fades in (badges not yet drawn on all posters); S1 keyboard focused, bar resting f2820..f2860 (overlays f2830, f2850); S2 focus moved up to the bar, bar enlarged, keyboard unfocused f2865..f2895 (overlays f2870, f2890); f2905-2920 Home pill focused (page about to close), f2925+ Home page (X-SEARCH-TO-HOME). Page layout (below the bar) is identical in S1 and S2.
Method: `probe --row/--col` (cells, posters, pill), `m.py bbox` (text), `mx.py` (colours).

## Bar on this page
- S1 (rest): search icon sits in a grey circle `SearchPillRest` [540,36,63,63] fill #2D2D2D (the current-tab pill role, as TopPillRest, same fill #2C2C2C), icon light (#DADADA). Tabs at the S-TOPBAR rest positions (Home [642,60,66,18], Shows 780, Movies 927, Games 1080, My Netflix 1230); no tab pill (none of them is current).
- S2 (focused): white circle `SearchPillFocus` [461,33,75,75] fill #FFFFFF, dark magnifier (as TopSearchFocus [480,51,36,36]); tabs at S-TOPBAR focused positions (Home [582,63,78,18], Shows 747, Movies 921, Games 1104, My Netflix 1281; measured f2870). Avatar/mark as S-TOPBAR.

## Keyboard (x 68..459, y 161..619)
- Top row: space `SearchKbdSpace` [68,161,193,61] (underscore-like glyph, centre) and delete `SearchKbdDelete` [267,161,193,61] (backspace glyph); fill #1F1F1F, gap 6.
- Letter grid `SearchKbdGrid` [68,228,392,391]: 6 columns x 6 rows (a-f, g-l, m-r, s-x, "y z 1 2 3 4", "5 6 7 8 9 0"); cell 61x61 (x 68 + 66c, y 228 + 66r), pitch 66, fill #1F1F1F (#202020), radius ~6; glyphs lower-case, centred, 'b' ascender 27 -> ~36 px, weight 400, #919191 (max, thin).
- Focused cell (S1 only) `SearchKbdFocusA` [68,227,62,63] on "a": 3-unit (1 source px) white outline #FFFFFF inside the cell edge (probe 69-72 white at x, 228-231 at y), the glyph turns white (#EFEFEF), fill unchanged. No scale. Only the "a" focus is seen; no typed text, no other focus position, no key-press state (partial).
- Keyboard unfocused (S2): same cells, "a" back to #919191-ish.

## Genre / suggestion list
`SearchGenres` [102,672,204,372]: Comedies, Action, Kids & Family, Horror, Documentaries, Anime (6 lines, tops 672 / 741 / 813 / 885 / 954 / 1026, pitch ~71), x 102, cap 21 -> 29 px, weight 400, #A5A5A5 (max, thin), no icons/separators. List runs to the screen bottom (cut at 1080 possible: more items below Anime not seen).

## Recommendations grid
- Title `SearchRecTitle` [567,159,642,30] "Your Search Recommendations": 'Y' cap 30 -> 41 px, weight 500, #FCFCFC.
- Posters 4x2 `SearchPoster1..8`: 297x416 (row 1) / 415 (row 2), x 565 / 872 / 1178 / 1484 (pitch 306, gap ~9..11), y 231 and 655 (pitch 424), aspect ~0.714 (5:7), radius ~12, art with N mark top-left [576,246,27,42] (own mark in AIOSflix) and bottom gradient; row 2 bottom ~1070.
- Badges, centred on the poster, bottom-aligned (bottom 645): red pills `SearchBadge1` [615,598,192,46] "New Season", `SearchBadge2` [900,598,241,46] "Recently Added"; fill #F9070B (flat sample (700,636)), text white bold ~29 px. Poster 4: red "New Episode" `SearchBadge4Episode` [1548,564,170,42] stacked over white "Watch Now" `SearchBadge4Watch` [1548,606,170,39] (black text); their right/left edges by symmetry about the poster centre (partial). Posters 5-8 have no badge.
- Top-10 ribbon `SearchRibbon1` [811,231,51,65] top-right corner of posters 1-4 (red #F9070B-ish with "TOP 10" in white, flush with the poster right edge and top); notched bottom shape not measured.
- No focus state on any poster (keyboard/bar hold the focus); no scroll seen (rows below not shown: partial).

## Substitutions
Own AIOSflix mark on posters and bar; badge texts and genre names are data-driven (backend); "Top 10" ribbon uses our own glyph; Inter for Netflix Sans.

## Uncertain
Keyboard cell width 61 (edges 66-69 / 129 partial, +-3); outline 3 = 1 source px (floor); sizes from cap/ascender heights +-3; ribbon height by one probe; row-2 poster bottom (1068-1071 fade); badge widths text-driven.
