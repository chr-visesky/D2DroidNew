# D2 Rules ABI v1 contract draft

Status: thin P4 slice `ANDROID_PACKAGED`; general build/combat transaction headers remain `CONTRACT_ONLY`.

The implemented header is `Native/libd2/rules-kernel/include/d2rules.h`. It is
a project-owned wrapper over the pinned libd2 commit and does not modify or
expand the upstream `d2item` ABI v2.

## Data separation

### D2BuildSnapshot

Immutable build input: schema/ruleset/catalog/source revisions, stat atoms, hard/effective skills and equipment/build identity. It does not contain current life, timers, corpses or RNG cursor.

### D2CombatState

Mutable actor/encounter state: current resources, state revision, Buff/curse/cooldown/summon/corpse references and effect digest. Mutations are returned as a transaction result and committed by D2droid Runtime/ORK.

### D2AttackContext

Single transaction input: transaction ID, skill ID/level, attacker/defender references, difficulty/environment flags and explicit RNG state/stream/cursor.

## ABI rules

- Every public structure starts with `struct_size` and `schema_version`.
- Variable data uses caller-owned flat buffers with count/capacity pairs.
- Two-call capacity discovery is required where output size is unknown.
- Native code never retains a C# pointer and never returns allocator-owned memory.
- API and result structures carry stable named error codes.
- Packing, alignment, endianness and every field offset are asserted in Native and managed tests.
- RNG state is input/output data; no hidden global RNG is allowed.
- `ruleset_revision`, `catalog_revision` and `source_digest` are part of replay/save compatibility.

## Initial POD sizes

| Structure | Size | Role |
|---|---:|---|
| `D2StatAtom` | 16 | stat/layer/value plus stable source kind/index |
| `D2BuildSnapshotHeader` | 48 | immutable build metadata and counts |
| `D2CombatStateHeader` | 48 | mutable actor state metadata |
| `D2AttackContextHeader` | 56 | transaction and deterministic RNG metadata |

These sizes are Phase P1 contracts, not proof of a Native rules implementation.

## Implemented P4 slice

```c
uint32_t d2rules_abi_version(void);
D2RulesContext* d2rules_create(int32_t* error_code);
void d2rules_destroy(D2RulesContext* context);

int32_t d2rules_materialize_item_stats_v1(...);
int32_t d2rules_elemental_cast_v1(...);
int32_t d2rules_basic_attack_v1(...);
```

- `materialize_item_stats_v1` consumes the binary-identical 52-byte d2item v2
  drop identity and returns caller-owned 16-byte stat atoms through two-call
  capacity discovery. It does not constitute the coarse roll/lifecycle API
  required by D2Item ABI v3.
- `elemental_cast_v1` consumes a Skills.txt skill ID, effective level, explicit
  hard-skill levels, target resistance and the two-word D2 seed. Fire Ball uses
  the generic table-driven elemental path; no Fire Ball damage number is coded
  in the wrapper.
- `basic_attack_v1` consumes precomputed AR and defender defense, explicit
  levels/damage/mitigation and the two-word D2 seed. Character AR aggregation,
  blocking, elemental riders and other unaccepted mechanics are outside this
  first ABI call.
- All result buffers belong to the caller. Native retains no managed pointer,
  and RNG output is returned explicitly.

The fixed vectors pass on Windows Zig, a managed .NET host and Unity EditMode.
Android arm64 and APK packaging pass, but an online-device runtime result is
still required before any of these capabilities can become `ANDROID_PROBED` or
`GOLDEN_VERIFIED`.
