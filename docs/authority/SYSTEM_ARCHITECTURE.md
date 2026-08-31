# System architecture

## 1. 总体架构

```text
Layer 6  AI Development Control
         Codex / Unity AI Gateway / MCP / Git / Test / Build

Layer 5  Unity Product Runtime
         Scene / GameObject / URP 2D / Tilemap / Animator / Particle
         Input / Audio / Physics / Navigation / Android lifecycle

Layer 4  ORK RPG Runtime
         Combatant / Class / Status / Formula / Ability / Ability Tree
         Inventory / Equipment / Status Effect / Battle AI / Save / UI

Layer 3  D2droid Runtime
         Rift / Item Bridge / Stat Bridge / Combat Transaction
         Skill Semantics / Socket / Runeword / Cube / Tooltip

Layer 2  libd2-item Native Plugin
         TC / MF / quality / affix / unique / set / socket / rune / runeword

Layer 1  Compiled Content
         ORK data / ScriptableObject catalogs / Rift themes / Prefabs / Sprites

Layer 0  Offline Toolchain
         TXT/TBL/DCC/DC6/DT1/DS1/COF/WAV → Unity/ORK runtime assets
```

## 2. Authority

### Unity

Unity 持有场景对象生命周期、视觉表现、动画、碰撞、导航、输入、音频、资源加载、Android 前后台状态与产品构建。

### ORK Framework 3

ORK 持有 RPG Domain：Combatant、职业、属性、公式、技能、技能树、库存、装备、状态效果、Battle AI、商店、存档与 RPG UI。

### libd2-item

libd2-item 持有 D2 物品随机算法：Treasure Class、NoDrop、MF、品质、Affix、Unique、Set、Socket、Rune/Gem 与 Runeword property roll。

### D2droid Runtime

D2droid Runtime 承载 D2 专属语义与秘境产品逻辑，并通过 ORK Extension/Bridge 写入角色、装备和技能状态。

## 3. 核心组件

### D2RiftService

- 创建与恢复 RiftRun；
- 派生 layout/monster/elite/guardian/loot RNG stream；
- 选择 Theme、Floor、Monster Pool 与 Guardian；
- 管理进度、计时、死亡惩罚、守卫与奖励结算；
- 驱动 D2RiftWorldBuilder 创建 Unity 房间图。

### D2RiftWorldBuilder

- 使用 Room Graph 生成楼层拓扑；
- 将 RoomPrefab、走廊、入口、出口、事件槽与 Spawn Zone 组合为 Unity Scene 内容；
- 使用 Seed 生成可重复布局；
- 输出可恢复的 Floor Manifest。

### D2LootBridge

- 将怪物、精英、守卫与 Reward Cache 映射为 Treasure Class 请求；
- 调用 libd2 Native Plugin；
- 接收 D2BuiltItem 与 RolledStat；
- 交给 D2ItemBridge 创建 ORK 物品实例。

### D2ItemBridge

- 为每件装备维护稳定 Instance UID 与 D2ItemPayload；
- 将品质、底材、Affix、Unique、Set、Socket 与耐久映射到 ORK Inventory/Equipment 实例；
- 将 rolled stats 转换为 ORK Status Bonus、Ability Grant、Proc 与 D2 Combat Trait；
- 负责 Tooltip 数据源与保存数据。

### D2StatBridge

- 聚合 ORK Status、装备、Charm、Aura、Set、Runeword 与临时效果；
- 生成 D2CombatSnapshot；
- 管理 IAS/FCR/FHR/FBR、AR、Defense、Resist、Pierce、CB、DS、OW、Leech 等构筑语义。

### D2CombatTransaction

- 组织命中、格挡、伤害类型、抗性、减抗、吸收、CB、DS、OW、Poison、Leech 与 Proc 事件；
- 将最终结果提交给 ORK Combatant/Status；
- 将动画与特效事件提交给 Unity Presentation。

### D2SkillBridge

- Skills/SkillDesc 经 Editor Importer 生成 ORK Ability 与 Ability Tree；
- 维护 Hard Level、Effective Level、Synergy、+Class/+Tree/+Specific、Oskill 与 Charges；
- 将技能表现绑定 Unity Prefab、AnimationClip、Projectile 与 FX。

### D2SocketRunewordService

- 维护有序 Socket Entry；
- 调用 libd2 生成 Rune/Gem property；
- 检测 Runeword；
- 聚合 Rune 与 Runeword 属性；
- 驱动 ORK Equipment 实例重算。

### D2CubeService

- 使用 ItemSelector 匹配实例；
- 使用 Operation IR 执行升级、重投、打孔、清孔、Craft、维修与充能；
- 通过 D2ItemBridge 提交物品变换。

## 4. 关键调用流

### 开启秘境

```text
ORK/Unity Obelisk UI
 → D2RiftService.Start
 → RiftRunState
 → D2RiftWorldBuilder.BuildFloor
 → Unity RoomPrefab/Tilemap
 → ORK Combatant Spawn
```

### 怪物掉落

```text
ORK Combatant Death
 → D2RiftService
 → D2LootBridge
 → libd2-item Native Plugin
 → D2ItemBridge
 → ORK Inventory Ground/Reward Item
```

### 装备重算

```text
ORK Equip / Socket / Cube Mutation
 → D2ItemBridge
 → D2StatBridge.Rebuild
 → ORK Status / Ability / Effect
 → D2 Combat Traits
 → UI / Tooltip refresh
```

### Codex 开发闭环

```text
Codex
 → 修改 C# / Importer / Tests
 → Unity MCP 操作 Scene/Prefab/Inspector
 → Unity Compile
 → EditMode + PlayMode + Validator
 → Android Build
 → Console/Report
 → Git Commit
```
