# G2 map generation toolchain V1

Status: accepted component ownership, revised by the concept-first Hub route on 2026-09-01.

## Decision

The Hub and Rift use the installed generators as their physical-layout owners. Project code may build
Editor importers, configure assets and bind gameplay meaning, but it may not calculate a replacement
terrain, road network, town layout, dungeon topology or spawn distribution.

| Layer | Component-owned route | Project-owned work |
|---|---|---|
| Hub terrain | Gaia `WorldCreationSettings` -> `GaiaSessionManager.CreateOrUpdateWorld` -> World Designer/Stamper session operations | Select a versioned terrain profile and seed; invoke the vendor operation in batch mode |
| Hub biome | Gaia `BiomePreset.CreateBiome(true)` -> its `BiomeController` auto-spawner stack -> Gaia spawn/session operation | Use Alpine Meadow for terrain textures and a Gaia coverage GameObject Spawner for purchased Synty vegetation; capture counts and output |
| Hub composition | Approved master concept -> normalized semantic layout trace | Trace zones, anchors, spline guides and masks; never trace individual purchased Prefab coordinates |
| Hub lots and roads | GeNa Spline/Spawner extensions using controlled role Presets and the traced guide splines | Supply zone/anchor roles, road widths, profile and fixed seed |
| Hub fences and dressing | GeNa Spline/Spawner extensions using controlled Fence, Camp, PropCluster, Rock and Vegetation Presets | Assign existing Presets to traced splines/zones; tune density and exclusions |
| Hub gameplay points | ORK interaction components and Schematics attached after generation | Map generated semantic anchors to ORK data; do not reposition the generated composition |
| Rift topology | Dungeon Architect SnapGridFlow Flow Graph + Module Database + connection prefabs | Configure D2-like paths, multiple floors, keys/goal/boss constraints and deterministic seed |
| Rift contents | Dungeon Architect Spawn Items/Placeable Markers/Theme mappings | Map marker IDs to ORK `CombatantSpawner`, loot/cache and portal configurations |
| Rift navigation | Dungeon Architect runtime navigation with theme nodes marked `Affects Navigation`, backed by Unity AI Navigation | Enable and validate component configuration only |

Dungeon Architect remains Rift-only and does not arrange the Hub. Gaia and GeNa do not own RPG state,
combatants, inventory or abilities; those remain ORK/libd2 mappings.

## Fixed Hub and random Rift boundary

The same generators serve two different lifetime policies:

- the Rogue Encampment Hub is generated in the Editor/headless pipeline from the approved Blueprint,
  fixed seed `22051998` and versioned GeNa Presets, then saved as a normal fixed Unity scene;
- the Hub is never regenerated from a random seed when a player enters it, so NPC bindings, stash,
  waypoints, collision and visual composition remain stable across sessions;
- free Gaia + GeNa Map Builder generation is retained only as an automation-ceiling comparison, not as
  the production Hub source;
- large and small Rifts are generated at runtime by Dungeon Architect from a random seed, and save data
  persists the seed, floor and progress so loading reconstructs the same unfinished Rift.

This boundary permits component-owned automation without making the authored camp random or replacing
Dungeon Architect's procedural Rift topology.

## GeNa preset semantics

The installed GeNa Map Builder treats each input Spawner's `SpawnRange` as the lot footprint and invokes
that Spawner once at a fitted lot. Therefore:

- the seven broad category Presets remain the controlled source for dressing and spline spawning;
- Map Builder receives derived one-structure Presets with exactly one prototype and one instance;
- the Editor importer measures bounds through GeNa's own utility and derives the lot footprint;
- the importer calls GeNa's official ingestion API against the prefab's main `SpawnerData`;
- no prefab coordinates or town grid are written by project code.

The current generated inventories are:

- 21 broad role Presets containing 680 purchased Synty prototypes;
- 39 Map Builder lot Presets: 13 Adventure buildings, 25 Fantasy Kingdom buildings and one
  structure-sized Fantasy Kingdom camp preset;
- manifests under `Assets/D2droidNew/SceneGeneration/GeNaPresets/v1`.

The final Hub road presentation is also component-owned. The approved concept is traced into a small
set of guide points, then GeNa's own spline and `GeNaRoadExtension` create the road meshes. The project
assigns a derived GeNa Dirt Road Profile in `Material` mode and asks that same extension to execute.
This is the smallest Unity 6 URP migration for the vendor profile. Project code does not build road
meshes, fence segments or intersections.

## Real smoke result

Under Unity `6000.3.23f1`, GeNa Map Builder found one valid area on a Gaia-created 384 m terrain and,
from the 39 lot Presets, generated:

- 188 purchased Synty scene objects;
- 37 distinct purchased building prefab types;
- 18 component-owned internal road curves.

The raw report is `build/unity-reports/g2-gena-map-builder-smoke.txt`. This is generator ownership
evidence, not art acceptance: the diagnostic road material and some source-material contexts remain
visually invalid and must be fixed through GeNa/Gaia/URP configuration.

The combined Hub smoke executed the component compatibility order on one scene:

1. Gaia created a 384 m terrain and applied the project Stamp through its Session API.
2. Alpine Meadow supplied eight terrain layers.
3. Gaia's coverage GameObject Spawner generated 163 purchased Synty environment objects.
4. GeNa Map Builder consumed 39 controlled lot Presets, found three candidate areas and built one.
5. GeNa generated 18 road curves and 118 purchased Synty objects spanning 31 building types.
6. GeNa's road extension re-rendered the road network with the project GeNa Dirt Road Profile.

The combined raw report is `build/unity-reports/g2-hub-toolchain-smoke.txt`; it records
`DirectPlacementAlgorithm=None`. This proves ownership and headless compatibility, not Rogue
Encampment composition or visual acceptance. Map Builder remains a vendor capability smoke; the final
Hub follows `G2_CONCEPT_TO_GENERATOR_PIPELINE_V1.md` so its composition comes from the approved image
rather than a random town grid.

## Rejected paths

- The previous `G2ProjectSetup.CreateCampScene` hand-places tents, NPCs, props, paths, fences and lights
  with explicit coordinates. It is legacy scaffolding and must not be used for the new Hub. Its former
  `Configure` entry point now fails closed and the legacy body has no menu or command-line entry point.
- A category-wide random scatter Spawner is not a Map Builder building-lot input.
- Copying temporary GeNa data into a prefab is rejected because nested resources retain dead
  `SpawnerData` references.
- Project-written road, fence, vegetation or lot-placement algorithms are prohibited.
- The existing three manually offset Grid dungeons are not the production Rift route; SnapGridFlow's
  multi-floor graph, markers and runtime navigation replace that scaffolding.
