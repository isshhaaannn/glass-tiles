# Glass Tiles

This folder is a finished Claude Code mod (a plugin). It needs no build step and no dependencies.

## When the person asks to install it

1. Run this, with this folder's absolute path (the folder that holds this file):

   ```
   claude plugin install glass-tiles --marketplace "<absolute path of this folder>"
   ```

   If `claude` isn't found, run the same command with the program that the `CLAUDE_CODE_EXECPATH` environment variable names. In PowerShell: `& $env:CLAUDE_CODE_EXECPATH plugin install ...`. In bash: `"$CLAUDE_CODE_EXECPATH" plugin install ...`.
2. Run `claude plugin list` and check that `glass-tiles` is listed as enabled. If it isn't, show the person the error.
3. Tell the person:
   - Type `/reload-plugins`, or start a new session, to turn the mod on.
   - Keep this folder where it is, because Claude loads the mod from it.
   - The theme shows in the Claude desktop app. The iPhone app didn't draw mods when last tried. Terminals and code editors don't draw themes.
   - The trip? switch is above the prompt in the desktop app. On Linux it needs Python 3 and opens full screen in a browser. On a phone, type `/trip` for a link that opens the visual in the browser.

Change no files to install it. To remove it: `claude plugin uninstall glass-tiles@glass-tiles`.

## When changing the mod

Run `claude plugin validate .` and `claude plugin test .` afterwards. Raise the number in `TRIP` in `hooks/register.tsx` after any change to `hooks/trip.cs`, `hooks/trip.html` or `hooks/trip-page.ts`. The shaders live only in `trip.cs`; `trip.html` gets them from there. Every push to `main` that passes the tests also puts the page at https://isshhaaannn.github.io/glass-tiles/, which the phone link opens.
