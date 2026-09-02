# System architecture

## 1. 总体架构

```text
Layer 6  AI Development Control
         Codex / Unity AI Gateway / MCP / Git / Test / Build

Layer 5  Unity Product Runtime
         Scene / GameObject / URP 3D / Mesh / Prefab / Animator / VFX
         Input / Audio / Physics / Navigation / Android lifecycle
         Dungeon Architect / FEEL / DOTween Pro / Cinemachine / Addressables

Layer 4  ORK RPG Runtime
         Combatant lifecycle / Class / Status mirror / Ability / Ability Tree
         Inventory / Equipment / Status Effect / Battle AI / Save / UI

Layer 3  D2droid Runtime
         Rift / Native Adapters / Rule Transaction / State Commit
         Item lifecycle / Socket / Runeword / Cube / Tooltip / Presentation events

Layer 2  Evidence-gated D2 Native Rules Kernel
         accepted item / build / skill-calc / combat capabilities only

Layer 1  Compiled Content
         ORK data / ScriptableObject catalogs / Rift themes / Synty Prefabs / Materials

Layer 0  Offline Toolchain
         Synty package merge + D2 TXT/TBL/UI/Icon/Audio → Unity/ORK runtime assets
```

## 2. Authority

### Unity

Unity 持有场景对象生命周期、视觉表现、动画、碰撞、导航、输入、音频、资源加载、Android 前后台状态与产品构建。

Dungeon Architect 通过 D2RiftWorldBuilder Adapter 生成候选布局与放置标记；Rift seed、规则、进度和恢复状态仍由 D2droid Runtime 持有。FEEL 和 DOTween Pro 只执行反馈与表现动画，不得写入伤害、掉落、技能冷却或存档权威状态。

### ORK Framework 3

ORK 持有 RPG 宿主能力：Combatant 生命周期、职业/技能定义宿主、库存、装备容器、状态效果生命周期、Battle AI 编排、商店、存档与 RPG UI。ORK 可以保存和显示 Native 计算结果，但不得重复实现已由 Native 接管的 D2 公式。

### D2 Native Rules Kernel

Native Kernel 从锁定的 libd2 源码分阶段接入。只有 `NATIVE_RULES_KERNEL.md` 台账中达到对应 Gate 的能力才拥有规则权威；其余源码只能作为候选实现或参考。当前 `item.drop.identity.v2` 仅达到 Windows `HOST_TESTED`，不能据此宣称 Unity、Android、Stat Atom、技能或战斗已经完成。

### D2droid Runtime

D2droid Runtime 承载秘境产品逻辑、规则事务、Unity/ORK/Native Adapter 与状态提交。它不复制 Native 已接管的公式，也不将未验证的猜测规则用于发布内容。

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

- 从 ORK/D2ItemPayload 收集装备、Charm、Set、Runeword、技能与临时效果输入；
- 编组 `D2BuildSnapshot`、`D2CombatState` 与调用缓冲区；
- 调用达到 Gate 的 Native 聚合能力，并将结果镜像到 ORK Status/UI；
- 不在 C# 中维护第二套 IAS/FCR/FHR/FBR、AR、Defense、Resist 或战斗特性公式。

### D2CombatTransaction

- 组织 `D2BuildSnapshot + D2CombatState + D2AttackContext`；
- 调用已通过 Gate 的 Native 命中/伤害能力；
- 将结果作为单次事务提交给 ORK Combatant/Status；
- 将动画与特效事件提交给 Unity Presentation。

### D2SkillBridge

- Skills/SkillDesc 经 Editor Importer 生成 ORK Ability 与 Ability Tree；
- 采集 Hard Level、Effective Level、Synergy、+Class/+Tree/+Specific、Oskill 与 Charges 输入，计算权威随能力台账逐项迁入 Native；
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
 → Unity 3D RoomPrefab/NavMesh
 → ORK Combatant Spawn
```

### 怪物掉落

```text
ORK Combatant Death
 → D2RiftService
 → D2LootBridge
 → D2 Native Rules Kernel (`item.drop.identity` capability)
 → D2ItemBridge
 → ORK Inventory Ground/Reward Item
```

### 装备重算

```text
ORK Equip / Socket / Cube Mutation
 → D2ItemBridge
 → D2StatBridge.BuildInputs
 → D2 Native Rules Kernel (only accepted capabilities)
 → ORK Status / Ability / Effect mirror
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
