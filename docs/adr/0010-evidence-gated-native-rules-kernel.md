# ADR-0010: Evidence-gated D2 Native Rules Kernel

- Status: Accepted
- Date: 2026-09-01
- Affects: F-007, F-011, F-017, F-022, F-024, F-030, F-031

## Context

Freeze v0.3 limited libd2 to item generation while assigning attributes, formulas and combat semantics to ORK/D2droid Runtime. A proposed rules design expanded Native ownership to item materialization, build aggregation, skill calculation and combat resolution.

The pinned libd2 source proves useful item generation, data, calculation and partial combat implementations, but does not prove a complete product C ABI, full layered stat aggregation, complete skill behavior, Unity loading, Android AOT compatibility or 1.14d live equivalence. D2MOO supplies valuable reverse-engineered behavior references but targets 1.10f and remains incomplete.

## Decision

1. Introduce one D2 Native Rules Kernel boundary, but grant ownership per capability rather than per package claim.
2. Record each capability as `SOURCE_ONLY`, `HOST_TESTED`, `UNITY_PROBED`, `ANDROID_PACKAGED`, `ANDROID_PROBED`, `GOLDEN_VERIFIED` or `SHIPPED`.
3. ORK remains the RPG host and state/container integration layer. Once a D2 calculation becomes Native-owned, ORK and C# may mirror its output but may not carry a second implementation.
4. D2droid Runtime owns orchestration, transactions, adapters, lifecycle and presentation events; it does not silently replace missing Native formulas with guessed product rules.
5. Split immutable build input, mutable combat state and per-transaction attack/RNG context.
6. Use versioned flat C ABI structures, caller-owned buffers, stable error codes and deterministic RNG state.
7. Treat D2MOO as a pinned secondary reference. Behavior extraction produces candidate IR with evidence status, not automatically accepted gameplay.
8. Add G1.5 before scaling D2 rules work. A thin host/native probe is required before ABI v3, Android and rule breadth.

## Consequences

- Freeze v0.4 accepts the boundary and evidence process, not a claim that all rules are implemented.
- Existing v0.3 item/stat contracts remain inputs, but their acceptance criteria are tightened.
- Content cannot ship when it depends on a capability below its required evidence state.
- A vertical slice validates one real item/skill/attack path before broad catalog conversion.
