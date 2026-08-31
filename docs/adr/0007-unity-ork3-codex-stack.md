# ADR-0007: Unity 6 + ORK3 + Codex/MCP runtime stack

Status: **Accepted**

Date: **2026-08-31**

Supersedes: ADR-0001 runtime choice and ADR-0005 implementation-language/runtime coupling.

## Context

D2droidNew requires a mature ARPG/RPG domain, modern Android production tooling, modern 2D rendering, Editor automation and an AI-first development loop.

## Decision

The active implementation stack is:

```text
Unity 6 LTS
+ ORK Framework 3
+ Unity AI Gateway/MCP
+ Codex
+ libd2-item Native Plugin
+ D2droid Runtime/Importer layer
```

### Unity responsibility

Scene, Prefab, URP 2D, Tilemap, Animator, Particle, Input, Audio, navigation/physics, Android lifecycle and build.

### ORK3 responsibility

Combatant, Class, Status, Formula, Ability, Ability Tree, Inventory, Equipment, Status Effect, Battle AI, Save, Shop and RPG UI.

### libd2 responsibility

Treasure Class, MF, quality, affix, unique, set, socket, Rune/Gem and Runeword item algorithms.

### D2droid responsibility

Rift, D2 item bridge, D2 stat bridge, combat transaction, skill semantics, socket/runeword lifecycle, Cube, content importer and validation.

### Codex responsibility

C# implementation, Editor automation through Unity MCP, tests, validators, build scripts, logs, regression and Git changes.

## Repository impact

Freeze version advances to **v0.2**. The implementation line begins at G1 with Unity project bootstrap, ORK package import, MCP connection and Android build baseline.
