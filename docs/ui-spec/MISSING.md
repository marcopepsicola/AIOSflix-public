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
- More Like This page (from title detail): not in the video (frames f1650-1910 sampled every 3: the row is dim, never focused). Netflix TV equivalent = grid of similar titles (posters 4 across, with a heading), reached by OK on that row; for us a poster grid of similar titles from the backend, same card as S-SEARCH posters.
- Search with typed text / no-result and keyboard focus moves other than "a": not in the video (only the empty-query page with recommendations). Netflix TV: results grid replaces the recommendations as letters are typed; the list shows matching suggestions.
- Movies billboard with buttons (still frame) and the rows below its peek: only glimpsed f2787-2792 while fading (see S-MOVIES-PAGE.md).
