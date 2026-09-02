# G2 Hub component-owned toolchain smoke — 2026-09-01

## Result

The full Hub map-generation ownership chain passes under Unity `6000.3.23f1`:

`Gaia World/Stamp -> Gaia Biome/Spawner -> GeNa Map Builder/AreaSpawnBuilder -> GeNa Roads`

The test scene contains no project-written terrain, lot, road or scatter algorithm. Project Editor code
selects versioned profiles, supplies controlled purchased-asset Presets, invokes the installed tools and
records their output.

## Measured output

- Gaia terrain: `384 x 80 x 384` metres.
- Gaia biome: `Alpine Meadow`, restricted to its eight terrain texture layers.
- Gaia purchased-environment Spawner: 163 generated Synty objects.
- GeNa Map Builder inputs: 39 one-structure controlled lot Presets.
- GeNa candidate areas: 3; built areas: 1.
- GeNa road curves: 18.
- GeNa purchased output: 118 objects and 31 distinct building types.
- Direct project placement algorithm: none.

The original GeNa PW road shader rendered bright blue under the pinned Unity 6 URP setup. The
compatibility route now derives a project GeNa Dirt Road Profile, selects GeNa's supported `Material`
mode with a URP Lit material, assigns it to the generated `GeNaRoadExtension`, and lets the extension
rebuild its own road meshes. No road geometry or path is project-generated.

## Evidence

- Raw report: `build/unity-reports/g2-hub-toolchain-smoke.txt`
- Unity log: `build/unity-logs/g2-hub-toolchain-smoke.log`
- Look audit: `build/unity-reports/g2-hub-toolchain-look-audit.txt`
- Generated scene: `Assets/D2droidNew/SceneGeneration/Smoke/G2HubToolchainSmoke.unity`
- Fixed-camera image: `build/evidence/g2-hub-toolchain-smoke.png`

## Acceptance boundary

This is a map-tool ownership and Unity 6 compatibility pass only. It is not the final Rogue Encampment
composition and it is not visual approval. The image still contains a small set of bright-pink generated
objects and the current day lighting is flatter than the Golden Look target. Those must be resolved
through Synty catalog exclusions/material migration, GeNa Preset tuning and Gaia/URP look configuration;
they do not authorize hand placement or a replacement generator.
