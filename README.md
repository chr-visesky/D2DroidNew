# D2droidNew

> **状态：架构 Freeze v0.4；G2 可玩闭环与 Android ARM64/IL2CPP 构建已通过（2026-09-02），实机性能验收待设备**

D2droidNew 是一个 Android 优先的离线单机俯视角 3D ARPG。核心体验由 D2 风格七职业、技能树、装备、随机词缀、暗金、套装、符文之语、赫拉迪克方块与 BD 构筑组成，关卡主循环采用普通秘境与大秘境；主美术采用 Synty Studios `POLYGON Fantasy` 统一风格。

## 冻结技术栈

```text
Codex
  │
  ├─ Git / C# / Tests / Build
  └─ Unity AI Gateway / MCP
              │
              ▼
           Unity 6 LTS
   Scene / Prefab / URP / Animator
   Input / Audio / Android / Editor
              │
              ▼
      ORK Framework 3 host
 Combatant lifecycle / Class / Ability
 Ability Tree / Inventory / Equipment
 Status Effect / Battle AI / Save / UI
              │
      ┌───────┴────────┐
      ▼                ▼
D2droid Runtime     D2 Content Pipeline
Rift/Transactions   Skills/Monsters/Assets
Adapters/Lifecycle  Importers/Validators
      │                │
      └───────┬────────┘
              ▼
 Evidence-gated Native Rules Kernel
 capability ledger + versioned C ABI
```

## 权责

- **Unity 6 LTS**：场景、Prefab、URP 3D、动画、VFX、输入、音频、导航、Android 生命周期与构建。
- **Synty POLYGON Fantasy**：营地、城镇、地下城、角色模块与装备换装的主美术基线。
- **ORK Framework 3**：RPG 宿主、角色/容器/生命周期、Battle AI 编排、商店、存档与 UI；镜像而不重复计算 Native D2 公式。
- **D2 Native Rules Kernel**：只执行能力台账中通过相应 Gate 的确定性 D2 规则；上游源码存在不等于产品能力完成。
- **D2droid Runtime**：秘境、规则事务、Unity/ORK/Native Adapter、物品/Socket/Runeword/Cube 生命周期与项目规则。
- **D2 Content Pipeline**：D2 数据与素材的离线解析、转换、ORK 数据生成、Unity 资源生成与覆盖率校验。
- **Codex + Unity MCP**：项目主开发闭环，覆盖代码、Editor 操作、Prefab/Scene、测试、日志、构建与回归。

## 游戏主循环

```text
秘境营地
  → 选择普通秘境或大秘境
  → Seed 生成连续楼层
  → 击杀怪物推进进度
  → 100% 生成秘境守卫
  → 守卫结算装备
  → 返回营地整理 BD
  → 挑战更高层级
```

- **普通秘境**：承担升级、实时掉落与大秘境钥石来源。
- **大秘境**：承担计时挑战、层级推进与守卫集中结算。
- **秘境营地**：承载仓库、商店、赌博、维修、鉴定、方块、洗点与训练。

## Unity 工程结构

```text
Assets/D2droidNew/
  Runtime/
    Rift/
    Items/
    Combat/
    Skills/
    Cube/
    Integration/ORK/
    Native/
  Editor/
    Importers/
    Validators/
    Build/
  Content/
    Catalogs/
    RiftThemes/
    Monsters/
    Skills/
  Tests/
    EditMode/
    PlayMode/

Packages/
ProjectSettings/
Native/libd2/
third_party/libd2/
tools/d2_asset_pipeline/
tools/d2_content_pipeline/
docs/authority/
docs/adr/
```

## 首个端到端 Gate

> Android 真机从秘境营地开启普通秘境，Sorceress 击杀 Fallen，证据通过的 Native 能力生成并物化真实装备，装备完成拾取、鉴定、穿戴、属性生效、保存与重启恢复；相同输入在 Windows/Android 产生相同语义摘要。

## 权威文档

1. [`docs/authority/FROZEN_DECISIONS.md`](docs/authority/FROZEN_DECISIONS.md)
2. [`docs/authority/PRODUCT_SCOPE.md`](docs/authority/PRODUCT_SCOPE.md)
3. [`docs/authority/SYSTEM_ARCHITECTURE.md`](docs/authority/SYSTEM_ARCHITECTURE.md)
4. [`docs/authority/NATIVE_RULES_KERNEL.md`](docs/authority/NATIVE_RULES_KERNEL.md)
5. [`docs/authority/AI_DEVELOPMENT_WORKFLOW.md`](docs/authority/AI_DEVELOPMENT_WORKFLOW.md)
6. [`docs/authority/RIFT_GAMEPLAY.md`](docs/authority/RIFT_GAMEPLAY.md)
7. [`docs/authority/ITEM_AND_BUILD_SYSTEM.md`](docs/authority/ITEM_AND_BUILD_SYSTEM.md)
8. [`docs/authority/CONTENT_ASSET_PIPELINE.md`](docs/authority/CONTENT_ASSET_PIPELINE.md)
9. [`docs/authority/DELIVERY_GATES.md`](docs/authority/DELIVERY_GATES.md)
