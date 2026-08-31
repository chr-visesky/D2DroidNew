# D2droidNew

> **状态：架构与产品范围已冻结（Freeze v0.1，2026-08-31）**

D2droidNew 是一个面向 Android 的离线单机 2D ARPG：

- 使用 **Diablo II 风格的七职业、技能树、装备、词缀、暗金、套装、符文之语、赫拉迪克方块与 BD 构筑**；
- 不复刻五幕战役，不承载原版任务状态机；
- 关卡主循环改为 **普通秘境 + 大秘境**；
- 使用 **FLARE** 承担完整 ARPG 运行时；
- 使用定制版 **libd2-item** 承担 D2 1.14d 物品掉落与属性随机；
- D2 视觉素材在 PC 构建阶段转换为 FLARE 可直接加载的 PNG、OGG、动画定义、Tileset 和秘境房间模板。

## 已冻结的主架构

```text
D2 原始数据/素材（仅 PC 构建阶段读取）
             │
             ▼
    D2 Content & Asset Compiler
             │
     ┌───────┴────────┐
     ▼                ▼
D2 内容目录       D2 秘境主题包
Items/Skills      Tiles/Actors/FX/Audio
     │                │
     └───────┬────────┘
             ▼
     FLARE Engine Fork
  ┌──────────┼────────────┐
  │          │            │
秘境运行时  D2 语义扩展   Android/SDL
  │          │
  │       libd2-item ABI v3
  │          │
  └──────────┴────────────┘
```

## 游戏主循环

```text
秘境营地
  → 选择普通秘境或大秘境
  → 依据 Seed 生成连续楼层
  → 击杀怪物填充秘境进度
  → 100% 后生成秘境守卫
  → 击杀守卫并结算装备
  → 返回营地整理 BD
  → 挑战更高层级
```

- **普通秘境**：无硬计时；怪物正常掉落；守卫额外掉落奖励与大秘境钥石。
- **大秘境**：消耗钥石并选择层级；默认计时；普通怪不掉装备，守卫集中结算；完成后解锁更高层级。
- 所有数值门槛均数据驱动，机制边界冻结，具体平衡值不冻结。

## 上游固定版本

| 上游 | 固定提交 | 用途 |
|---|---|---|
| `flareteam/flare-engine` | `620a9e026ab159c5c209f441e49306b2e50b3c7a` | 唯一 ARPG 运行时权威 |
| `flareteam/flare-game` | `af6eee6d339ac98011864bfe89da837fe7769c28` | `fantasycore`、完整游戏壳和样例内容 |
| `jaenster/libd2` | `ac4d735e57fcab6a3c356f810bb256da95a93716` | `d2-item`、`d2-data` 与 D2 算法来源 |

详见 [`docs/authority/UPSTREAM_PINS.md`](docs/authority/UPSTREAM_PINS.md)。

## 权威文档

发生冲突时按以下顺序解释：

1. [`docs/authority/FROZEN_DECISIONS.md`](docs/authority/FROZEN_DECISIONS.md)
2. [`docs/authority/PRODUCT_SCOPE.md`](docs/authority/PRODUCT_SCOPE.md)
3. [`docs/authority/SYSTEM_ARCHITECTURE.md`](docs/authority/SYSTEM_ARCHITECTURE.md)
4. [`docs/authority/RIFT_GAMEPLAY.md`](docs/authority/RIFT_GAMEPLAY.md)
5. [`docs/authority/ITEM_AND_BUILD_SYSTEM.md`](docs/authority/ITEM_AND_BUILD_SYSTEM.md)
6. [`docs/authority/CONTENT_ASSET_PIPELINE.md`](docs/authority/CONTENT_ASSET_PIPELINE.md)
7. [`docs/authority/DELIVERY_GATES.md`](docs/authority/DELIVERY_GATES.md)

修改冻结项必须新增 ADR，并在 `FROZEN_DECISIONS.md` 中显式变更状态；普通实现提交不得顺手改变产品边界。

## 仓库结构

```text
engine_ext/          D2Item/D2Stat/D2Combat/D2Skill/D2Rift 扩展
third_party/         固定提交的三个上游子模块
game/mods/d2core/    七职业、装备、技能、UI、方块等公共内容
game/mods/d2rift/    秘境主题、怪物池、守卫池、生成参数
tools/               内容、素材与覆盖率编译器
contracts/           运行时和 ABI 合同
docs/authority/      冻结权威文档
docs/adr/            架构决策记录
tests/               无素材测试、Golden 与 Android Smoke
```

## 本地初始化

```bash
git submodule update --init --recursive
cmake -S . -B build
cmake --build build
ctest --test-dir build --output-on-failure
```

Windows PowerShell：

```powershell
./scripts/bootstrap.ps1
cmake -S . -B build
cmake --build build
ctest --test-dir build --output-on-failure
```

当前根工程只编译不依赖 FLARE 和 D2 素材的领域骨架，以便先验证冻结的数据边界。FLARE 集成在后续 Gate 中接入。

## 首个端到端 Gate

> Android 真机从秘境营地开启普通秘境，进入一个由 D2 Tileset 生成的楼层，击杀一只使用 D2 动画的 Fallen；进度上涨，libd2-item 根据 TC 与 MF 生成一件装备；装备可拾取、查看、穿戴、保存并在重启后恢复。

## 当前明确不做

- 原版五幕、原版剧情任务、原版 NPC 对话链；
- D2 DRLG 整体接管地图运行时；
- Battle.net、原版网络协议、联机与 PvP；
- 原版存档兼容；
- 逐帧、逐 RNG、逐 AI 的 1.14d 二进制级一致；
- 首版多尺寸俄罗斯方块背包；
- 首版完整 COF 装备外观组合。

这些边界不是“以后忘了做”，而是当前产品定义的一部分。
