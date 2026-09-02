#ifndef D2RULES_H
#define D2RULES_H

#include <stdint.h>

#ifdef __cplusplus
extern "C" {
#endif

#define D2RULES_ABI_VERSION 1u
#define D2RULES_SCHEMA_VERSION 1u

typedef enum D2RulesError {
    D2RULES_OK = 0,
    D2RULES_INVALID_ARGUMENT = -1,
    D2RULES_UNSUPPORTED_SCHEMA = -2,
    D2RULES_BUFFER_TOO_SMALL = -3,
    D2RULES_DATA_LOAD_FAILED = -4,
    D2RULES_OUT_OF_MEMORY = -5,
    D2RULES_SKILL_NOT_FOUND = -6,
    D2RULES_NOT_ELEMENTAL = -7
} D2RulesError;

typedef struct D2RulesContext D2RulesContext;

/* Binary-identical to the pinned d2item ABI v2 drop structure. */
typedef struct D2ItemDropV2 {
    uint8_t kind;
    uint8_t item_code[4];
    uint8_t quality;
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
    uint8_t sockets;
    uint8_t ethereal;
    int32_t quantity;
    int32_t item_level;
    uint32_t item_seed;
} D2ItemDropV2;

typedef struct D2StatAtomV1 {
    int32_t stat;
    int32_t layer;
    int32_t value;
    uint16_t source_kind;
    uint16_t source_index;
} D2StatAtomV1;

typedef struct D2SkillLevelV1 {
    uint16_t skill_id;
    int16_t hard_level;
} D2SkillLevelV1;

typedef struct D2ElementalCastRequestV1 {
    uint32_t struct_size;
    uint32_t schema_version;
    uint16_t skill_id;
    int16_t effective_level;
    int32_t target_resist;
    uint32_t rng_low;
    uint32_t rng_high;
} D2ElementalCastRequestV1;

typedef struct D2ElementalCastResultV1 {
    uint32_t struct_size;
    uint32_t schema_version;
    uint32_t element;
    int32_t damage_min;
    int32_t damage_max;
    int32_t rolled_damage;
    int32_t applied_damage;
    int32_t effective_resist;
    uint32_t rng_low;
    uint32_t rng_high;
} D2ElementalCastResultV1;

/* AR and defense are deliberately precomputed by the caller. */
typedef struct D2BasicAttackRequestV1 {
    uint32_t struct_size;
    uint32_t schema_version;
    int32_t attack_rating;
    int32_t defender_defense;
    int32_t attacker_level;
    int32_t defender_level;
    int32_t weapon_min_damage;
    int32_t weapon_max_damage;
    int32_t enhanced_damage_percent;
    int32_t defender_flat_reduction;
    int32_t defender_physical_resist;
    uint32_t rng_low;
    uint32_t rng_high;
} D2BasicAttackRequestV1;

typedef struct D2BasicAttackResultV1 {
    uint32_t struct_size;
    uint32_t schema_version;
    uint32_t hit;
    uint32_t blocked;
    int32_t chance_to_hit;
    int32_t attack_rating;
    int32_t defender_defense;
    int32_t raw_damage;
    int32_t applied_damage;
    int32_t elemental_damage;
    uint32_t rng_low;
    uint32_t rng_high;
} D2BasicAttackResultV1;

uint32_t d2rules_abi_version(void);
D2RulesContext* d2rules_create(int32_t* error_code);
void d2rules_destroy(D2RulesContext* context);

int32_t d2rules_materialize_item_stats_v1(
    D2RulesContext* context,
    const D2ItemDropV2* drop,
    D2StatAtomV1* stats,
    uint32_t stat_capacity,
    uint32_t* required_stat_count);

int32_t d2rules_elemental_cast_v1(
    D2RulesContext* context,
    const D2ElementalCastRequestV1* request,
    const D2SkillLevelV1* hard_levels,
    uint32_t hard_level_count,
    D2ElementalCastResultV1* result);

int32_t d2rules_basic_attack_v1(
    D2RulesContext* context,
    const D2BasicAttackRequestV1* request,
    D2BasicAttackResultV1* result);

#ifdef __cplusplus
}
#endif

#endif
