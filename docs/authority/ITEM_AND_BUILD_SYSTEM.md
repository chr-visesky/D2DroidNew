# Item and build system

## 1. 目标

物品系统需要给玩家提供 D2 式构筑深度，而不是只复刻装备名称和颜色。Tooltip 展示的核心属性必须真正参与角色、技能或命中事务。

## 2. libd2-item 权责

libd2-item 负责：

- TreasureClassEx 解析；
- NoDrop 与玩家数；
- MF 与品质判定；
- low/normal/superior/magic/rare/unique/set/crafted 选择；
- affix、rare name、automagic；
- sockets 与 ethereal 生成；
- property value roll；
- Rune/Gem socket property；
- Runeword 检测和 property roll。

不负责：

- FLARE 地面物品；
- 背包、装备、仓库和商店；
- 耐久运行时；
- 插孔交互；
- Cube 配方事务；
- 角色最终属性；
- 战斗命中和伤害顺序。

## 3. 物品实例

FLARE Extended ItemID 继续作为运行时句柄，但每件非堆叠装备增加稳定实例数据：

```text
instance_uid
schema_version
catalog_revision
base_code
quality / ilvl
prefix/suffix ids
unique/set/quality ids
origin_seed / mutation_seed
rolled_stats[]
sockets[]
runeword_id
durability / max_durability
ethereal / identified
```

原则：

- ItemID 可在不同存档加载中变化；`instance_uid` 不变；
- 随机结果持久化为具体 rolled stats，加载时不依赖当前 libd2 重新随机；
- 原始 ID 与 seed 一并保存，用于审计和迁移；
- 所有物品变换使用原子事务，失败时输入不变；
- 动态 Item 必须能按 BaseCode、ItemType、Quality、Set 和 Tag 查询。

## 4. Stat 分类

每个 D2 `{stat, layer, value}` 必须落入以下一种：

1. `NATIVE_BONUS`：可直接转换为 FLARE Bonus/Effect；
2. `DERIVED_STAT`：由 D2StatService 聚合，如 IAS/FCR/FHR/FBR、AR、Defense；
3. `COMBAT_TRAIT`：在命中事务中使用，如 CB、DS、OW、Pierce、Absorb；
4. `SKILL_MODIFIER`：+All Skills、+Class、+Tree、+Specific、Oskill、Charges；
5. `PROC`：on attack/on striking/when struck/on kill/on death 等触发；
6. `DISPLAY_ONLY`：确认不会影响玩法的展示字段；
7. `UNSUPPORTED`：禁止随发布内容进入构建。

CI 扫描所有 shipped item/affix/runeword/set/gem。出现 `UNSUPPORTED` Gameplay Stat 时构建失败。

## 5. Core Build Fidelity 必须覆盖

### 攻击与施法速度

- IAS；
- FCR；
- FHR；
- FBR；
- Breakpoint 表可针对 FLARE 动画重新标定，但构筑关系必须成立。

### 命中与防御

- AR vs Defense；
- Block；
- Ignore Target Defense；
- Target Defense Reduction；
- 对恶魔/不死的 AR 与伤害。

### 伤害与状态

- 物理、火、冰、电、毒、魔法；
- Critical Strike 与 Deadly Strike；
- Crushing Blow；
- Open Wounds；
- Leech；
- Knockback；
- Chill/Freeze 与 Cannot Be Frozen；
- 抗性、最大抗性、减抗和穿透；
- 百分比/固定 Damage Reduction；
- 百分比/固定 Absorb。

### 技能与触发

- +All/Class/Tree/Specific Skill；
- Oskill；
- Charges；
- Aura When Equipped；
- Chance to Cast 的主要事件族。

## 6. 装备生命周期

```text
生成
 → 地面掉落
 → 拾取
 → 鉴定
 → 穿戴/Charm 生效
 → 耐久变化
 → 维修/出售/赌博
 → 镶嵌 Rune/Gem
 → Runeword
 → Cube 变换
 → 仓库/保存
```

每个阶段必须保持 Instance UID 和审计字段。

## 7. 符文之语

- 孔位有序；
- 必须严格匹配 Rune 数量、顺序和底材类型；
- Rune/Gem 的单颗属性与 Runeword 属性分开保存和聚合；
- Runeword 成立后保留孔内 Rune；
- 清孔配方移除 Rune/Gem 与其属性，并清除 Runeword；
- Tooltip 分别展示底材、孔位和 Runeword 名称/属性。

## 8. Cube

首版支持：

- 宝石/符文升级；
- 装备打孔；
- 清孔；
- Magic/Rare 重投；
- 底材升级；
- Crafted 装备；
- 修理与充能；
- 必要的 Quest-independent utility recipe。

配方从 CubeMain 编译成 ItemSelector + Operation，不在每条配方中手写专用代码。

## 9. 背包

首版坚持单格背包，保留装备类型、装备槽、堆叠数量与排序。D2 原始尺寸只作为 Catalog 元数据保留，不参与库存占格。
