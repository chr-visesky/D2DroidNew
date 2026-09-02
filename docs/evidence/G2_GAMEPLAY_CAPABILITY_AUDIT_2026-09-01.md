# G2 component-first gameplay capability audit — 2026-09-01

## Result

The current project contains concrete component coverage for all seven audited capability areas.
This audit does not approve a full gameplay implementation by name alone; it identifies the path that
must be proven first with a real configuration spike. No area currently authorizes a parallel project
Runtime `Manager`, `System`, `Controller` or `Behavior`.

| Capability | Concrete current-project evidence | First implementation path | Permitted project bridge |
|---|---|---|---|
| Character Assembly | 120 Synty hero presets, 720 modular parts, `PsychoticLab.CharacterRandomizer`, ORK `EquipmentViewer`, Synty Prop Bone Tool, Animation Rigging `RigBuilder` | Synty hierarchy plus ORK model/equipment configuration | Editor importer or stable D2 appearance ID-to-part mapping only |
| Equipment Visual | ORK `EquipmentViewer`, `EquipmentSlot`, slot-change nodes; 54 Synty hero weapon prefabs; Prop Bone Tool | ORK equipment slots/viewer with Synty attachment bones and Animation Rigging where needed | Narrow equipment-ID/prefab mapping Adapter |
| Animation Sequencing | Makinom `AnimationMachineComponent`, `PlayMecanimAnimationNode`, ORK combatant animation nodes; 692 locomotion, 237 sword, 1001 bow and 971 mage clips | Mecanim controllers plus ORK/Makinom Schematics | Clip/state-name importer and event mapping only |
| Monster Spawn | ORK `CombatantSpawner`, start/despawn schematic nodes; Dungeon Architect `DungeonMarkerEmitter` and scene spawner | Dungeon markers select ORK spawner/combatant configuration | Marker-ID-to-ORK-spawn Adapter only |
| Movement | Makinom `NavMeshAgentMovementComponentSetting`, ORK combatant Move AI settings, Unity `NavMeshSurface`, Dungeon Architect runtime navigation | ORK/Makinom movement over Unity AI Navigation | Input/action mapping or post-build NavMesh invocation only |
| Battle AI | ORK `BattleAI`, `BattleAIAsset`, rule and target-selection types, Move AI settings | Map D2MOO/OpenDiablo2 behavior into ORK Battle AI assets/settings | Data importer or a narrow unsupported-condition node only after a failed configuration spike |
| Ability Execution | ORK `BattleActionSchematic`, `UseBattleActionNode`, `CalculateActionNode`, ability cast/reuse nodes | ORK abilities, battle actions and Schematics fed by libd2 values and D2 behavior references | libd2/D2 data importer and identifier/value Adapter only |

## Practical caveats found by the audit

- Synty's `CharacterRandomizer` is sample code, not production ownership. It is useful for hierarchy
  discovery, but ORK remains the equipment/appearance lifecycle owner.
- The Synty locomotion sample controller must not become a second gameplay motor. It can inform
  Mecanim presentation parameters after ORK/Unity movement is proven.
- Dungeon Architect owns procedural dungeon topology and markers, not combatant lifecycle or Hub
  layout.
- A type existing in a DLL is only candidate evidence. Each row still needs a serialized, real-asset
  configuration spike and a runtime check before it can be called adopted.

The raw reflection and asset-count evidence is in
`build/unity-reports/g2-gameplay-capability-audit.txt`.
