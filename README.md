<p align="center">
  <img src="res/Icon.png" alt="Rombadil" width="128" />
</p>

<h1 align="center">Rombadil</h1>

<p align="center">
  <em>"It's aight" - Tom</em>
</p>

<p align="center">
  <a href="https://github.com/samuelmasse/Rombadil/actions/workflows/ci.yml"><img src="https://github.com/samuelmasse/Rombadil/actions/workflows/ci.yml/badge.svg" alt="CI" /></a>
  <img src="https://img.shields.io/badge/.NET-11-512BD4" alt=".NET 11" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-blue" alt="MIT License" /></a>
</p>

Rombadil is a cycle-accurate Nintendo Entertainment System (NES) emulator implemented in C# / .NET 11 on [AlvorKit](https://github.com/samuelmasse/AlvorKit) and Vulkan 1.3 across Windows, macOS, and Linux, alongside its 16-bit SNES companion [SuperRombadil](https://github.com/samuelmasse/SuperRombadil).

It implements the 6502 CPU (official and undocumented opcodes), cycle-exact PPU (dot-level rendering, NMI/VBL edge timing, mid-scanline palette and scroll splits, NTSC/PAL 50 Hz timing), band-limited `Blip` + Hermite resampled APU audio, 20+ cartridge mappers including `MMC5`, `VRC6`, and `Sunsoft 5B` expansion audio, plus standalone `rombadilasm` (6502 assembler) and `rombadil6502` (CPU emulator) CLIs. Commercial NES benchmarks run at `720` to `2,053 frame/s` (`12x` to `34x` real-time) with `0 B/op` managed allocations per frame.

This repository contains no commercial ROMs. Supply your own legally owned `.nes` or `.zip` images.

| Super Mario Bros. (`NROM`, Mapper 0)               | Super Mario Bros. 3 (`MMC3` scanline IRQ)         |
| :------------------------------------------------- | :------------------------------------------------ |
| ![Super Mario Bros.](docs/images/game-smb.png)     | ![Super Mario Bros. 3](docs/images/game-smb3.png) |
| **The Legend of Zelda (`MMC1`, Mapper 1)**         | **Mega Man 2 (`MMC1`, Wood Man stage)**           |
| ![The Legend of Zelda](docs/images/game-zelda.png) | ![Mega Man 2](docs/images/game-megaman2.png)      |

https://github.com/user-attachments/assets/d5cc7d3b-a1da-48b6-9f64-b36f3302b425

_60 fps capture with band-limited `Blip` + Hermite APU and expansion audio: Super Mario Bros. 3 (`MMC3`), Akumajou Densetsu (`Konami VRC6` expansion audio), Gimmick! (`Sunsoft 5B` expansion audio), Mega Man 2 (`MMC1`), and Super Mario Bros. (`NROM`)._

## Mappers and expansion audio

Rombadil supports 20+ iNES / NES 2.0 mappers, including full hardware expansion audio chips mixed through the band-limited `Blip` synthesizer (`1.79 MHz` CPU clock -> `96 kHz` Blip -> `44.1 kHz` Hermite resampler):

| Mapper family                    | iNES IDs         | Highlights                                                      | Example titles                           |
| :------------------------------- | :--------------- | :-------------------------------------------------------------- | :--------------------------------------- |
| **NROM / CNROM / GxROM**         | `0, 3, 66`       | Fixed/banked PRG and CHR boards                                 | Super Mario Bros., Arkanoid              |
| **MMC1 / MMC1A**                 | `1, 155`         | Serial shift register, battery SRAM, mirroring control          | The Legend of Zelda, Mega Man 2, Metroid |
| **UxROM / AxROM / BNROM**        | `2, 7, 34`       | PRG bank switching, 1-screen mirroring, tight PPU timing        | Castlevania, Contra, Battletoads         |
| **MMC3 / MMC6**                  | `4`              | A12-filtered scanline IRQ counter, split-screen status bar      | Super Mario Bros. 3, Kirby's Adventure   |
| **MMC5 (+ Expansion Audio)**     | `5`              | Extended attributes, split-screen, scanline IRQ, 2x pulse + PCM | Castlevania III: Dracula's Curse         |
| **MMC2 / MMC4**                  | `9, 10`          | PPU `$FD`/`$FE` tile-triggered CHR bank latches                 | Punch-Out!!, Fire Emblem                 |
| **Konami VRC2/4/6 (+ Audio)**    | `23, 24, 25, 26` | Cycle/scanline IRQs, 2x pulse + sawtooth expansion synth        | Akumajou Densetsu, Gradius II            |
| **Sunsoft FME-7 / 5B (+ Audio)** | `69`             | Cycle IRQ counter + YM2149F 3-channel expansion synth           | Gimmick!, Batman: Return of the Joker    |
| **Unlicensed / Other**           | `11, 71, 148`    | Color Dreams, Camerica, Sachen SA-008-A                         | Micro Machines, Crystal Mines            |

