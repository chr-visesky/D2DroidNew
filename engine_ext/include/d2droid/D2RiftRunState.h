#ifndef D2DROID_D2_RIFT_RUN_STATE_H
#define D2DROID_D2_RIFT_RUN_STATE_H

#include "d2droid/D2Types.h"

namespace d2droid {

class D2RiftRunState {
public:
    D2RiftRunState();

    void clear();
    bool start(uint64_t uid, RiftMode run_mode, uint32_t seed_value,
               int rank_value, int area_level_value, int target_progress,
               int timer_limit_value_ms);
    int addProgress(int amount);
    bool markGuardianSpawned(int guardian_value);
    bool markGuardianDefeated();
    bool complete();
    bool abandon();
    void addElapsed(int milliseconds);
    void applyDeathPenalty(int milliseconds);
    bool validate(std::string* error) const;

    uint32_t schema_version;
    uint64_t run_uid;
    RiftMode mode;
    RiftStatus status;
    uint32_t run_seed;
    int rank;
    int area_level;
    int floor_index;
    uint32_t floor_seed;
    int progress;
    int progress_target;
    int guardian_id;
    bool guardian_spawned;
    bool guardian_defeated;
    int elapsed_ms;
    int timer_limit_ms;
    int death_count;
    bool reward_claimed;
    bool keystone_consumed;
};

} // namespace d2droid

#endif
