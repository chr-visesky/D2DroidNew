# Content and asset pipeline

## 1. 总原则

D2 原始格式只存在于 PC 离线工具链。Android 包和 FLARE Runtime 只读取标准化内容。

```text
用户本地 D2 安装
  │
  ├─ MPQ + TXT + TBL
  ├─ DCC/DC6/COF
  ├─ DT1/DS1
  └─ WAV
        │
        ▼
 D2 Asset & Content Compiler
        │
        ├─ Catalog JSON/INI
        ├─ PNG atlases
        ├─ FLARE animations
        ├─ FLARE tileset definitions
        ├─ Rift room templates
        ├─ OGG audio
        └─ conversion-manifest.json
```

## 2. 转换矩阵

| D2 输入 | 运行时输出 | 用途 |
|---|---|---|
| `DCC` | PNG atlas + FLARE AnimationSet | 怪物、职业、召唤物与部分特效 |
| `DC6` | PNG/atlas | 物品图标、UI、对象和特效 |
| `COF`/Composit | 离线扁平合成规则 | 角色/怪物分件合成 |
| `DT1` | PNG tilesheet + FLARE tilesetdef | 秘境地面、墙体、装饰与遮挡 |
| `DS1` | Room/Preset 模板 | 作为 Procgen 模块，不导入五幕拓扑 |
| `TXT` | Catalog、FLARE INI、数值表 | 物品、怪物、技能、TC、Rune、Cube |
| `TBL` | PO/语言 Catalog | 名称和说明 |
| `WAV` | OGG | 音效和环境声 |

## 3. 地图素材策略

D2 地图素材可以迁移，但要改变使用方式：

- DT1 Tile 允许保持其原始像素尺寸和逻辑 Offset；FLARE Tileset 支持单 Tile 的任意 Clip 尺寸和 Offset，Tile 基准尺寸由主题配置；
- DS1 不直接转换为完整关卡，而是切成可验证的 `RoomTemplate`；
- RoomTemplate 标注入口、出口、碰撞、刷怪区、事件槽、装饰槽和禁生成区；
- FLARE Procgen 连接 RoomTemplate，并负责可达性验证；
- 一个 Rift Theme 可以混合手工模板、DS1 Preset 与程序走廊；
- 首个主题使用 Act I 户外、洞穴、墓穴和修道院视觉素材，但不保留 Act I 任务/路线结构。

## 4. 怪物素材策略

### 视觉

- 转换 D2 怪物各 Mode 与 Direction；
- 输出统一的 `stance/walk/attack/cast/hit/block/death` 动画名；
- 记录 active frame，用于 FLARE Power/Hazard 时序；
- 保留 palette/tint 元数据，以便普通、Champion、Elite 和召唤变体复用图集。

### 行为

D2 MonStats/MonAI 用于生成数值和行为标签，但运行时映射到有限 AI Archetype：

```text
melee_chaser
ranged_kiter
raiser
spawner
coward
burrower
stationary_caster
teleport_boss
support
suicide
```

Fallen 逃跑、Shaman 复活、Mummy 复活、Nihlathak 尸爆等高辨识行为使用专用 Handler；其余不追求原版逐 RNG AI。

## 5. 玩家角色素材策略

### MVP

- 每职业一个扁平化基础外观；
- 支持 stance/walk/run/attack/cast/hit/block/death；
- 武器类型可选择不同预烘焙动画组；
- 装备只改变属性和 Tooltip，不要求身体分件同步变化。

### 后续

- 先增加武器/盾牌 Overlay；
- 再评估身体、头盔、盔甲分件；
- 不以完整 COF 动态合成为 Gate 依赖。

## 6. 物品与技能素材

- Item code → PNG icon atlas index；
- Unique/Set 若有专属图标则覆盖底材图标；
- Skills/SkillDesc → 技能图标、树位置、名称和说明；
- Missile/Overlay/DCC/DC6 → FLARE Power/Hazard/Effect 动画；
- 缺失映射输出覆盖报告，不允许静默用空图。

## 7. 确定性与缓存

`conversion-manifest.json` 至少记录：

```text
source_install_fingerprint
source_file_hashes
compiler_version
catalog_revision
output_file_hashes
warnings
unsupported_assets
```

相同输入和编译器版本必须产生相同 Catalog 与资源文件名。运行时通过内容 Hash 判断存档兼容和迁移需求。

## 8. 开发阶段素材策略

- G0～G2：只用 FLARE 占位素材，先验证 Runtime 和秘境循环；
- G3：接入一个 D2 Tileset、Fallen、一名职业、一种技能特效和一件物品图标；
- G4 以后：按 Theme/Monster Family 批量转换；
- 不允许为了等待全量素材而阻塞 Item、Rift、Save 或 Combat Runtime。
