# G1.5 Native foundation evidence — 2026-09-01

## Scope

This record covers P1 Windows host boundary and P2 Unity Editor boundary only. It does not accept Android, Item ABI v3, materialized stats, skills or combat.

## Pinned inputs

- libd2 commit: `ac4d735e57fcab6a3c356f810bb256da95a93716`;
- Zig: `0.16.0`, project-local x86_64-windows archive;
- Zig archive SHA-256: `68659eb5f1e4eb1437a722f1dd889c5a322c9954607f5edcf337bc3684a75a7e`;
- Unity: `6000.3.23f1` Personal.

## P1 results

- pinned libd2 item `zig build test`: exit 0;
- ReleaseFast Windows `d2item.dll`: 1,121,280 bytes;
- DLL SHA-256: `2d363f05c15283ab768b52dff1227707e2aa5f816b9ce5cb554857065f55c03c`;
- managed host loaded the exact DLL and returned ABI `2`;
- managed host validated `D2ItemDropV2` size 52 and item seed offset 48;
- rule POD sizes: StatAtom 16, BuildSnapshotHeader 48, CombatStateHeader 48, AttackContextHeader 56.

Reproduction entry: `scripts/windows/native-g1_5.ps1`.

## P2 results

- Unity hidden batchmode result: `Passed`;
- total/passed/failed/skipped: `17/17/0/0`;
- `UnityLoadsPinnedWindowsItemPlugin`: Passed;
- `UpstreamItemAbiLayoutMatchesPinnedHeader`: Passed;
- `ProjectRulesContractsKeepBuildAndMutableCombatStateSeparate`: Passed.

Local evidence paths:

- `build/unity-reports/editmode-results.xml`;
- `build/unity-logs/g1-editmode.log`;
- `build/native-g1.5/windows/manifest.json`.

The first sandboxed Unity attempt could not access the real user's licensing channel and was stopped. The same hidden test run under the activated Windows user resolved the entitlement and passed; no desktop interaction was used.

## Still pending

- Android arm64 `.so` and IL2CPP/runtime load;
- Item ABI v3 buffer/error/materialized-stat implementation;
- Spirit/Rare/Unique item Goldens;
- Fireball and attack Native APIs/Goldens;
- Windows/Android semantic digest equality.
