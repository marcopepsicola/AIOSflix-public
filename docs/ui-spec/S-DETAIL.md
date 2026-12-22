# S-DETAIL (title detail page, "Play Episode 1" / "Episodes & More" / "More Like This")
Source: 2025 Netflix TV UI.mp4, units 1920x1080 (floor +-3). Spec: `S-DETAIL.json` (group `detail`).
Frames: Play focused f1670, f1690 (f1650..f1704); Episodes & More focused f1720 (f1707..f1745) and f1880 (return from episodes, f1860..f1905; backdrop gone, bg black). f1750 black cut; f1760 is mid-slide (not used).
Method: `m.py bbox` (bright-pixel bounds per element), `probe --row/--col` for pill edges, scan of f1650-1910 every 3 frames for a white pill at the 3rd button row.

## Layout (all left aligned at x 72; no top bar on this page)
- Backdrop `DetailBackdrop` full-bleed 1920x1080: the show video plays (f1650-1745); left scrim to #060606 ((20,300) f1670), art visible from x ~ 640 on. Gradient profile not measured (partial: only the two sample points). At f1870+ (return) the video is gone: pure #060606.
- Series tag `DetailSeriesTag` [69,48,147,36]: red N mark [69,48,21,36] + "SERIES" letter-spaced caps x 105..216 (cap 15), light grey.
- Title art `DetailTitleArt` [72,93,561,111] (pink "S" #E93476 sample + white logotype; art, not text).
- Meta `DetailMeta` [72,228,447,30] "2025 . Comedy 6 Episodes HD [CC]": digits cap 18 -> 24 px, weight 500, "HD" bold; dot separators; max colour #9E9E9E (thin text, understated).
- Rating `DetailRating` [72,267,42,27] "16+" grey chip (fill ~#4A4A4A, text #C0C0C0, radius ~6, same chip as S-DETAIL-EPISODES) + advisory `DetailAdvisory` [129,273,36,18] "Sex" (#878787, 21 px).
- Synopsis `DetailSynopsis` [72,318,792,105]: 3 lines, 'I' cap 21 -> 29 px, line pitch 39, weight 400, max #AEAEAE (#C5C5C0 over the video), wraps at ~x 864.
- Cast `DetailCast` [72,450,543,18] "Cast: A, B, C": 'M' cap 15 -> 21 px, #838383.
- Icon row y 516..555: dislike `DetailIconDislike` [108,516,30,39], like `DetailIconLike` [198,516,30,39], love (two thumbs) `DetailIconLove` [282,516,36,39]; outline icons #AEAEAE; centres 123/213/300 (pitch ~90). No focus state seen on them.
- Buttons, full-width rectangles, x 68..638 (w 570), h 63, pitch 69, radius ~6 (not a pill; corner pixel at +3 units), label x 153, icon x 99..108:
  - `DetailPlayPill` [68,580,570,63] (Play Episode 1; edges from probe: left 66-69 partial #575959 -> 68, right 636-639 -> 638, top 579-582 -> 580, bottom 642-645 -> 643). Focused = fill #FFFFFF, icon `DetailPlayIcon` [108,597,27,30] black triangle, label `DetailPlayLabel` [153,603,192,24] dark (darkest px #111313..#191B1B; thin text), cap 21 -> 29 px, weight 500.
  - `DetailEpisodesPill` [68,649,570,63] (Episodes & More), same size; unfocused: no fill, icon `DetailEpisodesIcon` [99,666,36,27] (stacked-cards glyph) + label `DetailEpisodesLabel` [153,672,231,24]; text #B0B0B0 (thin); when focused fill #FFFFFF, text #111313. Y 649..712 at f1880 (probe 648-651 / 711-714).
  - More Like This: icon `DetailMoreIcon` [99,735,36,27] (2x2 grid glyph) + label `DetailMoreLabel` [153,741,198,21]; always dim #5B5B5B (about 30 % of the active grey) in every frame f1650-1910. Pill row would be y 718 (pitch 69), never drawn.
  - Unfocused Play label/icon #B0B0B0 (f1870-1880); at f1670 Play-focused the other two rows read #B3B5B5 over video.
- Focus change Play -> Episodes: pill jumps between f1704 (Play) and f1707 (Episodes) (3 frames, no intermediate fill seen at 3-frame sampling), i.e. <= 120 ms; not a measured curve (partial).

## More Like This page
Not shown. Frames f1650-1910 sampled every 3 frames: the third row never gets the white pill, and no grid page appears (Episodes & More page f1790-1870 is the only sub page). Recorded in MISSING.md (closest Netflix TV equivalent described there).

## Substitutions
Own AIOSflix mark instead of the Netflix N in the series tag (same slot); title logo art from the backend; Inter (OFL, R1.3-003; Geist fallback) for Netflix Sans; our own thumb/stack/grid glyphs; "SERIES" tag text ours.

## Uncertain
Font sizes from cap heights +-3; weights by comparison (+-1 step); text colours are max-pixel of thin text (understated); backdrop scrim gradient not measured; icon boxes are the glyph bounds (rows 516..555 shared).
