# AIOSflix

A native Samsung TV app that shows your own [AIOStreams](https://github.com/Viren070/AIOStreams) instance in a
Netflix-style interface. It is written in C# on Tizen .NET with Tizen NUI (no web view, no HTML), and packaged as a `.tpk`.

This is a personal project. It is not affiliated with, endorsed by or sponsored by Netflix, Samsung or AIOStreams.

<!-- Screenshots: add images here once there are captures from a real TV. -->

## Status

Nothing has been verified on a real TV yet. Everything below builds and passes its unit tests on a PC
(244 tests at the end of phase 1.5), but frame rate, playback and the remote control have not been
tried on a Samsung TV. Expect rough edges.

## Features, by phase

- 1.1 First TV slice: sign-in with an on-screen keyboard, a "Choose a Profile" picker, Home with rows, an FPS overlay, and a demo mode that needs no server.
- 1.2 Playback: Stremio-style streams from your instance, AVPlay player with a Netflix-style overlay (seek, audio and subtitle choice, other versions, next episode), watch progress through the AIOStreams Jellyfin-compatible API, Continue Watching and Next Up rows.
- 1.3 Fidelity spec: measured screen specs in `docs/ui-spec/`, a comparison tool (`scripts/ui_compare.py`), original assets (own wordmark, avatars and icons, Inter font), picker and Home matched to the spec.
- 1.4 Catalog layer: the profile's catalogs on Home, Shows and Movies pages, a Top 10 row, a request cache and an image cache.
- 1.5 Title pages: a detail page with ratings, Episodes and More, and More Like This. Sign-in also accepts a pasted `/jellyfin` address.
- Planned, not built yet: search, My List and settings (1.6, in progress), measured validation on a TV (1.7). See Roadmap below.

## Roadmap

- 1.1 First TV slice: installable .tpk with sign-in, profile picker, Home rows and FPS counter (done).
- 1.2 Playback through AVPlay with a Netflix-style player (done).
- 1.3 Fidelity spec and original assets, picker and Home matched to the spec (done).
- 1.4 Catalog layer: the profile's catalogs on Home, Shows and Movies, image pipeline and caching (done).
- 1.5 Title pages: detail page, Episodes & More, More Like This (done).
- 1.6 Search, My List, settings and profile switch (in progress).
- 1.7 Validation on a TV: 60 fps, memory, cold start, error paths (planned).

## Requirements

- A Samsung TV on Tizen 6.0 or newer (API 8) with Developer Mode on.
- The .NET SDK version in `global.json`.
- For installing: apps2samsung on a PC in the same network as the TV (steps in `docs/INSTALL_TV.md`).
- Your own AIOStreams instance (or use the built-in demo mode).

## Build

    dotnet build AIOSflix.sln -c Release

This writes `dist/AIOSflix.tpk`. Tests run with `dotnet test`.

## Install

In apps2samsung choose "Install a file" and pick `AIOSflix.tpk`. Full steps, including Developer Mode and
troubleshooting, are in [docs/INSTALL_TV.md](docs/INSTALL_TV.md). A prebuilt `.tpk` is attached to the
GitHub Releases page; it is not committed to the repository.

## Disclaimer

AIOSflix contains no Netflix logos, fonts, artwork or code. The interface imitates a layout; the wordmark,
avatars, icons and demo posters are original, and the font is Inter (SIL OFL 1.1). The app only talks to the
AIOStreams server you point it at and provides no content of its own. Use it at your own risk.

## License

MIT, see [LICENSE](LICENSE).

## Attributions

- Font: Inter, SIL Open Font License 1.1 (text in `src/AIOSflix.Tv/res/fonts/OFL.txt`).
- Demo mode plays public test streams: mux.dev test streams, Apple devstreaming examples, and
  test-videos.co.uk Big Buck Bunny (CC-BY 3.0, (c) Blender Foundation). Nothing from them is bundled.
- Not affiliated with, endorsed by or sponsored by Netflix, Samsung or AIOStreams (see above).
