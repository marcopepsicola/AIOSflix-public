# S-HOME-ROW: focused row (Netflix TV reference), spec units 1920x1080
Data: `S-HOME-ROW.json` (group `home-rows`). Source frames (still): f300+f330 (A, "Romantic Favorites"/Ginny & Georgia), f700+f720 (B, "Bingeworthy TV Shows"/Cocaine Air), f1600+f1606 (C, "TV Comedies"/Shafted); also read f420, f900, f1000, f1100.
Method: `ui_compare.py probe <f> --row/--col` edges, `--at` flats, plus per-pixel profiles of the native frame (cache `.cache/ui-frames/n<f>.rgb`, same data as `probe --at r=0`); cookbook C0006. Floor +-3 units. Suffix A/B/C on keys = element content differs per hold, box drawn on its own pair of frames.
Type: PixelSize = cap height / 0.727 (Inter). Weight from stem width / em measured on isolated stems (ink integral of the stem profile, 1 src px = 3 units): Regular ~0.115, Medium ~0.135, Bold ~0.19 (calibrated: synopsis 0.115, meta 0.134, row title 0.19, badge 0.20). Netflix Sans is ~1.35x heavier than Inter at equal weight name, so the names are relative.

## Geometry
- Page bg `#060606` (probe --at 1500,880 f300). Rows: focused-row title cap top y~152, peek (next) title cap top 948, peek posters top 998: row pitch 797 (title 795 +-3).
- Row left x = 67 (slot of the focused card and first peek poster: peek poster x 67..379).
- Focused card: outer incl. border `Card` [64,198,908,512]; image slot 67..969 x 200..705 (902x505-507, 16:9). Border drawn OUTSIDE the slot, ~3 units outset.
- Focus scale = focused/unfocused slot: x 902/311 = 2.90 (`FocusScaleXx100` 290), y 507/505 = 1.00 (`FocusScaleYx100` 100): the card keeps the poster height, only widens; the border rings it. Outer incl. border 908x512.
- Border: width 4 (+-1; ink integral 3.75 units), colour `#E6E6E6` estimated (blurred peak seen #B8B1AE/#CBC1B4; --at 967,450 f300 = #84715E, 970,450 = #BEAB98 at the 1-src-px edge). Outer corner radius 14, image radius 10 (straight edge starts 10-14 units from the corner, f300 corner rows y198-216).
- Posters: `Poster1` [988,200,311,505], `Poster2` [1317,200,311,505], third at 1646; pitch 329, gap 18; radius 10 (f1600 corner rows). Gap card->poster1 = 16 (972->988). Poster bottoms fade to black in the art, visible bottom ~704.
- Peek row (next row): title colour `#808080` (peak #7C-#81 on cap-height-32 glyphs), size 32 bold, cap top 948; posters `PeekPoster1` [67,998,312,82 visible], pitch 329. Posters not visibly dimmed (colours match the same posters in f700 within noise) - only the title is dim.

## Row title
Size 32 (cap 23.5: top 152.4, baseline 175.9 from R stem col 75 f300), weight 700 (stem 0.19 em), colour `#FFFFFF`, x 72 (ink; origin ~71). Boxes `RowTitleA/B/C` are ink boxes.

## Title art, mark
- Art left x 87 (card x + 23), bottom ~678-681 (card bottom 710 - 29). Ink boxes: `TitleArtA` Ginny & Georgia [87,591,237,90], `TitleArtB` Cocaine Air [87,579,138,99], `TitleArtC` Shafted [87,636,237,42]. Height depends on the art; anchor = left 87 + bottom 680.
- "N SERIES" mark above the art: red N [84,563,16,24] (f300; f700 y548, f1600 y605; gap to art top ~6), then letter-spaced "SERIES" text x 108..180, cap height 9 (size 12), colour `#999999` (peak #989D9C), tiny weight 700. Box `MarkA/B/C` = whole mark (N + text) [84,y,93,24].

## Badges (row `PillNewSeason`, `PillRankA`, `PillRecentlyAdded`, `PillRankB`, `PillQuote`)
- Pills sit bottom-right in the card, right edge 949 (card inner right 969 - 20), top 629 bottom 683 (h 54; inner bottom 708 - 25). Gap between pills 12. Radius ~8 (+-3, not resolvable). Fill: black ~70% (`#B3000000`; inside #0B1312/#0E100D vs outside #2F2F2B at f1600 700,634/622 => transmit 0.3). The Netflix pill has no border.
- Pill sizes: "New Season" [532,629,187,54]; "#1 in TV Shows" [731,629,218,54] ("#2": [725,..,224]); "Recently Added" [492,629,226,54]; quote pill [523,629,426,54]. Padding 14 each side, icon 27x27 (icon box [pill x+14, 642, 27-30, 27]), icon->text gap 9-12.
- Text: size 20 (cap 14.5, N of "New Season" col 585 f300: 649.5..664), weight 700 (stem 0.20 em), colour `#FFFFFF` (peak #EDE2E5, thin glyph blur).
- Icons: megaphone-like pink icon (New Season / Recently Added), pink "10" square (rank), speech bubble (quote). Substitution: not Netflix icons, own flat icons: a rounded-square dot in `#E50914`-family pink for megaphone, a small own "TOP" tile for rank, an own speech-bubble outline for quote.
- Press quote: in the pill as `"Tender and hilarious" - Le Parisien` (f1600; straight quotes, em dash, outlet name; the pill grows to fit, right-aligned at 949). In the synopsis the quote is inline, typographic quotes, outlet attribution wraps to its own line: `... is "lovable and endlessly watchable," says Vox.` (f300 line 3 = "says Vox.").
- Pill content comes per card: up to two pills, rank text "#n in TV Shows" / "#n in Movies"; a card may have none (f420 "A Discovery of Witches" has no pill).

## Metadata line
Size 24 (cap 17.2: D top 734.1, baseline 751.3), weight 500 (stem 0.134 em), colour `#FFFFFF` (peaks #F8-#FF). Cap top 734 (+-3 per frame, f700 reads 3 higher). Items "Drama", "2025", "3 Seasons", "16+", CC icon, separated by a dot: diameter ~6 (ink bbox 9 after blur, peak #686868 so true colour ~`#808080`), text-end -> dot start 15, dot end -> next text 15. Rating "16+" plain text, no box. CC icon (speech bubble with "CC") ink box 30x24, colour white, directly after last dot (12 gap), x depends on the text (f300 504, f1600 534). Substitution: own CC icon drawn (rounded outline + "CC").
Meta x 72 (text origin ~71), y box [72,732,..,24].

## Synopsis
x 72, cap top 776, baseline 797 / 836 / 875, line pitch 39, size 28 (cap 20.8: H of "Hitting" f300 776..796.7), weight 400 (stem 0.115 em), colour `#B3B3B3` (peak #B0-#B3). Max 3 lines (all three lines used in f300/f700/f1600; third line often a short tail like "says Vox." / "aviation."). Width ~1000 (longest line 993 f700, wraps before ~1070), box [70,772,1000,108]. Ellipsis: none seen.
Meta/synopsis x vs card: card 64 -> text 72 (+8); in S-HOME-TOP10 card 192 -> text 198.

## Substitutions
- Font: Inter (OFL, R1.3-003; Geist fallback) instead of Netflix Sans; sizes/weights above are Inter-equivalent.
- "N SERIES" mark: AIOSflix own mark (own glyph "A" chip) + "SERIES" text; no red Netflix N.
- Badge icons, CC icon: own drawn (see Badges, Metadata).
- Poster/title art: from our own metadata (logo or title text), not Netflix art.

## Uncertain
Border colour (blur; +-0x18) and width (+-1). Radii +-3. Pill fill alpha +-0.1. Dot colour. Weights are judgments from stem/em with a heuristic calibration (+-1 step). Pill left edge on f700 +-3 (very low contrast); `PillRankB` left 725 vs `PillRankA` 731 reflects text width. Meta/synopsis y +-3 (1 src px).
