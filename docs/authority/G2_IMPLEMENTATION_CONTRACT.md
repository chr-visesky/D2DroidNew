# G2 implementation contract

Status: active implementation contract for G2. It narrows the component ownership already fixed by
`SYSTEM_ARCHITECTURE.md` and ADR-0009; it does not expand the product scope.

## 0. Production-flow gate

G2 must validate the production flow before tuning its output. The default route is:

`authoritative reference -> design/data input -> semantic Blueprint or mapping -> mature component execution -> fixed evidence acceptance`

For the Hub this is `paired Concept/Layout image -> semantic Blueprint -> Gaia/GeNa -> admitted Synty output -> fixed 45-degree captures`. For the Rift it is `D2 rules/theme requirements -> run/floor seed mapping -> Dungeon Architect graph/module database -> DA navigation and ORK marker binding -> deterministic PlayMode evidence`.

Codex owns constraint extraction, component configuration, the narrowest necessary Adapter and evidence automation. It does not own hand-placement, a parallel generator, or repeated end-stage tweaking used to compensate for a wrong upstream flow. When results fail, the investigation order is reference input, Blueprint/mapping, component ownership/Preset, parameters, then admitted asset/material. A downstream workaround is prohibited until the upstream stages have been checked.

## 1. Component ownership

| Capability | Owner used in G2 | Project code boundary |
|---|---|---|
| RPG project, combatants, factions, health/death, inventory host and save host | ORK Framework 3.24.0 | Create project data, map D2 identifiers and observe lifecycle events |
| Hub terrain, ground cover, trees, grass, rocks, biome and base environment | Gaia Pro VS 4.2.5 | Configure Gaia profiles and generated terrain only |
| Hub roads, functional zones, fences, building groups and prop clusters | GeNa Pro 3.5.11 plus project-controlled GeNa presets | Generate presets from the purchased Synty catalog, tune their parameters and bind named gameplay anchors |
| Procedural Rift topology and themed marker placement | Dungeon Architect 1.23.0 SnapGridFlow builder | Configure Flow Graph, module database, placeable markers and seed; do not author a parallel layout owner |
| Runtime navigation | Dungeon Architect runtime navigation backed by AI Navigation 2.0.9 | Mark static theme nodes as navigation contributors and enable the component option; no project navigation manager |
| ARPG camera | Cinemachine 3.1.5 | Bind its tracking target to the ORK player instance |
| Desktop/mobile input | ORK player control plus Unity Input System | Map input actions; no parallel movement simulation |
| Feedback and presentation animation | FEEL 6.0 and DOTween Pro 1.0.430 | Trigger feedback only; never settle damage, progress, loot or save state |
| Asset loading, IK, localization, thermal policy, profiling, rendering | Addressables, Animation Rigging, Localization, Adaptive Performance, Memory Profiler, URP/Shader Graph | Project-owned configuration and validation only |
| Item identity/drop payload | pinned `libd2-item` native plugin | Translate accepted native payload into the ORK inventory host |
| G2 run identity, seed streams, checkpoints and idempotent reward settlement | D2droid Runtime | This is the small project-specific core; it must not reimplement component-owned systems |

All four local production components supplied for this project are mandatory imports: ORK Framework,
Dungeon Architect, FEEL and DOTween Pro. The official Unity packages pinned in `Packages/manifest.json`
are mandatory registered dependencies. `scripts/windows/unity-g2.ps1 -Action ImportComponents` is the
repeatable import and verification entry point.

The Hub scene additionally requires Gaia Pro and GeNa Pro. The PWS POLYGON Fantasy Kingdom Spawner Pack
is not a dependency. An Editor Importer scans the purchased POLYGON Fantasy Kingdom, Adventure and
Dungeon Realms prefab catalogs and creates versioned, project-controlled GeNa presets for Building,
Camp, Fence, Road, Prop Cluster, Rock and Vegetation roles. Hub generation order is fixed: Gaia
environment base -> GeNa roads and zones -> controlled GeNa preset content -> gameplay-anchor binding ->
project lighting/PostFX -> fixed-camera capture. Dungeon Architect remains Rift/Dungeon-only and must
not arrange the Hub.

The authoritative map-tool route is recorded in `docs/adr/G2_MAP_GENERATION_TOOLCHAIN_V1.md`. In
particular, GeNa Map Builder receives one structure-sized Spawner per lot. A broad category Spawner is
valid for dressing, but must not be substituted for Map Builder's building-lot inputs.

All D2-facing G2 behavior also follows ADR-0011's reference chain. G2 may add only run-state,
checkpoint/idempotence and component adapters that those sources and the component stack do not already
own; a D2-named behavior is not authorization to invent a parallel implementation.

### Runtime implementation veto

No general-purpose Runtime `Manager`, `System`, `Controller` or `Behavior` may be added merely for
convenience. Before any such type is introduced, the change must contain evidence that ORK, the pinned
Unity packages, purchased plugins, libd2 and the D2MOO/OpenDiablo2 reference implementations cannot
cover the capability. If configuration, ORK Schematic, Importer or a narrow Adapter can solve it, a new
complete Runtime system is prohibited. Compatibility work for Gaia/GeNa is limited to the smallest
serialization/API migration needed to load and run the vendor presets; it must not recreate their
placement systems.

