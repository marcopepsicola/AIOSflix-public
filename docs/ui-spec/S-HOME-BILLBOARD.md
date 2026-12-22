# S-HOME-BILLBOARD (expanded billboard)
Source: 2025 Netflix TV UI.mp4, units 1920x1080 (floor +-3). Spec: `S-HOME-BILLBOARD.json` (group `home-rows`).
Frames: f150, f221 (same layout, video plays inside the frame; shrink starts ~f200, X-BILLBOARD-TO-ROWS). f3040 is NOT this layout (loop tail: bar focused, billboard not drawn) -> not used.
Method: `probe --row/--col` partial-pixel edges for frame and pills, `m.py bbox` for text/title bounds, overlay on both frames.

## Frame
- `BillboardFrame` [67,141,1793,771] (x 67..1860, y 141..912), 1-pixel light border ~#3D3C3F (right edge pixel (1857,500) f150), corner radius 32 (circle fit on rows: top-left 30, bottom-left 36; mean 32 +-6). Not 16:9 (aspect 2.32).
- Screen background around it: ambient tint from the art, #3C3A4C at the top ((960,20) f150; varies with the art), fading to #090909 by y~950 ((100,950)). The bar sits on it (see S-TOPBAR).

## Content (left aligned at x 102)
- Title art `BillboardTitle` [99,462,540,81] (white logotype "S.W.A.T.", bottom edge 543; art, not text).
- Meta `BillboardMeta` [102,582,459,21] "Action . 2022 . 6 Seasons . 16+ . [CC icon]": 24 px (cap 18), weight 700 (visibly bolder than synopsis), max #EEEEEE, dot separators, subtitles icon at the end (x 535..562).
- Synopsis `BillboardSynopsis` [102,636,684,105]: 3 lines, 25 px (cap 'I' 18), line pitch 39, weight 400, max #F8F8F3, wraps at about x 790 (max line width ~685).
- Buttons, row y 792..876 (h 84, radius 42 = full pill), gap 15:
  - Play `BillboardPlay` [98,792,200,84] white #FFFFFF (sample (110,850) f150), black triangle `BillboardPlayIcon` [150,822,24,27], label `BillboardPlayLabel` [195,822,57,27] dark #0B0B0B (darkest pixel), 27 px, weight 500.
  - More Info `BillboardMore` [313,792,225,84], grey translucent: fill #606162 (mean of (330,820),(520,850) on f150 #606164/#636867 and f221 #5F6162/#5F5F60; translucent over video, so it varies +-4), label `BillboardMoreLabel` [360,825,129,21] white, 27 px, weight 500.
  - Label size: cap Play 18 / More 21 -> 27 (+-3).
- Badge `BillboardBadge` [1494,834,312,30] bottom right: thumbs-up icon (pink/red, x 1494..1530) + "We think you'll love this!" text x 1536..1806, white, 22 px (cap 15-16), weight 700, on a faint dark rounded backing (about #0A0A0A over the video; its outer edge is below the measurement floor, box covers icon + text only). Right edge 1806 = 54 units inside the frame; baseline y ~858.
- Row peek: title `BillboardRowTitle` [75,951,294,24] "Romantic Favorites" dimmed (max #7E7C7D, 32 px, bold), first card `BillboardRowCard1` [68,999,310,81] (310 wide, next at 396: gap 18), top y 999, cut by the screen bottom.

## Substitutions
Own AIOSflix wordmark/mark in the bar; own title art from the backend; Inter (OFL, R1.3-003; Geist fallback) for Netflix Sans; thumbs icon own glyph; 5th tab "My AIOSflix", 4th tab per HomeText.FourthTabLabel (see S-TOPBAR).

## Uncertain
Frame radius +-6 (top 30 / bottom 36); border colour from one pixel; badge backing not measured; font sizes from cap heights +-2, weights by comparison (+-1 step); More Info fill translucent +-4; background tint is data-driven (ambient from art), only the two sample points are measured. Title art box is the logotype extent at thr 225 (glow excluded).
