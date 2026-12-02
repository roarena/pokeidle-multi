# PokeIdle Multi

**English** · [Português (Brasil)](README.pt-BR.md)

A small Windows app that shows up to **4 [PokeIdle](https://pokeidle.io/app) game windows at once**, in a 2×2 grid,
each logged in to a different account. Every slot is a separate browser profile, so logins are kept apart and
remembered after a restart.

It only **displays** the game. It does not click, play or automate anything.

![PokeIdle Multi with 4 slots, dark theme](docs/screenshots/en-dark.png)

<details>
<summary>Light theme</summary>

![PokeIdle Multi with 4 slots, light theme](docs/screenshots/en-light.png)

</details>

## Download

**[⬇ Download PokeIdleMulti.exe](https://github.com/roarena/pokeidle-multi/releases/latest/download/PokeIdleMulti.exe)**
(latest version, Windows 10/11 x64, about 50 MB)

All versions and release notes are on the [Releases page](https://github.com/roarena/pokeidle-multi/releases).
The current version is [v1.0.0](https://github.com/roarena/pokeidle-multi/releases/tag/v1.0.0).

Windows SmartScreen may warn the first time you run it, because the exe isn't code-signed. Click
**More info → Run anyway**, or [build it yourself](#build).

## Game rules: read this first

PokeIdle's terms allow:

- at most **4 accounts per person**,
- at most **4 accounts connected at once per network**,
- automation only if it doesn't exploit bugs, get around limits or overload the server.

More than 4 accounts on one device counts as multi-accounting and can get you a **permanent ban**.
That's why the app has a hard limit of 4 slots. Don't run a second copy of it (it refuses to start twice) or
log in to other accounts in a normal browser on the same PC.

Logging in to the **same account in two slots** makes the game show "session taken" and disconnect the older one.
Use a different account in each slot.

## Usage

1. [Download](#download) and run `PokeIdleMulti.exe`. No install is needed.
2. Log in to one account in each slot. Email/password, Google and Discord all work: Google and Discord open a
   popup window that closes itself after login.
3. Each slot's header shows the logged-in account's nick (✓ nick), so you know which is which.

Controls:

| Where | Control | What it does |
|---|---|---|
| Top bar | **Slots 1 2 3 4** | How many slots to show (default 4). Hidden slots are closed, but their logins stay saved. |
| Top bar | **Reload all** | Reloads every slot. |
| Top bar | **Reset layout** | Puts the slots back in order (1 2 / 3 4) and makes them equal size. |
| Top bar | **Theme** | System (follows Windows), Light or Dark. |
| Slot header | **✓ nick** / **Not logged in** | Whether this slot has a saved PokeIdle login. Only a saved login comes back after a restart. |
| Slot header | **≡ Slot N** (drag) | Drag the handle or the slot name onto another slot's header to swap their places. |
| Slot header | **⋯** | Swap with another slot, reset zoom, developer tools. |
| Slot header | **↻** / **⌂** | Reload that slot / go back to `https://pokeidle.io/app`. |
| Slot header | **− 100% +** | Zoom that slot. Click the percentage to reset. Ctrl+mouse wheel also works. |
| Between slots | gaps | Drag the gap between slots to resize them. |

The app is in **Portuguese (PT-BR)** when the Windows display language is Portuguese, and in **English (EN-US)**
otherwise. It checks once at startup. To force a language, set `POKEIDLE_MULTI_LANG` to `pt` or `en`.

Slot order, sizes, zoom and theme are remembered. Moving, resizing and theme changes never reload
a game: the slots keep running while you rearrange them.

The games keep running when the window is not focused, covered by other windows, or minimized: background tab
throttling, timer throttling and occlusion throttling are turned off for every slot. A slot whose page crashes
reloads itself.

When you close the app, the window disappears at once, but the app keeps running for a few more seconds
while each slot's browser shuts down. That makes sure the game's saved login (kept in the slot's localStorage)
is written to disk. Killing the app from Task Manager skips this step.

### Where data is stored

Everything is under `%LOCALAPPDATA%\PokeIdleMulti\`:

- `Profiles\Slot1` … `Profiles\Slot4`: one browser profile per slot (cookies, localStorage, logins).
  Delete a folder (with the app closed) to log that slot out completely.
- `settings.json`: slot count, zoom, slot order, splitter sizes, theme and window position.

## Requirements

- Windows 10/11 x64.
- Microsoft Edge **WebView2 Runtime**. It comes with Windows 11, so normally there's nothing to install.
  If it's missing, the app says so and links to the download.

## Build

You need the .NET 10 SDK:

```powershell
winget install Microsoft.DotNet.SDK.10
```

Then, from the repo folder:

```powershell
.\build.ps1
```

This runs the following, and the result is a single self-contained file, `dist\PokeIdleMulti.exe` (about 50 MB, no .NET install needed to run it):

```powershell
dotnet publish src\PokeIdleMulti.csproj -c Release -o dist
```

### App icon

`tools\make-icon.ps1` draws `src\app.ico`: four type tiles (fire, water, grass, electric) on a dark square.
It's original artwork, not taken from the game or the Pokémon franchise. It also writes a preview,
`tools\app-icon-preview.png`. `-Design egg` makes the alternative hatching-egg icon. Re-run the script after
changing the design, then rebuild.

## How it works

- WinForms + [WebView2](https://learn.microsoft.com/microsoft-edge/webview2/) (the Edge/Chromium engine built
  into Windows, updated by Windows Update). This keeps the browser engine current, which Cloudflare Turnstile on the
  login page needs, and WebGL runs on the GPU.
- Each slot creates its own `CoreWebView2Environment` with its own user data folder, so each slot is a separate
  browser with separate storage.
- Chromium flags for each slot: `--disable-background-timer-throttling --disable-renderer-backgrounding
  --disable-backgrounding-occluded-windows --disable-features=CalculateNativeWinOcclusion,IntensiveWakeUpThrottling`.
- Popups use WebView2's default handling: a new window in the same profile, with `window.opener`, which can close itself.

### Self-test

`PokeIdleMulti.exe --selftest` loads the visible slots, checks each one and writes
`%LOCALAPPDATA%\PokeIdleMulti\selftest.json`, then exits. It checks:

- each slot sees only its own test cookie and localStorage key (isolation),
- WebGL is available,
- timers still fire at full rate while the window is minimized for 12 seconds,
- `window.open` popups work,
- swapping slots, moving a splitter and switching theme don't reload the page (`pageSurvivedRelayout`).
  The test puts your layout and theme back afterwards.

To test without touching your real profiles, set `POKEIDLE_MULTI_DATA` to a scratch folder first. The app
then keeps all its data there:

```powershell
$env:POKEIDLE_MULTI_DATA = "$env:TEMP\pim-test"; .\dist\PokeIdleMulti.exe --selftest
```

`--selftest-flush` writes a lot of localStorage data, sets a marker, and closes at once. It checks that the
marker reached the disk. Use it only with `POKEIDLE_MULTI_DATA`.

It writes only `pim_selftest_*` keys and removes them again. The exception is one marker that checks persistence:
run the self-test twice, and the second run reports the marker from the first (`persistMarkerFromPreviousRun`)
and removes it. It never enters credentials.
