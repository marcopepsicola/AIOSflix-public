# UI spec index (reference: 2025 Netflix TV UI.mp4, 640x360, 25 fps, 3049 frames, 121.96 s)
Frames are 1-based (frame n at t=(n-1)/25 s). View: `python scripts/video_frames.py extract --frames N` -> `.cache/ui-frames/fNNNN.png` (1920x1080, not committed).
Cut list: `python scripts/video_frames.py scenes` (19 cuts; per-scene focus-move peaks). Time ranges below are from contact sheets (1 frame/2 s) and the cuts; edges +-1 s.
Focus moves (card to card in a row) are NOT cuts: ~every 1.5-3 s inside a scene (focused card expands, 16:9 art + synopsis line + metadata; neighbours stay posters).

## Screens
- S-PICKER 0-3 s (f1-80): "Choose a profile" list, left column, avatar big when focused + name; Netflix wordmark top-left, pencil icon. Refs f1, f50.
- S-PICKER-PREVIEW 2-4 s (f50-100): focused profile shows full-bleed show art behind (title art bottom right, genres, "Watch Season 3 Now"). Ref f60.
- S-HOME-BILLBOARD 4-11 s (f100-280): top bar + large rounded billboard (title logo, meta line, synopsis, Play pill white, More Info pill grey, "We think you'll love this!" badge); billboard video plays; first row peeks below. Refs f150, f221.
- S-HOME-BILLBOARD-COLLAPSED 8-11 s (f200-280): billboard shrunk/scrolled up, row title "Romantic Favorites" appears. Ref f250.
- S-HOME-ROW 11-46 s (f281-1165): rows "Romantic Favorites", "Bingeworthy TV Shows" (and "TV Comedies" 58-66 s); row title, focused card big with badges (Recently Added, #n in TV Shows, New Season), meta line + synopsis under it, next row title peeks. Refs f300, f700, f1600 (f900 is the Top 10 row; 1.3/T3).
- S-HOME-TOP10 44-58 s (f1100-1453) and 94-100 s: "Top 10 TV Shows in France Today"; large outlined numerals 1..10 behind posters; focused card expands over its numeral. Refs f900, f1000-f1140, f2400 (f1170/f1300 are the Love row; 1.3/T3).
- S-HOME-ROW-LOVE 58-65 s (f1453-1630): "We Think You'll Love These" (thumbs-up icon in title). Ref f1500.
- S-HOME-GAMES-ROW 65-66 s (f1630-1650) and ~64 s: row "Games" with BETA tag, peeking under TV Comedies. Ref f1620.
- S-TOPBAR all home/page screens: avatar (small), search icon, tabs Home/Shows/Movies/Games/My Netflix, red N logo right. Focused tab = white pill with dark text; unfocused page tab = grey pill/dim. Bar collapses small when content has focus, enlarges when focused (f1860 vs f1960). Refs f1950, f2500.
- S-DETAIL 66-70 s (f1650-1755): full-bleed backdrop, logo, meta (year, seasons, HD), synopsis, cast line, icon row (like/dislike/add), buttons "Play Episode 1", "Episodes & More", "More Like This" (dim, never focused or opened: see MISSING.md). Focused button = white rect. Refs f1670, f1690 (Play focused), f1720, f1880 (Episodes focused); f1700 is Play-focused, f1760 mid-slide (1.3/T4).
- S-DETAIL-EPISODES 70-76 s (f1760-1900): "Episodes & More": left column season/trailers selectors, right list of episodes (thumb, title, runtime, synopsis); first episode focused with outline. Refs f1810, f1850 (stable f1800-f1870; f1760-1790 slide in) (1.3/T4).
- S-SHOWS-PAGE 80-96 s (f2012-2400): Shows tab pill white; billboard "The Last Kingdom" (Play / More Info); rows "Because you watched The Lincoln Lawyer", "European TV Shows", "Top 10 TV Shows..."; skeleton f2012-2062 (ghost cards only), billboard A f2068-2112 (logo bottom), B f2118-2145 (synopsis + buttons), rows f2162+. Refs f2037, f2100, f2137, f2162 (f2060 is skeleton, f2150 mid-collapse) (1.3/T4).
- S-MOVIES-PAGE 103-112 s (f2550-2800): Movies tab; skeleton f2610-2650 then billboard "Happy Gilmore" (no buttons; buttons only glimpsed f2787-2792 while fading), row "We Think You'll Love These" peeks. Refs f2630, f2700 (f2600 is the Shows/Movies switch) (1.3/T4).
- S-SEARCH 111-116 s (f2788-2900): search icon pill focused; left on-screen keyboard grid (a-z 0-9), suggestions list (Comedies, Action...), right "Your Search Recommendations" poster grid 4x2 with badges (New Season, Recently Added, Top 10). Refs f2830, f2850 (keyboard focus), f2870, f2890 (bar focus); f2800 is blank (1.3/T4).
- S-LOOP-END 118-122 s (f2950-3049): returns to Home, ends on S.W.A.T. billboard (loop to start of Home). Ref f3040.

## Transitions
- X-PICKER-TO-HOME 3-5 s (f80-125): profile preview fades to home billboard; top bar fades in. Refs f80, f100, f125.
- X-BILLBOARD-TO-ROWS 8-12 s (f200-285): billboard shrinks up, first row focus card expands. Ref f221, f285.
- X-ROW-FOCUS-MOVE continuous: card to card, expand/shrink + synopsis cross-fade (peaks in `scenes` output). Ref f1214-f1288 (several in 1 s).
- X-ROW-TO-ROW cuts at 11.2/27.4/35.12/46.6/58.12 s: vertical scroll to next row, focus lands on first card. Refs f281, f686, f879, f1166, f1453.
- X-ROW-TO-DETAIL ~65-66 s (cut 65.2): OK on card -> full-screen detail. Refs f1630, f1660.
- X-DETAIL-TO-EPISODES ~70 s (f1748-1790): "Episodes & More" -> episodes page in one-frame steps (no slide; data loading), banner dim fade. Refs f1757, f1763 (1.3/T5).
- X-EPISODES-BACK ~76-77 s (f1904-1924): detail fades out, Home snaps in (measured as Back* components of X-DETAIL-TO-EPISODES, 1.3/T5). Refs f1922.
- X-HOME-TO-TOPBAR ~78-80 s (f1950-2011): focus up to top bar; bar enlarges. Ref f1960.
- X-TAB-HOME-TO-SHOWS 80-82 s (cut 80.44): tab switch, page skeleton then billboard fills in. Refs f2012, f2064.
- X-SHOWS-BILLBOARD-TO-ROWS 85-86 s (cut 85.96): billboard collapses to rows. Ref f2155.
- X-SHOWS-TO-HOME 93-95 s (cuts 93.04, 94.76): tab back to Home, rows restored. Refs f2332, f2375.
- X-TAB-HOME-TO-SHOWS-2 99-101 s (cuts 99.36, 101.6): tab Home -> Shows again. Refs f2490, f2546.
- X-TAB-SHOWS-TO-MOVIES 103-106 s (peaks f2599, f2656): Movies tab, skeleton then billboard. Refs f2599, f2660.
- X-MOVIES-TO-SEARCH 106-112 s (cut 106.28, peaks f2788-f2813): focus moves to search icon, search page opens. Refs f2788, f2813.
- X-SEARCH-TO-HOME 116-120 s (cut 116.88, 119.92): search closes to Home. Refs f2928, f3004.
- X-FAST-CUTS-END 120-122 s (cuts 120.72, 121.08, 121.68): rapid Home rows then billboard (loop tail). Refs f3022, f3032, f3046.

## Spec ids for later 1.3 tasks (one doc per id under docs/ui-spec/)
Screens: S-PICKER, S-PICKER-PREVIEW, S-HOME-BILLBOARD, S-HOME-ROW, S-HOME-TOP10, S-HOME-GAMES-ROW, S-TOPBAR, S-DETAIL, S-DETAIL-EPISODES, S-SHOWS-PAGE, S-MOVIES-PAGE, S-SEARCH.
Transitions: X-PICKER-TO-HOME, X-BILLBOARD-TO-ROWS, X-ROW-FOCUS-MOVE, X-ROW-TO-ROW, X-ROW-TO-DETAIL, X-DETAIL-TO-EPISODES, X-HOME-TO-TOPBAR, X-TAB-SWITCH (merges all tab transitions), X-SEARCH-OPEN-CLOSE.
Theme tokens: T-FONT (family, sizes, weights), T-COLOURS (bg, text, grey, red, badge colours), T-FOCUS (scale, outline, animation timing), T-TOPBAR (pill, sizes, collapse), T-TOP10 (numeral style, offset), T-BADGES (New Season, Recently Added, #n in..., BETA, We think you'll love this), T-CARD (poster 2:3, focused 16:9 expand, meta + synopsis block, rounded radius), T-BILLBOARD (rounded frame, buttons, logo), T-SKELETON (loading boxes).

## Written
- 1.3/T3: S-PICKER (group picker); S-TOPBAR, S-HOME-BILLBOARD, S-HOME-ROW, S-HOME-TOP10, S-HOME-GAMES-ROW (group home-rows). Check: `ui_compare.py overlay picker`, `overlay home-rows`.
- 1.3/T4: S-DETAIL, S-DETAIL-EPISODES, S-SHOWS-PAGE, S-MOVIES-PAGE, S-SEARCH (group detail; More Like This page not shown, noted in S-DETAIL.md and MISSING.md). Check: `ui_compare.py overlay detail`.
- 1.3/T5: all 9 transitions X-* (json traces + md; fit = shared D + bezier over pooled instances). Check: `video_frames.py check-x`. Row scrolls: f681, f879, f1166, f1454, f2327, f2370 (f281 is billboard-to-rows; f968/f1085/f1155 are Top-10 card moves).
