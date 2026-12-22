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
1. Rename each file to the spec id of its moment (your notes from 9.2), keeping the number:
   `picker-1.png` to `S-PICKER-1.png`, billboard to `S-HOME-BILLBOARD-1.png`, rows to `S-HOME-ROW-1.png`,
   `S-HOME-ROW-2.png`, Top 10 to `S-HOME-TOP10-1.png`, top bar to `S-TOPBAR-1.png`. The compare reads the spec
   from the name (`docs/ui-spec/<id>.json`); a name with no spec stops it with "unknown spec id".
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
