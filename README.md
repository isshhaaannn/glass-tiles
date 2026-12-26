# Glass Tiles

A dark theme mod for Claude Code: slow, colored light moving behind small glass tiles, with messages on dark glass cards. It also adds a **trip?** switch that fades the whole app away and leaves only the visual.

![Mockup of the theme: message cards on dark glass over the moving tiles](preview.jpg)

## Install

### Let Claude do it

1. Download this repository (**Code**, then **Download ZIP**), unzip it, and put the folder somewhere you'll keep it.
2. Open Claude Code in that folder and say **install**.
3. Type `/reload-plugins` or start a new session.

### Or install it straight from GitHub

At the prompt of a terminal session:

```
/plugin install glass-tiles --marketplace isshhaaannn/glass-tiles
```

From a shell:

```
claude plugin install glass-tiles --marketplace isshhaaannn/glass-tiles
```

In the Claude desktop app: click **+** next to the prompt box, then **Plugins**, **Add marketplace** with `isshhaaannn/glass-tiles`, then **Add plugin**.

## What works where

| Where you use Claude Code | Theme | trip? |
|---|---|---|
| Desktop app on Windows | Yes, moving | Yes |
| Desktop app on Mac | Yes, moving | Yes |
| Desktop app on Linux | Yes, moving | Yes, full screen in a browser window |
| Mobile app | Not on iPhone when last tried (December 2026): the app didn't draw mods. Where it does, a still picture | Type `/trip` and tap the link it replies with. It opens in your phone's browser |
| Terminal, VS Code and other editors | They don't draw themes, so nothing changes | Hidden |

On a computer, trip? is also hidden when the session runs somewhere else, because the visual has to open on yours. `/trip` works either way.

## trip?

![The trip? visual, with its switch floating in a glass bubble](preview-trip.jpg)

Press the switch above the prompt. The app fades out and the tiles bloom into patterns made up live, different every time. The switch floats around inside the visual and holds still when your pointer comes close. Click it, or press Esc, and everything fades back in.

> **Photosensitivity:** the visual is full of moving, saturated color. Its brightness changes slowly on purpose, and in test runs no part of the screen flashed more than three times a second. That is not a medical guarantee, so skip it if moving patterns affect you.

**How it works:** a mod can't hide the app's own panels, so the visual is a window of its own. On a computer, the first press builds it there, and it doesn't use the internet.

| | How the visual opens | What it needs |
|---|---|---|
| Windows | Laid exactly over Claude by [`trip.cs`](hooks/trip.cs), built with the C# compiler that comes with Windows | Windows 10 or later, OpenGL 3.3 graphics |
| Mac | [`trip.html`](hooks/trip.html) laid exactly over Claude by [`trip-mac.js`](hooks/trip-mac.js), which macOS runs itself | Tested on macOS 15 and 26 with Apple chips. Intel Macs should work too, but the visual hasn't been seen on one yet |
| Linux | [`trip.html`](hooks/trip.html) full screen in your browser, opened by [`trip-linux.py`](hooks/trip-linux.py) | Python 3 and a browser with WebGL 2. Chrome, Chromium, Brave or Edge give the full-screen view; others open a tab |
| Phone | [`trip.html`](hooks/trip.html) as a [web page](https://isshhaaannn.github.io/glass-tiles/) that GitHub hosts. Tap the switch to end it, then close the tab | A browser with WebGL 2. Tested at phone size on a computer; `/trip` tested from an iPhone |

## Change the look

- `hooks/register.tsx`: colors, glass cards and message styles.
- `hooks/tiles.ts`: the backdrop. `TILE` is the tile size and `DIM` the brightness.
- `hooks/trip.cs`: the trip? visual on Windows, and the shaders for every system. `hooks/trip.html` is the same visual for Mac, Linux and phones. Raise the number in `TRIP` in `register.tsx` after a change to either, so they get built again. The phone link goes to the page of this repository: to use your own, turn on GitHub Pages in your fork (source: GitHub Actions), then change `WEB` in `register.tsx` and the repository name in the `page` job of `.github/workflows/test.yml`.

Run the tests with `claude plugin test .`

## License and credit

Copyright 2026 [isshhaaannn](https://github.com/isshhaaannn). Licensed under the [Apache License 2.0](LICENSE).

You're welcome to fork this, change it and publish your own version. If you do:

- **Keep the credit:** include the [`LICENSE`](LICENSE) and [`NOTICE`](NOTICE) files, which name isshhaaannn as the creator of Glass Tiles.
- **Say what you changed:** mark the files you modified.

A line like this in your README is appreciated too:

> Based on [Glass Tiles](https://github.com/isshhaaannn/glass-tiles) by isshhaaannn.
