# ADR-0011: D2 reference and validation chain

Status: accepted  
Date: 2026-09-01

## Context

Unity, ORK3 and the evidence-gated libd2 Native Rules Kernel remain the product architecture. However,
implementing a D2-named feature directly from its name risks inventing behavior or duplicating a mature
implementation pattern. D2MOO alone also does not cover every modern-engine organization problem.

## Decision

Before project code is designed, every D2 feature follows this reference order:

```text
accepted libd2 capability
  → Diablo II 1.14d original data
  → pinned D2MOO behavior
  → pinned old OpenDiablo2 / AbyssEngine implementations
  → Phrozen Keep research
  → D2droidNew Unity/ORK mapping
```

- libd2 remains the numeric/rule authority only for capabilities that pass the project evidence gate.
- D2MOO is the primary skill and combat behavior reference, with an explicit version-delta record.
- old OpenDiablo2 is consulted for skill-tree, Inventory, Equipment, Projectile/Entity and modern-engine
  data-loading organization.
- AbyssEngine is consulted for D2 resource, animation, scene/entity and data-reader implementation.
- Phrozen Keep is corroborating research, not executable product authority.
- ORK owns RPG state and lifecycle; Unity owns presentation/physics; reference engines are never added as
  a second runtime.

“Reuse first” means reuse an accepted implementation, data contract, algorithm or behavior pattern where
licensing and the authority ledger permit it. Otherwise create a traceable adapter/port. It does not mean
copying code whose license has not been accepted, nor promoting a reference result without a Golden Case.

Each feature mapping records the source repository, pinned commit, source path/symbol, relevant 1.14d
delta, ORK/Unity owner and validation evidence. If no source covers the behavior, the project-specific
design must explicitly say so before implementation.

## Consequences

- The architecture remains Unity 6 + ORK3 + libd2.
- Reference source is fetched into an ignored project-local cache and pinned by lock manifests.
- Feature work begins with reference discovery and mapping, not a new parallel gameplay implementation.
- Divergence from all reference sources becomes a reviewable project decision rather than an implicit one.
