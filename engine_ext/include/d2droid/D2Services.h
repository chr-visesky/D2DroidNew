#ifndef D2DROID_D2_SERVICES_H
#define D2DROID_D2_SERVICES_H

#include "d2droid/D2ItemInstanceData.h"
#include "d2droid/D2RiftRunState.h"

namespace d2droid {

struct D2LootRequest {
    std::string treasure_class;
    uint32_t drop_seed;
    uint32_t game_seed;
    int monster_level;
    int drop_level;
    int magic_find;
    int player_count;

    D2LootRequest();
};

class ID2LootService {
public:
    virtual ~ID2LootService() {}
    virtual int roll(const D2LootRequest& request,
                     std::vector<D2ItemInstanceData>* items,
                     std::string* error) = 0;
};

class ID2RiftPersistence {
public:
    virtual ~ID2RiftPersistence() {}
    virtual bool save(const D2RiftRunState& state, std::string* error) = 0;
    virtual bool load(D2RiftRunState* state, std::string* error) = 0;
    virtual bool clear(std::string* error) = 0;
};

} // namespace d2droid

#endif
