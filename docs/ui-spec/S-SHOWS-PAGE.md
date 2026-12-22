# S-SHOWS-PAGE (Shows tab: skeleton, billboard, rows)
Source: 2025 Netflix TV UI.mp4, units 1920x1080 (floor +-3). Spec: `S-SHOWS-PAGE.json` (group `detail`). Bar = S-TOPBAR, rows = S-HOME-ROW, billboard frame/buttons = S-HOME-BILLBOARD: only differences are measured here.
Frames: skeleton f2012..f2062 (bar enlarged, Shows pill white; overlays f2037, f2060; f2015 is shifted +27 units in x, still sliding in); billboard A f2068..f2112, fade in f2063-2066 (logo at the bottom, no synopsis/buttons; overlays f2100, f2112); billboard B f2118..f2145 (logo up, synopsis, Play/More Info; f2118-2122 fade in; overlays f2125, f2140); f2150 mid-collapse (X-SHOWS-BILLBOARD-TO-ROWS, not used); rows f2162.. (overlays f2162, f2187 = "Ginny & Georgia" focused; f2212-f2290 other cards, same layout). Page order differs from INDEX refs f2060/f2160/f2250.
Method: `probe --row/--col` (edges), `m.py bbox` (text), per-frame state scan of (250,835)/(790,70).

## Skeleton (f2037, f2060)
Everything black (#060606) except the bar and one ghost row at the bottom: 6 rounded boxes, fill ~#151515 (#141414..#161616), top 1001, x 69 / 398 / 727 / 1055 / 1383 / 1712 (width ~311, gap 18, pitch ~329 = same slots as the home peek cards), radius ~9, cut by the screen bottom (`ShowsSkelCard1..6`). No billboard skeleton, no title bar skeleton. The bar is already the enlarged focused bar (Shows pill white `ShowsTabPillFocus` [705,33,170,75], tabs as S-TOPBAR focused).

## Billboard A (f2100, f2112) - same frame as S-HOME-BILLBOARD
- Frame `ShowsFrame` [67,141,1793,771] (right edge 1860, bottom 909-912, top 141-144; radius 32 as home). Ambient tint top #29404B ((960,20) f2100). Bar enlarged, Shows pill white.
- Tag `ShowsTagA` [102,582,147,36] (N [102,582,18,36] + "SERIES" [138,591,111,15]); logo art `ShowsLogoA` [102,627,567,162] ("THE LAST KINGDOM" serif art); meta `ShowsMetaA` [102,828,459,24] "Drama . 2022 . 5 Seasons . 16+ . [CC]" white (max #FFF8F5), 24 px weight 700 as home.
- Quote badge `ShowsQuote` [1320,819,501,57] bottom right: dark translucent backing (visible here, radius ~8; right edge = text end 1803 + 18 pad, not measured), pink quote icon x 1338..1366, text '"A sensational series" - The Guardian' x 1374..1803 (22 px, cap 15-16, bold, white). Left/top/bottom edges measured (1320, 819, 876); the Home badge is the same element type with another icon.
- Row peek: title `ShowsBbRowTitle` [75,951,636,30] "Because you watched The Lincoln Lawyer" dim (max #787A7A), cards from y 1001 (`ShowsPeekCard1` [69,1001,310,79]) = S-HOME-BILLBOARD row peek.

## Billboard B (f2125, f2140)
Everything moves up 249 (tag 582 -> 330, logo 627 -> 378, meta 828 -> 582 (+3 between measurements)); synopsis and buttons appear: `ShowsTagB` [102,330,147,36], `ShowsLogoB` [102,378,558,162], `ShowsMetaB` [102,582,459,21] (= BillboardMeta), `ShowsSynopsisB` [102,636,771,105] 3 lines white, `ShowsPlayB` [98,792,200,84] and `ShowsMoreB` [313,792,225,84] identical to BillboardPlay / BillboardMore (edges checked on the pill corners at y 805: Play 285-288 / More 525 consistent with right edges 298 / 538), Play white focused, More Info grey #696461 over video. Quote badge and row peek unchanged. Bar is the resting bar here (grey Shows pill `ShowsTabPillRest` [747,36,141,63] fill #2C2C2C, text positions as S-TOPBAR rest).
Whether A -> B is a timed reveal or a focus event is not visible: A lasts f2068-2112 (1.8 s), then the bar shrinks and B appears (f2118) while the video continues (partial).

## Rows (f2162, f2187)
Identical to S-HOME-ROW within +-3: row title `ShowsRowTitle` [72,153,642,30] (title text longer; height 30 incl. descenders), focused card `ShowsCard` [64,198,908,512] (ring 64..972, 198..711), meta `ShowsMeta` [72,732,459,24], synopsis `ShowsSynopsis` [72,777,984,102], next title `ShowsPeekTitle` [75,948,306,30] "European TV Shows", badges (New Season / #1 in TV Shows) at the same offsets as PillNewSeason / PillRankA. Bar resting: Shows pill grey. Not re-measured: poster2.. positions (checked only poster2 left edge 1314-1317), Top 10 row on this page (see S-HOME-TOP10, same row type, seen f2387).

## Substitutions
Own AIOSflix mark/wordmark/avatar (S-TOPBAR); show art, logo art and quote text from the backend; the quote badge "A sensational series - The Guardian" is data-driven (optional per title); Inter for Netflix Sans.

## Uncertain
Skeleton fill and edges are faint (+-3 and +-2 levels); quote backing right edge by symmetry; B/A switch trigger unknown; tag text letter-spacing not measured.
