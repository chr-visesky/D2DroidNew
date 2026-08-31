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

- Role: Codex connection to Unity Editor context and Editor actions.
- Version authority: Unity package manifest and package lock.

## libd2

- Repository: `jaenster/libd2`
- Pin: `ac4d735e57fcab6a3c356f810bb256da95a93716`
- Clean-room source license: MIT
- Role: `d2-item`, selected `d2-data`, deterministic item algorithms and C ABI source.

## D2 source installation

D2 source data and visual/audio assets enter the project through the local content/asset conversion pipeline. Generated runtime packs carry source fingerprint, compiler revision and output hashes in `conversion-manifest.json`.

## Project source

Project-owned source is governed by the repository root `LICENSE`. A dedicated licensing ADR can revise the project-source license as the Unity migration reaches product implementation.
