# Content and asset pipeline

## 1. 总体管线

```text
Licensed local Synty Unity packages
  → SHA-256 verification
  → deterministic package merge
  → Assets/Synty (local, Git-ignored)
  → Prefab / Mesh / Material / Texture / Animator sources

User-authorized D2 data inputs
  → D2 Content Compiler
  → normalized catalogs
  → Unity Editor Importers
  → ORK Class / Ability / Equipment / Combatant
  → ScriptableObject catalogs / validators

Project presentation layer
  → 3D RoomPrefab / CharacterPreset / EquipmentVisual / VFX
  → RiftTheme catalog
  → Windows + Android visual/performance smoke
```

## 2. Visual authority

| Input | Unity output/use | Authority |
|---|---|---|
| Fantasy Kingdom + Adventure | camp, bright wilderness, roads, buildings and shared props | primary Hub/world baseline through Gaia/GeNa |
| Dungeon Realms + Dungeons | cave, dungeon, undead, demon and endgame SnapGridFlow modules | primary Rift baseline through Dungeon Architect |
| Nature Biomes Arid Desert + Swamp Marshland | later desert/swamp Biomes, terrain dressing and theme variants | Gaia/GeNa environment expansion pool |
| Modular Fantasy Hero Characters | seven-class bodies, armor, weapons and shields | primary player baseline |
| Fantasy Rivals | elite, Guardian and Boss silhouettes | primary elite/Boss character pool |
| Base Locomotion / Idles / Sword / Bow / Mage animation packs | locomotion, melee, ranged and caster combat motion | Mecanim/ORK animation source pool |
| POLYGON Icons + Fantasy Menus + Fantasy Warrior HUD | item/skill icons, menus, HUD and mobile controls | ORK UI/presentation source pool |
| POLYGON Particle FX | shared stylized ambient and combat effects | baseline Synty VFX pool |
| Epic Toon FX 1.81 | cartoon combat effects, materials and effect audio | primary VFX source library |
| Super Magic FX 1.8 | broad spell, elemental and status-effect library | secondary spell VFX source library |
| D2 TXT/TBL | gameplay catalogs and localization | data semantics |
| Authorized UI/Icon/Audio inputs | UI theme, item icons and audio | supporting presentation |

Synty source payloads are licensed local dependencies. Git tracks only the package lock, importer and project-owned bindings; it does not redistribute `.unitypackage` files or `Assets/Synty`.

## 3. Deterministic package merge

`Packages/synty-packages.lock.json` records package ID, version, filename, SHA-256 and import order. Later packages replace shared GUID records. The original baseline order was:

```text
Fantasy Kingdom
  → Dungeon Realms
  → Modular Fantasy Hero Characters
  → Dungeons
```

The current lock additionally includes Adventure, Fantasy Rivals, Icons, Particle FX, the four Synty animation packs, both Interface packs, Arid Desert and Swamp Marshland. The lock order selects the newest installed shared `PolygonGeneric` material/shader payload while retaining package-specific assets. `scripts/windows/import-synty-packages.ps1` validates paths remain under `Assets/` and preserves every Unity GUID/meta file.

### Purchased-package coverage rule

Every current-version purchased package must have a registered production role, an exact catalog or clip/VFX/UI manifest, a consuming mature component and at least one representative integration smoke before its capability is called used. This does not mean placing every Prefab in one scene. Variants that do not fit the active scene stay in the appropriate weighted theme pool rather than being randomly scattered.

- Hub environment assets are consumed only through admitted Gaia/GeNa profiles and role Presets.
- Rift environment assets are consumed through admitted Dungeon Architect module databases and marker/theme pools.
- Character/equipment assets are consumed through the Synty hierarchy plus ORK Equipment Viewer/slots and Mecanim/Animation Rigging.
- Animation, UI and VFX packages are consumed through ORK/Mecanim, ORK UI, FEEL and DOTween bindings; they do not become gameplay authorities.
- Controller-heavy animation packages may remain catalog-only until approved clips are extracted without importing their conflicting controllers/scripts. That still requires a clip manifest and a real Mecanim/ORK smoke before claiming use.
- Older versions, source archives and Unreal packages are preserved inputs, not separate production dependencies and are not required to appear in Unity output.

## 4. Rift Theme

```text
RiftTheme
  ├─ 3D RoomPrefab pool
  ├─ corridor/socket set
  ├─ navigation/collision profile
  ├─ Monster / Elite / Guardian pools
  ├─ prop set
  ├─ ambient audio
  ├─ URP lighting/volume profile
  └─ Android budget profile
```

First themes use bright Kingdom/Village-like wilderness, castle spaces and Dungeon Realms cave/dungeon spaces. Theme identity comes from layout, lighting, VFX, prop density and audio as well as mesh selection.

Additional local theme sources include Synty Arid Desert and Swamp Marshland. Dungeon Architect is the adopted Rift layout owner: SnapGridFlow generates module topology and placeable markers, while admitted Synty Prefabs remain the visual authority.

## 5. 3D RoomPrefab contract

Each room module exposes:

- entrance and exit sockets;
- walkable and collision bounds;
- NavMesh/navigation data;
- spawn and event zones;
- prop and VFX sockets;
- guardian-arena tag;
- occlusion/camera bounds;
- theme and performance tags.

Dungeon Architect SnapGridFlow uses the run-derived floor seed, Flow Graph and Module Database to compose deterministic floors from these modules. Project code may map DA markers into ORK and persist the run state, but must not implement a parallel room-graph builder.

## 6. Characters and equipment

Modular Fantasy Hero Characters supplies the common skeleton and modular parts. Project-owned `CharacterVisualProfile` bindings define:

- seven-class body/head/hair baseline;
- armor slot to mesh-part mapping;
- right/left hand weapon and shield anchors;
- Animator Controller and combat animation events;
- VFX sockets and class silhouette rules;
- mobile LOD/material budget.

ORK/D2 Runtime owns skills, equipment and numeric state. Unity presentation bindings react to that state without becoming gameplay authority.

## 7. Content compilation

Editor importers generate ORK Class/Ability/Ability Tree/Equipment/Combatant definitions, D2 catalogs, Cube Recipe IR, RiftTheme data and visual bindings. Stable IDs come from normalized source keys, not from asset discovery order.

## 8. Validation

Every package/content update runs:

1. source package SHA-256 verification;
2. duplicate GUID and merge-order report;
3. missing Prefab/Material/Shader reference validator;
4. ORK/D2 catalog coverage validator;
5. representative scene visual smoke;
6. Android frame-time, memory and draw-call baseline;
7. license-payload Git ignore check.

## 9. Delivery rhythm

- G1: Unity/ORK/Synty import and one deterministic 3D baseline scene;
- G2: POLYGON camp plus generated 3D Rift floor;
- G3: Kingdom camp, Dungeon Realms room, Sorceress modular visual, one monster, one combat VFX and one item icon;
- G4+: expand themes, monsters, class visuals and VFX under Android budgets.
