# Third-party components

## Unity 6 LTS

- Role: game engine, Editor, URP, Android build pipeline and platform runtime.
- Version authority: `ProjectSettings/ProjectVersion.txt`.
- Terms: Unity software terms associated with the installed Editor and runtime.

## ORK Framework 3

- Role: RPG domain framework for Combatant, Class, Status, Ability, Ability Tree, Inventory, Equipment, Status Effect, Battle AI, Save and RPG UI.
- Version authority: `Packages/ork-package.lock.json`.
- License authority: project-held ORK license/seat records associated with the package used for production.

## Unity AI Gateway / MCP

- Role: Codex connection to Unity Editor context and Editor actions through Unity CLI, Unity Pipeline and MCP.
- CLI authority: `tools/unity-cli.lock.json`.
- Editor Pipeline authority: Unity package manifest and package lock after the package is connected.

## Synty Studios POLYGON Fantasy

- Role: licensed local 3D environment, dungeon, character, equipment and shared stylized assets.
- Version/hash authority: `Packages/synty-packages.lock.json`.
- License authority: project-held Synty purchase/license records.
- Distribution: source `.unitypackage` files and imported `Assets/Synty` payloads remain local and Git-ignored.

## Licensed animation packages

- Role: Sword, Bow and Mage combat animation sources plus catalogued Mecanim reference packages.
- Version/hash authority: `Packages/animation-packages.lock.json`.
- Import boundary: the code-free Mage pack is active; controller-heavy ExplosiveLLC packages remain local catalog inputs until clips are extracted without importing a second gameplay controller.
- Distribution: source packages and imported payloads remain local and Git-ignored.

## Licensed VFX packages

- Role: Epic Toon FX 1.81 and Super Magic FX 1.8 provide licensed cartoon combat, spell and status-effect Prefabs, materials, textures, shaders and effect audio.
- Version/hash authority: `Packages/vfx-packages.lock.json`.
- Runtime boundary: project/ORK combat events choose and time effects; package demo scripts do not own gameplay.
- Distribution: source packages and imported `Assets/Epic Toon FX` / `Assets/Piloto Studio` payloads remain local and Git-ignored.

## Universal Sound FX

- Role: licensed, code-free source library for combat, UI, ambience and world SFX.
- Version/hash authority: `Packages/audio-packages.lock.json`.
- Runtime boundary: project and ORK events own playback, timing, prioritization and mixing.
- Distribution: source package and imported `Assets/Universal Sound FX` payload remain local and Git-ignored.

## Dungeon Architect

- Role: candidate procedural dungeon layout and authoring component for the Rift implementation.
- Version/hash authority: `Packages/dungeon-architect-package.lock.json`.
- Integration boundary: catalogued but not imported during G1; G2 adoption requires compile, determinism, save/resume, Android performance and ORK ownership checks.
- Distribution: source package remains local and Git-ignored until the component gate is accepted.

## FEEL and DOTween Pro

- Role: FEEL supplies combat-feedback building blocks; DOTween Pro supplies UI and presentation tween execution.
- Version/hash authority: `Packages/presentation-components.lock.json`.
- Runtime boundary: ORK and D2droid Runtime decide gameplay outcomes and semantic event timing; these components only render feedback and transitions.
- Distribution: source packages and imported `Assets/Feel` / `Assets/Plugins/Demigiant` payloads remain local and Git-ignored.

## libd2

- Repository: `jaenster/libd2`
- Pin: `ac4d735e57fcab6a3c356f810bb256da95a93716`
- Clean-room source license: MIT
- Role: pinned source for candidate D2 item/data/rule capabilities. Runtime authority is granted only through `docs/authority/NATIVE_RULES_KERNEL.md`; upstream source or tests alone do not prove Unity/Android/product behavior.

## Zig

- Version: 0.16.0 x86_64-windows.
- Lock: `tools/zig-toolchain.lock.json` records the official archive and SHA-256.
- Scope: downloaded to the ignored `tools/work` tree; it is not installed globally and is not added to the global PATH.

## D2MOO reference

- Repository/commit: recorded in `Native/d2moo-reference.lock.json`.
- Upstream base: Diablo II 1.10f.
- Role: secondary behavior reference with per-skill delta/evidence records; not copied product code and not treated as 1.14d runtime authority.

## D2 source installation

D2 source data and visual/audio assets enter the project through the local content/asset conversion pipeline. Generated runtime packs carry source fingerprint, compiler revision and output hashes in `conversion-manifest.json`.

## Project source

Project-owned source is governed by the repository root `LICENSE`. A dedicated licensing ADR can revise the project-source license as the Unity migration reaches product implementation.
