# VisitAPI Editor

> A visual story editor for SPT 5.0: dialogue, chapters, quests, hint cards, bot outfits and trader stock

**English** · [中文](README.zh-CN.md)

![VisitAPI Editor](VisitAPI%20Editor%20Showcase.png)

It lets **people who don't write code** write stories for SPT. It is the companion to the [VisitAPI](https://github.com/TricolourSky/VisitAPI) framework: write here, and saving builds your work straight into a content pack that VisitAPI loads into the game.

> Current version **1.4.1**, for VisitAPI 1.4.1 and SPT 5.0.0.
>
> Still on SPT 4.1.x? Use [1.3.7](https://github.com/TricolourSky/VisitAPI-Editor/releases/tag/V1.3.7).

## What it does

| | |
|---|---|
| **Dialogue** | The in-game dialogue view on one side, a flowchart of the whole story on the other. Add backgrounds, videos, voice, music and 3D scenes, and translate in place with one tab per language. |
| **Chapters** | Lay out a chapter the way the stock Story tab shows it: icon, banner, main and optional objectives, journal and related items, all edited in place. |
| **Quests** | Standard SPT quest files: objectives, rewards, mail, failure branches and quest chains. Items, maps and traders are picked from lists, so you don't have to memorize 24-character IDs. |
| **Hints** | The small card that slides in on the right when the player enters a raid, reaches a place or moves a quest forward. |
| **Outfits** | Change a bot's head, body, hands, bottom and voice, using stock pieces or the ones your mod adds. |
| **Assort** | Set what a trader sells, for how much and at which level. It reminds you when a container is still empty. |
| **Backups** | The previous version is kept on every save, and one click brings it back. |
| **Guide** | From your first dialogue to a full story chapter, one card per topic, each with an example. |

- **Save to build**: saving builds your scripts into the selected content pack and points to the exact line if something is wrong.
- **Extra lines for stock traders**: add your own options to the main page of 12 stock traders such as Prapor and Therapist, using their own animations and Russian voice clips.
- **Import 4.1 scripts**: press **Open** on the Dialogue page and choose **Import from 4.1.6…** to convert them to the new syntax.
- **English and Chinese**: the interface, error messages and guide come in both languages.
- **Guided tours**: each page walks you through itself the first time you open it. To see the tours again, choose **Replay the tour** on the Guide page.

## Install

1. The [VisitAPI](https://github.com/TricolourSky/VisitAPI/releases) download already includes the editor, so you may have it. If you only want the editor, get it from [Releases](../../releases).
2. Put `VisitAPI.Editor.exe` in your SPT root folder, next to `EscapeFromTarkov.exe`, and double-click it.
3. Click **Content pack** in the top bar and pick a pack, or choose **+ New content pack…**.

It needs the [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0). SPT doesn't include it; if it's missing, double-clicking the editor brings up a download prompt.

The editor opens in its own window using the WebView2 runtime that comes with Windows, and falls back to your browser without it. To always use the browser, start it with `--browser`. It runs only on your own machine (`127.0.0.1`) and quits when you close the window.

## Where things live

| | |
|---|---|
| Scripts, quests, pictures, sounds | all inside the content pack: `SPT_Runtime\user\mods\VisitAPI-Server\packs\<pack name>\`. See the [VisitAPI README](https://github.com/TricolourSky/VisitAPI#what-a-content-pack-looks-like) for what each folder holds |
| Bot outfits, trader stock | the `db\` folder of the mod you pick |
| The editor's settings, logs and backups | `%LOCALAPPDATA%\VisitAPI Editor\` |

- Restart the SPT server, then the game, to see your changes.
- Saving a script only changes the lines you edited; comments, blank lines and layout stay as they are. Translation files (`.loc`) are rewritten as a whole, so don't add comments to them by hand.
- You can also save quests under another mod, but SPT doesn't read quest files on its own, so that mod has to load them. VisitAPI only reads the content packs in its own `packs\` folder.

## Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [Node.js](https://nodejs.org/) 22.12 or newer.

The script compiler lives in the VisitAPI repository, and the editor is built with that same source. Keep the two repositories side by side, with the VisitAPI folder named `VisitAPI 5.0`:

```powershell
git clone https://github.com/TricolourSky/VisitAPI "VisitAPI 5.0"
git clone https://github.com/TricolourSky/VisitAPI-Editor
cd VisitAPI-Editor
.\build.ps1        # produces publish\VisitAPI.Editor.exe
```

| In `src\` | What it is |
|---|---|
| `VisitAPI.Web` | the interface (Svelte), embedded into the exe once built |
| `VisitAPI.Server` | the window and the local web server; the exe comes from here |
| `VisitAPI.Script` | reads, writes and builds scripts, using `Compiler\` and `tools\DlgConvert\` from the VisitAPI repository |
| `VisitAPI.Quests` | reads, writes and checks quests, bot outfits, trader stock and backups |
| `VisitAPI.Packs` | what counts as a content pack and how its folders are laid out |

## License

[MIT](LICENSE) · © 2026 TricolourSky

The fonts and components inside the editor have their own licenses, see [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
