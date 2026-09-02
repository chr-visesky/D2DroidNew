# Item and build system

## 1. 总体模型

D2droidNew 使用 **证据通过的 Native Item 能力 + ORK Inventory/Equipment 实例 + D2ItemPayload** 组成完整物品实例。当前 upstream ABI v2 只能提供掉落身份；完整 RolledStat 属于 ABI v3 待实现能力。

```text
Treasure Class / MF / Seed
        │
        ▼
 D2 Native Rules Kernel
        │
 D2BuiltItem + RolledStat[]
        │
        ▼
    D2ItemBridge
        │
        ├─ ORK Item/Equipment instance
        └─ D2ItemPayload
```

## 2. D2ItemPayload

每件装备拥有稳定实例数据：

```text
instance_uid
schema_version
catalog_revision
base_code
quality
item_level
prefix_ids[]
suffix_ids[]
unique_id
set_id
quality_id
auto_prefix_id
origin_seed
mutation_seed
rolled_stats[]
sockets[]
runeword_id
durability
max_durability
ethereal
identified
```

ORK 实例承担库存、装备槽、商店、仓库和保存宿主；D2ItemPayload 承担 D2 身份、随机结果和专属生命周期。

G2 只实现上述模型的最小垂直切片：`libd2-item` ABI 2 生成一个 Reward Cache 身份 payload，
`RiftRunState` 保存该 payload，ORK `ItemShortcut` 以稳定 run GUID 和实例变量承载它。完整 RolledStat、
装备生效、地面拾取、商店/仓库等仍属于 G4/G5，不能由 G2 的 generic host item 冒充完成。

## 3. Stat 映射

每个 D2 `{stat, layer, value}` 映射到以下运行时类别：

1. `ORK_STATUS`：Strength、Dexterity、Vitality、Energy、HP、Mana、Resist 等；
2. `ORK_ABILITY`：+Specific Skill、Oskill、Charges 与装备授予能力；
3. `D2_DERIVED_STAT`：IAS、FCR、FHR、FBR、AR、Defense 等；
4. `D2_COMBAT_TRAIT`：CB、DS、OW、Pierce、Absorb、DR 等；
5. `D2_PROC`：attack、striking、struck、kill、death 等触发族；
6. `DISPLAY_META`：名称、颜色、需求、审计与展示元数据。

`D2StatCoverageValidator` 对 shipped Catalog 生成覆盖报告，并将全部 Gameplay Stat 映射到明确处理器。

## 4. Core Build Fidelity

### 速度与 Breakpoint

- IAS；
- FCR；
- FHR；
- FBR；
- breakpoint table 与 Unity 动画节奏绑定。

### 命中与防御

- AR vs Defense；
- Block；
- Ignore Target Defense；
- Target Defense Reduction；
- Demon/Undead modifiers。

### 伤害与状态

- Physical / Fire / Cold / Lightning / Poison / Magic；
- Critical Strike / Deadly Strike；
- Crushing Blow；
- Open Wounds；
- Leech；
- Knockback；
- Chill / Freeze / Cannot Be Frozen；
- Resist / Max Resist / Pierce；
- Damage Reduction；
- Absorb。

### 技能与触发

- +All Skills；
- +Class Skills；
- +Skill Tree；
- +Specific Skill；
- Oskill；
- Charges；
- Aura When Equipped；
- Chance to Cast。

## 5. 装备生命周期

```text
生成
 → 地面掉落/Reward Cache
 → 拾取
 → 鉴定
 → ORK Inventory
 → 装备/Charm 生效
 → 耐久变化
 → 维修/出售/赌博
 → Rune/Gem 镶嵌
 → Runeword
 → Cube 变换
 → 仓库
 → 保存/恢复
```

Instance UID 与 D2ItemPayload 贯穿整个生命周期。

## 6. Socket 与 Runeword

```text
ORK Equipment Instance
  └─ D2ItemPayload
       └─ sockets[]
            ├─ filler_code
            └─ rolled_stats[]
```

- Socket Entry 保持顺序；
- Rune/Gem property 来自通过 Gate 的 Native item capability；
- Runeword detection 与 property roll 来自通过 Gate 的 Native item capability；
- D2SocketRunewordService 聚合底材、Rune 与 Runeword 属性；
- D2ItemBridge 将结果刷新为 ORK Status/Ability 与 D2 Combat Trait。

## 7. Cube

`D2CubeService` 使用标准 Recipe IR：

```text
Recipe
  ├─ input selectors[]
  ├─ conditions[]
  └─ operation
```

首批 Operation Family：

- Rune/Gem upgrade；
- socket add；
- socket clear；
- magic reroll；
- rare reroll；
- base upgrade；
- crafted item；
- repair；
- recharge。

## 8. Skill/BD 数据关系

```text
ORK Class
  └─ ORK Ability Tree
       └─ ORK Ability
            ├─ hard_level
            ├─ effective_level
            ├─ synergy inputs
            └─ presentation binding
```

D2ItemBridge/D2SkillBridge 采集职业、技能树、装备和临时效果输入。最终 Effective Level、Synergy 与技能参数只有在对应 Native capability 通过 Gate 后才由 Native 计算；此前仅允许测试 fixture，不得形成第二套发布公式。

## 9. Build 与 Combat 状态分离

```text
D2BuildSnapshot   装备、技能、Stat Atom、Ruleset/Catalog/Source revision
D2CombatState     当前资源、Buff/Curse、Cooldown、Corpse、Summon、State revision
D2AttackContext   单次技能/攻击事务、环境参数、RNG state/stream/cursor
```

- BuildSnapshot 是不可变构筑输入，不随每帧资源变化重建；
- CombatState 是可变状态，Native 返回 mutation/result 后由 D2droid Runtime 事务式提交；
- AttackContext 只存在于单次规则调用，禁止使用隐藏全局 RNG；
- ORK 保存容器和镜像值，但不重复计算已由 Native 接管的 D2 公式。
