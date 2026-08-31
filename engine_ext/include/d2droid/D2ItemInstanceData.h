#ifndef D2DROID_D2_ITEM_INSTANCE_DATA_H
#define D2DROID_D2_ITEM_INSTANCE_DATA_H

#include "d2droid/D2Types.h"

namespace d2droid {

class D2ItemInstanceData {
public:
    D2ItemInstanceData();

    void clear();
    bool setBaseCode(const std::string& code);
    bool addSocket(const D2SocketEntry& socket_entry);
    bool isSocketFull() const;
    bool validate(std::string* error) const;
    std::vector<D2RolledStat> collectAllStats() const;

    uint64_t instance_uid;
    uint32_t schema_version;
    uint64_t catalog_revision;

    std::string base_code;
    int quality;
    int item_level;

    uint16_t prefix_ids[3];
    uint16_t suffix_ids[3];
    uint16_t unique_id;
    uint16_t set_id;
    uint16_t quality_id;
    uint16_t low_quality_id;
    uint16_t auto_prefix_id;

    uint32_t origin_seed;
    uint32_t mutation_seed;

    std::vector<D2RolledStat> intrinsic_stats;
    std::vector<D2SocketEntry> sockets;
    std::vector<D2RolledStat> runeword_stats;
    uint16_t runeword_id;
    int socket_capacity;

    int durability;
    int max_durability;
    bool ethereal;
    bool identified;
};

} // namespace d2droid

#endif
