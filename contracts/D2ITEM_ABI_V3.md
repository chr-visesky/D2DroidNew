# D2Item ABI v3 contract draft

Status: `CONTRACT_ONLY`

The pinned upstream ABI is v2. This document specifies new D2droidNew work; it is not evidence that materialized stats, Runeword properties or crafting are implemented.

## Goals

- One coarse call returns drop identity and fully materialized stat atoms.
- Caller owns all buffers; Zig retains no pointers and transfers no allocator ownership.
- Seeds and RNG cursor are explicit input/output values.
- Layout is stable on Windows x64 and Android arm64.
- ABI, schema, ruleset, catalog and source revisions are replay-visible.

## Draft C structures

```c
typedef struct D2RollContextV3 {
    uint32_t struct_size;
    uint32_t schema_version;
    uint64_t ruleset_revision;
    uint64_t catalog_revision;
    uint64_t source_digest;
    uint32_t drop_seed;
    uint32_t game_seed;
    uint64_t rng_cursor;
    int32_t monster_level;
    int32_t drop_level;
    int32_t magic_find;
    int32_t player_count;
    uint32_t flags;
    uint32_t reserved;
} D2RollContextV3;

typedef struct D2RolledStatV3 {
    int32_t stat;
    int32_t layer;
    int32_t value;
    uint16_t source_kind;
    uint16_t source_index;
} D2RolledStatV3;

typedef struct D2DropHeaderV3 {
    uint32_t struct_size;
    uint32_t schema_version;
    uint8_t kind;
    uint8_t item_code[4];
    uint8_t quality;
    uint8_t sockets;
    uint8_t ethereal;
    int32_t item_level;
    int32_t quantity;
    uint32_t item_seed;
    uint16_t prefix_id;
    uint16_t suffix_id;
    uint16_t rare_prefix_ids[3];
    uint16_t rare_suffix_ids[3];
    uint16_t rare_prefix_name;
    uint16_t rare_suffix_name;
    uint16_t unique_id;
    uint16_t set_id;
    uint16_t quality_id;
    uint16_t low_quality_id;
    uint16_t auto_prefix_id;
    uint16_t reserved;
    uint32_t stat_offset;
    uint32_t stat_count;
} D2DropHeaderV3;

typedef struct D2RollResultV3 {
    uint32_t struct_size;
    uint32_t schema_version;
    int32_t error_code;
    uint32_t required_drop_count;
    uint32_t required_stat_count;
    uint32_t written_drop_count;
    uint32_t written_stat_count;
    uint32_t reserved;
} D2RollResultV3;
```

`source_kind` and `source_index` use a project-stable numeric registry. Unity object IDs, pointers and strings never enter the ABI.

## Required functions

```c
uint32_t d2item_abi_version(void);
D2ItemCtx* d2item_create_v3(const D2ItemCreateV3* create, D2ErrorV3* error);
void d2item_destroy_v3(D2ItemCtx* ctx);

int32_t d2item_roll_v3(
    D2ItemCtx* ctx,
    D2RollContextV3* io_context,
    const char* treasure_class,
    uint32_t treasure_class_bytes,
    D2DropHeaderV3* drops,
    uint32_t drop_capacity,
    D2RolledStatV3* stats,
    uint32_t stat_capacity,
    D2RollResultV3* result);

int32_t d2item_get_base_info_v3(...);
int32_t d2item_detect_runeword_v3(...);
int32_t d2item_socket_filler_stats_v3(...);
int32_t d2item_runeword_stats_v3(...);
int32_t d2item_roll_crafted_v3(...);
```

## Buffer and error model

- `0` is success; negative values are stable named errors.
- Null output buffers with zero capacity perform capacity discovery.
- `BUFFER_TOO_SMALL` returns required counts and writes no partial semantic result.
- Invalid input or capacity discovery does not advance any seed or RNG cursor.
- Input strings carry explicit byte lengths; no unbounded reads are allowed.
- Structures larger than the known prefix are forward-compatible; smaller structures are rejected.

## Acceptance

- ABI size/offset assertions in Zig and managed code;
- Windows x64 and Android arm64 builds;
- capacity discovery, undersized buffer and invalid-input tests;
- at least Spirit, one Rare and one Unique materialized-stat Golden;
- 10,000 fixed-seed Windows/Android cases produce the same semantic digest;
- Unity IL2CPP P/Invoke probe and device/runtime probe;
- no per-frame invocation and no retained managed pointer.
