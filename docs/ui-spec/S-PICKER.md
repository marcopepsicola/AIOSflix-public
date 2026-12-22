# S-PICKER (profile picker; includes the preview state)
Source: 2025 Netflix TV UI.mp4, units 1920x1080 (1 src px = 3 units, floor +-3). Spec: `S-PICKER.json` (group `picker`).
Frames: intro f1/f5/f10 (wordmark/heading still sliding in, only profile 1 visible, dim); resting list f50, f60, f80 (layout identical; backdrop fade-in is in progress at f50, complete by f80).
Method: boxes = `m.py bbox` (thresholded pixel bounds on the native 640x360 frame) and `probe --row/--col` edges; every box checked with `overlay S-PICKER` on 3 frames.

## Layout (f50/f60/f80)
- Wordmark `PickerWordmark` [192,54,204,57], red. Heading `PickerHeading` [198,126,192,21] "Choose a Profile", centred under the wordmark (centre x 294 vs 294).
- Focused avatar `PickerFocusedAvatar` [197,169,195,195] outer incl. white border; border 5 units (integral of the edge pixels: 0.35+1+0.25 src px), radius 12. Colour: white, sample (199,270) r0 f60 = #FFF3FF -> #FFFFFF.
- Unfocused avatars 126x126 at x 231, tops 390, 546, 702, 858 (pitch 156; edges from col probe at x 294: 390, 546, 672 bottom of #3), radius 8. Focus scale outer 195/126 = 1.55; the image inside the border is 185/126 = 1.47. Radius scales with it (8 -> 12).
- Focused slot is taller: focused bottom 364 -> next top 390 (gap 26). The avatar column is centred on x 294 (focused x 197..392).
- Name `PickerName` [423,249,105,36] "Brian": cap height 33-36 -> 46 px (cap/0.727), white, weight 700 (isolated B stem integral 6.2 units = 0.134 em).
- Pencil `PickerPencil` [120,246,33,36], thin outline, left of the focused avatar, vertically centred on it; stroke #BDBDBD (max in box; thin so true colour a bit brighter).
- Heading size 28 (ascender-to-baseline 21 = 0.757 em), weight 500 (stem integral 0.12 em, thin text), colour max #A6A6A6.

## Preview state (backdrop, f60/f80)
- Backdrop `PickerBackdrop` [0,0,1920,1080] full-bleed show art. Left black ramp `PickerFadeLeft` [400,0,600,1080]: opaque #060606 left of x~400, alpha falls to 0 by x~1000 (column-mean luminance of the top strip rises linearly 12 -> ~60 over 420..960). Bottom ramp `PickerFadeBottom` [0,780,1920,300]: darkens to #060606 by y~1000 (row means 25 at 690 -> 12 at 930 -> 8 at 1020). Both are indicative +-100 units (content varies).
- Featured title art `PickerFeatureTitle` [1230,777,597,57] (right aligned at x 1827; thin white logotype, f60 x1230, f80 x1233). Series tag `PickerFeatureTag` [1710,744,117,24]: small red N + "SERIES" spaced caps (cap 12 -> 16 px).
- Genres `PickerFeatureGenres` [1449,876,378,27] "Soapy . Emotional . Teen" right aligned x 1827, 28 px, 400, small round dot separators; colour max #F0E5E1 (f80; ~white at 90%).
- "Watch Season 3 Now" `PickerFeatureWatch` [1530,945,294,21] right aligned x 1824, 28 px, 700 (visibly bolder than genres), max #E9E2DF.
- Vertical rhythm right block: title 777..834, genres 876..903, watch 945..966.

## Intro (f1..f10, then slides up to final over f10..f35)
Wordmark [192,114,204,57], heading [198,186,192,21], only avatar 1 [231,234,126,126] at 20-30 % brightness; wordmark/heading rise 60 units while the list expands (f20: wordmark y 84, f30: 54). Wordmark colour sample (294,66) f60 = #FF0A0F.

## Substitutions
Own AIOSflix wordmark for the Netflix wordmark and the red N in the series tag; own (original) avatars; Inter (OFL, R1.3-003; Geist fallback) for Netflix Sans; own pencil glyph; featured title art = the show's own art from the backend or text.

## Uncertain
Border 5 +-3 (blur); radii +-3; weights +-1 step (stem integrals only clean on isolated stems); fade positions +-100; text colours are max-pixel of thin text (true colour brighter). Heading weight/colour: frame f1 shows it brighter than f60 (fade). Theme.cs guesses (PickerBorder 3, PickerAvatarSize 126, PickerPitch 156, PickerNameSize 44, PickerHeadingSize 24) are close: heading 28, border 5, name 46 differ.
