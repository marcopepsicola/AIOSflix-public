# S-TOPBAR (home / page top bar)
Source: 2025 Netflix TV UI.mp4, units 1920x1080 (floor +-3). Spec: `S-TOPBAR.json` (group `home-rows`).
Frames: resting (content has focus) f300, f700, f900 (f1960 same); focused/enlarged f2490, f2500, f3040 (f2480..f2510 identical; f2520+ transitions out, f1860 shows no pill = bar hidden/collapsed).
Method: `m.py runs` (column runs of bright pixels, gap 15-18) per tab text, `probe --row 69/--col 636` for pill edges (partial-pixel edge estimate), overlay on 3 frames per state.

## Resting bar (f300/f700/f900)
- Bar background #060606 (sample (960,10) r1); over the billboard (f150) it is transparent to the ambient tint.
- Avatar `TopAvatar` [66,45,51,51], radius ~6 (own art). Caret `TopCaret` [138,69,9,6] small down triangle.
- Search icon `TopSearchRest` [558,51,27,30] (magnifier, stroke ~light grey).
- Current-tab pill `TopPillRest` [609,36,136,63] (x edge 609 -> 745, y 36 -> 99), fully rounded (r 32), fill #2C2C2C (mean of flat samples (620,50) #2A2A2A, (720,90) #2D2D2D, (625,86) #2E2E2E, f700). Pill pad: text starts 33 after the pill left, ends 34 before the right.
- Tab text boxes (y 57..81 around centre y 69): Home [642,60,69,18], Shows [780,57,75,21], Movies [927,60,81,18], Games [1080,57,78,21], My Netflix [1230,60,114,21]. Constant text gap 72 (855->927, 1008->1080, 1158->1230, pill-to-pill 69 after Home).
- Tab size 24 (cap 'M'/'H' 18 / 0.727), weight 500 (isolated 'H' stem integral 3.4 units = 0.14 em; Medium 0.11, Bold 0.15 -> 500), colour max #D8D8DA (thin text).
- Red mark `TopNMark` [1824,42,30,54] colour sample (1830,60) = #FF0708 (video levels; Netflix red). Unchanged between states, as are avatar and caret.

## Focused / enlarged bar (f2490/f2500/f3040)
- Scale ~1.18: pill 136x63 -> 159x75 (1.17/1.19), tab text 24 -> 28 (cap 18 -> 21, widths x1.17-1.20), tab gap 72 -> 84, pad 33 -> 40.
- Search icon `TopSearchFocus` [480,51,36,36]. Pill `TopPillFocus` [542,33,159,75], fill #FFFFFF (sample (600,48) f2490), fully rounded (r 38). Pill text "Home" `TopTabHomeFocus` [582,60,81,24] dark #1D1D1D (darkest text pixel; thin so true colour a bit darker, ~#141414), pad left 40.
- Other tabs white (max #FFFFFF on f2490): Shows [747,60,90,24], Movies [921,60,96,24], Games [1101,60,96,24], My Netflix [1281,60,135,27]. Tab centre line y 70 (rest 69/68), pill centre y 70.5.
- Content below is dimmed while the bar has focus (row titles/cards darker, shifted 12 units left in f2490: card x 56 vs 68) -> see S-HOME-ROW; not measured here.
- f3040 (loop tail, no billboard) shows the same enlarged bar: identical boxes.

## Substitutions
Own AIOSflix mark (same slot [1824,42,30,54], red) for the Netflix N; own avatar art; Inter 500 (OFL, R1.3-003; Geist fallback) for Netflix Sans; 4th tab label per HomeText.FourthTabLabel ("Games" in the video); 5th tab "My AIOSflix" replaces "My Netflix": same slot, left aligned at the same text start (1230 rest / 1281 focused); the text is wider than "My Netflix" (about +10 %), so it extends right, the gap to the mark stays > 300.

## Uncertain
Pill edges +-3 (anti-aliased edge estimate); tab text boxes depend on glyph threshold (+-3, focused vs rest not the same polarity); weight +-1 step; text colours are max-pixel of thin text. Theme.cs guesses to check: TopSelectedPill (610,37,132,62) -> 609,36,136,63; PillGrey 0x3A3A3C -> #2C2C2C; TopTabSize 26 -> 24 rest / 28 focused; TopMark x 1820 -> 1824 (own glyph).
