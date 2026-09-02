# G2 fixed Hub Blueprint-to-GeNa evidence - 2026-09-01

## Result

The fixed Rogue Encampment Hub now uses the intended ownership split under Unity `6000.3.23f1`:

`Blueprint constraints -> GeNa native Spline Spawner / role Spawners -> Synty output`

The Blueprint supplies the camp boundary, south-gate opening, road graph, functional zones and
semantic anchors. The Palisade segment positions, spline tangents, ground snapping and prefab
selection are produced by `GeNaSpawnerExtension.Spawn()` rather than a project-owned placement loop.

## Corrected failure modes

1. Locking random yaw/scale in the controlled Preset was necessary but insufficient. Serialized scene
   inspection proved that the earlier low-level `Spawner.Spawn(location)` route left all Palisade roots
   at zero yaw, so the wall pieces crossed the boundary like a comb.
2. The admitted Fantasy Kingdom spike-wall Prefabs are lengthwise on local X while GeNa spline calls
   point local Z along the tangent. The controlled Spline extension therefore uses a fixed 90 degree
   `OffsetRotation`; this is an asset-axis mapping, not per-segment authoring.
3. A 1.55 metre flow rate over-sampled the wall assets and produced overlapping fans at corners. The
   admitted setting is 2.8 metres, with a 45..58 segment acceptance range and an explicit south-gate
   opening in the two Blueprint spline endpoints.
4. Unity batchmode does not automatically tick GeNa's native spawn queue. The Editor compatibility
   adapter now drives `GeNaManager.SpawnEntryQueue` until empty and drains GeNa's coroutine bridge.
   SpawnCalls and entity creation remain vendor operations.
5. Renderer-bounds checks caught real Palisade intersections with a large tent, small tent, market
   stalls and the blacksmith. Those were corrected by moving Blueprint zone envelopes inward and by
   controlled GeNa resource scale; no scene object was hand-placed or vendor Prefab modified.

## Measured output

- Fixed Hub seed: `22051998`; runtime regeneration: `false`.
- Fixed camera: perspective, pitch `45`, yaw `0`.
- GeNa native Palisade spawn calls / objects: `52 / 51`.
- Palisade flow rate: `2.8 m`; local-axis offset: `90 degrees`.
- Palisade-to-structure renderer intersections: `0`.
- Functional clusters: central `22`, forge `25`, guard `21`, shrine `8`, tent `22`, trader `21`.
- Direct purchased-Prefab placement: `false`.
- Smoke result: `PASS`.

## Evidence

- Raw report: `build/unity-reports/g2-rogue-encampment-concept-hub-v1.txt`
- Unity log: `build/unity-logs/g2-concept-hub-smoke.log`
- Generated scene: `Assets/D2droidNew/SceneGeneration/Generated/G2RogueEncampmentHubV1.unity`
- Overview: `build/evidence/g2-rogue-encampment-concept-hub-v1.png`
- Entrance camera: `build/evidence/g2-rogue-encampment-gameplay-entrance-v1.png`
- Central camera: `build/evidence/g2-rogue-encampment-gameplay-central-v1.png`
- Forge camera: `build/evidence/g2-rogue-encampment-gameplay-forge-v1.png`

## Acceptance boundary

This proves component ownership, deterministic generation, fixed-camera visibility and zero structural
intersection. It does not freeze final art quality. Remaining continuity around curved wall sections,
the visual width of the gate opening, road-edge blending and cluster dressing still require screenshot
iteration through Blueprint/GeNa parameters; they do not authorize individual wall or prop placement.
