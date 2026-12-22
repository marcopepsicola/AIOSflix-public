# Pages the reference video lacks
Each lists the closest current Netflix TV equivalent (description only, named as the Netflix TV app; no Netflix assets used). Our app is AIOSflix: names and branding are ours.

- Sign-in: Netflix TV sign-in screen = dark page, centred form (email/phone, password) with on-screen keyboard, "Sign in" button, alt "Sign in with code/QR". For us: server URL + manifest/credentials entry (AIOStreams).
- Player: Netflix TV player = full-screen video; on key press an overlay: progress bar with time, title top-left, bottom row icons (episodes, audio & subtitles, next episode, speed), pause/resume centre; auto-hide after few seconds; "Skip intro" button bottom-right.
- My Netflix (our "My AIOSflix"): Netflix TV "My Netflix" tab = profile header (avatar, name), rows "Continue Watching", "My List", "Downloads for you" (not on TV), "Reminders".
- Games tab page: Netflix TV Games tab = billboard of a game plus rows of game posters (e.g. "Mobile Games", "Games on TV"); similar to Shows page layout. Video shows only the Games row (BETA) in Home.
- Settings / account: Netflix TV "Account/Settings" (from picker or avatar menu): list on left (Manage profiles, Account, Help, Sign out), detail on right.
- Add profile: Netflix TV add-profile = avatar choice grid, name input via keyboard, Kids toggle, Save/Cancel; reached from the "Add Profile" tile in the picker.
- Loading: Netflix TV shows the red N animation at launch, and skeleton boxes (grey rounded rectangles) while a page loads (the skeleton is in the video at f2015, f2600).
- Empty states: Netflix TV "My List" empty = centred text "Add shows and movies to My List" with icon; search with no result = "Oh darn. We don't have that" plus suggestions.
- Error states: Netflix TV error = centred message with code and "Try again"/"Cancel" buttons (e.g. network error), full-screen dark background.
- More Like This page (from title detail): not in the video (frames f1650-1910 sampled every 3: the row is dim, never focused). Built as the closest Netflix TV equivalent, not taken from the video: heading "More Like This" over a 4-across poster grid using the S-SEARCH poster card (297x416, radius 12, pitch 306x424; focused card gets a white ring, own choice), 2D focus without wrap, rows scroll to keep focus visible. Items: the genre catalog query for the title's first matching genre, else the title's source catalog page. A poster replaces the current title in the same screen; Back closes the grid, then walks back through the titles seen, then leaves to Home.
- Search with typed text / no-result and keyboard focus moves other than "a": not in the video (only the empty-query page with recommendations). Netflix TV: results grid replaces the recommendations as letters are typed; the list shows matching suggestions.
- Movies billboard with buttons (still frame) and the rows below its peek: only glimpsed f2787-2792 while fading (see S-MOVIES-PAGE.md).

## Title page (S-DETAIL): own choices
- Movie variant: the video only shows a series; a movie has Play and More Like This only (More Like This at row 1, no Episodes & More, no SERIES tag).
- Unfocused Play fill: none (text #B0B0B0 as f1870-1880); only the focused row has the white fill.
- Rating icons: focus ring = white circle d 66 with an inner #060606 circle d 60, centred on the icon; Select toggles that rating (the same again clears it); the set rating shows the filled white icon; saved on this TV first, then mirrored to the server UserData best effort.
- Focus between icons and buttons: Up from Play goes to the icons (on the current rating's icon, else Like), Left/Right among them without wrap, Down goes back to Play; focus changes are instant.
- More Like This is focusable (white when focused, dim #5B5B5B when not); Select opens the More Like This grid (T6); Episodes & More opens the episodes view (T5).
- Synopsis is 3 lines with an ellipsis; the cast is one line with an ellipsis, hidden when the title has none.
- Title art fallback: when the logo is missing or fails, the name as bold text (72 px, bottom-aligned, ellipsis).
- No age rating chip or advisory: the data is not available (their spec keys stay in Theme, unused).
- Background: a still image (backdrop, else poster) instead of the trailer video, with left shade strips of #060606 (1200 px, 12 strips, opaque at x 0 to clear).
- Play label wording follows TitleText.PlayLabel (Play / Resume, with "Episode n" or "S{s}:E{e}" for a series).
- Back from the title page pops instantly to Home as it was (the video shows no Back from the title page).
- Loading: the preview data shows at once, the meta (meta line, cast, episodes) fills in, a failed meta keeps the preview.
- Continue Watching / Next Up cards keep resuming on Select (plan default); every other card and More Info open the title page.

## Episodes & More (S-DETAIL-EPISODES): own choices
- Trailers & More row omitted (no trailer data); the series tag and the age rating chip are not shown on this page either (the title page has none of the chip data).
- One flat list of all seasons' episodes; a season change jumps to that season's first episode (shown at the top), moving down the list moves the highlighted season on. Season count text is "n episodes" at 24 px, right aligned to x 582.
- Focus: the video shows only the list focused (white ring on the first thumb). The season column's focus is ours: the selected row keeps its #444444 fill and gets a 4 px white ring while the column has the focus; Left / Right switch between column and list, Select in the column moves to the list.
- Progress bar: the video shows none; ours is the Home card bar (track #404040, red) along the thumb bottom, inset 12 px, from the local watch entry (this TV), shown for any entry with a position.
- Scroll: the focus stays in the first 3 slots (thumb tops 143, 425, 707); beyond that the list moves up by one row per key, instantly (the video has no scroll). The 4th row (top 989) is the cut one. The season column scrolls the same way past 10 rows.
- "Episode n" label has no dark gradient behind it (the video's art has its own); runtime is "(40m)" from the meta when known, else hidden.
- Forward steps follow X-DETAIL-TO-EPISODES (logo + meta +360 ms, season column +600, rows +960; the 40 ms steps); the dim of the show art (BannerDim) and the 21-unit text reflow are not done. Back fades the content over 476 ms (8 ms delay), then the title page shows at once with focus on Episodes & More.
