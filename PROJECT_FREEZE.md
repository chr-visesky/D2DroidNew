# D2droidNew Freeze v0.1

冻结日期：2026-08-31

本文件是仓库根目录的冻结摘要。细节以 `docs/authority/` 为准。

## 冻结产品定义

D2droidNew 是 Android 优先、Windows 开发验证的离线单机 2D ARPG。产品使用 D2 风格职业、技能、装备与 BD 系统，但关卡采用普通秘境和大秘境循环，不包含五幕战役。

## 冻结技术定义

- 唯一 Gameplay Runtime：FLARE Engine Fork。
- 游戏壳：FLARE `fantasycore`，Empyrean Campaign 仅作参考和回归样例。
- D2 物品生成：libd2-item 定制 ABI v3。
- C++ 扩展标准：C++98；不开异常；不使用 `auto`、lambda、范围 for、智能指针等 C++11+ 语法。
- 跨语言边界：稳定 C ABI；Zig 不进入每帧移动、渲染、AI 与攻击循环。
- Android：SDL2 + NDK，首发 ABI 为 `arm64-v8a`。
- 运行时资产：PNG/OGG/FLARE INI；DCC/DC6/DT1/DS1/COF/MPQ 仅允许在 PC 工具链中出现。

## 冻结玩法定义

- 营地是唯一常驻非战斗空间。
- 普通秘境承担练级、常规掉落和钥石来源。
- 大秘境承担计时挑战、层级推进和集中结算。
- 秘境由 `Run Seed + Mode + Rank + Theme` 唯一决定。
- 秘境进度由怪物权重累计，达到目标后生成守卫。
- 大秘境普通怪默认不掉装备和金币，奖励在守卫死亡后结算。
- Android 可能随时杀进程，因此秘境状态必须可恢复。

## 冻结内容边界

- 七职业与 D2 核心 BD 是最终范围。
- 首个架构验证职业：Sorceress 与 Necromancer。
- 首个素材主题：Act I 户外/地牢视觉主题，但不是 Act I 战役。
- 怪物视觉可使用 D2 转换素材，行为使用 FLARE AI 模板与少量特殊 Handler。
- 地图使用 FLARE Procgen；D2 DS1 仅可转换为房间/Preset 模块，不接管世界生成。
- 首版装备改变数值，不要求完整改变角色身体分件外观。

## 冻结非目标

见 `docs/authority/PRODUCT_SCOPE.md`。任何把项目重新带向“重实现完整 D2”或“先造通用 ARPG 引擎”的提案默认拒绝，除非走冻结变更流程。
