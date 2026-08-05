# ZenDeck

> A low-profile touch cockpit for the ASUS Zenbook ScreenPad-style secondary display.

ZenDeck turns a long, shallow Windows display into an always-ready control surface: large hotkeys, a relative touchpad, a procedural pond, music tools, and a compact tabletop workspace. It is intentionally specific hardware software—dark, tactile, fast to read, and built around a fixed `2048 × 579` stage.

## What works today

| Surface | Current state |
| --- | --- |
| Shell | Borderless, always-on-top WinUI window; automatically targets the widest secondary monitor it can find |
| Hotkeys | Copy, paste, undo, media, volume, browser, app, and file-location actions through Windows input APIs |
| Felix home | Clock, 15-minute focus timer, configurable quick strip, and a location-neutral weather shortcut |
| Touchpad | Relative pointer movement across the virtual desktop with tap-to-click and a visible proxy cursor option |
| Pond | Procedural fish, food, plants, particles, day cycle, saved slots, and lightweight local persistence |
| Piano | Touch keyboard, generated synthesis, sustain, labels, presets, scales, and trainer modes |
| DJ / Loop | Local-track playback, transport controls, scratch interaction, generated pad sounds, and starter loop controls |
| RPG table | Pan/zoom/rotate map, movable tokens, initiative, dice, HP/conditions, drawing, map saves, token folders, and a small sample quest |
| Bug desk | Local bug-note capture, search, archive, and folder access |

The meditation, gesture, soundboard, and creator-console areas are experimental. Several interactions are useful demonstrations rather than production-grade creative tools. There is no installer or automated test suite yet.

## Design character

ZenDeck uses a true-black foundation, restrained lime and cyan signals, oversize touch targets, and deliberate hold-to-confirm behavior for destructive actions. The interface is dense underneath but calm on the surface: the selected tab is unmistakable, state is shown in place, and the most common controls sit within easy thumb reach.

The small human detail is the pond. A utility surface occasionally remembers that water exists.

## Requirements

- Windows 10 version 1809 or newer; Windows 11 is the primary target
- .NET 8 SDK
- Windows App SDK / WinUI build tooling supported by the project restore
- A registered Windows App Runtime compatible with the project’s Windows App SDK version for local launch
- Visual Studio with the Windows application development workload is recommended
- `x64` is the verified local target
- A wide secondary touch display is strongly recommended

The project targets `net8.0-windows10.0.26100.0` and uses Microsoft Windows App SDK `2.2.0`. Package restore requires internet access the first time.

## Build and run

From PowerShell in the repository root:

```powershell
dotnet restore .\ZenDeck\ZenDeck.csproj -p:Platform=x64
dotnet build .\ZenDeck\ZenDeck.csproj -p:Platform=x64
dotnet run --project .\ZenDeck\ZenDeck.csproj -p:Platform=x64 --no-build
```

The optional `ZenDeckLauncher.csproj` builds a tiny Windows Forms launcher that runs the already-built WinUI project. It is a developer convenience, not a self-contained installer:

```powershell
dotnet build .\ZenDeckLauncher.csproj -c Release
```

Generated executables and runtime bundles are intentionally excluded from version control. Build them locally from the source above.

## Repository map

```text
ZenDeck/
├── MainWindow.xaml(.cs)        secondary-display selection and window shell
├── MainPage.xaml(.cs)          fixed control surface and current interaction logic
├── Models/                     action data contracts
├── Services/                   actions, configuration, pond, piano, and bug persistence
├── Assets/                     application artwork and generated pad sounds
└── Properties/                 launch and publish profiles

ZenDeckLauncher.cs              optional source-based launcher
ZenDeckLauncher.csproj
_zen_pond_pack/                 original pond concept and implementation reference
```

`MainPage.xaml.cs` is currently large because the prototype grew through rapid hardware iteration. A future architecture pass should separate tab state and rendering into focused controls without changing the tactile interaction contract.

## Local data and privacy

ZenDeck has no analytics service, account system, or cloud sync. It stores configuration and working files beneath the current Windows user’s local application-data folders, including:

- interface settings and quick-key state;
- pond save slots;
- bug notes;
- RPG map saves and token captures;
- the path and playhead for the last locally chosen DJ track.

Hotkeys can control other applications, and some actions open Windows folders or public websites. Review `Services/ActionRunner.cs` before adapting the app for a shared or kiosk computer. Local files, logs, private agent notes, build output, packages, and generated binaries are excluded from this repository.

## Hardware and safety notes

- Monitor selection is heuristic: ZenDeck chooses the widest secondary display. On unusual multi-monitor rigs, it may choose the wrong screen.
- The window is borderless, non-resizable, hidden from normal task switching, and always on top by design.
- Input automation uses Windows `user32.dll`. Test custom key mappings before relying on them in a live workflow.
- Layout is intentionally fixed to the target ScreenPad geometry; this is not a responsive general-purpose desktop UI.
- Hold-to-close protects the primary destructive action, but individual operating-system shortcuts can still affect whichever app has focus.

## Verification

The publication build was checked with:

```powershell
dotnet build .\ZenDeck\ZenDeck.csproj -p:Platform=x64
dotnet build .\ZenDeckLauncher.csproj -c Release
```

Launch verification requires a responsive `ZenDeck` window with a non-zero main-window handle. On the publication machine, both source projects built with zero warnings and zero errors, but the application could not complete Windows App Runtime activation: direct launch ended with `REGDB_E_CLASSNOTREG` while initializing the Windows App SDK deployment manager. No screenshot is presented as verified until the matching Windows App Runtime is installed/registered and the real window passes that check.

## License

No project license was supplied with ZenDeck, so none has been added. The repository is public for inspection, but public visibility alone does not grant permission to copy, modify, or redistribute the code or assets.
