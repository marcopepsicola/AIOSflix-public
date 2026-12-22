# Install AIOSflix on a Samsung TV

This guide takes you from nothing to AIOSflix running on your TV. You do steps 1 and 2 once; after that,
installing a new build is only step 3.

## 1. Turn on Developer Mode on the TV (once)
1. Find your PC's IP address: on the PC open PowerShell and type `ipconfig`; note the "IPv4 Address"
   (for example `192.168.1.20`). The PC and TV must be on the same home network.
2. On the TV, open the **Apps** panel (Home button, then Apps).
3. With the remote's number keys type `1 2 3 4 5`. A "Developer Mode" window opens.
   (No number keys? Use the on-screen number pad that some remotes show.)
4. Switch Developer Mode **On**, type the PC's IP from step 1, and press OK.
5. Do a **full restart** of the TV: hold the remote's power button until the TV turns off and back on
   (a normal off/on only puts it to sleep). Developer Mode is active only after this restart.
6. Note the TV's IP: Settings > General > Network > Network Status > IP Settings.

## 2. Install apps2samsung on the PC (once)
Open PowerShell and type:

    winget install Apps2Samsung.Apps2Samsung

Then start apps2samsung from the Start menu.

## 3. Build and install AIOSflix
1. Build the package on the PC (in the project folder):

       dotnet build AIOSflix.sln -c Release

   This writes `dist/AIOSflix.tpk`.
