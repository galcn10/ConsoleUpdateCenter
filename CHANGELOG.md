# Changelog

## 1.1.0

Released together with Console Overlay 1.4.0.

### New
- **Guide on the home screen opens Downloads.** With no game focused, Guide (or your chosen button) opens the general panel with every download. It does nothing while a Playnite menu, search or settings is open, or while a game is running. Setting: *On the home screen with no game selected, open Downloads* (on by default).
- **Live Steam progress.** Steam only writes the progress to `appmanifest_<id>.acf` now and then, so a download could look stuck (for example at 6 %) and then jump straight to "up to date". The `steamapps\downloading` folder doesn't help either (Steam reserves the full size of every file as soon as it starts). The plugin now reads Steam's own `logs\content_log.txt`: when the download started, how much was already downloaded and the real download rate Steam reports every minute. While the panel is open it refreshes every 2.5 s. It's an estimate, but it follows Steam's own percentage closely, and the speed is Steam's.
- **Pause and resume downloads.** *Pause downloads* closes Steam normally (it keeps the progress) and *Resume downloads* opens it quietly again. It pauses every Steam download: Steam doesn't allow pausing a single game from outside. For that, the sheet of a downloading game has **Manage in Steam**, which opens Steam's Big Picture downloads page.
- **Opened from a game (Console Overlay).** With a game running, the panel hides everything that restarts a launcher or verifies files (it would close the game) and shows "Close the game to check for updates". Downloads keep showing their progress.
- **New version notice with direct download.** Once a day the plugin checks GitHub. If there's a new version you get a card with its changes and *Download and install* / *Later* / *Skip this version*. The `.pext` is checked (same Id and version) and opened with Playnite, which shows its own install prompt. It never shows up during a game or with the panel open, and it waits if Console Overlay is already showing its own notice. Setting: *Notify me about new versions* (on by default).

### Look (matching Console Overlay 1.4.0)
- Sliding glass pill that moves to the focused row or icon, and a soft zoom on the focused item (3 % rows, 5 % icons).
- Staggered entrance with the same timings as Console Overlay (24 ms per item, 18 px slide); new pages (game sheet, patch notes, launchers) slide in from the right.
- New settings: *Panel animations* and *Reduced motion* (fades only, no sliding or zoom).

### Other
- Integration API for Console Overlay unchanged (`IntegrationApiVersion` stays at 1), so Console Overlay 1.4.0 keeps working.
- All new texts in the 15 languages.

## 1.0.0

First public release.

- Downloads side panel in the style of a console control center, with Playnite dimmed behind it and the logo's own colors (same family of glass rows, icons and Inter/Nunito fonts as Console Overlay).
- Opens on the focused game only when a game has the focus; from the hub or menus it shows all downloads.
- Patch notes in your language: official Steam translation when available, otherwise Google Translate (optional).
- Steam: per-game detection with progress, speed, time left and free-space check; Check for update, Patch notes, Verify files and "Always keep this game updated".
- Epic Games: unfinished downloads and quiet launcher restart. GOG Galaxy: quiet restart. Xbox / Microsoft Store: opens Downloads and updates.
- Notice when selecting a game with an update (works with any theme).
- "Update complete" and low-disk-space notices; notices received while playing are shown afterwards.
- Ask before launching a game with a pending update.
- Shut down or sleep when downloads finish, with a cancellable countdown.
- Guide button on the home screen opens Downloads (other buttons available in settings).
- Button icons for Xbox, PlayStation and Nintendo controllers.
- 15 languages (6 in beta).
- Optional theme integration (cover badge and data for buttons) and an experimental cover badge that needs no theme changes.
- `status.json` with the download status for other plugins.
