# System architecture

## 1. 总体原则

- **一个运行时权威**：FLARE 持有世界、角色、怪物、AI、技能执行、背包、装备、任务事件、地图和存档。
- **一个物品算法权威**：libd2-item 负责 D2 掉落与属性随机，不持有世界对象。
- **离线转换优先**：能在 PC 构建阶段完成的解析和编译，不放进 Android Runtime。
- **语义适配而非双 Runtime**：不允许 FLARE 和 libd2 同时维护 Unit、World、Inventory 或 Combat State。

## 2. 分层

```text
Layer 5  Android Product Shell
         SDL Activity / storage / lifecycle / touch / packaging

Layer 4  FLARE Runtime
         world / procgen / entity / AI / power / hazard / inventory / save / UI

Layer 3  D2 Runtime Extensions
         Rift / ItemInstance / Stat / Combat / Skill / Socket / Cube / Tooltip

Layer 2  libd2-item ABI v3
         TC / MF / quality / affix / unique / set / sockets / runeword stats

Layer 1  Compiled Content
         d2core mod / d2rift mod / catalogs / generated asset themes

Layer 0  Offline Toolchain
         MPQ/TXT/TBL/DCC/DC6/DT1/DS1/COF → runtime content
```

## 3. 核心组件

### D2RiftService

- 创建、恢复和结束 RiftRun；
- 选择 Theme、Floor、Monster Pool 与 Guardian；
- 持有进度、计时、死亡惩罚和奖励结算状态；
- 向 FLARE Map/Entity 系统发出粗粒度命令。

### D2LootService

- 把怪物、精英、守卫、箱子和 Reward Cache 映射到 D2 TreasureClass；
- 维护 drop seed 与 game seed；
- 调用 libd2-item ABI v3；
- 把 D2BuiltItem 交给 D2ItemService。

### D2ItemService

- 建立 FLARE Extended Item；
- 赋予稳定 Instance UID；
- 保存 D2ItemInstanceData；
- 管理鉴定、耐久、孔位、底材身份和生命周期；
- 提供统一 ItemSelector，避免动态 ItemID 与底材身份脱节。

### D2StatService

- 聚合装备、Set、Charm、Aura 和临时 Effect；
- 把 D2 `{stat, layer, value}` 分成原生 Bonus、派生属性、Combat Trait、Skill Modifier、Proc 和 Display-only；
- 生成一次攻击使用的不可变 Snapshot。

### D2CombatRules

- 负责 D2 核心命中/格挡/伤害顺序；
- 在 FLARE Hazard 创建与 `takeHit` 链路挂钩；
- 不接管动画、碰撞、目标选择和生命周期。

### D2SkillService

- 管理 Hard Level、Effective Level、Synergy 和装备技能加成；
- 读取离线编译后的每级数值表；
- 将技能映射到 FLARE Power 行为族；
- 只为少数无法表达的技能提供 C++ Handler。

### D2SocketService

- 管理有序孔位；
- 调用 libd2 计算 Rune/Gem 属性；
- 检测并应用 Runeword；
- 触发装备重算和 Tooltip 更新。

### D2CubeService

- 使用 ItemSelector 做实例感知匹配；
- 以原子事务消费输入并生成/变换输出；
- 实现固定产出、重投、打孔、升级、修理、清孔和 Crafted 等操作族。

## 4. 关键调用流

### 秘境开启

```text
Obelisk UI
 → D2RiftService::start(request)
 → 生成 RiftRunState
 → ThemeCatalog 选择主题
 → FLARE Procgen 创建 Floor
 → MonsterSpawner 按池生成怪物
 → 周期性保存 RiftRunState
```

### 怪物掉落

```text
FLARE Entity death
 → D2RiftService 判断当前模式是否允许即时掉落
 → D2LootService 组装 TC/mlvl/MF/seed
 → libd2-item ABI v3
 → D2ItemService materialize
 → FLARE LootManager 创建地面物品
```

### 装备重算

```text
Inventory equip/unequip/socket/cube mutation
 → D2StatService::rebuild
 → Native FLARE effects
 → D2 derived stats
 → Skill modifiers / procs / auras
 → Character UI & Power levels refresh
```

### 大秘境结算

```text
Guardian death
 → D2RiftService::complete
 → 计算时间结果与可解锁层级
 → D2LootService 生成 Reward Cache
 → 持久化最高层级
 → 打开返回营地传送门
```

## 5. 禁止依赖

- `game/mods/*` 不直接包含或调用 Zig 头文件；
- libd2 不引用 FLARE 类型；
- Asset Converter 不修改用户原始安装；
- Android Runtime 不读取 MPQ/DCC/DC6/DT1/DS1/COF；
- `D2CombatRules` 不创建第二套 Entity/World；
- `D2RiftService` 不持有渲染对象指针作为持久化状态。
