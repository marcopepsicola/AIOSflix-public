# S-DETAIL-EPISODES ("Episodes & More": season column + episode list)
Source: 2025 Netflix TV UI.mp4, units 1920x1080 (floor +-3). Spec: `S-DETAIL-EPISODES.json` (group `detail`).
Frames: stable f1800..f1870 (f1810, f1830, f1850 identical; f1770-1790 slide in with the dim show art behind, f1870+ back to S-DETAIL). Overlays f1810, f1850. The focused card is the first episode.
Method: `m.py bbox` (text), `probe --row/--col` (ring, season row, thumb edges), `mx.py` (max colour).

## Left column (x 66..614)
- Series tag `EpsSeriesTag` [66,96,108,27] (N + "SERIES"), title art `EpsTitleArt` [72,126,393,78] = S-DETAIL art scaled x0.70 (561 -> 393).
- Meta `EpsMeta` [72,234,219,24] "2025 . 6 Episodes" 24 px #9E9E9E + rating chip `EpsRating` [312,228,48,30] "16+" (fill #4A4A4A..#515151, text #C0C0C0).
- Season selector, selected row `EpsSeasonRow` [68,346,546,63], fill #444444, radius ~6: label `EpsSeasonLabel` [102,369,102,21] "Shafted" (#C2C2C2, cap 21 -> 29 px), count `EpsSeasonCount` [462,369,120,21] "6 episodes" right aligned to x 582 (32 before the row end), #B2B2B2.
- Second row (not selected, no fill) `EpsTrailersLabel` [105,438,204,21] "Trailers & More" #C4C4C4 and `EpsTrailersCount` [510,441,72,15] "1 video" #8F8F8F. Row pitch ~72 (labels 369 / 438).
- No selector focus state seen: the focus is in the episode list.

## Episode list (right), pitch 282
- Thumb 450x252 at x 780, tops 143 / 425 / 707 / 989 (4th cut by the screen bottom): `EpsThumb1..4`; radius ~12 (corner starts 3 units in at +3 rows). Bottom of unfocused thumbs fades into the bg (art has a bottom gradient), bottom edge not crisp (+-6).
- Focused outline `EpsFocusRing` [775,138,460,261]: white ring ~5 thick drawn 5 outside the thumb (outer x 775..1235; f1850 probe 774-777 partial #ADAFAA, 1230-1236 #FFFFFE), colour #FFFFFF (#EBEBEB on the thin top/bottom rows), radius ~14 (not measured separately: partial). Unfocused cards: no ring, no scale change.
- Label on thumb `EpsLabel1..3` e.g. [804,354,111,21] "Episode 1": left 24 inside the thumb, bottom 21 above its bottom, cap 21 -> 29 px, weight 500, ~#EEE over a dark bottom gradient (max #949995 under blur).
- Text column x 1269 (glyph start 1272): title `EpsTitle1..` [1272,186,144,21] bold 29 px white #FFFFFF, top = 186 + 282 (k-1); synopsis `EpsSyn1..` [1269,231,558,87] 3 lines, 'E' cap 18 -> 25 px, line pitch 33, #A9ABAB (max, thin), wraps at ~x 1855; runtime `EpsRun1..` [1269,336,63,21] "(40m)" #6F6F6C (dim, 25 px).
- 4th item title "Cavemen" [1269,1032,129,21]; its synopsis is below the screen.
- Backdrop: pure #060606 at f1850; at f1800 the dim show art is still visible top right (sample (1500,300) #2D2A26..), gone later. Not boxed (fade-out transition, partial).

## Substitutions
Own AIOSflix mark in the series tag; show/episode art from the backend (thumb 16:9); Inter (OFL, R1.3-003; Geist fallback); "Episode n" labels ours.

## Uncertain
Thumb height 252 +-3 (ring outer 261 - 2x5, thumb 16:9 at 450 would be 253); ring thickness +-1.5; radii by corner fit +-3; sizes from cap heights +-3; weights by comparison.
