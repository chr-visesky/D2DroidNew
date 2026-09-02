# ADR-0007: Unity 6 + ORK3 + Codex/MCP runtime stack

Status: **Accepted**

Date: **2026-08-31**

Supersedes: ADR-0001 runtime choice and ADR-0005 implementation-language/runtime coupling.

Amended by: ADR-0010 for ORK/Native formula ownership and evidence gates.

## Context

D2droidNew requires a mature ARPG/RPG domain, modern Android production tooling, Editor automation and an AI-first development loop. The original 2D rendering clause is superseded by ADR-0008.

## Decision

The active implementation stack is:

```text
Unity 6 LTS
+ ORK Framework 3
+ Unity AI Gateway/MCP
+ Codex
+ evidence-gated D2 Native Rules Kernel
+ D2droid Runtime/Importer layer
```

### Unity responsibility

Scene, Prefab, URP, Animator, VFX/Particle, Input, Audio, navigation/physics, Android lifecycle and build. ADR-0008 selects the active 3D presentation.

### ORK3 responsibility

Combatant lifecycle, Class/Ability host data, Inventory, Equipment, Status Effect lifecycle, Battle AI orchestration, Save, Shop and RPG UI. Native-owned D2 formulas are mirrored, not reimplemented.

### libd2 responsibility

Pinned candidate source for D2 rules. Runtime authority is assigned per capability by ADR-0010 and `NATIVE_RULES_KERNEL.md`, not to the whole package.

### D2droid responsibility

Rift, D2 item bridge, D2 stat bridge, combat transaction, skill semantics, socket/runeword lifecycle, Cube, content importer and validation.

### Codex responsibility

C# implementation, Editor automation through Unity MCP, tests, validators, build scripts, logs, regression and Git changes.

## Repository impact

Freeze version advances to **v0.2**. The implementation line begins at G1 with Unity project bootstrap, ORK package import, MCP connection and Android build baseline.
