# D2droidNew Freeze v0.4

冻结日期：2026-09-01

## 产品定义

D2droidNew 是 Android 优先、Windows 开发验证的离线单机俯视角 3D ARPG。玩法核心由 D2 七职业、技能树、装备、词缀、暗金、套装、符文之语、方块与 BD 构筑组成，长期循环采用普通秘境和大秘境。

## 技术定义

- 游戏引擎：**Unity 6 LTS**。
- RPG 宿主：**ORK Framework 3**。
- AI 开发入口：**Codex + Unity AI Gateway/MCP**。
- D2 规则：**证据门控的 D2 Native Rules Kernel**，从锁定的 `libd2` 提交分阶段接入稳定 C ABI。
- 渲染：Unity URP 3D、Mesh/Prefab、Animator、VFX/Particle、Shader、实时/烘焙灯光与后处理。
- 主美术基线：Synty Studios `POLYGON Fantasy`。
- Android：Unity Android Build Pipeline，首发 ABI `arm64-v8a`。
- 数据生产：D2 Content Importer 将 Skills、MonStats、Item 数据编译为 Unity/ORK 可加载资产。

## 运行时权威

- Unity 持有 Scene、GameObject、渲染、动画、输入、物理/导航、音频与平台生命周期。
- ORK3 持有 Combatant 生命周期、Class/Ability 定义宿主、Inventory/Equipment 容器、Status Effect 生命周期、Battle AI 编排、Save 与 RPG UI；它可以镜像 Native 结果，但不重复实现已接管的 D2 公式。
- D2 Native Rules Kernel 只持有 [能力台账](docs/authority/NATIVE_RULES_KERNEL.md) 中达到相应 Gate 的确定性规则。未通过 Gate 的能力不得标记为 Native 已实现，也不得进入发布内容。
- D2droid Runtime 持有 Rift、事务编排、Unity/ORK/Native Adapter、Socket/Runeword/Cube 生命周期、表现事件与项目专属规则。

## 规则输入边界

Native 规则调用至少拆为三类数据，不使用一个含混的全量快照：

1. `D2BuildSnapshot`：装备、技能和静态构筑输入；
2. `D2CombatState`：生命、法力、Buff、诅咒、冷却、尸体、召唤等可变状态；
3. `D2AttackContext`：本次事务、技能、场景修正和确定性 RNG stream/cursor。

所有 ABI 都必须显式携带结构大小、Schema/Ruleset/Catalog 修订和错误码；调用方持有缓冲区，Native 不向 C# 转移内存所有权。

## 证据原则

- 上游 README、源码存在或测试通过，不等于 Unity/Android 产品能力通过。
- D2MOO 仅作为带提交号的行为参考，不是 1.14d 行为权威；每个可发布行为需要单独证据状态。
- `UNKNOWN` 只阻断准备发布的 Catalog，不阻断尚未进入发布范围的技能。
- 禁止 ORK、C# 与 Native 同时维护同一套 D2 公式。

## 首阶段目标

G1.5-P1 证明项目本地 Zig 工具链、锁定 libd2、Windows Native Plugin、C# ABI 布局和 Managed→Native 调用链。Unity Editor 和 Android arm64 验证属于后续子门，不得由宿主进程测试替代。

## 玩法定义

- 秘境营地是常驻中心；普通秘境承担升级、常规掉落和钥石产出；大秘境承担计时挑战、层级推进和集中奖励。
- Sorceress 与 Necromancer 作为首批架构闭环职业，七职业作为完整内容范围。
