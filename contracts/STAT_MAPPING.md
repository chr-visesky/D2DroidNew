# D2 stat mapping contract

Each known D2 ItemStatCost ID has one generated mapping row:

```text
stat_id
stat_name
layer_semantics
category
runtime_handler
tooltip_formatter
stacking_rule
save_rule
test_id
source_count
shipped_count
required_capability
capability_state
```

Allowed categories:

```text
NATIVE_BONUS
DERIVED_STAT
COMBAT_TRAIT
SKILL_MODIFIER
PROC
DISPLAY_ONLY
UNSUPPORTED
```

## Build rules

- `shipped_count > 0 && category == UNSUPPORTED` → build failure;
- `shipped_count > 0 && capability_state < required_capability` → build failure;
- missing Tooltip formatter for non-hidden stat → build failure;
- missing equip/unequip round-trip test for Gameplay stat → release failure;
- unknown `layer` semantics → build failure;
- `DISPLAY_ONLY` requires an explicit rationale in generated coverage report.