2. In apps2samsung, connect to the TV (it finds it, or type the TV's IP from step 1.6).
3. Choose **Install a file** and pick `dist/AIOSflix.tpk`. apps2samsung signs the package for your TV and
   installs it. Wait until it says the install is done.
4. On the TV, open the Apps list and launch **AIOSflix**.

## 4. Sign in
On first launch AIOSflix shows a sign-in screen. Use the arrow keys to move on the on-screen keyboard and
Enter (OK) to type a letter.
- **Server URL**: the address of your AIOStreams server, with `https://`, for example
  `https://aiostreams.example.com`.
- **Username (UUID or alias)**: your AIOStreams config UUID (the long id like `1a2b3c4d-...`) or its alias.
- **Password**: the password of that config.
Then choose **Sign In**. The app remembers you; next time it opens straight on "Choose a Profile".

**Capital letters**: press the **Shift** key on the on-screen keyboard; the next letter is typed in capitals.

**Why there is no QR sign-in**: AIOStreams' "Quick Connect" is the Jellyfin one. It is approved from a Jellyfin
app that is already signed in, not from the AIOStreams web page, and it gives the TV only a sealed token, not the
config the app needs. So AIOSflix signs in with the keyboard form above.

**Demo mode**: choose **Try demo** instead of signing in. The app then uses built-in sample titles with no
server, which is enough to check the look, the animations and the frame rate.

## 5. If the install fails
- **"Author certificate not match"**: an older AIOSflix signed differently is on the TV. Uninstall it
  (TV: Apps, select AIOSflix, hold Enter or open its menu, Delete), then install again.
- **Error 118 or -12** (connection or install refused): fully restart the TV (hold power, step 1.5),
  check Developer Mode still shows your PC's IP, and try again.
- **apps2samsung does not work at all**: the Tizen Studio route. Install Tizen Studio with its CLI, create a
  Samsung certificate profile in its Certificate Manager (it needs the TV's DUID), then:

      sdb connect <TV IP>
      tizen package -t tpk -s <your profile name> -- dist/AIOSflix.tpk
      tizen install -n dist/AIOSflix.tpk -t <device name shown by "sdb devices">

## 6. Where problems show
- **Crash screen**: if the app crashes it shows full-screen red error text instead of closing. Take a photo.
- **crash.log**: the same text is added to `crash.log` in the app's data folder
  (`/opt/usr/home/owner/apps_rw/org.aiosflix.tv/data/crash.log`; the code finds it through
  `Application.Current.DirectoryInfo.Data`). With Tizen Studio you can fetch it with
  `sdb pull /opt/usr/home/owner/apps_rw/org.aiosflix.tv/data/crash.log`.
- **FPS overlay**: top-right "FPS n | p95 x ms". "(timer)" after it means the precise frame callback was not
  available and the number is approximate. Red, 1 or Info toggles it.
- **Key readout**: "Key: <name>" shows the name of the last remote key pressed.

## Try playback
Sign in with "Try demo" (or your server), open a profile, move to a movie card and press Select. The player opens
full screen: Left/Right seek 10 s per press (presses add up), Select pauses/resumes, Back leaves. The FPS key
(Red, 1 or Info) also shows a debug line (engine, status, buffering %, error code, URL host). The Stop key switches
between the two players ("media" and "videoview"). A failed play offers the next version or the other player.
Failures are appended to `player.log` in the app Data folder (next to `crash.log`); it holds no cookie or full URL.

## 7. Morning checklist (the milestone, step by step)
Keep the reference video (`2025 Netflix TV UI.mp4`) open on the PC next to the TV. For each step write down
what is asked; "looks unlike the video" means anything in layout, colour, size, motion or timing.
1. **Install**: did step 3 succeed first time? Note any error text or code.
2. **Launch**: does the app open to sign-in (or profiles, if already signed in)? Note how long it takes.
3. **Sign-in screen**: note the FPS shown; move around the keyboard with every arrow; note the key names
   the readout shows for arrows, Enter, Back, and the Red/Green/Yellow/Blue keys.
4. **Sign in** with your real server (or Try demo). Note any error message word for word.
5. **Choose a Profile**: note FPS while moving between profiles; compare with the video (tiles, sizes,
   spacing, focus look). Back should return to sign-in.
6. **Home**: open a profile. Note FPS at rest and while holding Right/Left (posters sliding under the card)
   and Down/Up (rows sliding). Note whether any motion stutters, skips or is slower/faster than the video.
7. **Home details**: posters load? Focused card picture fades over? Genre/year line and synopsis shown?
   Top bar reachable with Up from the first row? Anything that looks unlike the video.
8. **Back** from Home, then relaunch the app: does it remember the sign-in?
9. **Crash**: if anything crashed, photo of the red screen and, if possible, `crash.log`.
Send the notes back as a short list: step number, FPS, key names, and what looked wrong.

## 8. Playback checklist (phase 1.2)
Do this after the checklist above, with the new build installed (step 3). The new build asks for two more
permissions (media storage, external storage); accept them if the TV asks.

**What to play, in order**
1. Try demo, open a profile, pick a movie. In "Other versions" play each demo stream: "HLS test stream (Mux)",
   "HLS test stream (Apple fMP4)" and "MP4 test clip (Big Buck Bunny)".
2. Sign out, sign in with your real server, play a movie from Home.
3. Play an episode of a series.

**What to note for each play**
- Seconds from pressing Select to the first picture.
- The FPS number while the video plays (press Red, 1 or Info to show it).
- Which keys work: Left/Right (10 s seek), Select (pause), Back, and the remote's Play, Pause, Stop, Rewind and
  Fast-forward keys. Write the key name the readout shows for any key that does nothing.
- Audio & Subtitles panel: does switching audio language work? Embedded subtitles? Server subtitles?
- Resume: watch a few minutes, press Back, close the app fully, open it again, play the same title. Does it start
  where you stopped?
- Home: do "Continue Watching" (with progress bars) and "Next Up" rows appear?
- Series: near the end of an episode, does the "Next episode in 10 s" card appear and play the next one? Does the
  Next Episode button work?
- Open the official AIOStreams app on the TV: does the same title show in its Continue Watching at the same place?

**"Progress saved on this TV only"**: the app shows this when your AIOStreams instance has its Jellyfin API turned
off. Progress then stays on this TV and the official app will not see it. To turn it on, set `JELLYFIN_ENABLED=true`
in the instance's environment (or `jellyfin.enabled` in its config; on by default) and restart the instance. Demo
mode always saves on the TV only; that is expected.

**Switching engine and the debug line**: there are two players, "media" and "videoview". The Stop key switches
between them while playing; when a play fails, the error card offers "Switch engine". Press Red, 1 or Info to show
the debug line: engine name, status, buffering %, error code and the server name. If a stream fails in one engine,
try the other and note which one works.

**When something fails**: photograph the whole error card (its text and the debug line) with your phone. Failures
are also added to `player.log` in the app data folder, next to `crash.log`
(`/opt/usr/home/owner/apps_rw/org.aiosflix.tv/data/player.log`; fetch with `sdb pull` as in section 6). It holds
no password, cookie or full link. Watch-sync messages go to `watch.log` in the same folder.

**Results that mean a REPLAN** (we reconsider the approach rather than patch it):
- Neither engine plays the demo HLS or the demo MP4.
- Real streams fail in both engines for most titles (not one or two).
- Video plays but FPS stays well under the 1.1 Home numbers or stutters badly with both engines.
- Remote keys cannot be read at all inside the player (no key name shows).
Anything else (one key missing, a subtitle not shown, slow start) is a normal fix.

Send back: for each play, seconds to first picture, FPS, engine, which keys worked, audio/subtitle results,
resume yes/no, rows yes/no, next episode yes/no, official app yes/no, and photos of any error card.

## 9. TV check for phase 1.3 (captures, compare, FPS)
Goal: photograph each screen at the same moment as the reference video, compare on the PC, note FPS.
Keep `2025 Netflix TV UI.mp4` open on the PC next to the TV.

**9.1 Install the new build**
1. On the PC, in the project folder: `dotnet build AIOSflix.sln -c Release` (makes `dist/AIOSflix.tpk`).
2. Install it as in section 3 (apps2samsung, "Install a file", pick `dist/AIOSflix.tpk`). It replaces the old app;
   the sign-in is kept.
3. Open AIOSflix. Press **Red** (or **1** / **Info**) once: the FPS number appears top-left. Press again to hide it.

**9.2 How a capture works**
Press **Green** (or **2** on remotes without colour keys) on any screen. The app saves
`captures/<screen>-<n>.png` (1920x1080, e.g. `picker-1.png`, `home-3.png`) in its data dir
`/opt/usr/home/owner/apps_rw/org.aiosflix.tv/data/captures/` and shows "Saved <name>" for 2 s.
The FPS overlay is hidden while the capture runs. Write down, for each capture, which moment below it is
(e.g. "home-2 = Top 10 row"); you need it in 9.5.

**9.3 Demo mode: screens and capture moments** (Sign out if needed, then "Try demo")
1. Profile picker, first profile focused, wait 2 s for the backdrop: capture (S-PICKER; video 0-3 s).
2. Move Down to the next profile, wait 2 s: capture (picker backdrop; video 2-4 s).
3. Open a profile. Home shows the billboard at the top; wait until pictures load: capture (S-HOME-BILLBOARD; video 4-11 s).
4. Press Down once to the first row, wait 1 s: capture (S-HOME-ROW; video 11-46 s: focused card with title art
   and badges, metadata and synopsis under it).
5. Press Right twice, wait 1 s: capture (S-HOME-ROW, focus moved).
6. Press Down until the Top 10 row (big outlined numbers): capture (S-HOME-TOP10; video 44-58 s).
7. Press Up until the top bar opens: capture (S-TOPBAR). Check the 4th tab and "My AIOSflix" are shown.
8. Move Right along the tabs: capture once with Shows focused (white pill).

**9.4 Live mode** (Sign out, sign in with your real server)
Repeat steps 1-8 of 9.3. The Top 10 row and badges may be missing in live mode (they come in phase 1.4);
note it, it is not a failure.

**9.5 Get the captures to the PC**
There is no standalone `sdb.exe` (R1.3-005); it ships only with Tizen Studio.
1. Install the Tizen Studio CLI (`web-cli_Tizen_Studio_<version>.exe` from the Tizen Studio download page);
   `sdb` is in `<install>/tools/`.
2. TV in Developer Mode with this PC's IP (section 1); power-cycle the TV fully if connect fails.
3. `sdb connect <tv-ip>:26101` then `sdb devices` (the TV must be listed).
4. `sdb pull /opt/usr/home/owner/apps_rw/org.aiosflix.tv/data/captures/ <captures>/`
Not verified: retail TVs may refuse `sdb pull` from an app's data dir (shell/root are denied on 2024 sets,
R1.3-005). If step 4 says "Permission denied" or "closed", tell Claude: the fallback is an in-app upload of
the captures to a small HTTP receiver on the PC (a later task).

**9.6 Run the compare**
1. The TV already names each capture by the spec id of what had focus (`S-PICKER-1.png`, `S-HOME-BILLBOARD-1.png`,
   `S-HOME-ROW-1.png`, `S-HOME-TOP10-1.png`, `S-TOPBAR-1.png`), so no renaming: the batch runs as-is.
2. In the project folder: `python scripts/ui_compare.py batch <captures> --out <captures>/out`
3. It prints one score per capture (0 = identical) and "batch: N compared, M flagged". Flagged means the
   difference is over the threshold: look at those first.

**9.7 What to compare by eye** (open `out/side-<name>.png`: TV left, video right; `diff-<name>.png` shows
where they differ)
- Position and size of the big blocks: backdrop, focused card, billboard, top bar, row titles.
- Text: size, weight, colour of titles, metadata line, synopsis; title art instead of plain text names.
- Badges (red labels), the Top 10 numerals (outlined, behind the posters), the tab pills.
- Colours and fades (backdrop gradient on the picker, dark tint behind text).
- Motion (watch on the TV beside the video): focus move, row slide, picker to Home, top bar opening;
  same speed and smoothness?
Expected differences, not failures: artwork, logos, names and font (Netflix ones are replaced on purpose,
`docs/ui-spec/ASSETS.md`), and the 5th tab named "My AIOSflix".

**9.8 FPS on each screen**
With the FPS number shown (Red / 1 / Info), note it on each screen of 9.3: at rest, and while holding the
arrow keys (picker Up/Down, Home Left/Right and Up/Down, top bar Left/Right). 60 is the target; write the
lowest number you see while moving.

Send back: the `out` folder (or the flagged side images), the FPS list per screen, and anything that looked
unlike the video, with the step number.

## 10. TV check for phase 1.4 (catalog pages, Continue Watching, speed)
Goal: check Home, Shows and Movies with your real catalogs against the video, see Continue Watching update,
measure FPS and start time, try the app offline, and bring back captures. Keep `2025 Netflix TV UI.mp4` open
on the PC. Write down everything you see, with the step number (e.g. "10.4 step 3: no Top 10 row").

**10.1 Install the new build**
1. On the PC, in the project folder: `dotnet build AIOSflix.sln -c Release` (makes `dist/AIOSflix.tpk`).
2. Install it as in section 3 (apps2samsung, "Install a file", pick `dist/AIOSflix.tpk`). It replaces the old
   app; your sign-in is kept.
3. If you were in demo mode: open the app, Sign out, then sign in with your real server (section 4).
   Every step below is in live mode.

**10.2 Before you start: delete old captures**
Old captures would mix with the new ones. If you pulled them before, empty
`<captures>/` on the PC. On the TV, new captures get the next free number, so old
ones do not get overwritten: only compare the new numbers.

**10.3 FPS and capture keys (same as section 9)**
- **Red** (or **1** / **Info**): show or hide the FPS line top-left. It reads `FPS <n> | p95 <ms> | start <ms>`.
- **Green** (or **2**): capture. The file is named after what has focus (`S-HOME-ROW-1.png`,
  `S-SHOWS-PAGE-1.png`...), so `ui_compare.py batch` reads it with no renaming.

**10.4 Home against the video**
1. Open your profile. Wait until the posters load.
2. Billboard at the top (big picture, title art, buttons): capture (S-HOME-BILLBOARD; video 4-11 s).
3. Press Down. The rows should be: Continue Watching (if you watched something), Next Up (if any), then the
   Top 10 row third (big outlined numbers 1-10 behind the posters), then your catalogs in their order.
   Capture on the first row (S-HOME-ROW; video 11-46 s).
4. Press Down to the Top 10 row: capture (S-HOME-TOP10; video 44-58 s). No Top 10 row at all is fine only
   if none of your catalog names contains "Top 10", "Trending" or "Popular": note it.
5. Press Right a few times on a row: the focused card shows title art and badges, the metadata line and
   synopsis slide in under it. Compare the motion with the video.

**10.5 Tab switch with skeleton**
1. Press Up until the top bar opens: capture (S-TOPBAR). The focused tab has a white pill.
2. Move Right to **Shows** and press OK. Watch closely: grey placeholder shapes (the skeleton) should show
   for a moment, then fade to the Shows page with its own billboard and series rows. Capture once loaded
   (S-SHOWS-PAGE).
3. Back to the top bar, go to **Movies**, press OK: same skeleton, then movie rows. Capture (S-MOVIES-PAGE).
4. Go back to **Home**. Check the switch looks smooth, with no black flash or jump.

**10.6 Play a title, see Continue Watching update**
1. On Home, open any title and play it (section "Try playback" / section 8). Let it play at least 2 minutes.
2. Press Back to stop and return to Home.
3. Without restarting the app, Continue Watching should now be the first row with that title first and a
   red progress bar under it. If the row only appears after a restart, note it.

**10.7 Fast scroll and FPS**
1. Show the FPS line (Red / 1 / Info).
2. On Home, hold Down until you have passed 20 rows (or the last row), then hold Up back to the top.
3. Then hold Right along a long row for about 5 seconds.
4. Write down the lowest FPS you saw while moving, and the p95 number. 60 is the target. Note any stutter
   or posters that stay blank for long.
5. Repeat step 2 on Shows and on Movies.

**10.8 Start time (first and second start)**
1. Close the app completely: Home button, then in the TV's app list close AIOSflix (or turn the TV off and
   on with the remote's power button held for 3 s, to be sure).
2. Open AIOSflix, open your profile, show the FPS line: note the `start <ms>` number (first start).
3. Close it completely again and repeat: note the second `start` number. The second is usually faster
   because catalogs come from the saved copy. Each start is also written to `startup.log` in the app data
   dir (section 6), with "cache hit" or not.

**10.9 Start with the network off**
1. Close the app completely. On the TV: Settings, General, Network, turn Wi-Fi off (or unplug the cable).
2. Open AIOSflix and your profile. Expected: Home shows the rows saved last time (posters may be missing),
   or a clear error message. Not expected: a crash, a black screen, or the app hanging. Note what you see.
3. Turn the network back on and reopen the app: everything loads again.

**10.10 Bring the captures back and compare**
1. Pull the captures as in 9.5 into `<captures>/`.
2. In the project folder: `python scripts/ui_compare.py batch <captures> --out <captures>/out`
3. Look first at the flagged ones; open `out/side-<name>.png` (TV left, video right). What to look at: 9.7.

Send back: the `out` folder (or the flagged side images), photos of anything wrong, the FPS numbers from 10.7,
the two start times from 10.8, what happened in 10.6 and 10.9, all with step numbers.

## 11. TV check for phase 1.5 (title pages)
Goal: open the new title page from every way in, compare it with the video, rate a title, play from it, and
bring back captures. Keep `2025 Netflix TV UI.mp4` open on the PC (title page: the part after a card is opened).
Write down everything you see with the step number (e.g. "11.5 step 2: wrong episode").

**11.1 Install the new build**
1. On the PC, in the project folder: `dotnet build AIOSflix.sln -c Release` (makes `dist/AIOSflix.tpk`).
2. Install it as in section 3 (apps2samsung, "Install a file", pick `dist/AIOSflix.tpk`). Sign-in is kept.
3. Use live mode (your real server), not demo. Empty `<captures>/` on the PC (see 10.2).
Keys as in 10.3: **Red** (or **1** / **Info**) shows the FPS line, **Green** (or **2**) captures.

**11.2 Open the title page from each billboard and from a card**
1. Home: on the billboard press Right to **More Info**, then OK. The title page opens (big picture, title art,
   meta line, synopsis, buttons). Press Back: you are on Home again.
2. Top bar, **Shows**, OK; on its billboard do the same (More Info, OK, Back). Then **Movies**, the same.
3. On Home press Down to a catalog row (not Continue Watching), move Right to any card, press OK: the title
   page of that card opens. Also try one card of the Top 10 row.
4. On a Continue Watching or Next Up card, OK still plays at once (on purpose); its title page opens from
   the billboard's More Info only when that title is on the billboard.

**11.3 Check the title page against the video**
1. Open a series. Wait until the picture and text load. Compare with the video: title art top-left, grey meta
   line (year, seasons, rating), 3 lines of synopsis, cast line, the three round icons, then the buttons
   (Play white when focused, Episodes & More, More Like This).
2. Capture (S-DETAIL; the file is `S-DETAIL-<n>.png`).
3. Show the FPS line: note the number at rest and while moving Up/Down on the buttons. 60 is the target.
4. Open a movie too: there is no Episodes & More button, the rest is the same.

**11.4 Episodes & More and More Like This**
1. On a series, go to **Episodes & More**, OK. Left: small logo, seasons; right: episode list with pictures,
   "Episode n", title, synopsis, runtime; the focused picture has a white ring. Move Down past 4 episodes:
   the list scrolls. Move Left to the seasons and pick another season.
2. Capture (S-DETAIL-EPISODES; file `S-DETAIL-EPISODES-<n>.png`). Press Back: you are on the title page.
3. Go to **More Like This**, OK: a heading and a grid of 4 posters per line. OK on a poster: that title
   replaces the page. Back returns to the title before, Back again closes the grid. Capture (S-DETAIL-SIMILAR).
   An empty grid, or titles that are not similar at all, is worth a note.

**11.5 Rate a title, see it stay after a restart**
1. On the title page press Up to the round icons (Not for me, Like, Love). Pick **Like** with OK: the icon
   fills. Note which one you picked.
2. Close the app completely (as in 10.8 step 1), open it again, open the same title: the same icon must
   still be filled. If it is empty, note it.

**11.6 Play from the title page**
1. On a series you have half watched, press **Play**: the player must start at the right episode and at the
   point where you stopped (or the next episode if that one was finished).
2. Back to the title page, Episodes & More, pick a different episode, OK: that episode plays from its
   start (or from its own resume point).
3. A movie: Play starts it (from the resume point if you watched part of it).
4. After the player, press Back to the title page, then Back again: you must land on Home on the same card
   you opened, with Continue Watching updated.

**11.7 Bring the captures back and compare**
1. Pull the captures as in 9.5 into `<captures>/`. No renaming: the names are spec ids.
2. In the project folder: `python scripts/ui_compare.py batch <captures> --out <captures>/out`
3. Look at the flagged ones first (`out/side-<name>.png`, TV left, video right; what to look at: 9.7).
   Expected differences: the video's backdrop is a trailer playing, ours is a still picture.

**11.8 Photos of anything wrong**
Anything that looks wrong (cut text, wrong colours, missing pictures, a crash): take a phone photo of the
TV and note the step. After a crash, send `crash.log` (section 6).

**11.9 Still-open checks from earlier phases** (yes/no; do each once if not done yet)
- [ ] Posters and pictures appear at all (the plain image path works), on Home and on the title page. (10.4)
- [ ] Top bar tabs look medium weight (a bit bolder than plain text), not regular. (10.5 step 1)
- [ ] With the network off the app opens and shows the saved rows, no crash or hang. (10.9)
- [ ] Continue Watching updates after playing without a restart. (10.6)
- [ ] FPS while holding arrows on Home, Shows and Movies, and both start times. (10.7, 10.8)
- [ ] Captures of the 1.3/1.4 screens compared with `ui_compare.py batch`. (9.3-9.7, 10.10)
- [ ] Playback of real streams: start, seek, audio and subtitles, resume. (section 8)
- [ ] Morning checklist items still open. (section 7)

Send back: the `out` folder (or the flagged side images), the FPS numbers from 11.3, the photos, the answers
to 11.5, 11.6 and the 11.9 checklist, all with step numbers.
