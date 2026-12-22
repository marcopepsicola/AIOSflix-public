namespace AIOSflix.Tv.Ui
{
    /// <summary>
    /// Layout numbers in 1920x1080 units, measured from "2025 Netflix TV UI.mp4" (640x360 source, x3, so +-3 px).
    /// Frames: frames/f<N>.png = video second N-1 (ffmpeg fps=1, scaled to 1920x1080).
    /// Boxes are (x, y, w, h); colours 0xRRGGBB; sizes are pixel heights of the font (text px, not NUI PointSize).
    /// </summary>
    public static class Theme
    {
        // ---- Profile picker (docs/ui-spec/S-PICKER.json; tagged lines are checked by scripts/ui_compare.py check-theme) ----
        public const int PickerBg = 0x060606;                                 // spec: S-PICKER.PickerBg
        public static readonly int[] PickerWordmark = { 192, 54, 204, 57 };   // spec: S-PICKER.PickerWordmark // was { 190, 55, 210, 55 }
        public static readonly int[] PickerHeading = { 198, 126, 192, 21 };   // spec: S-PICKER.PickerHeading // was { 190, 122, 210, 30 }
        public const int PickerHeadingSize = 28;                              // spec: S-PICKER.PickerHeadingSize // was 24
        public const int PickerHeadingText = 0xA6A6A6;                        // spec: S-PICKER.PickerHeadingText
        public static readonly int[] PickerFocusedAvatar = { 197, 169, 195, 195 }; // spec: S-PICKER.PickerFocusedAvatar // was { 198, 171, 194, 194 }
        public const int PickerAvatarSize = 126;                              // spec: S-PICKER.PickerAvatarSize
        public const int PickerAvatarX = 231;                                 // spec: S-PICKER.PickerAvatarX
        public const int PickerFirstY = 169;                                  // spec: S-PICKER.PickerFocusedY // was 171
        public const int PickerPitch = 156;                                   // spec: S-PICKER.PickerAvatarPitch
        public const int PickerFocusGap = 26;                                 // S-PICKER: focused bottom 364 -> next top 390 // was 25
        public const int PickerBorder = 5;                                    // S-PICKER values.PickerFocusBorder = 5 (not tagged: same key exists in colours and check-theme reads colours first) // was 3
        public const int PickerRadius = 8;                                    // spec: S-PICKER.PickerAvatarRadius
        public const int PickerFocusedRadius = 12;                            // spec: S-PICKER.PickerFocusedRadius
        public static readonly int[] PickerPencil = { 120, 246, 33, 36 };     // spec: S-PICKER.PickerPencil // was { 118, 246, 36, 36 }; edit glyph, inert in 1.1
        public const int PickerPencilStroke = 0xBDBDBD;                       // spec: S-PICKER.PickerPencilStroke
        public static readonly int[] PickerName = { 423, 249, 105, 36 };      // spec: S-PICKER.PickerName
        public const int PickerNameSize = 46;                                 // spec: S-PICKER.PickerNameSize // was 44
        public const int PickerNameText = 0xFFFFFF;                           // spec: S-PICKER.PickerNameText
        public static readonly int[] PickerAvatar2 = { 231, 390, 126, 126 };  // spec: S-PICKER.PickerAvatar2
        public static readonly int[] PickerAvatar3 = { 231, 546, 126, 126 };  // spec: S-PICKER.PickerAvatar3
        public static readonly int[] PickerAvatar4 = { 231, 702, 126, 126 };  // spec: S-PICKER.PickerAvatar4
        public static readonly int[] PickerAvatar5 = { 231, 858, 126, 126 };  // spec: S-PICKER.PickerAvatar5
        public static readonly int[] PickerBackdrop = { 0, 0, 1920, 1080 };   // spec: S-PICKER.PickerBackdrop // was { 640, 0, 1280, 720 }
        public static readonly int[] PickerFadeLeft = { 400, 0, 600, 1080 };  // spec: S-PICKER.PickerFadeLeft: opaque left of x400, alpha 0 by x1000
        public static readonly int[] PickerFadeBottom = { 0, 780, 1920, 300 }; // spec: S-PICKER.PickerFadeBottom: alpha ramps over y780..1000, opaque y1000..1080
        public const int PickerFadeColour = 0x060606;                         // spec: S-PICKER.PickerFadeColour
        public const int PickerFadeStartX = 400;                              // spec: S-PICKER.PickerFadeStartX
        public const int PickerFadeEndX = 1000;                               // spec: S-PICKER.PickerFadeEndX
        public const int PickerBottomFadeStartY = 780;                        // spec: S-PICKER.PickerBottomFadeStartY
        public const int PickerBottomFadeEndY = 1000;                         // spec: S-PICKER.PickerBottomFadeEndY
        public const int PickerGradientStrips = 15;                           // T8: left ramp = 15 strips of falling alpha (no gradient asset in API 8 views) // was 16
        public const int PickerGradientStripW = 40;                           // T8: 15 x 40 = 600 px ramp x400..1000 // was 40 (16 strips)
        public const int PickerBottomStrips = 11;                             // T8: bottom ramp = 11 strips of rising alpha
        public const int PickerBottomStripH = 20;                             // T8: 11 x 20 = 220 px ramp y780..1000
        public static readonly int[] PickerFeatureTag = { 1710, 744, 117, 24 };    // spec: S-PICKER.PickerFeatureTag
        public static readonly int[] PickerFeatureTitle = { 1230, 777, 597, 57 };  // spec: S-PICKER.PickerFeatureTitle
        public static readonly int[] PickerFeatureGenres = { 1449, 876, 378, 27 }; // spec: S-PICKER.PickerFeatureGenres
        public static readonly int[] PickerFeatureWatch = { 1530, 945, 294, 21 };  // spec: S-PICKER.PickerFeatureWatch
        public const int PickerFeatureRight = 1827;                           // S-PICKER: right edge of the feature block (title/tag/genres; watch 1824)
        public const int PickerFeatureTitleSize = 48;                         // T8: px of the featured title text (spec = title art box h57); own choice // was 30 (PointSize)
        public const int PickerFeatureTagSize = 16;                           // S-PICKER: tag cap 12 -> 16 px
        public const int PickerGenresSize = 28;                               // spec: S-PICKER.PickerGenresSize // was 18 (PointSize)
        public const int PickerGenresText = 0xF0E5E1;                         // spec: S-PICKER.PickerGenresText
        public const int PickerWatchSize = 28;                                // spec: S-PICKER.PickerWatchSize
        public const int PickerWatchText = 0xE9E2DF;                          // spec: S-PICKER.PickerWatchText
        public const int PickerTitleText = 0xFFFAF6;                          // spec: S-PICKER.PickerTitleText
        public const int PickerViewportBottom = 1040;                         // T4: focused avatar is scrolled up until its bottom is above this (7+ profiles); own choice, bottom margin 40
        public static readonly int[] PickerStatus = { 1230, 1000, 650, 50 }; // T4: loading / error line, bottom right; own choice

        // ---- Sign-in / add-profile forms (T4: sign-in page is not in the video; keyboard copies the video's last search frames, sizes by eye) ----
        public static readonly int[] FormWordmark = { 120, 55, 300, 55 };     // T4: same red wordmark as the picker, moved left
        public static readonly int[] FormTitle = { 120, 130, 700, 60 };      // T4: "Sign In" under the wordmark
        public static readonly int[] KeyboardOrigin = { 120, 250 };           // T4: top-left of the key grid
        public const int KeyW = 84;                                           // T4: one key column; 6 x 84 + 5 x 6 = 534 px grid
        public const int KeyH = 70;                                           // T4: key height; 8 rows x 70 + 7 x 6 = 602 px
        public const int KeyGap = 6;                                          // T4
        public const int KeyLabelSize = 19;                                   // T4: NUI PointSize
        public const int FormX = 800;                                         // T4: right panel left edge
        public const int FormY = 250;                                         // T4: first field caption top
        public const int FormW = 800;                                         // T4: field / button width
        public const int FieldCaptionH = 30;                                  // T4: grey caption above each field
        public const int FieldH = 70;                                         // T4: field box height
        public const int FieldGap = 24;                                       // T4: gap after a field
        public const int ButtonH = 70;                                        // T4: button height
        public const int ButtonGap = 20;                                      // T4
        public const int FormRing = 3;                                        // T4: focus ring thickness (white parent view + inset child; API 8 has no View border)
        public const int FieldTextSize = 22;                                  // T4: NUI PointSize in fields and buttons
        public const int FieldVisibleChars = 36;                              // T4: longer text shows its tail so the end stays visible
        public static readonly int[] FormStatus = { 800, 830, 800, 160 };     // T4: error / progress text under the buttons
        public const int FieldFill = 0x141414;                                // T4: field inside colour
        public const int FieldRing = 0x333333;                                // T4: unfocused field ring
        public const int KeyFill = 0x262626;                                  // T4: key / button colour
        public const int ErrorText = 0xFF6B6B;                                // T4: error message colour

        // ---- Home: top bar (docs/ui-spec/S-TOPBAR.json; tagged lines are checked by scripts/ui_compare.py check-theme) ----
        public const int TopBarCenterY = 68;                                  // spec: S-TOPBAR.TopBarCentreYRest
        public static readonly int[] TopAvatar = { 66, 45, 51, 51 };          // spec: S-TOPBAR.TopAvatar // was { 66, 46, 50, 50 }
        public static readonly int[] TopCaret = { 138, 69, 9, 6 };            // spec: S-TOPBAR.TopCaret // was { 124, 66, 12, 8 }
        public static readonly int[] TopSearchRest = { 558, 51, 27, 30 };     // spec: S-TOPBAR.TopSearchRest // was TopSearch { 557, 53, 30, 30 }
        public static readonly int[] TopSearchFocus = { 480, 51, 36, 36 };    // spec: S-TOPBAR.TopSearchFocus
        public static readonly int[] TopPillRest = { 609, 36, 136, 63 };      // spec: S-TOPBAR.TopPillRest // was TopSelectedPill { 610, 37, 132, 62 }
        public static readonly int[] TopPillFocus = { 542, 33, 159, 75 };     // spec: S-TOPBAR.TopPillFocus
        public static readonly int[] TopTabHomeRest = { 642, 60, 69, 18 };    // spec: S-TOPBAR.TopTabHomeRest
        public static readonly int[] TopTabShowsRest = { 780, 57, 75, 21 };   // spec: S-TOPBAR.TopTabShowsRest
        public static readonly int[] TopTabMoviesRest = { 927, 60, 81, 18 };  // spec: S-TOPBAR.TopTabMoviesRest
        public static readonly int[] TopTabGamesRest = { 1080, 57, 78, 21 };  // spec: S-TOPBAR.TopTabGamesRest (4th tab, label per HomeText.FourthTabLabel)
        public static readonly int[] TopTabMyRest = { 1230, 60, 114, 21 };    // spec: S-TOPBAR.TopTabMyRest ("My AIOSflix" is about 10 % wider, see TopTabMyWidePct)
        public static readonly int[] TopTabHomeFocus = { 582, 60, 81, 24 };   // spec: S-TOPBAR.TopTabHomeFocus
        public static readonly int[] TopTabShowsFocus = { 747, 60, 90, 24 };  // spec: S-TOPBAR.TopTabShowsFocus
        public static readonly int[] TopTabMoviesFocus = { 921, 60, 96, 24 }; // spec: S-TOPBAR.TopTabMoviesFocus
        public static readonly int[] TopTabGamesFocus = { 1101, 60, 96, 24 }; // spec: S-TOPBAR.TopTabGamesFocus
        public static readonly int[] TopTabMyFocus = { 1281, 60, 135, 27 };   // spec: S-TOPBAR.TopTabMyFocus
        public static readonly int[][] TopTabRest = { TopTabHomeRest, TopTabShowsRest, TopTabMoviesRest, TopTabGamesRest, TopTabMyRest };
        public static readonly int[][] TopTabFocus = { TopTabHomeFocus, TopTabShowsFocus, TopTabMoviesFocus, TopTabGamesFocus, TopTabMyFocus };
        public const int TopTabSizeRest = 24;                                 // spec: S-TOPBAR.TopTabSizeRest // was TopTabSize 26
        public const int TopTabSizeFocus = 28;                                // spec: S-TOPBAR.TopTabSizeFocus
        public const int TopTabGapRest = 72;                                  // spec: S-TOPBAR.TopTabGapRest
        public const int TopTabGapFocus = 84;                                 // spec: S-TOPBAR.TopTabGapFocus
        public const int TopPillPadRest = 33;                                 // spec: S-TOPBAR.TopPillPadRest // was PillPadX 36
        public const int TopPillPadFocus = 40;                                // spec: S-TOPBAR.TopPillPadFocus
        public const int TopPillHRest = 63;                                   // spec: S-TOPBAR.TopPillHRest
        public const int TopPillHFocus = 75;                                  // spec: S-TOPBAR.TopPillHFocus
        public const int TopPillRadiusRest = 32;                              // spec: S-TOPBAR.TopPillRadiusRest
        public const int TopPillRadiusFocus = 38;                             // spec: S-TOPBAR.TopPillRadiusFocus
        public const int TopAvatarRadius = 6;                                 // spec: S-TOPBAR.TopAvatarRadius
        public static readonly int[] TopMark = { 1824, 42, 30, 54 };          // spec: S-TOPBAR.TopNMark (own glyph in the same slot) // was { 1820, 42, 34, 56 }
        public const int PillGrey = 0x2C2C2C;                                 // spec: S-TOPBAR.TopPillRestFill // was 0x3A3A3C
        public const int PillWhite = 0xFFFFFF;                                // spec: S-TOPBAR.TopPillFocusFill
        public const int TopPillFocusText = 0x1D1D1D;                         // spec: S-TOPBAR.TopPillFocusText
        public const int TopTabTextRest = 0xD8D8DA;                           // spec: S-TOPBAR.TopTabTextRest
        public const int TopTabTextFocus = 0xFFFFFF;                          // spec: S-TOPBAR.TopTabTextFocus
        public const int TopTabCharWRest = 16;                                // own choice: glyph width of a 4th-tab label at 24 px (Games 78 / 5 = 15.6)
        public const int TopTabCharWFocus = 19;                               // own choice: same at 28 px (Games 96 / 5)
        public const int TopTabMyWidePct = 110;                               // S-TOPBAR Substitutions: "My AIOSflix" about +10 % over "My Netflix"
        public const int TopMarkSize = 44;                                    // own choice, text px of the red "A"
        public static readonly string[] TopTabNames = { "Home", "Shows", "Movies", "", "My AIOSflix" }; // own wording; slot 3 = FourthTabLabel

        // ---- Home: billboard (docs/ui-spec/S-HOME-BILLBOARD.json) ----
        public static readonly int[] BillboardFrame = { 67, 141, 1793, 771 }; // spec: S-HOME-BILLBOARD.BillboardFrame
        public const int BillboardRadius = 32;                                // spec: S-HOME-BILLBOARD.BillboardRadius
        public const int BillboardFrameBorder = 0x3D3C3F;                     // spec: S-HOME-BILLBOARD.BillboardFrameBorder (1 px ring)
        public const int BillboardBgTop = 0x3C3A4C;                           // spec: S-HOME-BILLBOARD.BillboardBgTop (ambient tint at the top, fixed here)
        public const int BillboardBgBottom = 0x090909;                        // spec: S-HOME-BILLBOARD.BillboardBgBottom
        public static readonly int[] BillboardTitle = { 99, 462, 540, 81 };   // spec: S-HOME-BILLBOARD.BillboardTitle (bottom edge 543)
        public static readonly int[] BillboardMeta = { 102, 582, 459, 21 };   // spec: S-HOME-BILLBOARD.BillboardMeta
        public const int BillboardMetaSize = 24;                              // spec: S-HOME-BILLBOARD.BillboardMetaSize (bold, BillboardMetaWeight 700)
        public const int BillboardMetaText = 0xEEEEEE;                        // spec: S-HOME-BILLBOARD.BillboardMetaText
        public static readonly int[] BillboardSynopsis = { 102, 636, 684, 105 }; // spec: S-HOME-BILLBOARD.BillboardSynopsis
        public const int BillboardSynopsisSize = 25;                          // spec: S-HOME-BILLBOARD.BillboardSynopsisSize
        public const int BillboardSynopsisLine = 39;                          // spec: S-HOME-BILLBOARD.BillboardSynopsisLine
        public const int BillboardSynopsisText = 0xF8F8F3;                    // spec: S-HOME-BILLBOARD.BillboardSynopsisText
        public static readonly int[] BillboardPlay = { 98, 792, 200, 84 };    // spec: S-HOME-BILLBOARD.BillboardPlay
        public static readonly int[] BillboardPlayIcon = { 150, 822, 24, 27 }; // spec: S-HOME-BILLBOARD.BillboardPlayIcon
        public static readonly int[] BillboardPlayLabel = { 195, 822, 57, 27 }; // spec: S-HOME-BILLBOARD.BillboardPlayLabel
        public static readonly int[] BillboardMore = { 313, 792, 225, 84 };   // spec: S-HOME-BILLBOARD.BillboardMore
        public static readonly int[] BillboardMoreLabel = { 360, 825, 129, 21 }; // spec: S-HOME-BILLBOARD.BillboardMoreLabel
        public const int BillboardButtonRadius = 42;                          // spec: S-HOME-BILLBOARD.BillboardButtonRadius
        public const int BillboardButtonSize = 27;                            // spec: S-HOME-BILLBOARD.BillboardButtonSize
        public const int BillboardPlayFill = 0xFFFFFF;                        // spec: S-HOME-BILLBOARD.BillboardPlayFill
        public const int BillboardPlayText = 0x0B0B0B;                        // spec: S-HOME-BILLBOARD.BillboardPlayText
        public const int BillboardMoreFill = 0x606162;                        // spec: S-HOME-BILLBOARD.BillboardMoreFill
        public const int BillboardMoreText = 0xFFFFFF;                        // spec: S-HOME-BILLBOARD.BillboardMoreText
        public const int BillboardH = 940;                                    // own choice: the billboard layer covers y 0..940; the peek row title (945) and posters (998) stay visible below
        public const int BillboardTitleSize = 56;                             // own choice: styled title when the item has no logo (spec title art box h 81)
        public const int BillboardFocusRing = 4;                              // own choice: white ring around the focused pill (spec gives no focused look)
        public const int BillboardShadeStrips = 8;                            // own choice: left-to-right black strips keep the text readable on any backdrop
        public const int BillboardShadeW = 1000;                              // own choice: width of the shade from the frame's left edge
        public const float BillboardShadeMax = 0.85f;                         // own choice: opacity of the leftmost strip
        public const int BillboardTintStrips = 6;                             // own choice: strips of BillboardBgTop fading out below the top
        public const int BillboardTintH = 300;                                // own choice: height of that tint

        // ---- Title page (docs/ui-spec/S-DETAIL.json) ----
        public static readonly int[] DetailBackdrop = { 0, 0, 1920, 1080 };   // spec: S-DETAIL.DetailBackdrop
        public static readonly int[] DetailSeriesTag = { 69, 48, 147, 36 };   // spec: S-DETAIL.DetailSeriesTag
        public static readonly int[] DetailTitleArt = { 72, 93, 561, 111 };   // spec: S-DETAIL.DetailTitleArt
        public static readonly int[] DetailMeta = { 72, 228, 447, 30 };       // spec: S-DETAIL.DetailMeta
        public static readonly int[] DetailRating = { 72, 267, 42, 27 };      // spec: S-DETAIL.DetailRating (age rating chip: not shown, no data)
        public static readonly int[] DetailAdvisory = { 129, 273, 36, 18 };   // spec: S-DETAIL.DetailAdvisory (not shown, no data)
        public static readonly int[] DetailSynopsis = { 72, 318, 792, 105 };  // spec: S-DETAIL.DetailSynopsis
        public static readonly int[] DetailCast = { 72, 450, 543, 18 };       // spec: S-DETAIL.DetailCast
        public static readonly int[] DetailIconDislike = { 108, 516, 30, 39 };// spec: S-DETAIL.DetailIconDislike
        public static readonly int[] DetailIconLike = { 198, 516, 30, 39 };   // spec: S-DETAIL.DetailIconLike
        public static readonly int[] DetailIconLove = { 282, 516, 36, 39 };   // spec: S-DETAIL.DetailIconLove
        public static readonly int[] DetailPlayPill = { 68, 580, 570, 63 };   // spec: S-DETAIL.DetailPlayPill
        public static readonly int[] DetailPlayIcon = { 108, 597, 27, 30 };   // spec: S-DETAIL.DetailPlayIcon
        public static readonly int[] DetailPlayLabel = { 153, 603, 192, 24 }; // spec: S-DETAIL.DetailPlayLabel
        public static readonly int[] DetailEpisodesPill = { 68, 649, 570, 63 };// spec: S-DETAIL.DetailEpisodesPill
        public static readonly int[] DetailEpisodesIcon = { 99, 666, 36, 27 };// spec: S-DETAIL.DetailEpisodesIcon
        public static readonly int[] DetailEpisodesLabel = { 153, 672, 231, 24 }; // spec: S-DETAIL.DetailEpisodesLabel
        public static readonly int[] DetailMoreIcon = { 99, 735, 36, 27 };    // spec: S-DETAIL.DetailMoreIcon
        public static readonly int[] DetailMoreLabel = { 153, 741, 198, 21 }; // spec: S-DETAIL.DetailMoreLabel
        public const int DetailBgLeft = 0x060606;                             // spec: S-DETAIL.DetailBgLeft
        public const int DetailMetaText = 0x9E9E9E;                           // spec: S-DETAIL.DetailMetaText
        public const int DetailSynopsisText = 0xAEAEAE;                       // spec: S-DETAIL.DetailSynopsisText
        public const int DetailCastText = 0x838383;                           // spec: S-DETAIL.DetailCastText
        public const int DetailIconStroke = 0xAEAEAE;                         // spec: S-DETAIL.DetailIconStroke
        public const int DetailPlayFill = 0xFFFFFF;                           // spec: S-DETAIL.DetailPlayFill
        public const int DetailPlayText = 0x111313;                           // spec: S-DETAIL.DetailPlayText
        public const int DetailEpisodesFill = 0xFFFFFF;                       // spec: S-DETAIL.DetailEpisodesFill
        public const int DetailEpisodesText = 0x111313;                       // spec: S-DETAIL.DetailEpisodesText
        public const int DetailButtonText = 0xB0B0B0;                         // spec: S-DETAIL.DetailButtonText
        public const int DetailMoreDimText = 0x5B5B5B;                        // spec: S-DETAIL.DetailMoreDimText
        public const int DetailRatingFill = 0x4A4A4A;                         // spec: S-DETAIL.DetailRatingFill (age chip, not shown)
        public const int DetailRatingText = 0xC0C0C0;                         // spec: S-DETAIL.DetailRatingText (age chip, not shown)
        public const int DetailTitlePink = 0xE93476;                          // spec: S-DETAIL.DetailTitlePink (the trailer's title colour, not used)
        public const int DetailMetaSize = 24;                                 // spec: S-DETAIL.DetailMetaSize
        public const int DetailMetaWeight = 500;                              // spec: S-DETAIL.DetailMetaWeight (Medium)
        public const int DetailSynopsisSize = 29;                             // spec: S-DETAIL.DetailSynopsisSize
        public const int DetailSynopsisWeight = 400;                          // spec: S-DETAIL.DetailSynopsisWeight (Regular)
        public const int DetailSynopsisLine = 39;                             // spec: S-DETAIL.DetailSynopsisLine
        public const int DetailCastSize = 21;                                 // spec: S-DETAIL.DetailCastSize
        public const int DetailButtonSize = 29;                               // spec: S-DETAIL.DetailButtonSize
        public const int DetailButtonWeight = 500;                            // spec: S-DETAIL.DetailButtonWeight (Medium)
        public const int DetailButtonW = 570;                                 // spec: S-DETAIL.DetailButtonW
        public const int DetailButtonH = 63;                                  // spec: S-DETAIL.DetailButtonH
        public const int DetailButtonPitch = 69;                              // spec: S-DETAIL.DetailButtonPitch
        public const int DetailButtonRadius = 6;                              // spec: S-DETAIL.DetailButtonRadius
        public const int DetailButtonLabelX = 153;                            // spec: S-DETAIL.DetailButtonLabelX
        public const int DetailButtonIconX = 99;                              // spec: S-DETAIL.DetailButtonIconX
        public const int DetailLeftX = 72;                                    // spec: S-DETAIL.DetailLeftX
        public const int DetailShadeW = 1200;                                 // own choice: width of the left shade strips (DetailBgLeft, alpha 1 at x 0 to 0) over the backdrop
        public const int DetailShadeStrips = 12;                              // own choice: number of those strips
        public const int DetailTitleSize = 72;                                // own choice: title as bold text when the item has no logo (spec art box h 111)
        public const int DetailPlayIconSize = 24;                             // own choice: px of the play triangle glyph (as the Home billboard)
        public const int DetailIconRingD = 66;                                // own choice: focused rating icon: white circle diameter, centred on the icon
        public const int DetailIconRingInnerD = 60;                           // own choice: inner DetailBgLeft circle (leaves a 3 px white ring)
        public const int DetailGlyphLineH = 3;                                // own choice: stroke of the Episodes / More glyphs (small Views, so they recolour)
        public const float DetailPlayFadeFrom = 0.67f;                        // own choice: focused Play fill starts here and fades to 1 (spec trace starts at 0, f1645 -> f1646 jumps to 0.72)

        // ---- Episodes (docs/ui-spec/S-DETAIL-EPISODES.json, X-DETAIL-TO-EPISODES.json) ----
        public static readonly int[] EpsTitleArt = { 72, 126, 393, 78 };      // spec: S-DETAIL-EPISODES.EpsTitleArt
        public static readonly int[] EpsMeta = { 72, 234, 219, 24 };          // spec: S-DETAIL-EPISODES.EpsMeta
        public static readonly int[] EpsSeasonRow = { 68, 346, 546, 63 };     // spec: S-DETAIL-EPISODES.EpsSeasonRow
        public static readonly int[] EpsSeasonLabel = { 102, 369, 102, 21 };  // spec: S-DETAIL-EPISODES.EpsSeasonLabel
        public static readonly int[] EpsSeasonCount = { 462, 369, 120, 21 };  // spec: S-DETAIL-EPISODES.EpsSeasonCount (right aligned to x 582)
        public static readonly int[] EpsThumb1 = { 780, 143, 450, 252 };      // spec: S-DETAIL-EPISODES.EpsThumb1
        public static readonly int[] EpsLabel1 = { 804, 354, 111, 21 };       // spec: S-DETAIL-EPISODES.EpsLabel1
        public static readonly int[] EpsTitle1 = { 1272, 186, 144, 21 };      // spec: S-DETAIL-EPISODES.EpsTitle1
        public static readonly int[] EpsSyn1 = { 1269, 231, 558, 87 };        // spec: S-DETAIL-EPISODES.EpsSyn1
        public static readonly int[] EpsRun1 = { 1269, 336, 63, 21 };         // spec: S-DETAIL-EPISODES.EpsRun1
        public const int EpsBg = 0x060606;                                    // spec: S-DETAIL-EPISODES.EpsBg
        public const int EpsSeasonFill = 0x444444;                            // spec: S-DETAIL-EPISODES.EpsSeasonFill
        public const int EpsSeasonText = 0xC2C2C2;                            // spec: S-DETAIL-EPISODES.EpsSeasonText
        public const int EpsSeasonCountText = 0xB2B2B2;                       // src S-DETAIL-EPISODES.colours.EpsSeasonCount (the key is also a box name, so check-theme cannot tag it)
        public const int EpsMetaText = 0x9E9E9E;                              // spec: S-DETAIL-EPISODES.EpsMetaText
        public const int EpsRing = 0xFFFFFF;                                  // spec: S-DETAIL-EPISODES.EpsRing
        public const int EpsTitleText = 0xFFFFFF;                             // spec: S-DETAIL-EPISODES.EpsTitleText
        public const int EpsSynText = 0xA9ABAB;                               // spec: S-DETAIL-EPISODES.EpsSynText
        public const int EpsRunText = 0x6F6F6C;                               // spec: S-DETAIL-EPISODES.EpsRunText
        public const int EpsPitch = 282;                                      // spec: S-DETAIL-EPISODES.EpsPitch
        public const int EpsRingThick = 5;                                    // spec: S-DETAIL-EPISODES.EpsRingThick
        public const int EpsThumbRadius = 12;                                 // spec: S-DETAIL-EPISODES.EpsThumbRadius
        public const int EpsSeasonRadius = 6;                                 // spec: S-DETAIL-EPISODES.EpsSeasonRadius
        public const int EpsTitleSize = 29;                                   // spec: S-DETAIL-EPISODES.EpsTitleSize
        public const int EpsSynSize = 25;                                     // spec: S-DETAIL-EPISODES.EpsSynSize
        public const int EpsSynLine = 33;                                     // spec: S-DETAIL-EPISODES.EpsSynLine
        public const int EpsRunSize = 25;                                     // spec: S-DETAIL-EPISODES.EpsRunSize
        public const int EpsLabelSize = 29;                                   // spec: S-DETAIL-EPISODES.EpsLabelSize
        public const int EpsSeasonLabelSize = 29;                             // spec: S-DETAIL-EPISODES.EpsSeasonLabelSize
        public const int EpsMetaSize = 24;                                    // spec: S-DETAIL-EPISODES.EpsMetaSize
        public const int EpsSeasonPitch = 69;                                 // own choice: pitch of the season rows (EpsSeasonLabel 369 to EpsTrailersLabel 438)
        public const int EpsLabelText = 0xEEEEEE;                            // own choice: "Episode n" label colour (the spec measures ~#EEE)
        public const int EpsPanelRing = 4;                                    // own choice: white ring around the season row while the season column has the focus (spec shows none)
        public const int EpsRingRadius = 14;                                  // own choice: radius of the focus ring (the spec says ~14, not measured)
        public const int EpsSeasonCountSize = 24;                             // own choice: season count text (spec box 120 wide fits "6 episodes" at about 24 px)
        public const int EpsRows = 4;                                         // own choice: row views in the pool (4 rows reach the screen bottom: thumb tops 143, 425, 707, 989)
        public const int EpsFocusSlots = 3;                                   // own choice: the focus stays in the first 3 slots; the list scrolls by one row beyond (the 4th row is cut by the screen)
        public const int EpsBarInset = 12;                                    // own choice: progress bar inset from the thumb's side edges (its rounded corners)
        // X-DETAIL-TO-EPISODES: no slide; the page appears in steps (shorts <= 40 ms), Back fades the content out
        public const int DetailToEpisodesLogoAppearDelayMs = 360;             // spec: X-DETAIL-TO-EPISODES.LogoAppearDelayMs
        public const int DetailToEpisodesPanelAppearDelayMs = 600;            // spec: X-DETAIL-TO-EPISODES.PanelAppearDelayMs
        public const int DetailToEpisodesListRowsAppearDelayMs = 960;         // spec: X-DETAIL-TO-EPISODES.ListRowsAppearDelayMs
        public const int DetailToEpisodesStepMs = 40;                         // src X-DETAIL-TO-EPISODES.md LogoAppear / PanelAppear / ListRowsAppear: short, <= 40 ms
        public const int DetailToEpisodesBackFadeMs = 476;                    // spec: X-DETAIL-TO-EPISODES.BackDetailFadeOutMs
        public const int DetailToEpisodesBackFadeDelayMs = 8;                 // spec: X-DETAIL-TO-EPISODES.BackDetailFadeOutDelayMs
        public static readonly float[] DetailToEpisodesBackFadeCurve = { 0.27f, 0.50f, 0f, 0.66f }; // src X-DETAIL-TO-EPISODES.curves.BackDetailFadeOut
        public static readonly float[] DetailToEpisodesStepCurve = { 0.71f, 0.44f, 0.31f, 0.63f };  // src X-DETAIL-TO-EPISODES.curves.BannerDim (the shorts assume it)

        // ---- More Like This grid (T6; not in the video: S-SEARCH poster card, docs/ui-spec/S-SEARCH.json) ----
        public const int SimilarBg = 0x060606;                                // spec: S-SEARCH.SearchBg
        public static readonly int[] SimilarHeading = { 567, 159, 642, 30 };  // spec: S-SEARCH.SearchRecTitle
        public const int SimilarHeadingSize = 41;                             // spec: S-SEARCH.SearchRecTitleSize
        public const int SimilarHeadingText = 0xFCFCFC;                       // spec: S-SEARCH.SearchRecTitleText
        public static readonly int[] SimilarPoster1 = { 565, 231, 297, 416 }; // spec: S-SEARCH.SearchPoster1
        public const int SimilarPosterW = 297;                                // spec: S-SEARCH.SearchPosterW
        public const int SimilarPosterH = 416;                                // spec: S-SEARCH.SearchPosterH
        public const int SimilarPitchX = 306;                                 // spec: S-SEARCH.SearchPosterPitchX
        public const int SimilarPitchY = 424;                                 // spec: S-SEARCH.SearchPosterPitchY
        public const int SimilarCols = 4;                                     // spec: S-SEARCH.SearchPosterCols
        public const int SimilarRadius = 12;                                  // spec: S-SEARCH.SearchPosterRadius
        public const int SimilarRing = 4;                                     // own choice: white focus ring around the card (S-SEARCH has no poster focus; same white as the episode ring)
        public const int SimilarRows = 2;                                     // own choice: grid rows on screen (S-SEARCH shows 2)

        // ---- Shows / Movies pages (docs/ui-spec/S-SHOWS-PAGE.json, S-MOVIES-PAGE.json) ----
        public const int SkelBg = 0x060606;                                   // spec: S-SHOWS-PAGE.ShowsBg
        public const int SkelFill = 0x151515;                                 // spec: S-SHOWS-PAGE.ShowsSkelFill
        public const int SkelTop = 1001;                                      // spec: S-SHOWS-PAGE.ShowsSkelTop
        public const int SkelCardW = 311;                                     // spec: S-SHOWS-PAGE.ShowsSkelCardW
        public const int SkelPitch = 329;                                     // spec: S-SHOWS-PAGE.ShowsSkelPitch
        public const int SkelRadius = 9;                                      // spec: S-SHOWS-PAGE.ShowsSkelRadius
        public static readonly int[] SkelCardX = { 69, 398, 727, 1055, 1383, 1712 }; // own composite of the ShowsSkelCard1..6 boxes (x of each)
        public const int SkelCardH = PosterH;                                 // own choice: cut by the screen bottom (top 1001 + 505 > 1080)
        public static readonly int[] PageBbTagA = { 102, 582, 147, 36 };     // spec: S-SHOWS-PAGE.ShowsTagA
        public static readonly int[] ShowsLogoA = { 102, 627, 567, 162 };    // spec: S-SHOWS-PAGE.ShowsLogoA
        public static readonly int[] ShowsMetaA = { 102, 828, 459, 24 };     // spec: S-SHOWS-PAGE.ShowsMetaA
        public static readonly int[] ShowsTagB = { 102, 330, 147, 36 };      // spec: S-SHOWS-PAGE.ShowsTagB
        public static readonly int[] ShowsLogoB = { 102, 378, 558, 162 };    // spec: S-SHOWS-PAGE.ShowsLogoB
        public static readonly int[] ShowsMetaB = { 102, 582, 459, 21 };     // spec: S-SHOWS-PAGE.ShowsMetaB
        public static readonly int[] ShowsSynopsisB = { 102, 636, 771, 105 }; // spec: S-SHOWS-PAGE.ShowsSynopsisB
        public static readonly int[] ShowsPlayB = { 98, 792, 200, 84 };      // spec: S-SHOWS-PAGE.ShowsPlayB
        public static readonly int[] ShowsMoreB = { 313, 792, 225, 84 };     // spec: S-SHOWS-PAGE.ShowsMoreB
        public static readonly int[] ShowsQuote = { 1320, 819, 501, 57 };    // spec: S-SHOWS-PAGE.ShowsQuote
        public const int ShowsQuoteRadius = 8;                                // spec: S-SHOWS-PAGE.ShowsQuoteRadius
        public const int ShowsBillboardShiftAB = 249;                         // spec: S-SHOWS-PAGE.ShowsBillboardShiftAB
        public const int ShowsAmbientTop = 0x29404B;                          // spec: S-SHOWS-PAGE.ShowsAmbientTop
        public static readonly int[] MoviesLogo = { 102, 579, 408, 210 };    // spec: S-MOVIES-PAGE.MoviesLogo
        public static readonly int[] MoviesMeta = { 102, 828, 435, 24 };     // spec: S-MOVIES-PAGE.MoviesMeta
        public static readonly int[] MoviesBadge = { 1608, 819, 217, 57 };   // spec: S-MOVIES-PAGE.MoviesBadge
        public const int MoviesBadgeRadius = 8;                               // spec: S-MOVIES-PAGE.MoviesBadgeRadius
        public const int MoviesBadgeIcon = 0xFA3A80;                          // spec: S-MOVIES-PAGE.MoviesBadgeIcon
        public const int PageBadgeRight = 1825;                               // own choice: right edge of the badge = MoviesBadge right edge (1608 + 217), by symmetry for the quote
        public const int PageBadgeIconSize = 24;                              // own choice: pink icon tile
        public const int PageBadgeTextSize = 22;                              // own choice: bold white badge text
        public const int PageBadgeCharW = 12;                                 // own choice: text width per char at 22 px bold (BadgeCharW 11 at 20 px)
        public const int PageTagMarkSize = 28;                                // own choice: series tag mark (res/ui/mark.png) square
        public const int PageTagGap = 10;                                     // own choice: mark to "SERIES" label
        public const int PageTagTextSize = 22;                                // own choice: "SERIES" label px
        public const int PageTagText = 0xB3B3B3;                              // own choice: "SERIES" label colour
        public const int PageBbAToBDelayMs = 1800;                            // own choice: S-SHOWS-PAGE A lasts f2068-f2112, trigger unknown
        public const int PageBbAToBMs = 200;                                  // own choice: B fades in f2118-2122 (S-SHOWS-PAGE)
        public static readonly float[] PageBbAToBCurve = { 0f, 0f, 0.58f, 1f }; // own choice: ease-out
        public const int TabSwitchPopMs = 40;                                 // own choice: X-TAB-SWITCH fills are one step <= 80 ms

        // ---- Home: rows (docs/ui-spec/S-HOME-ROW.json, S-HOME-GAMES-ROW.json) ----
        public const int LabelCapInset = 2;                                   // own choice: label box top = cap top - this (the offset the old values had: box 148, cap ~150)
        public const int RowTitleX = 72;                                      // spec: S-HOME-ROW.RowTitleX // was 71
        public const int RowTitleCapTop = 152;                                // spec: S-HOME-ROW.RowTitleCapTop
        public const int RowTitleY = RowTitleCapTop - LabelCapInset;          // 150, was 148
        public const int RowTitleSize = 32;                                   // spec: S-HOME-ROW.RowTitleSize // was 30, bold white
        public static readonly int[] FocusedCard = { 64, 198, 908, 512 };     // spec: S-HOME-ROW.Card // was { 66, 200, 905, 509 }, incl. the border
        public const int CardBorder = 4;                                      // S-HOME-ROW values.CardBorder = 4 (not tagged: same key exists in colours and check-theme reads colours first) // was 3
        public const int CardRadius = 14;                                     // spec: S-HOME-ROW.CardRadius // was 8
        public const int CardImageRadius = 10;                                // spec: S-HOME-ROW.CardImageRadius
        public const int PosterW = 311;                                       // spec: S-HOME-ROW.PosterW // was 310
        public const int PosterH = 505;                                       // spec: S-HOME-ROW.PosterH // was 506
        public const int PosterGap = 18;                                      // spec: S-HOME-ROW.PosterGap
        public const int PosterRadius = 10;                                   // spec: S-HOME-ROW.PosterRadius
        public const int PosterY = 200;                                       // S-HOME-ROW Poster1 y
        public const int PosterFirstX = 988;                                  // S-HOME-ROW Poster1 x // was 990
        public const int MetaCapTop = 734;                                    // spec: S-HOME-ROW.MetaCapTop
        public const int MetaY = MetaCapTop - LabelCapInset;                  // 732, was 730
        public const int MetaSize = 24;                                       // spec: S-HOME-ROW.MetaSize
        public const int SynopsisCapTop = 776;                                // spec: S-HOME-ROW.SynopsisCapTop
        public const int SynopsisW = 1000;                                    // spec: S-HOME-ROW.SynopsisW // was 990
        public const int SynopsisSize = 28;                                   // spec: S-HOME-ROW.SynopsisSize
        public const int SynopsisLine = 39;                                   // spec: S-HOME-ROW.SynopsisLine
        public const int SynopsisMaxLines = 3;                                // spec: S-HOME-ROW.SynopsisMaxLines
        public const int SynopsisText = 0xB3B3B3;                             // spec: S-HOME-ROW.Synopsis
        public static readonly int[] Synopsis = { RowTitleX, SynopsisCapTop - LabelCapInset, SynopsisW, SynopsisLine * SynopsisMaxLines }; // x, y, w, h; was { 70, 768, 990, 120 }
        public const int PeekTitleCapTop = 948;                               // spec: S-HOME-ROW.PeekTitleCapTop
        public const int NextRowTitleY = PeekTitleCapTop - LabelCapInset;     // 946, was 945
        public const int NextRowPosterY = 998;                                // spec: S-HOME-ROW.PeekPosterTop
        public const int NextRowTitleColor = 0x808080;                        // spec: S-HOME-ROW.PeekTitle

        // ---- Home: added in T5.c1 (animation, peek row, card, tabs) ----
        public const int HomeSlideMs = 200;                                   // unused since T11.c1 (Motion X-ROW-FOCUS-MOVE): frames t=15.36-15.52 Left/Right slide + crossfade
        public const int RowSlideMs = 300;                                    // unused since T11.c1 (Motion X-ROW-TO-ROW): frames t=27.0-27.36 Up/Down row slide
        public const int RowPitch = 797;                                      // spec: S-HOME-ROW.RowPitch: focused title -> peek title // was NextRowTitleY - RowTitleY (797)
        public const int PeekPosterX = 67;                                    // spec: S-HOME-ROW.RowLeft // was 66
        public const int PeekPosterY = NextRowPosterY - RowPitch;             // peek poster top inside a row at +RowPitch (= NextRowPosterY)
        public const float PeekOpacity = 1f;                                  // S-HOME-ROW: peek posters are not dimmed, only the title is // was 0.5f
        public const float Opaque = 1f;                                       // full opacity
        public const int PosterViews = 6;                                     // own choice: posters per row view (3 visible + slide margin)
        public const int RowViews = 3;                                        // own choice: above, current, below-peek
        public const int MaxRows = 40;                                        // was 10; plan: first 40 catalogs
        public const int RowTitleW = 1200;                                    // own choice
        public const int CardTitleInset = 24;                                 // own choice: item name inset left / bottom, logo box by eye t=00:12.0
        public const int CardTitleSize = 44;                                  // own choice, text px
        public const int CardTitleH = 56;                                     // own choice
        public const int CardFadeStrips = 8;                                  // own choice: bottom fade = black strips of rising opacity (pattern T4 gradient)
        public const int CardFadeH = 160;                                     // own choice
        public const float CardFadeMax = 0.85f;                               // own choice: opacity of the lowest strip

        // ---- Home: card badges, title art, Top 10 row (T10; docs/ui-spec/S-HOME-ROW.json, S-HOME-TOP10.json) ----
        public const int BadgeH = 54;                                         // spec: S-HOME-ROW.BadgeH
        public const int BadgeRadius = 8;                                     // spec: S-HOME-ROW.BadgeRadius
        public const int BadgeGap = 12;                                       // spec: S-HOME-ROW.BadgeGap
        public const int BadgePadX = 14;                                      // spec: S-HOME-ROW.BadgePadX
        public const int BadgeIconSize = 27;                                  // spec: S-HOME-ROW.BadgeIconSize
        public const int BadgeIconGap = 10;                                   // spec: S-HOME-ROW.BadgeIconGap
        public const int BadgeTextSize = 20;                                  // spec: S-HOME-ROW.BadgeTextSize (bold, BadgeTextWeight 700)
        public const int BadgeRightInset = 20;                                // spec: S-HOME-ROW.BadgeRightInset
        public const int BadgeBottomInset = 26;                               // spec: S-HOME-ROW.BadgeBottomInset
        public const int BadgeText = 0xFFFFFF;                                // spec: S-HOME-ROW.BadgeText
        public const float BadgePillAlpha = 0.7f;                             // S-HOME-ROW colours.BadgePill #B3000000 = black at 0.70 (not an int, not tagged)
        public const int BadgeCharW = 11;                                     // own choice: text width per char at 20 px bold ("#1 in TV Shows" 218 - 28 - 27 - 10 = 153 / 14)
        public const int BadgeIconRadius = 6;                                 // own choice: icon tile corner (spec: own flat icon)
        public const int TitleArtInsetX = 23;                                 // spec: S-HOME-ROW.TitleArtInsetX (from the card's outer left)
        public const int TitleArtBottomInset = 28;                            // spec: S-HOME-ROW.TitleArtBottomInset (from the card's outer bottom)
        public const int TitleArtW = 300;                                     // own choice: logo box (spec art 138..237 wide, 42..99 high; anchor left + bottom)
        public const int TitleArtH = 100;                                     // own choice
        public const int CardTitleW = 520;                                    // own choice: title text stays left of the pills
        public const int Top10CardShift = 128;                                // spec: S-HOME-TOP10.CardRankShiftX
        public const int Top10PosterFirstX = 1246;                            // S-HOME-TOP10: PosterR2 x 1244, PosterNext x 1248
        public const int Top10PosterPitch = 460;                              // spec: S-HOME-TOP10.PosterPitch
        public const int Top10Max = 10;                                       // rows flagged Top 10 show their first 10 items
        public const int NumeralSize = 300;                                   // spec: S-HOME-TOP10.NumeralSize (px; bold, NumeralWeight 700)
        public const int NumeralOutlineW = 4;                                 // S-HOME-TOP10 values.NumeralOutline = 4 (not tagged: same key exists in colours)
        public const int NumeralOutline = 0x7D7D7D;                           // spec: S-HOME-TOP10.NumeralOutline (near the focus)
        public const int NumeralOutlineFar = 0x515151;                        // spec: S-HOME-TOP10.NumeralOutlineFar
        public const int NumeralFill = 0x060606;                              // spec: S-HOME-TOP10.NumeralFill
        public const int NumeralTop = 204;                                    // spec: S-HOME-TOP10.NumeralTop (digit outer top)
        public const int NumeralLeftOfPoster = 117;                           // spec: S-HOME-TOP10.NumeralLeftOfPoster
        public const int NumeralLeftOfCard = 111;                             // S-HOME-TOP10 Numerals: focused numeral left = card left - 111
        public const int NumeralCapInset = 19;                                // own choice: label top = cap top - this (LabelCapInset 2 at 32 px, same ratio at 300), unverified on the TV
        public const int NumeralTenExtra = 70;                                // own choice: "10" is not in the video; it starts this much further left
        public const int NumeralNear = 2;                                     // own choice: this many unfocused numerals use the near outline colour

        // ---- Player: added in T4 (Netflix TV player, own measure) ----
        public const int PlayerW = 1920;                                        // Netflix TV player, own measure: window width
        public const int PlayerH = 1080;                                        // Netflix TV player, own measure: window height
        public static readonly int[] PlayerTopFade = { 0, 0, 1920, 260 };       // Netflix TV player, own measure: top fade box
        public const int PlayerTopFadeStrips = 12;                              // Netflix TV player, own measure: top fade black strips
        public const float PlayerTopFadeMax = 0.75f;                            // Netflix TV player, own measure: top fade opacity at the top edge, falling to 0
        public static readonly int[] PlayerBottomFade = { 0, 640, 1920, 440 };  // Netflix TV player, own measure: bottom fade box
        public const int PlayerBottomFadeStrips = 16;                           // Netflix TV player, own measure: bottom fade black strips
        public const float PlayerBottomFadeMax = 0.9f;                          // Netflix TV player, own measure: bottom fade opacity at the bottom edge, rising from 0
        public static readonly int[] PlayerBack = { 80, 64, 48, 48 };           // Netflix TV player, own measure: back arrow icon
        public static readonly int[] PlayerBackRing = { 68, 52, 72, 72 };       // Netflix TV player, own measure: back arrow focus ring, circle
        public const float PlayerFocusAlpha = 0.25f;                            // Netflix TV player, own measure: white alpha of a focused ring / control pill
        public static readonly int[] PlayerTitle = { 160, 56, 1500, 60 };       // Netflix TV player, own measure: title box
        public const int PlayerTitleSize = 40;                                  // Netflix TV player, own measure: title text px, bold white
        public static readonly int[] PlayerSubTitle = { 160, 114, 1500, 40 };   // Netflix TV player, own measure: second line (series name)
        public const int PlayerSubTitleSize = 28;                               // Netflix TV player, own measure: second line text px, TextSecondary
        public static readonly int[] PlayerTrack = { 80, 892, 1600, 6 };        // Netflix TV player, own measure: progress track
        public const float PlayerTrackAlpha = 0.35f;                            // Netflix TV player, own measure: white alpha of the track
        public const int PlayerDot = 24;                                        // Netflix TV player, own measure: scrubber dot diameter
        public const int PlayerDotFocused = 36;                                 // Netflix TV player, own measure: scrubber dot diameter when the bar is focused
        public const int PlayerDotCenterY = 895;                                // Netflix TV player, own measure: scrubber dot centre y
        public static readonly int[] PlayerRemaining = { 1710, 872, 130, 46 };  // Netflix TV player, own measure: remaining time box
        public const int PlayerRemainingSize = 30;                              // Netflix TV player, own measure: remaining time text px
        public const int PlayerBubbleW = 150;                                   // Netflix TV player, own measure: time bubble width
        public const int PlayerBubbleH = 52;                                    // Netflix TV player, own measure: time bubble height
        public const int PlayerBubbleRadius = 8;                                // Netflix TV player, own measure: time bubble corner radius
        public const int PlayerBubbleGap = 26;                                  // Netflix TV player, own measure: bubble bottom above the track top (bubble top 814)
        public const int PlayerBubbleFill = 0x262626;                           // Netflix TV player, own measure: time bubble colour
        public const float PlayerBubbleAlpha = 0.9f;                            // Netflix TV player, own measure: time bubble alpha
        public const int PlayerBubbleSize = 30;                                 // Netflix TV player, own measure: time bubble text px
        public const int PlayerControlY = 940;                                  // Netflix TV player, own measure: control row top
        public const int PlayerControlH = 76;                                   // Netflix TV player, own measure: control button height
        public const int PlayerControlX = 80;                                   // Netflix TV player, own measure: first control x
        public const int PlayerControlGap = 20;                                 // Netflix TV player, own measure: gap between control buttons
        public const int PlayerControlIcon = 44;                                // Netflix TV player, own measure: control icon size
        public const int PlayerControlIconInset = 16;                           // Netflix TV player, own measure: control icon inset in its button
        public const int PlayerControlIconOnlyW = 76;                           // Netflix TV player, own measure: width of an icon-only button
        public const int PlayerControlLabelSize = 28;                           // Netflix TV player, own measure: control label text px
        public const int PlayerControlLabelGap = 8;                             // Netflix TV player, own measure: label starts at x + IconOnlyW - this
        public const int PlayerControlLabelPad = 24;                            // Netflix TV player, own measure: labelled button width = IconOnlyW + chars x CharW + this
        public const int PlayerControlCharW = 14;                               // Netflix TV player, own measure: average glyph width at the label size
        public const int PlayerControlRadius = 38;                              // Netflix TV player, own measure: focused control pill radius
        public const float PlayerScrimAlpha = 0.4f;                             // Netflix TV player, own measure: black scrim behind a panel
        public static readonly int[] PlayerPanel = { 860, 0, 1060, 1080 };      // Netflix TV player, own measure: side panel box (slides in from x = PlayerW)
        public const int PlayerPanelFill = 0x141414;                            // Netflix TV player, own measure: side panel / error card colour
        public const float PlayerPanelAlpha = 0.96f;                            // Netflix TV player, own measure: side panel / error card alpha
        public const int PlayerPanelSlideMs = 250;                              // Netflix TV player, own measure: panel slide in / out
        public static readonly int[] PlayerPanelCols = { 940, 1400 };           // Netflix TV player, own measure: audio / subtitles column x
        public const int PlayerPanelColW = 420;                                 // Netflix TV player, own measure: two-column width
        public const int PlayerVersionColW = 900;                               // Netflix TV player, own measure: versions column width (x = first column)
        public const int PlayerPanelHeaderY = 110;                              // Netflix TV player, own measure: column header top
        public const int PlayerPanelHeaderH = 50;                               // Netflix TV player, own measure: column header height
        public const int PlayerPanelHeaderSize = 36;                            // Netflix TV player, own measure: column header text px, bold white
        public const int PlayerPanelRowY = 200;                                 // Netflix TV player, own measure: first row top
        public const int PlayerPanelPitch = 64;                                 // Netflix TV player, own measure: row pitch
        public const int PlayerPanelRowH = 56;                                  // Netflix TV player, own measure: row height
        public const int PlayerPanelRowSize = 30;                               // Netflix TV player, own measure: row text px
        public const int PlayerPanelTextInset = 48;                             // Netflix TV player, own measure: row text x inset from the column
        public const int PlayerPanelPillInset = 16;                             // Netflix TV player, own measure: focused row pill starts this far left of the column
        public const int PlayerPanelPillExtra = 20;                             // Netflix TV player, own measure: focused row pill width = column width + this
        public const float PlayerPanelPillAlpha = 0.15f;                        // Netflix TV player, own measure: focused row pill white alpha
        public const int PlayerCheckSize = 28;                                  // Netflix TV player, own measure: check icon size
        public const int PlayerCheckY = 14;                                     // Netflix TV player, own measure: check icon y inside the row
        public static readonly int[] PlayerSpinner = { 912, 492, 96, 96 };      // Netflix TV player, own measure: buffering spinner
        public const int PlayerSpinnerMs = 1000;                                // Netflix TV player, own measure: spinner turn duration
        public static readonly int[] PlayerErrorCard = { 510, 340, 900, 400 };  // Netflix TV player, own measure: error card
        public const int PlayerErrorRadius = 12;                                // Netflix TV player, own measure: error card corner radius
        public const int PlayerErrorPadX = 48;                                  // Netflix TV player, own measure: error card text inset
        public const int PlayerErrorTitleY = 48;                                // Netflix TV player, own measure: error title y in the card
        public const int PlayerErrorTitleSize = 40;                             // Netflix TV player, own measure: error title text px, bold
        public const int PlayerErrorDetailY = 120;                              // Netflix TV player, own measure: error detail y in the card
        public const int PlayerErrorNextY = 170;                                // Netflix TV player, own measure: next version line y in the card
        public const int PlayerErrorTextSize = 28;                              // Netflix TV player, own measure: error detail / next version text px
        public const int PlayerErrorLineH = 44;                                 // Netflix TV player, own measure: error text line height
        public const int PlayerErrorBtnY = 280;                                 // Netflix TV player, own measure: error buttons y in the card
        public const int PlayerErrorBtnH = 72;                                  // Netflix TV player, own measure: error button height
        public const int PlayerErrorBtnW = 240;                                 // Netflix TV player, own measure: error button width
        public const int PlayerErrorBtnGap = 24;                                // Netflix TV player, own measure: error button gap
        public const int PlayerErrorBtnSize = 28;                               // Netflix TV player, own measure: error button text px
        public const int PlayerErrorBtnFill = 0x333333;                         // Netflix TV player, own measure: unfocused error button fill
        public static readonly int[] PlayerSubtitle = { 160, 780, 1600, 220 };  // Netflix TV player, own measure: subtitle label (bottom edge 1000)
        public const int PlayerSubtitleSize = 46;                               // Netflix TV player, own measure: subtitle text px, white
        public const int PlayerSubtitleShift = 200;                             // Netflix TV player, own measure: subtitle label moves up this much while the overlay shows
        public const int PlayerSubtitleShadow = 3;                              // Netflix TV player, own measure: subtitle shadow offset x and y
        public const float PlayerSubtitleShadowAlpha = 0.9f;                    // Netflix TV player, own measure: subtitle shadow black alpha
        public const int PlayerFadeMs = 300;                                    // Netflix TV player, own measure: overlay fade in / out
        public const int PlayerUiTickMs = 100;                                  // Netflix TV player, own measure: overlay refresh tick
        public const int PlayerMessageMs = 4000;                                // Netflix TV player, own measure: transient message (no next episode) duration
        public static readonly int[] PlayerMessage = { 160, 440, 1600, 200 };   // Netflix TV player, own measure: centre message box ("The end")
        public const int PlayerMessageSize = 30;                                // Netflix TV player, own measure: centre message text px
        public static readonly int[] PlayerDebug = { 40, 20, 1400, 40 };        // Netflix TV player, own measure: debug line box (FPS key)
        public const int PlayerDebugSize = 22;                                  // Netflix TV player, own measure: debug line text px
        public static readonly int[] PlayerNextCard = { 1180, 700, 580, 120 }; // Netflix TV player, own measure: "Next episode in N s" card, bottom-right above the controls
        public const int PlayerNextSize = 32;                                   // Netflix TV player, own measure: next-episode card text px
        public const int PlayerNextSeconds = 10;                                // plan T5: countdown before the next episode starts by itself
        public const int ProgressBarH = 8;                                      // own measure: red watch-progress bar height under a poster / card
        public const int ProgressTrack = 0x404040;                              // own measure: bar track behind the red progress

        // ---- Motion (docs/ui-spec/X-*.json values / curves; Ms and DelayMs tagged lines are checked by scripts/ui_compare.py check-theme) ----
        /// <summary>Measured cubic-bezier as an NUI AlphaFunction (x1, y1, x2, y2). Property names in AnimateTo are the C# PascalCase ones ("PositionX", "PositionY", "Opacity"):
        /// Tizen.NUI.xml documents View.PositionX/PositionY/Opacity under those names and Animation.AnimateTo(View, string, object, ...) takes the property name as is; the xml has no remark on casing, so the TV is the last check.</summary>
        public static Tizen.NUI.AlphaFunction Alpha(float[] c) { return new Tizen.NUI.AlphaFunction(new Tizen.NUI.Vector2(c[0], c[1]), new Tizen.NUI.Vector2(c[2], c[3])); }

        public const int ImageFadeInMs = 200;                                 // own choice: a downloaded image fades in over this long (ease-out), UiKit.ShowImage

        // X-ROW-FOCUS-MOVE
        public const int RowFocusMoveStripSlideMs = 279;                      // spec: X-ROW-FOCUS-MOVE.StripSlideMs
        public const int RowFocusMoveCardFadeMs = 197;                        // spec: X-ROW-FOCUS-MOVE.CardFadeMs
        public const int RowFocusMoveTitleArtFadeMs = 196;                    // spec: X-ROW-FOCUS-MOVE.TitleArtFadeMs
        public const int RowFocusMoveMetaFadeMs = 307;                        // spec: X-ROW-FOCUS-MOVE.MetaFadeMs
        public const int RowFocusMoveSynopsisFadeMs = 311;                    // spec: X-ROW-FOCUS-MOVE.SynopsisFadeMs
        public const int RowFocusMoveMetaSlideMs = 252;                       // spec: X-ROW-FOCUS-MOVE.MetaSlideMs
        public const int RowFocusMoveStripSlideDelayMs = 23;                  // spec: X-ROW-FOCUS-MOVE.StripSlideDelayMs
        public const int RowFocusMoveCardFadeDelayMs = 0;                     // spec: X-ROW-FOCUS-MOVE.CardFadeDelayMs
        public const int RowFocusMoveTitleArtFadeDelayMs = 23;                // spec: X-ROW-FOCUS-MOVE.TitleArtFadeDelayMs
        public const int RowFocusMoveMetaFadeDelayMs = 8;                     // spec: X-ROW-FOCUS-MOVE.MetaFadeDelayMs
        public const int RowFocusMoveSynopsisFadeDelayMs = 7;                 // spec: X-ROW-FOCUS-MOVE.SynopsisFadeDelayMs
        public const int RowFocusMoveMetaSlideDelayMs = 41;                   // spec: X-ROW-FOCUS-MOVE.MetaSlideDelayMs
        public static readonly float[] RowFocusMoveStripSlideCurve = { 0.07f, 0.61f, 0f, 1.01f };   // src X-ROW-FOCUS-MOVE.curves.StripSlide
        public static readonly float[] RowFocusMoveCardFadeCurve = { 1f, 1.49f, 0.92f, 0.71f };     // src X-ROW-FOCUS-MOVE.curves.CardFade
        public static readonly float[] RowFocusMoveTitleArtFadeCurve = { 0f, 0.58f, 0f, 0.26f };    // src X-ROW-FOCUS-MOVE.curves.TitleArtFade
        public static readonly float[] RowFocusMoveMetaFadeCurve = { 0f, 0.37f, 0.59f, 0.91f };     // src X-ROW-FOCUS-MOVE.curves.MetaFade
        public static readonly float[] RowFocusMoveSynopsisFadeCurve = { 0f, 0.71f, 0.95f, 1.02f }; // src X-ROW-FOCUS-MOVE.curves.SynopsisFade
        public static readonly float[] RowFocusMoveMetaSlideCurve = { 0f, 0.4f, 0f, 0.88f };        // src X-ROW-FOCUS-MOVE.curves.MetaSlide
        public const int RowFocusMoveMetaSlideDx = 50;                        // src X-ROW-FOCUS-MOVE.md MetaSlide: the text block starts at x ~122 and rests at 72

        // X-ROW-TO-ROW
        public const int RowToRowRowScrollMs = 253;                           // spec: X-ROW-TO-ROW.RowScrollMs
        public const int RowToRowRowScrollUpMs = 207;                         // spec: X-ROW-TO-ROW.RowScrollUpMs
        public const int RowToRowMetaFadeMs = 426;                            // spec: X-ROW-TO-ROW.MetaFadeMs
        public const int RowToRowSynopsisFadeMs = 390;                        // spec: X-ROW-TO-ROW.SynopsisFadeMs
        public const int RowToRowRowScrollDelayMs = 0;                        // spec: X-ROW-TO-ROW.RowScrollDelayMs
        public const int RowToRowRowScrollUpDelayMs = 0;                      // spec: X-ROW-TO-ROW.RowScrollUpDelayMs
        public const int RowToRowMetaFadeDelayMs = 186;                       // spec: X-ROW-TO-ROW.MetaFadeDelayMs
        public const int RowToRowSynopsisFadeDelayMs = 178;                   // spec: X-ROW-TO-ROW.SynopsisFadeDelayMs
        public static readonly float[] RowToRowRowScrollCurve = { 0.41f, 0.95f, 0.32f, 0.88f };     // src X-ROW-TO-ROW.curves.RowScroll
        public static readonly float[] RowToRowRowScrollUpCurve = { 0.5f, 1.21f, 0.69f, 0.74f };    // src X-ROW-TO-ROW.curves.RowScrollUp
        public static readonly float[] RowToRowMetaFadeCurve = { 0.19f, 0.79f, 0f, 0.47f };         // src X-ROW-TO-ROW.curves.MetaFade
        public static readonly float[] RowToRowSynopsisFadeCurve = { 0f, 0.88f, 0f, 0.4f };         // src X-ROW-TO-ROW.curves.SynopsisFade

        // X-HOME-TO-TOPBAR
        public const int HomeToTopbarTabsSpreadInMs = 217;                    // spec: X-HOME-TO-TOPBAR.TabsSpreadInMs
        public const int HomeToTopbarSearchIconInMs = 193;                    // spec: X-HOME-TO-TOPBAR.SearchIconInMs
        public const int HomeToTopbarPillLeftInMs = 281;                      // spec: X-HOME-TO-TOPBAR.PillLeftInMs
        public const int HomeToTopbarTabsSpreadOutMs = 144;                   // spec: X-HOME-TO-TOPBAR.TabsSpreadOutMs
        public const int HomeToTopbarSearchIconOutMs = 276;                   // spec: X-HOME-TO-TOPBAR.SearchIconOutMs
        public const int HomeToTopbarTabsSpreadInDelayMs = 22;                // spec: X-HOME-TO-TOPBAR.TabsSpreadInDelayMs
        public const int HomeToTopbarSearchIconInDelayMs = 17;                // spec: X-HOME-TO-TOPBAR.SearchIconInDelayMs
        public const int HomeToTopbarPillLeftInDelayMs = 0;                   // spec: X-HOME-TO-TOPBAR.PillLeftInDelayMs
        public const int HomeToTopbarTabsSpreadOutDelayMs = 0;                // spec: X-HOME-TO-TOPBAR.TabsSpreadOutDelayMs
        public const int HomeToTopbarSearchIconOutDelayMs = 2;                // spec: X-HOME-TO-TOPBAR.SearchIconOutDelayMs
        public static readonly float[] HomeToTopbarTabsSpreadInCurve = { 0.68f, 1.29f, 1f, 0.8f };  // src X-HOME-TO-TOPBAR.curves.TabsSpreadIn
        public static readonly float[] HomeToTopbarSearchIconInCurve = { 0.86f, 1.06f, 0f, 0.37f }; // src X-HOME-TO-TOPBAR.curves.SearchIconIn
        public static readonly float[] HomeToTopbarPillLeftInCurve = { 0.42f, 0.3f, 0.15f, 0.81f }; // src X-HOME-TO-TOPBAR.curves.PillLeftIn
        public static readonly float[] HomeToTopbarTabsSpreadOutCurve = { 0f, 0.54f, 0f, 0.46f };   // src X-HOME-TO-TOPBAR.curves.TabsSpreadOut
        public static readonly float[] HomeToTopbarSearchIconOutCurve = { 0f, 0.06f, 0.39f, 0.98f };// src X-HOME-TO-TOPBAR.curves.SearchIconOut
        // PillFill: spec says `short`, <= 40 ms (md), no duration in the json; delays from the md (In 19, Out 2), curve linear (own: a one-frame flip)
        public const int HomeToTopbarPillFillInMs = 40;                       // src X-HOME-TO-TOPBAR.md PillFillIn: short, <= 40 ms
        public const int HomeToTopbarPillFillOutMs = 40;                      // src X-HOME-TO-TOPBAR.md PillFillOut: short, <= 40 ms
        public const int HomeToTopbarPillFillInDelayMs = 19;                  // src X-HOME-TO-TOPBAR.md PillFillIn: assumed delay 19
        public const int HomeToTopbarPillFillOutDelayMs = 2;                  // src X-HOME-TO-TOPBAR.md PillFillOut: assumed delay 2
        public static readonly float[] ShortFlipCurve = { 0f, 0f, 1f, 1f };  // own: linear, for the `short` (<= 40 ms) components

        // X-TAB-SWITCH
        public const int TabSwitchPillSlideMs = 397;                          // spec: X-TAB-SWITCH.PillSlideMs
        public const int TabSwitchPillSlideDelayMs = 0;                       // spec: X-TAB-SWITCH.PillSlideDelayMs
        public const int TabSwitchPageSwapAfterPillStartMs = 700;             // spec: X-TAB-SWITCH.PageSwapAfterPillStartMs
        public const int TabSwitchBackdropToImageMs = 80;                     // spec: X-TAB-SWITCH.BackdropToImageMs
        public const int TabSwitchImageToRowsMs = 200;                        // spec: X-TAB-SWITCH.ImageToRowsMs
        public const int TabSwitchSkeletonHoldMs = 2180;                      // spec: X-TAB-SWITCH.SkeletonHoldMs
        public static readonly float[] TabSwitchPillSlideCurve = { 0.26f, 0.42f, 0.38f, 0.9f };     // src X-TAB-SWITCH.curves.PillSlide

        // X-PICKER-TO-HOME
        public const int PickerToHomeBillboardImageFadeMs = 242;              // spec: X-PICKER-TO-HOME.BillboardImageFadeMs
        public const int PickerToHomeTopBarFadeMs = 133;                      // spec: X-PICKER-TO-HOME.TopBarFadeMs
        public const int PickerToHomePickerFadeOutMs = 254;                   // spec: X-PICKER-TO-HOME.PickerFadeOutMs
        public const int PickerToHomeBillboardLogoFadeMs = 244;               // spec: X-PICKER-TO-HOME.BillboardLogoFadeMs
        public const int PickerToHomeBillboardImageFadeDelayMs = 1;           // spec: X-PICKER-TO-HOME.BillboardImageFadeDelayMs
        public const int PickerToHomeTopBarFadeDelayMs = 34;                  // spec: X-PICKER-TO-HOME.TopBarFadeDelayMs
        public const int PickerToHomePickerFadeOutDelayMs = 28;               // spec: X-PICKER-TO-HOME.PickerFadeOutDelayMs
        public const int PickerToHomeBillboardLogoFadeDelayMs = 0;            // spec: X-PICKER-TO-HOME.BillboardLogoFadeDelayMs
        public static readonly float[] PickerToHomeBillboardImageFadeCurve = { 0.64f, 1.34f, 1f, 0.45f };// src X-PICKER-TO-HOME.curves.BillboardImageFade
        public static readonly float[] PickerToHomeTopBarFadeCurve = { 0.09f, 0.54f, 0.99f, 0.88f };// src X-PICKER-TO-HOME.curves.TopBarFade
        public static readonly float[] PickerToHomePickerFadeOutCurve = { 0f, 0.9f, 0.69f, 0.64f }; // src X-PICKER-TO-HOME.curves.PickerFadeOut
        public static readonly float[] PickerToHomeBillboardLogoFadeCurve = { 0.44f, 1.22f, 0.95f, 0.52f };// src X-PICKER-TO-HOME.curves.BillboardLogoFade

        // X-BILLBOARD-TO-ROWS
        public const int BillboardToRowsPageScrollMs = 255;                   // spec: X-BILLBOARD-TO-ROWS.PageScrollMs
        public const int BillboardToRowsCardFadeMs = 184;                     // spec: X-BILLBOARD-TO-ROWS.CardFadeMs
        public const int BillboardToRowsCardMetaFadeMs = 712;                 // spec: X-BILLBOARD-TO-ROWS.CardMetaFadeMs
        public const int BillboardToRowsCardSynopsisFadeMs = 578;             // spec: X-BILLBOARD-TO-ROWS.CardSynopsisFadeMs
        public const int BillboardToRowsBillboardFadeMs = 261;                // spec: X-BILLBOARD-TO-ROWS.BillboardFadeMs
        public const int BillboardToRowsPageScrollDelayMs = 0;                // spec: X-BILLBOARD-TO-ROWS.PageScrollDelayMs
        public const int BillboardToRowsCardFadeDelayMs = 5;                  // spec: X-BILLBOARD-TO-ROWS.CardFadeDelayMs
        public const int BillboardToRowsCardMetaFadeDelayMs = 6;              // spec: X-BILLBOARD-TO-ROWS.CardMetaFadeDelayMs
        public const int BillboardToRowsCardSynopsisFadeDelayMs = 45;         // spec: X-BILLBOARD-TO-ROWS.CardSynopsisFadeDelayMs
        public const int BillboardToRowsBillboardFadeDelayMs = 10;            // spec: X-BILLBOARD-TO-ROWS.BillboardFadeDelayMs
        public const int BillboardToRowsBillboardImageOffDelayMs = 20;        // spec: X-BILLBOARD-TO-ROWS.BillboardImageOffDelayMs
        public const int BillboardToRowsBillboardImageOffMs = 40;             // src X-BILLBOARD-TO-ROWS.md BillboardImageOff: short, <= 40 ms
        public static readonly float[] BillboardToRowsPageScrollCurve = { 0.06f, 0.88f, 0.61f, 0.94f };// src X-BILLBOARD-TO-ROWS.curves.PageScroll
        public static readonly float[] BillboardToRowsCardFadeCurve = { 0f, 0.63f, 0f, 0.46f };     // src X-BILLBOARD-TO-ROWS.curves.CardFade
        public static readonly float[] BillboardToRowsCardMetaFadeCurve = { 0.46f, 0.78f, 0.23f, 0.58f };// src X-BILLBOARD-TO-ROWS.curves.CardMetaFade
        public static readonly float[] BillboardToRowsCardSynopsisFadeCurve = { 0f, 0.31f, 0f, 0.43f };// src X-BILLBOARD-TO-ROWS.curves.CardSynopsisFade
        public static readonly float[] BillboardToRowsBillboardFadeCurve = { 0f, 0.42f, 0f, 0.06f };// src X-BILLBOARD-TO-ROWS.curves.BillboardFade

        // X-ROW-TO-DETAIL (components with no duration in the json: `short` <= 40 ms, like HomeOff / LogoAppear / ListIconsAppear)
        public const int RowToDetailBackdropFadeMs = 647;                     // spec: X-ROW-TO-DETAIL.BackdropFadeMs
        public const int RowToDetailPlayButtonFadeMs = 280;                   // spec: X-ROW-TO-DETAIL.PlayButtonFadeMs
        public const int RowToDetailBackdropFadeDelayMs = 15;                 // spec: X-ROW-TO-DETAIL.BackdropFadeDelayMs
        public const int RowToDetailPlayButtonFadeDelayMs = 620;              // spec: X-ROW-TO-DETAIL.PlayButtonFadeDelayMs
        public const int RowToDetailHomeOffDelayMs = 0;                       // spec: X-ROW-TO-DETAIL.HomeOffDelayMs (Home hides at once on Push)
        public const int RowToDetailLogoAppearDelayMs = 640;                  // spec: X-ROW-TO-DETAIL.LogoAppearDelayMs
        public const int RowToDetailListIconsAppearDelayMs = 920;             // spec: X-ROW-TO-DETAIL.ListIconsAppearDelayMs
        public const int RowToDetailLogoAppearMs = 40;                        // src X-ROW-TO-DETAIL.md LogoAppear: short, <= 40 ms (logo + meta + synopsis + cast together)
        public const int RowToDetailListIconsAppearMs = 40;                   // src X-ROW-TO-DETAIL.md ListIconsAppear: short, <= 40 ms
        public static readonly float[] RowToDetailBackdropFadeCurve = { 0.54f, 0.11f, 0.46f, 1.01f }; // src X-ROW-TO-DETAIL.curves.BackdropFade (LogoAppear / ListIconsAppear assume it)
        public static readonly float[] RowToDetailPlayButtonFadeCurve = { 0f, 0.85f, 0f, 0.68f };     // src X-ROW-TO-DETAIL.curves.PlayButtonFade

        // ---- Colours ----
        public const int Background = 0x000000;                               // frame t=00:12.0
        public const int Accent = 0xE50914;                                   // frame t=00:01.0 wordmark red (approx)
        public const int TextPrimary = 0xFFFFFF;                              // frame t=00:12.0
        public const int TextSecondary = 0xB3B3B3;                            // frame t=00:12.0 synopsis/meta slightly dimmer (approx)
        public const int HeroTint = 0x1B1826;                                 // frame t=00:09.0 purple-tinted dark above the hero (approx)
    }
}