This veto explicitly applies to Character Assembly, Equipment Visual, Animation Sequencing, Monster
Spawn, Movement, Battle AI and Ability Execution. Before work begins, the work item must inspect Synty,
ORK3, Unity Mecanim/Animation Rigging and Dungeon Architect as applicable, then libd2 and the
D2MOO/OpenDiablo2 reference chain. Existing capability is consumed by configuration or a narrow Adapter;
project code may not create a parallel Runtime owner.

The concrete discovery record for this gate is `build/unity-reports/g2-gameplay-capability-audit.txt`.
Discovery alone is not adoption: each selected component path still requires a minimal configuration
spike with real project assets before production wiring. Failure of a spike authorizes only the next
narrowest Adapter investigation, not a new general Runtime owner.

## 2. Rogue Encampment functional layout

G2 uses purchased Synty POLYGON Fantasy Kingdom, Adventure and Dungeon Realms assets. It reproduces the
functional zoning and travel rhythm of the Diablo II Act I Rogue Encampment, not copyrighted geometry
or art. Codex must not choose individual Synty prefabs or author their coordinates. Gaia and controlled
GeNa presets own the physical composition; project code binds functions only after generated named
anchors are available.

The generated layout must preserve these relationships: spawn/stash, central fire, service tent,
blacksmith, market, staging/training, Rift obelisk and the outward gate form a readable continuous route;
the fire remains the central landmark; the gate and obelisk remain legible destinations. Exact positions,
asset variants, fence modules, road pieces, vegetation and prop clusters come from the mature generator
profiles rather than project-written scatter rules.

Unity's official `Fantasy Kingdom in Unity 6 | URP` 1.0.1 demo is a Golden Look Reference only. Its
camera, lighting, shadows, APV, URP, PostFX, vegetation density and visual layering may be measured and
mapped into project configuration. Demo assets are not copied into commercial game content; the project
continues to use its separately purchased Synty licenses.

The camp Golden Look must pass a controlled A/B before visual acceptance. Both sides render the same
admitted Synty house and tree, the same camp snapshot, the same fixed 45-degree gameplay camera, the
same framing, resolution and graphics backend. `A` is the current project rendering baseline. `B` is
produced only after the actual official Fantasy Kingdom demo has been imported locally and its real
Unity 6 URP/APV/lighting/shadow/PostFX settings have been audited and mapped. A hand-tuned approximation,
different asset, different camera or global color-only variant is not a valid `B`. Until that official
configuration is locally available, the result must say `B=BLOCKED_REFERENCE_NOT_IMPORTED`; it may not
claim the Golden Look A/B gate passed.

## 3. G2 playable slice

1. `G2RogueCamp` starts ORK and presents the safe camp.
2. The obelisk creates or resumes one Standard `RiftRunState` and immediately checkpoints it.
3. `G2Rift` asks Dungeon Architect SnapGridFlow to build Floor 1 from the derived floor seed, lets
   Dungeon Architect build its configured runtime navigation, and maps generated monster markers to
   ORK `CombatantSpawner` configurations.
4. ORK death notifications are settled once into Rift progress. Reaching the target suppresses normal
   spawns and creates one ORK Guardian.
5. Guardian death opens one Reward Cache. The cache calls pinned `libd2-item` ABI 2 with the run-derived
   reward seed and the admitted Act I Treasure Class, persists the complete returned identity payload,
   and projects one variable-backed `ItemShortcut` into the ORK leader inventory. The ORK instance GUID
   is derived from `runUid`; reopening, scene return or crash recovery must find/rebuild that exact
   instance rather than duplicate it. Only after that projection succeeds may the return portal be used.
6. Floor 1 exposes a next-floor portal; Floor 2 is generated from the same run seed with a different
   derived floor seed. The run cannot complete before Floor 2.
7. Creation, floor entry, guardian spawn/death, reward settlement, pause/background and periodic
   checkpoints persist the state. Recovery may regenerate the current floor but cannot duplicate
   progress, Guardian, Reward Cache or keystone settlement. The run store keeps primary, temporary
   and backup candidates in the same directory, validates all surviving candidates and restores the
   highest checkpoint after an interrupted write; it never creates an unrecoverable delete-before-move
   window.

## 4. G2 acceptance evidence

- Component gate proves all supplied local components, all pinned official packages and both native
  plugin targets are present in the project.
- EditMode tests prove deterministic floor seeds, a real repeatable `libd2-item` Treasure Class roll,
  state transitions, idempotent events and exact item-seed save roundtrip.
- PlayMode smoke proves camp -> obelisk -> Floor 1 -> Floor 2 -> Guardian -> native Reward Cache -> ORK
  inventory -> camp, including duplicate-open rejection and camp-side inventory recovery.
- Scene inspection proves Dungeon Architect, `NavMeshSurface`, ORK Game Starter/Combatants and
  Cinemachine are actual serialized components, not labels or reflection-only probes.
- Hub smoke proves Gaia and GeNa compile under the pinned Unity 6 version, the project-controlled GeNa
  presets load, and invoking GeNa creates purchased Synty content with catalog and preset provenance.
  A hand-authored collection of Synty prefabs does not satisfy this gate.
- Camp Golden Look A/B proves identical admitted Synty subjects and an identical fixed 45-degree camera
  were rendered under the current baseline and the audited official-demo-derived configuration. The
  report records renderer asset, lighting, shadow, APV, Volume/PostFX and vegetation-density differences,
  both image paths and a side-by-side contact sheet. Missing official-demo input is an explicit blocker,
  not permission to synthesize the B side.
- A Unity 6 IL2CPP arm64 APK is produced. Device runtime remains a separate claim until fresh Android
  launch evidence exists.
