# RiftRunState contract

## Persisted fields

```text
schema_version
run_uid
mode
status
run_seed
rank
area_level
ruleset_revision
content_revision
floor_index
floor_seed
progress
progress_target
guardian_id
guardian_spawned
guardian_defeated
elapsed_ms
timer_limit_ms
death_count
reward_claimed
keystone_consumed
completed_objective_ids[]
```

## Invariants

- `progress` is clamped to `[0, progress_target]`;
- Guardian can spawn at most once per Run;
- Reward can be claimed at most once;
- A Greater Rift must record keystone consumption before entering Floor 0;
- Completing a Run requires Guardian defeated;
- `content_revision` mismatch invokes migration or clean abort, never silent resume;
- persisted state contains no raw pointers or FLARE render handles.

## Recovery

A recovered floor may be regenerated from `floor_seed`. Persistent objectives and Guardian/Reward flags are reapplied after generation. Ordinary monster positions need not be identical.