| Castlevania III (`MMC5` extended PPU + audio)                  | Akumajou Densetsu (`Konami VRC6` expansion audio)               | Gimmick! (`Sunsoft 5B` expansion audio)                    |
| :------------------------------------------------------------- | :-------------------------------------------------------------- | :--------------------------------------------------------- |
| ![Castlevania III MMC5](docs/images/mapper-mmc5-cv3.png)       | ![Akumajou Densetsu VRC6](docs/images/mapper-vrc6-akumajou.png) | ![Gimmick Sunsoft 5B](docs/images/mapper-fme7-gimmick.png) |
| **Battletoads (`AxROM`, cycle-exact Sprite 0 split)**          | **Castlevania (`UxROM`, Stage 1)**                              | **Contra (`UxROM`, Stage 1 Jungle)**                       |
| ![Battletoads AxROM](docs/images/mapper-axrom-battletoads.png) | ![Castlevania UxROM](docs/images/mapper-uxrom-cv1.png)          | ![Contra UxROM](docs/images/mapper-uxrom-contra.png)       |

## Couch UI and desktop features

Built on `AlvorKit.UI.Blend` and Vulkan 1.3 with a 10-foot keyboard-and-gamepad interface (Royal Violet, Boot Gold, and Jacket Cyan theme):

- **Home Library & Sources:** Browse multiple ROM directories and subfolders with a controller, open the native OS picker, or drag-and-drop folders, `.nes`, and `.zip` files onto the window.
- **Hold-to-Open Control Bridge:** Hold `LT` anytime during gameplay to pause, display the live shortcut overlay (`Quick Save`, `Quick Load`, `Fast-Forward`, `Speed`, `Volume`, `Mute`, `Fullscreen`, `Perf Overlay`), and release `LT` to resume.
- **Save States & Battery SRAM:** 5 save-state slots per ROM with SHA-256 ROM and payload verification, plus automatic `.sav` persistence.
- **Audio, Video & Display:** Master volume/mute, 4 selectable NES palettes (`Composite`, `Smooth`, `Sharp`, `Grayscale`), `Auto` / `NTSC 60 Hz` / `PAL 50 Hz` timing, `4:3 NTSC (8:7)` vs `1:1` aspect ratio, 8px overscan crop, integer scaling, Windowed / Maximized / Borderless modes, monitor selection, VSync, FPS caps, and `F3` perf overlay.
- **Inline Controls Remapping:** Full 2-player NES controller and emulator shortcut rebinding with multiple bindings per action and Violet (keyboard) / Cyan (gamepad) pills.

| Home ROM library                                     | Hold-`LT` Control Bridge overlay                             | In-game Pause menu                                   |
| :--------------------------------------------------- | :----------------------------------------------------------- | :--------------------------------------------------- |
| ![Home ROM Library](docs/images/ui-home-library.png) | ![Control Bridge Overlay](docs/images/ui-control-bridge.png) | ![In-Game Pause Menu](docs/images/ui-pause-menu.png) |
| **5-slot Save States (SHA-256 verified)**            | **Audio, Video, Palette & Region settings**                  | **Inline keyboard + gamepad rebinding**              |
| ![Save States Menu](docs/images/ui-save-states.png)  | ![Settings Menu](docs/images/ui-settings.png)                | ![Controls Menu](docs/images/ui-controls.png)        |

## Hardware accuracy and tests

CI runs `150/150` automated tests across `Rombadil.Cpu.Emulator.Test`, `Rombadil.Nes.Emulator.Test`, `Rombadil.Assembler.Test`, and `Rombadil.Test`:

| Suite                             | Verified coverage                                                                                      |
| :-------------------------------- | :----------------------------------------------------------------------------------------------------- |
| **6502 CPU (`nestest.nes`)**      | All `8,991` official and undocumented instruction trace lines verified on registers, flags, and cycles |
| **Blargg PPU VBL / NMI**          | All `10/10` cycle-exact VBL set/clear, NMI suppression, NMI on/off timing, and even/odd frame tests    |
| **Blargg Full Palette Visual**    | Pixel-exact `full_palette.nes` test rendering all `512` NES color + RGB emphasis bits in one frame     |
| **Blargg APU (2005 + Singles)**   | All `11/11` `blargg_apu_2005` + `8/8` `apu_test_rom_singles` length, IRQ, jitter, and DMC tests        |
| **CPU Dummy Writes & Core Fixes** | `cpu_dummy_writes_oam.nes`, `cpu_dummy_writes_ppumem.nes`, MMC3 A12 IRQ filtering, secondary mappers   |
| **6502 Assembler**                | `66` unit tests covering directives, labels, expressions, segments, opcodes, and error diagnostics     |
| **Host & Persistence**            | `12` tests for `.nes`/`.zip` ROM loading, TOML settings, save-state verification, and controls         |

