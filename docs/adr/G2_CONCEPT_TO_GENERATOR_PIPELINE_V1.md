# G2 concept-to-generator pipeline V1

Status: active implementation route, 2026-09-01.

防回归摘要同时登记在 `docs/authority/IMPLEMENTATION_CORRECTNESS_LEDGER.md`；后续修改
Blueprint、GeNa Preset 或批处理 Adapter 前必须先核对该台账。

## Why the route changed

GeNa Map Builder is a mature town/city/village generator. Its own `AreaSpawnBuilder` divides a valid
area into a random road-and-lot grid, then fits weighted Spawners into the available lots. That is a
good component smoke and a useful future town generator, but it cannot preserve a specific Rogue
Encampment composition from a visual target. Giving it every purchased building preset produced a
random town, which is the wrong art-direction owner for G2.

The production Hub therefore uses a concept-first route. Project code traces semantic configuration
from an approved image and invokes Gaia and GeNa to generate the physical result. It does not place
purchased Prefabs or implement a competing terrain, road, fence or scatter algorithm.

## Frozen three-stage flow

1. **Master concept** - freeze one bright, Synty-POLYGON-compatible Rogue Encampment overview.
2. **Semantic trace** - convert the image into normalized zones, functional anchors, road splines,
   palisade splines and Gaia masks. This trace names roles, not individual purchased Prefabs.
3. **Component generation** - Gaia builds terrain/biome/environment from the masks; GeNa builds roads,
   fences, structure clusters and dressing from controlled role Presets; ORK binds gameplay anchors.

The current master image is `docs/art/g2-rogue-encampment-master-concept-v1.png`. Its machine-readable
trace is `Assets/D2droidNew/SceneGeneration/LayoutSpecs/G2RogueEncampmentLayoutV1.json`.

## What the trace may contain

- the camp footprint and vegetation exclusion/fill masks;
- entry, central fire and Rift obelisk functional anchors;
- tent/healer, forge/equipment, trader/stash and guard-post zones;
- the main road, footpaths and two palisade spline segments with a gate opening;
- normalized coordinates and world scale;
- GeNa/Gaia role names, profile names and density/width parameters.

It may not contain:

- a purchased Prefab-to-world-coordinate table;
- a project-owned town-grid, road-mesh, fence-segment or vegetation-scatter algorithm;
- per-prop placement chosen by Codex;
- a parallel runtime map-generation manager.

## Blueprint and GeNa ownership boundary

The fixed Hub does not mean that the Blueprint owns every transform. The Blueprint owns only the
stable art-direction constraints needed to reproduce the approved camp:

- the outer camp boundary and the south-gate opening;
- the road graph, functional-zone polygons and major semantic anchors;
- building frontage toward a road/plaza, exclusion margins and evidence-camera samples;
- admitted role Presets, density ranges and deterministic Hub seed.

GeNa owns the construction inside those constraints: spline sampling, spawned segment positions,
ground snapping, tangent alignment, resource choice and functional-cluster dressing. A project
adapter may drive a vendor queue or map a semantic role into a GeNa setting, but may not replace
the Spline Spawner with a project-owned fence-placement loop.

The Palisade implementation is the reference example. The Blueprint supplies two boundary splines
whose endpoints leave the south-gate opening. `GeNaSpawnerExtension.Spawn()` produces the wall
segments with `AlignToSpline`, a 2.8 metre flow rate and a fixed 90 degree local-axis offset required
by the admitted Fantasy Kingdom spike-wall Prefabs. The batch smoke admits 45 to 58 segments and
rejects any renderer-bounds intersection with a building, tent, market stall or cart. Random global
yaw and scale remain disabled in the controlled Preset.

## Headless execution boundary

Both generators have passed Unity `6000.3.23f1` batch execution in this project.

- GeNa: the Editor adapter supplies controlled Presets and invokes the vendor Map Builder, Spawner and
  Spline extension APIs. Unity batchmode does not tick GeNa's queued Spline spawn automatically, so
  the adapter drives the vendor `GeNaManager.SpawnEntryQueue` until it is empty while draining GeNa's
  own coroutine bridge synchronously. The queue entries, SpawnCalls and entity creation remain GeNa
  operations; the adapter does not calculate or place wall segments.
- Gaia: world creation, Stamp, BiomeController and Spawner remain Gaia operations. Gaia schedules some
  work through editor updates, so the Editor adapter waits for Gaia's own active operation to finish.
  It does not reproduce the operation.

This is sufficient for AI-driven iteration. Replacing Gaia would only be reconsidered if the same
layout seed or semantic trace fails three fresh batch runs, cannot be rebuilt on a clean checkout, or
cannot produce deterministic evidence artifacts.

## Component binding plan

| Trace element | Component operation | Project input |
|---|---|---|
| Terrain base | Gaia World/Stamp session operation | terrain profile, stamp and seed |
| Clearing/fringe | Gaia Biome/Spawner masks | normalized clearing mask and density parameters |
| Main road/footpaths | GeNa Spline + Road Extension | traced spline points, width and road profile |
| Palisade | GeNa Spline + Spawner Extension | two traced spline segments and Palisade role Preset |
| Structure zones | GeNa controlled role Spawners | zone bounds, weighting and role names |
| Campfire/obelisk/gate | GeNa anchor Spawners | semantic anchors and role names |
| NPC/interaction points | ORK components/Schematics | generated semantic anchor IDs |

Map Builder remains in the test suite as a real vendor capability smoke. It is no longer the final
Rogue Encampment composition authority.
