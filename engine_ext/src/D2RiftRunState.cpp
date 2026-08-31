#include "d2droid/D2RiftRunState.h"

namespace d2droid {

D2RiftRunState::D2RiftRunState() {
    clear();
}

void D2RiftRunState::clear() {
    schema_version = 1;
    run_uid = 0;
    mode = RIFT_MODE_STANDARD;
    status = RIFT_STATUS_EMPTY;
    run_seed = 0;
    rank = 0;
    area_level = 1;
    floor_index = 0;
    floor_seed = 0;
    progress = 0;
    progress_target = 0;
    guardian_id = 0;
    guardian_spawned = false;
    guardian_defeated = false;
    elapsed_ms = 0;
    timer_limit_ms = 0;
    death_count = 0;
    reward_claimed = false;
    keystone_consumed = false;
}

bool D2RiftRunState::start(uint64_t uid, RiftMode run_mode, uint32_t seed_value,
                           int rank_value, int area_level_value, int target_progress,
                           int timer_limit_value_ms) {
    if (uid == 0 || target_progress <= 0 || area_level_value < 1 || area_level_value > 99) {
        return false;
    }
    if (run_mode != RIFT_MODE_STANDARD && run_mode != RIFT_MODE_GREATER) {
        return false;
    }
    if (rank_value < 0 || timer_limit_value_ms < 0) {
        return false;
    }

    clear();
    run_uid = uid;
    mode = run_mode;
    status = RIFT_STATUS_ACTIVE;
    run_seed = seed_value;
    rank = rank_value;
    area_level = area_level_value;
    progress_target = target_progress;
    timer_limit_ms = timer_limit_value_ms;
    keystone_consumed = (run_mode == RIFT_MODE_GREATER);
    return true;
}

int D2RiftRunState::addProgress(int amount) {
    if (status != RIFT_STATUS_ACTIVE || amount <= 0) {
        return progress;
    }
    progress += amount;
    if (progress >= progress_target) {
        progress = progress_target;
    }
    return progress;
}

bool D2RiftRunState::markGuardianSpawned(int guardian_value) {
    if (status != RIFT_STATUS_ACTIVE || guardian_spawned || progress < progress_target || guardian_value <= 0) {
        return false;
    }
    guardian_id = guardian_value;
    guardian_spawned = true;
    status = RIFT_STATUS_GUARDIAN;
    return true;
}

bool D2RiftRunState::markGuardianDefeated() {
    if (status != RIFT_STATUS_GUARDIAN || !guardian_spawned || guardian_defeated) {
        return false;
    }
    guardian_defeated = true;
    return true;
}

bool D2RiftRunState::complete() {
    if (status != RIFT_STATUS_GUARDIAN || !guardian_defeated || reward_claimed) {
        return false;
    }
    status = RIFT_STATUS_COMPLETED;
    reward_claimed = true;
    return true;
}

bool D2RiftRunState::abandon() {
    if (status != RIFT_STATUS_ACTIVE && status != RIFT_STATUS_GUARDIAN) {
        return false;
    }
    status = RIFT_STATUS_ABANDONED;
    return true;
}

void D2RiftRunState::addElapsed(int milliseconds) {
    if ((status == RIFT_STATUS_ACTIVE || status == RIFT_STATUS_GUARDIAN) && milliseconds > 0) {
        elapsed_ms += milliseconds;
    }
}

void D2RiftRunState::applyDeathPenalty(int milliseconds) {
    if (status == RIFT_STATUS_ACTIVE || status == RIFT_STATUS_GUARDIAN) {
        ++death_count;
        if (milliseconds > 0) {
            elapsed_ms += milliseconds;
        }
    }
}

bool D2RiftRunState::validate(std::string* error) const {
    if (status == RIFT_STATUS_EMPTY) {
        if (run_uid != 0) {
            if (error) *error = "empty state must not carry a run_uid";
            return false;
        }
        if (error) error->clear();
        return true;
    }
    if (run_uid == 0) {
        if (error) *error = "active or terminal state requires run_uid";
        return false;
    }
    if (area_level < 1 || area_level > 99) {
        if (error) *error = "area_level must be between 1 and 99";
        return false;
    }
    if (progress_target <= 0 || progress < 0 || progress > progress_target) {
        if (error) *error = "progress invariant failed";
        return false;
    }
    if (guardian_spawned && progress != progress_target) {
        if (error) *error = "guardian may only exist after full progress";
        return false;
    }
    if (guardian_defeated && !guardian_spawned) {
        if (error) *error = "defeated guardian must have been spawned";
        return false;
    }
    if (status == RIFT_STATUS_COMPLETED && (!guardian_defeated || !reward_claimed)) {
        if (error) *error = "completed state requires guardian and reward settlement";
        return false;
    }
    if (mode == RIFT_MODE_GREATER && !keystone_consumed) {
        if (error) *error = "greater rift requires recorded keystone consumption";
        return false;
    }
    if (error) error->clear();
    return true;
}

} // namespace d2droid
