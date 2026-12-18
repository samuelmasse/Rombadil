# Game Repository Instructions

Before working in this repository, read:

1. This repository's `README.md` and relevant project and source files.
2. `../AlvorKit/AGENTS.md`.
3. `../AlvorKit/docs/GameRepositoryInstructions.md`.

Those shared game instructions apply repository-wide unless a closer
`AGENTS.md` or the local overrides below say otherwise. Do not assume any
sibling game repository exists.

## Local Overrides

- **Emulator Test Suite (`GAME-TEST-DEFAULT-001` override):** Rombadil is a
  cycle-accurate NES emulator rather than a content-driven game. Comprehensive
  unit tests are expected in `tests/Rombadil.Nes.Emulator.Test`,
  `tests/Rombadil.Cpu.Emulator.Test`, `tests/Rombadil.Assembler.Test`, and
  `tests/Rombadil.Test` for CPU/PPU/APU/bus accuracy, mappers, ROM validation,
  save states, settings, and input/ROM loading.
