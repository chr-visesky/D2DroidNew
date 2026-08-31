# D2Item ABI v3 contract draft

## Goals

- One coarse call can return drop identity and fully materialized stats.
- Caller owns output buffers; Zig owns no memory after return.
- Seeds are explicit and returned after advancement.
- Layout is stable on Windows x64 and Android arm64.

## Draft C structures

```c
typedef struct D2RollContextV3 {
    uint32_t drop_seed;
    uint32_t game_seed;
    int32_t monster_level;
    int32_t drop_level;
    int32_t magic_find;
    int32_t player_count;
    uint8_t expansion;
    uint8_t ladder;
    uint8_t socket_tier;
    uint8_t reserved;
} D2RollContextV3;

typedef struct D2RolledStatV3 {
    int32_t stat;
    int32_t layer;
    int32_t value;
} D2RolledStatV3;

typedef struct D2DropHeaderV3 {
    uint8_t kind;
    uint8_t item_code[4];
    uint8_t quality;
    uint8_t sockets;
    uint8_t ethereal;
    uint8_t reserved;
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
    uint16_t stat_offset;
    uint16_t stat_count;
} D2DropHeaderV3;
```

## Required functions

```c
uint32_t d2item_abi_version(void);
D2ItemCtx* d2item_create(void);
void d2item_destroy(D2ItemCtx* ctx);

int32_t d2item_roll_v3(
    D2ItemCtx* ctx,
    D2RollContextV3* io_context,
    const char* treasure_class,
    D2DropHeaderV3* drops,
    int32_t drop_capacity,
    D2RolledStatV3* stats,
    int32_t stat_capacity,
    D2RollResultV3* result);

int32_t d2item_get_base_info_v3(...);
int32_t d2item_detect_runeword_v3(...);
int32_t d2item_socket_filler_stats_v3(...);
int32_t d2item_runeword_stats_v3(...);
int32_t d2item_roll_crafted_v3(...);
```

## Error model

- `0`: success;
- negative values: stable named errors;
- required capacities returned even on buffer-too-small;
- no partial seed advancement on invalid input;
- output memory never allocated by Zig.

## Acceptance

- ABI size/offset assertions in Zig and C++;
- 32/64-bit integer assumptions documented;
- 10,000 fixed-seed cases match Windows and Android;
- no per-frame invocation.
