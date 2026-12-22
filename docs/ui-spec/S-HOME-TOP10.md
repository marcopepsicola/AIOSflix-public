# S-HOME-TOP10: "Top 10 TV Shows in France Today" row, spec units 1920x1080
Data: `S-HOME-TOP10.json` (group `home-rows`). Still frames: f900+f2400 (rank 1 focused, Ginny & Georgia; f2400 is the Shows page, same row), f1000+f1050 (rank 2 focused, Cocaine Air), f1100+f1140 (rank 3 focused, La Brea; f1140 caught mid image swap); read also f420. Method as S-HOME-ROW.md (probe --row/--col edges, bbox of outline pixels > luma 30, --at flats).
Ranks 4-10: the video never focuses past rank 3 and never shows numeral 10 (rank 5 is the last seen, partly), so 10 is NOT measured; numerals 1-5 only. Two-digit width for 10 must be decided from the font (see Substitutions).

## Row
- Row title same style as S-HOME-ROW (size 32 bold white), ink [72,153,519,30] (descenders y..183).
- Slot pitch 460 per rank: poster 311 + numeral zone 149. Focused card replaces its poster: after the focused card (right edge 1098) there is a 30 gap, then the next numeral, then its poster.
- Focused card: rank 1 `CardR1` [192,198,907,512]; ranks 2-3 `CardRn` [194,198,908,512] (the row shifts +2..+3 per step, +-3). Same border/radius as S-HOME-ROW. Card shift vs the normal row = 128 (192-64), i.e. the row's left numeral zone (visible numeral width 78-114 + gap).
- Meta/synopsis/pills inside the card follow S-HOME-ROW at card x + ~7: meta [198,732,462,24] (rank 1), synopsis [198,774,984,105].
- Posters: rank 2 poster `PosterR2` [1244,200,311,505] (f900); rank 3 `PosterR3` [1704,200,..] cuts at screen edge; after the focus moves one step `PosterNext` [1248,200,311,505], `PosterNext2` [1708,..]. Poster box 311x505, pitch 460, radius 10, top 200.

## Numerals
- Style: outlined digits, no fill (fill = page bg `#060606`, probe --at 160,330 f900 inside the "1" stem), outline only. Outline width ~4 (+-1.5: the stroke ink integral = 150 luma-units x src px per cross-section, 1 src px peak #7D at x=141 f900 row 330, so width x contrast is measured, split is a guess), colour `#7D7D7D` near the focus (peaks #7E7E7E rank 1 left, #7B rank 2 right, #757575 rank 2 left), fading with distance: #707070 (focus+2), #5E5E5E (rank 4 beside focus 3), #515151 (rank 5). `NumeralOutlineFar` #515151.
- Digit height (outer outline) 219 (1,3,4,5: 204/210..423/429), 222 for "2" (swash overshoot); top y 204, bottom ~426: numeral top = poster top + 4. Size: digit height 0.727 em => `NumeralSize` 300 (Inter Bold-like heavy digits; Netflix numerals are wide/bold).
- Weight: the outer shape is heavy (digit stem ~0.15 em => 700, judged from the "4" stem lines 24 units apart in f1100 row 390 and "1" flag thickness); recorded `NumeralWeight` 700.
- x: unfocused numeral left = poster left - 117 (2: 1128 vs 1245; 3: 1587 vs 1705; 4: 1125 vs 1248 +-3); numeral spans from there under the poster. Focused numeral: visible left of the card: left = card left - 111 (2/3: 81 vs 194; the "1" glyph has a left bearing: starts 114 = card left - 78).
- Boxes (visible parts): `Num1` [114,210,78,219], `Num2R` [1128,204,117,222], `Num3R` [1587,204,108,219], `Num2L` [81,204,113,222], `Num3L` [81,204,113,219], `Num4R` [1125,204,120,222].
- Overlap: the poster (z above) covers the right part of its numeral (the visible "2" ends exactly at the poster edge, the "4" stem's right outline is hidden; the "3" shows a ~10 unit gap before its poster); the focused card likewise covers its numeral's right part (the "1" is visible only 78 wide). Poster covers about 40 units of a 2/4 (Inter digit width at size 300 ~ 160 vs visible 117-120), +-20, from glyph metrics, not measured. Draw: numeral at x = poster left - 117, poster/card above.
- "Focused card over its numeral": the card sits at x 192/194, numeral at 81..192 left of it, partly covered at the card's left edge, same y as the unfocused ones.

## Substitutions
Inter (OFL; Geist fallback) outline digits instead of Netflix numerals (digit shapes differ: Inter "1" has a flag, ok); badges/mark/icons as S-HOME-ROW (own AIOSflix mark, own icons). Pill content "We think you'll love this!" with thumbs icon = own icon.

## Uncertain
Outline width/colour split (+-1.5 / +-0x18); numeral 10 not in video; overlap +-20; weight +-1 step; row shift per rank +-3.
