#include "d2droid/D2ItemInstanceData.h"
#include "d2droid/D2RiftRunState.h"

#include <iostream>
#include <string>
#include <vector>

int main() {
    using namespace d2droid;

    D2ItemInstanceData item;
    item.instance_uid = 1001;
    item.catalog_revision = 1;
    item.quality = D2_QUALITY_NORMAL;
    item.item_level = 85;
    item.socket_capacity = 4;
    item.max_durability = 40;
    item.durability = 40;
    item.identified = true;

    if (!item.setBaseCode("7cr")) {
        std::cerr << "base code setup failed" << std::endl;
        return 1;
    }

    const char* runes[] = {"r07", "r10", "r09", "r11"};
    size_t i;
    for (i = 0; i < 4; ++i) {
        D2SocketEntry socket(runes[i]);
        socket.stats.push_back(D2RolledStat(static_cast<int32_t>(i + 1), 0, 5));
        if (!item.addSocket(socket)) {
            std::cerr << "socket insertion failed at index " << i << std::endl;
            return 2;
        }
    }
    item.runeword_id = 1;
    item.runeword_stats.push_back(D2RolledStat(100, 0, 2));

    std::string error;
    if (!item.validate(&error)) {
        std::cerr << "item validation failed: " << error << std::endl;
        return 3;
    }
    std::vector<D2RolledStat> stats = item.collectAllStats();
    if (stats.size() != 5) {
        std::cerr << "unexpected stat count: " << stats.size() << std::endl;
        return 4;
    }

    D2RiftRunState run;
    if (!run.start(2001, RIFT_MODE_GREATER, 0x12345678u, 25, 85, 100, 900000)) {
        std::cerr << "rift start failed" << std::endl;
        return 5;
    }
    run.addProgress(60);
    run.addProgress(60);
    if (!run.markGuardianSpawned(77)) {
        std::cerr << "guardian spawn failed" << std::endl;
        return 6;
    }
    run.applyDeathPenalty(5000);
    if (!run.markGuardianDefeated() || !run.complete()) {
        std::cerr << "rift completion failed" << std::endl;
        return 7;
    }
    if (!run.validate(&error)) {
        std::cerr << "rift validation failed: " << error << std::endl;
        return 8;
    }

    std::cout << "D2droidNew domain smoke passed" << std::endl;
    return 0;
}
