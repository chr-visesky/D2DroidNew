# Skill behavior evidence contract

Each candidate skill behavior mapping records:

```text
skill_id
skill_name
behavior_family
evidence_state
libd2_commit
libd2_symbol
d2moo_commit
d2moo_symbol
d2moo_base_version
delta_1_10f_to_1_14d
data_rows[]
golden_cases[]
unity_binding
android_status
notes
```

Allowed evidence states:

```text
UNMAPPED
MAPPED_UNVERIFIED
HOST_VERIFIED
UNITY_VERIFIED
ANDROID_VERIFIED
GOLDEN_VERIFIED
SHIPPED
```

Rules:

- D2MOO mapping alone cannot advance beyond `MAPPED_UNVERIFIED`.
- Every D2MOO record includes the pinned commit, symbol and 1.10f→1.14d delta assessment.
- `SHIPPED` requires a Golden, presentation binding and required platform probes.
- `UNKNOWN` or insufficient evidence fails only when the skill appears in the shipped Catalog.
- A compiler may generate candidate behavior IR, but it may not upgrade evidence state automatically.
