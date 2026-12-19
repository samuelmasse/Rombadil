# Rombadil

Rombadil is a cycle-accurate NES emulator implemented in C# on AlvorKit (Vulkan, GLFW, miniaudio, and Blend UI).

<table>
  <tr>
    <td>
      <img src="res/Icon.png" width="80" alt="Rombadil Icon">
    </td>
    <td style="padding-left: 12px;">
      <strong>“It's aight”</strong><br>
      <em>– Tom</em>
    </td>
  </tr>
</table>

## Features

- **Home Screen & ROM Library:** Manage ROM library source folders in **Sources** (browse folders directly with a controller, click **Open File Explorer** / **Open Finder** / **Open Files** for the OS picker, or drag-and-drop folders/`.nes`/`.zip` files onto the window), navigate subfolders cleanly, and browse **Library** and **Recent** tabs.
- **Pause Menu & Controller Bridge:** Hold **Control Bridge** (`LT` by default, rebindable) anytime during gameplay to pause, display the live Emulator Controls overlay, and activate controller shortcuts (`Start`, `RB`, `LB`, `RT`, `Left Stick`, `RS`, `Y`, `LS`), then release to resume. Keyboard shortcuts work directly. All menus support D-Pad / Left Stick navigation, Right Stick scrolling, `A`/`Enter` confirm, `B`/`Esc` back, and `LB`/`RB` or `[`/`]` tab switching.
- **In-App Controls Remapping:** Remap Player 1, Player 2, Emulator, and System bindings inline inside **Controls** for keyboard and gamepads (including adding multiple bindings, clearing individual slots, and resetting defaults).
- **Multi-Slot Save States & Battery Saves:** 5 save-state slots per ROM (plus `F5` Quick Save / `F9` Quick Load) with integrity verification, alongside automatic battery-backed `.sav` persistence.
- **Audio, Video & Display Settings:** Master volume and mute, AlvorKit window modes (Windowed / Maximized / Borderless), monitor selector, VSync (`Off` / `On`), foreground and background FPS caps, NTSC overscan crop, `NTSC 4:3 (8:7)` vs `1:1` aspect ratio, integer scaling, selectable NES palettes (`Composite`, `Smooth`, `Sharp`, `Grayscale`), NTSC/PAL 50 Hz timing, and built-in performance overlay (`F3`).
- **Supported Mappers:** NROM (0), MMC1 (1), UxROM (2), CNROM (3), MMC3 & MMC6 (4), MMC5 with expansion audio (5), AxROM (7), MMC2 (9), MMC4 (10), Color Dreams (11), VRC2/VRC4 (23, 25), VRC6a/b with expansion audio (24, 26), BNROM / NINA-001 (34), GxROM (66), Sunsoft FME-7 / 5B with expansion audio (69), Camerica (71), Sachen SA-008-A (148), and MMC1A (155).

## Utils

- `rombadilasm` is a 6502 assembler
- `rombadil6502` is a standalone 6502 CPU emulator

## Controls & Settings

All settings, controls, battery saves, and save states live under `Documents/My Games/Rombadil/` (`Window.toml`, `Controls.toml`, `Settings.toml`, `Saves/`, and `States/`). Every binding and setting can be configured in-app via **Controls** and **Settings** (or reset to defaults at any time).

| Action                | Keyboard (P1 / P2)  | Controller (Hold Bridge for shortcuts)   |
| --------------------- | ------------------- | ---------------------------------------- |
| D-Pad                 | Arrows / U, J, H, K | D-Pad / Left Stick                       |
| A / B                 | S / A (P2: F / D)   | A / X                                    |
| Start / Select        | W / Q (P2: R / E)   | Start / Back                             |
| Control Bridge (Hold) | _(N/A)_             | LT (pauses & activates shortcuts)        |
| Pause / Menu          | Esc                 | Start _(while holding Bridge)_           |
| Quick Save / Load     | F5 / F9             | RB / LB _(while holding Bridge)_         |
| Fast-Forward          | P                   | RT _(while holding Bridge)_              |
| Slower / Faster       | `[` / `]`           | LS Left / Right _(while holding Bridge)_ |
| Volume Down / Up      | `-` / `=`           | LS Down / Up _(while holding Bridge)_    |
| Mute Audio            | M                   | RS _(while holding Bridge)_              |
| Fullscreen            | F11                 | Y _(while holding Bridge)_               |
| Performance Overlay   | F3                  | LS _(while holding Bridge)_              |
| Reset Console         | Ctrl+R              | _(Pause menu)_                           |
| VSync                 | F12                 | _(Settings → Display)_                   |
| Menu Tab / Scroll     | `[` / `]` / Wheel   | LB / RB / Right Stick                    |

## Developer Scripts

Use AlvorSense for visual capture (pass `-- --home` to start on the Home screen, or pass a ROM path after `--`):

```powershell
dotnet run --project ..\AlvorKit\scripts\AlvorKit.Script.AlvorSense -- start --id rombadil --project scripts\Rombadil.Dev --workdir .
dotnet run --project ..\AlvorKit\scripts\AlvorKit.Script.AlvorSense -- send --id rombadil --command "render" --command "screenshot out\shots\rombadil.png"
dotnet run --project ..\AlvorKit\scripts\AlvorKit.Script.AlvorSense -- stop --id rombadil
```

## Repository solution

From this checkout, generate the gitignored solution from projects and evaluated
dependencies, then open `Rombadil.slnx`:

```powershell
dotnet run --project ../AlvorKit/scripts/AlvorKit.Script.Solution -- --repo-root .
```

Add `--watch` for continuous updates. See
[the solution workflow](../AlvorKit/docs/Solutions.md) for discovery and CI.
