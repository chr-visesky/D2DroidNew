# Initial work items

These are intended to become GitHub issues after the remote repository is writable.

## Epic: G1 upstream bootstrap

1. Pin and initialize FLARE Engine/Game/libd2 submodules.
2. Reproduce FLARE desktop build on Windows.
3. Upgrade Android Gradle/SDK/NDK while preserving the pinned C++ runtime.
4. Reduce Android ABI to arm64-v8a for product builds.
5. Add Windows and Android smoke CI scripts.

## Epic: G2 rift runtime

1. Implement RiftRunState serializer.
2. Implement ThemeCatalog and deterministic Seed derivation.
3. Add Camp Obelisk UI.
4. Generate multi-floor Standard Rift with placeholder rooms.
5. Add ProgressTracker and summon-safe progress accounting.
6. Spawn one Guardian and settle one Reward Cache.
7. Resume an interrupted Rift without duplicate rewards.

## Epic: G3 asset vertical slice

1. Select donor codecs/converters for MPQ, DCC, DC6, DT1, DS1 and TBL.
2. Define conversion-manifest schema implementation.
3. Convert one DT1 pack to FLARE tileset.
4. Convert one DS1 preset to RoomTemplate.
5. Convert Fallen modes/directions to FLARE AnimationSet.
6. Convert one Sorceress animation family.
7. Convert one item icon and one missile effect.

## Epic: G4/G5 item vertical slice

1. Fork libd2 and define ABI v3 structures.
2. Export materialized RolledStats.
3. Cross-build libd2-item static library for Android arm64.
4. Implement D2ItemInstanceData serialization.
5. Add base-code-aware ItemSelector.
6. Integrate Monster death → TC → FLARE Loot.
7. Add D2 Tooltip Builder and unsupported-stat diagnostics.
