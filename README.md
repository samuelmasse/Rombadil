# Rombadil

Rombadil is a cycle accurate NES emulator implemented in C# using OpenTK (OpenGL, OpenAL, GLFW).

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

## Utils

- `rombadilasm` is a 6502 assembler
- `rombadil6502` is a standalone 6502 CPU emulator

## Controls & Settings

Player settings, controls, and battery saves live under `Documents/My Games/Rombadil/` (`Window.toml`, `Controls.toml`, and `Saves/`). Edit `Controls.toml` to remap any button, adjust 2-player device routing under `[Players]`, or delete it to restore defaults.

| Action               | Player 1                 | Player 2                 |
| -------------------- | ------------------------ | ------------------------ |
| D-Pad                | Arrow keys / Pad 1 D-Pad | U, J, H, K / Pad 2 D-Pad |
| A / B                | S / A (Pad 1 A / X)      | F / D (Pad 2 A / X)      |
| Start / Select       | W / Q (Pad 1 Start/Back) | R / E (Pad 2 Start/Back) |
| Pause / Fast-Forward | Esc / P                  | Esc / P                  |
| Slower / Faster      | `[` / `]`                | `[` / `]`                |
| Reset Console        | Ctrl+R                   | Ctrl+R                   |
| Fullscreen / VSync   | F11 / F12                | F11 / F12                |

## Developer Scripts

Use AlvorSense for visual capture:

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
