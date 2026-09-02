# G2 scene tooling compatibility smoke — 2026-09-01

## Result

The component generation chain passes under Unity `6000.3.23f1`:

- Gaia Pro VS `4.2.5` created a real `128 x 128 x 40` Unity Terrain through
  `GaiaSessionManager.CreateOrUpdateWorld`.
- The installed Gaia Alpine Meadow `BiomePreset` created a real `Gaia.BiomeController`.
- GeNa Pro `3.5.11` loaded a generated project-controlled preset and its own `Spawn` API created a
  purchased Fantasy Kingdom prefab instance.
- The spawned instance resolves back to
  `Assets/Synty/PolygonFantasyKingdom/Prefabs/Buildings/Presets/SM_Bld_Preset_House_05_Optimized.prefab`.

Gaia schedules terrain creation through `EditorApplication.update`. Unity command-line
`executeMethod` does not return to that update loop while the smoke method is active, so the
Editor-only compatibility adapter drains Gaia's own operation coroutine in batch mode. It does not
create terrain or implement terrain logic itself.

## Controlled GeNa preset inventory

The deterministic Synty catalog scanner inspected `3,598` prefabs across Fantasy Kingdom, Adventure
and Dungeon Realms. Snow variants and non-environment/modular fragments are excluded from the bright
Act I Hub catalog. The importer created `21` actual GeNa preset prefabs containing `680` GeNa
prototypes across these roles:

- Building
- Camp
- Fence
- Road
- Prop Cluster
- Rock
- Vegetation

All resource trees are now ingested directly through GeNa's own `SpawnerEditor.AddGameObject` into the
prefab's main `SpawnerData`. The first batch implementation copied temporary data back into the prefab
and left resource-to-spawner references broken; that path was rejected after the real Map Builder test.
The regenerated 21 presets contain `1,381` non-null and zero null `SpawnerData` references.

The versioned manifest is
`Assets/D2droidNew/SceneGeneration/GeNaPresets/v1/g2-gena-preset-manifest-v1.csv`.

## Evidence

- Unity report: `build/unity-reports/g2-scene-tooling-smoke.txt`
- Unity log: `build/unity-logs/g2-scene-tooling-smoke.log`
- Generated scene: `Assets/D2droidNew/SceneGeneration/Smoke/G2SceneToolingSmoke.unity`
- Fixed-camera smoke image: `build/evidence/g2-scene-tooling-smoke.png`

## Visual acceptance boundary

This is compatibility evidence only. Gaia now assigns eight terrain layers, thirteen tree prototypes
and seven detail prototypes, but this smoke does not execute the full Biome Spawner stack. The Gaia day
look still renders the one smoke building incorrectly, while the purchased Synty vendor Overview scene
renders the source pack normally. The issue is therefore in the generated scene look/material context,
not proof of a bad source asset. This image is **not** Rogue Encampment visual approval evidence.