<p align="center">
  <img src="docs/images/test-full-palette.png" alt="Blargg full_palette.nes showing all 512 NES colors and RGB emphasis bits in one frame" width="460" />
</p>

<p align="center"><em>Blargg's <code>full_palette.nes</code> verified pixel-for-pixel in CI: mid-scanline PPU timing displays all 512 NES color and RGB emphasis combinations on a single frame.</em></p>

## Performance

Measured with `Rombadil.Bench` (`.NET 11`, `Release`, `180` frames per sample on Intel Core Ultra 9 185H). Every sample checks framebuffer + audio-sample SHA-256 determinism across runs.

| Workload                | Mapper / workload exercised                      |      Throughput | Allocation |
| :---------------------- | :----------------------------------------------- | --------------: | ---------: |
| `Synthetic/CpuLoop`     | 6502 ALU, indexed, and subroutine loop           | `2,361 frame/s` |   `0 B/op` |
| `Synthetic/PpuApu`      | Full scrolling BG, 64 sprites, OAM DMA, 4 APU ch | `1,697 frame/s` |   `9 B/op` |
| **Super Mario Bros.**   | `NROM` (Mapper 0), World 1-1 gameplay            | `2,053 frame/s` |   `0 B/op` |
| **Mega Man 2**          | `MMC1` (Mapper 1), scrolling + sprites + APU     | `1,465 frame/s` |   `0 B/op` |
| **Legend of Zelda**     | `MMC1` (Mapper 1), overworld gameplay            | `1,361 frame/s` |   `0 B/op` |
| **Super Mario Bros. 3** | `MMC3` (Mapper 4), scanline IRQ + scrolling      | `1,233 frame/s` |   `0 B/op` |
| **Battletoads**         | `AxROM` (Mapper 7), tight PPU/CPU timing         | `1,230 frame/s` |   `0 B/op` |
| **Castlevania**         | `UxROM` (Mapper 2), Stage 1 gameplay             | `1,160 frame/s` |   `0 B/op` |
| **Castlevania III**     | `MMC5` (Mapper 5), extended PPU + IRQ + audio    |   `720 frame/s` |   `0 B/op` |

## Standalone 6502 toolchain

In addition to the NES emulator, this repository ships two standalone command-line tools:

- **`rombadilasm` ([src/Rombadil.Assembler.Cli](src/Rombadil.Assembler.Cli)):** Two-pass 6502 assembler with TOML segment maps (`Header`, `Code`, `Vectors`, `Chars`), labels, expressions, and line-accurate error reporting.
- **`rombadil6502` ([src/Rombadil.Cpu.Emulator.Cli](src/Rombadil.Cpu.Emulator.Cli)):** Standalone cycle-accurate 6502 runner with custom memory loading, region remapping, byte/word patching, and per-instruction trace output until `BRK`.

```bash
dotnet run --project src/Rombadil.Assembler.Cli -c Release -- program.asm --output program.nes
dotnet run --project src/Rombadil.Cpu.Emulator.Cli -c Release -- program.bin --memory-location 0x8000 --program-counter 0x8000
```

## Architecture and project layout

The NES hardware core (`Rombadil.Nes.Emulator`, `Rombadil.Cpu.Emulator`, `Rombadil.Cpu`) has zero graphics, windowing, or audio dependencies, keeping headless tests, benchmarks, CLI tools, and the Vulkan host on one core.

```mermaid
flowchart TD
    Host["Rombadil<br/>Vulkan 1.3 + Blend UI + Blip Audio"]
    Nes["Rombadil.Nes.Emulator<br/>PPU, APU, Bus + 20+ Mappers"]
    CpuEmu["Rombadil.Cpu.Emulator<br/>Cycle-Accurate 6502 Core"]
    Cpu["Rombadil.Cpu<br/>Opcodes + Addressing"]
    Asm["Rombadil.Assembler<br/>6502 Assembler + rombadilasm"]
    Cli["rombadil6502<br/>Standalone 6502 CLI"]

    Host --> Nes
    Nes --> CpuEmu
    Cli --> CpuEmu
    CpuEmu --> Cpu
    Asm --> Cpu
```

