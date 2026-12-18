# FlappyBet Template: context for Claude

For slot integration, read [AGENTS.md](AGENTS.md) first. It covers game-owned dialogs, data sources and round settlement.

A Unity package (`com.biznetx.flappytemplate`) that FlappyBet games are built on: the server connection, the state it
fills, and the UI round the game (bet bar, dialogs, navbar, history, toasts, hotkeys, sound, translations). Games run as
WebGL builds inside an iframe. Several games install this package from git, so a change here reaches all of them.

`README.md` is the index of every component's documentation. Read the component's own README before changing it.

This repository is public. Never commit tokens, internal URLs or anything about players.

## Working on it

- The repository root is the package root, not a Unity project. To work on it, clone it into a Unity 6 project as
  `Packages/com.biznetx.flappytemplate`. The project also needs DOTween and the TMP essentials: see "Getting started" in
  `README.md`.
- **Pull before you start and again before you push.** The package is also developed inside another Unity project and
  merged both ways.
- **Never force-push or rewrite `main`.** The merge into the other project starts from the last commit it took.
- Keep diffs small: no reformatting, mass renames or line-ending changes alongside a real change.
- Commit every `.meta` with its file, and move or delete the two together. Never regenerate a GUID: scenes and prefabs in
  other projects point at them.

## Rules for every change

1. **Bump `version` in `package.json`**, by a patch step, in the same commit. Games pick up updates by version. If someone
   else bumped it too, go one above the higher number.
2. **Update the docs in the same commit.** Most components have a `README.md` and a `README.html` in their folder with the
   same content. Update both, their "Describes package X.Y.Z" line, the component's version in the root `README.md` and
   `README.html`, and the `*Example.cs` if something new can be called from code. A new component gets all of these, and
   the root README says how its pages link back.
3. **A new string goes into `Runtime/_System/Translations/Translations.cs` in all 22 languages.** A missing language is a
   compile error on purpose, so do not loosen `Row`. Then run **Tools → FlappyBet → Rebuild Font Fallbacks**, because the
   Japanese, Korean and Chinese fonts hold only the characters in that file.
4. **Check that it compiles** in Unity's console, or with `dotnet build FlappyTemplateRuntimeAssembly.csproj` and
   `FlappyTemplateEditorAssembly.csproj` from the Unity project's root. Unity generates those files, and a script added
   since is silently left out of the build until Unity regenerates them. There are no automated tests.

## How it fits together

```
server → Socket → Incoming → StateManager.Inst.MainState → StateManager.Inst.Events → UI and game
game or UI → Emitter.Inst → Socket → server
```

| Folder | What is in it |
| --- | --- |
| `Runtime/_System/Socket/` | `Incoming` handles everything received, `Emitter` everything sent. WebGL talks through `JSPlugins/Socket.jslib`, the editor through the DLLs in `Plugins/SignalR`. |
| `Runtime/_System/States/` | `MainState` (what the server said), `MainEvents` (how to hear it change), `SettingStore` (the player's settings). |
| `Runtime/_System/Ui/` | The components, one folder each. |
| `Runtime/Prefabs/` | `FlappyManager`, `FlappyCanvas`, `FlappySlot`. |
| `Editor/` | Inspectors and the GameObject → UI (Canvas) → FlappyBet menu. |
| `WebGLTemplates/FlappyBet/` | The page round the build. Edit it here: the copy in a project's `Assets/WebGLTemplates` is overwritten from this one. |
| `Samples~/Slot Demo/` | A playable slot with a fake server. Unity does not compile this folder. Say so in the commit message when you change it, because the other project keeps its own copy. |

## Things that look like bugs or go wrong quietly

- **`MainState`'s DTO fields are never null**, whatever the `?` says: Unity fills them with blank objects. A null check
  cannot tell whether data has arrived. Listen to the matching event instead.
- **Input goes through the new Input System only** (`Keyboard.current`, null-checked). The Hotkeys API still takes
  `KeyCode` on purpose: saved scenes hold its numbers.
- **`UiSlotLayout` positions are fixed by design**, so that players find everything in the same place in every game. Looks
  go in `UiSlotSkin`. Do not add position, size or order options to either.
- **All windows share one look and size**, the slot page's own included, and are not skinned. Style values are saved in
  scenes, so a new default does not reach existing windows until **Restyle Windows** is run.
- **Japanese, Korean, Chinese, Hindi and Bengali show in English on purpose** (`Translator.EnglishOnly`). TextMesh Pro
  cannot shape Hindi or Bengali, and more fonts will not fix that.
- **Arabic, Persian and Urdu are handled by `ArabicText`** for every label. Compare its output with a browser's
  `dir="rtl"`, not by eye.
- **Playing in the editor writes letters into the dynamic font assets** in `Fonts/Resources/FlappyFonts`. Discard those
  changes unless you rebuilt the fonts on purpose.
- **"Total profit" in the game history window means the total won.** It is not a mistake.
- **Colours render lighter than their numbers**, because projects use Linear colour space. Judge them on screen.

## Code style

Match the file you are in: both tabs and spaces are used, and `#nullable enable` is set per file. Runtime code is in
`FlappyTemplate`, editor code in `FlappyTemplate.Editor`. Comments explain why, not what. Runtime code must work in WebGL:
no threads, and no file access outside `persistentDataPath`.
