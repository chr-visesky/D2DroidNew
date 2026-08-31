# Content and asset pipeline

## 1. 总体管线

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
        ├─ normalized catalogs
        ├─ PNG/Sprite atlases
        ├─ AnimationClip data
        ├─ Unity Tile/Tilemap data
        ├─ RoomPrefab manifests
        ├─ Audio assets
        └─ conversion-manifest.json
        │
        ▼
 Unity Editor Importers
        │
        ├─ ORK Class/Ability/Equipment/Combatant
        ├─ ScriptableObject catalogs
        ├─ SpriteAtlas
        ├─ Animator/AnimationClip
        ├─ Tile assets
        ├─ RoomPrefab
        └─ RiftTheme assets
```

## 2. 转换矩阵

| D2 输入 | Unity 输出 | 用途 |
|---|---|---|
| `DCC` | Sprite atlas + AnimationClip | 怪物、职业、召唤物、特效 |
| `DC6` | Sprite/atlas | 物品图标、UI、对象、技能特效 |
| `COF` / Composite | 预烘焙角色/怪物 Sprite set | 方向、动作与基础外观 |
| `DT1` | SpriteAtlas + Tile assets + collision metadata | 秘境地面、墙体、装饰、遮挡 |
| `DS1` | RoomPrefab manifest + Tilemap prefab | 秘境房间/Preset |
| `TXT` | normalized catalog + ORK/ScriptableObject data | 物品、怪物、技能、TC、Rune、Cube |
| `TBL` | localization catalog | 名称与说明 |
| `WAV` | Unity AudioClip source | 音效与环境声 |

## 3. Rift Theme

每个主题由以下资源组成：

```text
RiftTheme
  ├─ TileSet
  ├─ RoomPrefab pool
  ├─ Corridor set
  ├─ Monster pool
  ├─ Elite pool
  ├─ Guardian pool
  ├─ Prop set
  ├─ Ambient audio
  └─ Lighting profile
```

首批主题覆盖 Rogue Wilderness、Crypt/Catacombs、Desert/Tomb、Arcane、Jungle/Temple、Hell、Ice/Cavern 等视觉生态。

## 4. RoomPrefab

DS1/Preset 经转换后形成 RoomPrefab 数据：

- entrance sockets；
- exit sockets；
- walkable/collision mask；
- spawn zones；
- event sockets；
- prop sockets；
- guardian arena tag；
- nav metadata；
- theme tags。

`D2RiftWorldBuilder` 使用 Room Graph 将这些房间组合为 Seed 可重复的连续楼层。

## 5. 怪物

D2MonsterImporter 将数据映射为：

```text
MonStats/Skill data
  → ORK Combatant data

DCC modes/directions
  → Unity Sprite/AnimationClip

Monster archetype
  → Prefab + Battle AI binding
```

高辨识度行为以项目组件表达，例如 Fallen Coward、Shaman Raise、Corpse Explosion、Teleport Boss、Spawner 与 Stationary Caster。

## 6. 玩家角色

首发角色采用每职业预烘焙基础外观：

- stance；
- walk/run；
- attack；
- cast；
- hit；
- block；
- death；
- weapon/shield presentation layers。

职业技能、装备和数值由 ORK/D2 Runtime 管理，视觉层由 Unity Animator 管理。

## 7. 内容编译

Editor Importer 生成：

- ORK Class；
- ORK Ability；
- ORK Ability Tree；
- ORK Equipment/Item definitions；
- ORK Combatant definitions；
- D2 Stat Catalog；
- D2 Cube Recipe IR；
- RiftTheme；
- Monster/Guardian pools。

## 8. 确定性

`conversion-manifest.json` 记录：

```text
source_install_fingerprint
source_file_hashes
compiler_version
catalog_revision
output_file_hashes
warnings
coverage
```

相同输入、编译器版本与配置产生稳定 Catalog ID、资源名和 Hash。

## 9. 开发素材节奏

- G1：Unity/ORK placeholder；
- G2：Unity placeholder Rift Theme；
- G3：一个 D2 Tileset、一个 RoomPrefab、Fallen、Sorceress、一个技能 FX、一个物品图标；
- G4+：按 Theme 与 Monster Family 批量转换。
