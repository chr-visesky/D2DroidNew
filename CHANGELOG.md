# Changelog

## G2 playable release — 2026-09-02

- Built the fixed 45-degree Rogue Encampment-style Hub from the frozen
  Blueprint through Gaia terrain and project-controlled GeNa presets, using
  purchased Synty POLYGON assets without redistributing vendor source files.
- Added the camp obelisk entry and a seeded two-floor Dungeon Architect
  SnapGridFlow Rift with wide combat modules and runtime navigation.
- Completed the ORK-hosted combat, progress, guardian, native libd2 reward,
  idempotent inventory projection, return portal and checkpoint recovery loop.
- Promoted the passing Unity Fantasy Kingdom-mapped B lighting/APV configuration
  to the production camp.
- Passed 29/29 EditMode tests, the full PlayMode loop, component/Blueprint/native
  reward audits and the final G2 completion audit.
- Produced the Android ARM64 IL2CPP APK with `libd2item.so` and `libd2rules.so`;
  physical-device runtime, touch ergonomics and thermal performance remain a
  separate device acceptance step.

## Freeze v0.4 — 2026-09-01

- Added ADR-0010 and an evidence-gated D2 Native Rules Kernel boundary.
- Reclassified ORK as the RPG host and prohibited duplicate D2 formula ownership.
- Split build, mutable combat and per-attack/RNG inputs into separate ABI contracts.
- Added a capability evidence ledger and G1.5 Native feasibility sub-gates.
- Completed G1.5-P1: project-local Zig 0.16.0, pinned libd2 item tests, Windows DLL and managed ABI probe.
- Completed G1.5-P2 Unity Editor Native probe with the full 17/17 EditMode suite.
- Completed G1.5-P3 Android packaging evidence: AArch64 ELF, IL2CPP binding and APK inclusion; kept device runtime explicitly pending.
- Implemented the project-owned `d2rules` ABI v1 without modifying the pinned libd2 submodule.
- Added fixed P4 Windows/Unity Goldens for one Unique item stat materialization, table-driven Fire Ball calculation and a precomputed-AR basic attack.
- Cross-built and packaged `libd2rules.so` for Android arm64; verified exports and IL2CPP bindings while keeping device runtime/cross-target Golden pending.

## Freeze v0.2 — 2026-08-31

- Adopted Unity 6 LTS as the product engine.
- Adopted ORK Framework 3 as the RPG domain framework.
- Adopted Codex + Unity AI Gateway/MCP as the primary development loop.
- Kept libd2-item as the deterministic D2 item algorithm source through a native C ABI bridge.
- Defined Unity/ORK authority boundaries, D2 runtime bridges, Editor importers and automated validation.
- Converted the asset design to Unity Sprite, Tilemap, RoomPrefab, AnimationClip and RiftTheme outputs.
- Rebuilt delivery gates around Unity bootstrap, MCP automation, PlayMode smoke and Android build validation.

## Freeze v0.1 — 2026-08-31

- Created the D2droidNew repository bootstrap.
- Established the first rift-only product definition.
- Established libd2-item as the D2 item-generation boundary.
- Defined D2 assets as offline-converted Rift themes and room templates.
- Added the initial domain skeleton, contracts, ADRs and smoke workflow.
