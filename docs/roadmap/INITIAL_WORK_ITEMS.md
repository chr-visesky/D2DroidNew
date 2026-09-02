# Current work items after Freeze v0.4

## G1 closure

1. Restore a stable Unity Personal licensing channel for hidden batchmode.
2. Re-run compile and the complete EditMode suite without controlling the desktop.
3. Capture live Unity Pipeline/MCP Scene/GameObject/Console evidence.
4. Keep the previously passing Android shell artifact as historical evidence until a new build is produced.

## G1.5-P2 Unity Native probe

1. Import the generated Windows x64 `d2item.dll` through the Windows-only Plugin path.
2. Verify PluginImporter platform/CPU settings.
3. Run `G15NativeBoundaryTests` and confirm ABI 2 plus managed layout assertions.
4. Record compile/test XML and plugin hash.

## G1.5-P3/P4 cross-platform thin slice

1. Cross-build Android arm64 `libd2item.so` with the project-local Zig toolchain.
2. Add IL2CPP-safe P/Invoke and runtime probe.
3. Implement only the ABI v3 subset needed for one item materialization Golden.
4. Add Fireball calculation and one attack C ABI behind explicit capability IDs.
5. Compare Windows/Android semantic digests and replay data.

## G2 playable Rift shell

1. Implement RiftRunState serializer and deterministic RNG streams.
2. Create the camp/obelisk flow.
3. Gate Dungeon Architect through deterministic layout, save/resume and Android performance checks.
4. Generate at least two floors, progress, guardian and reward cache.
5. Add PlayMode smoke without using unverified D2 formulas as production rules.
