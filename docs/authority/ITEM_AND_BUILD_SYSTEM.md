# Item and build system

## 1. 总体模型

D2droidNew 使用 **libd2-item 生成结果 + ORK Inventory/Equipment 实例 + D2ItemPayload** 组成完整物品实例。

```text
Treasure Class / MF / Seed
        │
        ▼
    libd2-item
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
- Rune/Gem property 来自 libd2-item；
- Runeword detection 与 property roll 来自 libd2-item；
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

D2SkillBridge 聚合职业、技能树、装备和临时效果，生成最终 Effective Level 与技能参数。