| Path                                                           | Role                                                                         |
| :------------------------------------------------------------- | :--------------------------------------------------------------------------- |
| [src/Rombadil](src/Rombadil)                                   | Desktop host, Vulkan presentation, `Blip` + Hermite miniaudio sink, Blend UI |
| [src/Rombadil.Nes.Emulator](src/Rombadil.Nes.Emulator)         | Cycle-accurate PPU, APU, expansion audio (`MMC5`, `VRC6`, `5B`), 20+ mappers |
| [src/Rombadil.Cpu.Emulator](src/Rombadil.Cpu.Emulator)         | Cycle-accurate 6502 CPU execution core and trace formatter                   |
| [src/Rombadil.Cpu](src/Rombadil.Cpu)                           | 6502 opcode table and addressing modes                                       |
| [src/Rombadil.Assembler](src/Rombadil.Assembler)               | 6502 assembler library (`Rombadil.Assembler.Cli` provides `rombadilasm`)     |
| [src/Rombadil.Cpu.Emulator.Cli](src/Rombadil.Cpu.Emulator.Cli) | Standalone 6502 execution CLI (`rombadil6502`)                               |
| [scripts/Rombadil.Dev](scripts/Rombadil.Dev)                   | Dev launcher with AlvorBridge live eval/patching and AlvorSense support      |
| [scripts/Rombadil.Package](scripts/Rombadil.Package)           | Cross-platform self-contained release packager                               |
| [tests](tests)                                                 | `nestest`, Blargg PPU/APU/palette ROM suites, assembler, and host tests      |
| [bench/Rombadil.Bench](bench/Rombadil.Bench)                   | Deterministic synthetic and local commercial NES ROM benchmark suite         |

## Controls

All settings, controls, battery saves, and save states live under `Documents/My Games/Rombadil/` (`Window.toml`, `Controls.toml`, `Settings.toml`, `Saves/`, and `States/`). Every binding can be edited in-app under **Controls**.

| Action                | Keyboard (P1 / P2)        | Controller (Hold `LT` for shortcuts)     |
| :-------------------- | :------------------------ | :--------------------------------------- |
| D-Pad                 | Arrows / `U, J, H, K`     | D-Pad / Left Stick                       |
| `A` / `B`             | `S` / `A` (P2: `F` / `D`) | `A` / `X`                                |
| Start / Select        | `W` / `Q` (P2: `R` / `E`) | `Start` / `Back`                         |
| Control Bridge (Hold) | _(Direct hotkeys below)_  | `LT` (pauses & shows shortcut overlay)   |
| Pause / Menu          | `Esc`                     | `Start` _(while holding `LT`)_           |
| Quick Save / Load     | `F5` / `F9`               | `RB` / `LB` _(while holding `LT`)_       |
| Fast-Forward          | `P`                       | `RT` _(while holding `LT`)_              |
| Speed / Volume        | `[` `]` / `-` `=`         | `LS` Left/Right / `LS` Down/Up           |
| Mute / Perf / Full    | `M` / `F3` / `F11`        | `RS` / `LS` / `Y` _(while holding `LT`)_ |
| Reset / VSync         | `Ctrl+R` / `F12`          | Pause menu / Settings -> Display         |

## Build and run

Rombadil builds from a sibling checkout next to [AlvorKit](https://github.com/samuelmasse/AlvorKit) (`.NET 11` SDK required):

```bash
git clone https://github.com/samuelmasse/AlvorKit.git
git clone https://github.com/samuelmasse/Rombadil.git

cd AlvorKit
dotnet run --project scripts/AlvorKit.Script.MathsGen -- --setup-local
dotnet run --project scripts/AlvorKit.Script.Bindgen -- all --strict --setup-local
dotnet run --project scripts/AlvorKit.Script.Solution -- --repo-root ../Rombadil

cd ../Rombadil
dotnet build Rombadil.slnx -c Release
dotnet test Rombadil.slnx -c Release
```

Launch the desktop app (opens the Home library, or pass a ROM path directly):

```bash
dotnet run --project src/Rombadil -c Release
dotnet run --project src/Rombadil -c Release -- "path/to/game.nes"
```

Run benchmarks (`Synthetic` runs everywhere, and local ROMs in `Documents/Roms/NES` or `ROMBADIL_BENCH_ROMS` enable `Commercial`):

```bash
dotnet run --project bench/Rombadil.Bench -c Release -- run
```

## License and legal

Rombadil source code is licensed under the [MIT License](LICENSE).

Nintendo Entertainment System (NES) is a trademark of Nintendo Co., Ltd. Rombadil is an independent emulator built on AlvorKit and includes no copyrighted game ROMs.
