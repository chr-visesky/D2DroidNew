#include "d2droid/D2Services.h"

namespace d2droid {

D2LootRequest::D2LootRequest()
    : treasure_class(),
      drop_seed(0),
      game_seed(0),
      monster_level(1),
      drop_level(1),
      magic_find(0),
      player_count(1) {
}

} // namespace d2droid
