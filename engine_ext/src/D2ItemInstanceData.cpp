#include "d2droid/D2ItemInstanceData.h"

namespace d2droid {

D2RolledStat::D2RolledStat()
    : stat(0), layer(0), value(0) {
}

D2RolledStat::D2RolledStat(int32_t stat_value, int32_t layer_value, int32_t rolled_value)
    : stat(stat_value), layer(layer_value), value(rolled_value) {
}

D2SocketEntry::D2SocketEntry()
    : filler_code(), stats() {
}

D2SocketEntry::D2SocketEntry(const std::string& code)
    : filler_code(code), stats() {
}

D2ItemInstanceData::D2ItemInstanceData() {
    clear();
}

void D2ItemInstanceData::clear() {
    size_t i;

    instance_uid = 0;
    schema_version = 1;
    catalog_revision = 0;
    base_code.clear();
    quality = D2_QUALITY_INVALID;
    item_level = 0;

    for (i = 0; i < 3; ++i) {
        prefix_ids[i] = 0;
        suffix_ids[i] = 0;
    }

    unique_id = 0;
    set_id = 0;
    quality_id = 0;
    low_quality_id = 0;
    auto_prefix_id = 0;
    origin_seed = 0;
    mutation_seed = 0;
    intrinsic_stats.clear();
    sockets.clear();
    runeword_stats.clear();
    runeword_id = 0;
    socket_capacity = 0;
    durability = 0;
    max_durability = 0;
    ethereal = false;
    identified = false;
}

bool D2ItemInstanceData::setBaseCode(const std::string& code) {
    if (code.empty() || code.size() > 4) {
        return false;
    }
    base_code = code;
    return true;
}

bool D2ItemInstanceData::addSocket(const D2SocketEntry& socket_entry) {
    if (socket_entry.filler_code.empty() || socket_entry.filler_code.size() > 4) {
        return false;
    }
    if (socket_capacity <= 0 || sockets.size() >= static_cast<size_t>(socket_capacity)) {
        return false;
    }
    sockets.push_back(socket_entry);
    return true;
}

bool D2ItemInstanceData::isSocketFull() const {
    return socket_capacity > 0 && sockets.size() >= static_cast<size_t>(socket_capacity);
}

bool D2ItemInstanceData::validate(std::string* error) const {
    if (instance_uid == 0) {
        if (error) *error = "instance_uid must be non-zero";
        return false;
    }
    if (base_code.empty() || base_code.size() > 4) {
        if (error) *error = "base_code must contain 1 to 4 characters";
        return false;
    }
    if (quality < D2_QUALITY_LOW || quality > D2_QUALITY_TEMPERED) {
        if (error) *error = "quality is outside the D2 quality range";
        return false;
    }
    if (item_level < 0 || item_level > 99) {
        if (error) *error = "item_level must be between 0 and 99";
        return false;
    }
    if (socket_capacity < 0 || socket_capacity > 6) {
        if (error) *error = "socket_capacity must be between 0 and 6";
        return false;
    }
    if (sockets.size() > static_cast<size_t>(socket_capacity)) {
        if (error) *error = "socket list exceeds socket capacity";
        return false;
    }
    if (durability < 0 || max_durability < 0 || durability > max_durability) {
        if (error) *error = "durability values are invalid";
        return false;
    }
    if (runeword_id != 0 && !isSocketFull()) {
        if (error) *error = "runeword requires all sockets to be filled";
        return false;
    }
    if (error) error->clear();
    return true;
}

std::vector<D2RolledStat> D2ItemInstanceData::collectAllStats() const {
    std::vector<D2RolledStat> result;
    size_t i;
    size_t j;

    result.insert(result.end(), intrinsic_stats.begin(), intrinsic_stats.end());
    for (i = 0; i < sockets.size(); ++i) {
        for (j = 0; j < sockets[i].stats.size(); ++j) {
            result.push_back(sockets[i].stats[j]);
        }
    }
    result.insert(result.end(), runeword_stats.begin(), runeword_stats.end());
    return result;
}

} // namespace d2droid
