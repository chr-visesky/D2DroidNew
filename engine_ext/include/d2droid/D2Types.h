#ifndef D2DROID_D2_TYPES_H
#define D2DROID_D2_TYPES_H

#include <stdint.h>
#include <string>
#include <vector>

namespace d2droid {

enum RiftMode {
    RIFT_MODE_STANDARD = 0,
    RIFT_MODE_GREATER = 1
};

enum RiftStatus {
    RIFT_STATUS_EMPTY = 0,
    RIFT_STATUS_ACTIVE = 1,
    RIFT_STATUS_GUARDIAN = 2,
    RIFT_STATUS_COMPLETED = 3,
    RIFT_STATUS_FAILED = 4,
    RIFT_STATUS_ABANDONED = 5
};

enum D2ItemQuality {
    D2_QUALITY_INVALID = 0,
    D2_QUALITY_LOW = 1,
    D2_QUALITY_NORMAL = 2,
    D2_QUALITY_SUPERIOR = 3,
    D2_QUALITY_MAGIC = 4,
    D2_QUALITY_SET = 5,
    D2_QUALITY_RARE = 6,
    D2_QUALITY_UNIQUE = 7,
    D2_QUALITY_CRAFTED = 8,
    D2_QUALITY_TEMPERED = 9
};

struct D2RolledStat {
    int32_t stat;
    int32_t layer;
    int32_t value;

    D2RolledStat();
    D2RolledStat(int32_t stat_value, int32_t layer_value, int32_t rolled_value);
};

struct D2SocketEntry {
    std::string filler_code;
    std::vector<D2RolledStat> stats;

    D2SocketEntry();
    explicit D2SocketEntry(const std::string& code);
};

} // namespace d2droid

#endif
