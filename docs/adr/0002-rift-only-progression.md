# ADR-0002: Replace the five acts with rift-only progression

- Status: Accepted
- Date: 2026-08-31
- Affects: F-006, F-007, F-008, F-023, F-024

## Context

五幕会强制项目实现 D2 DRLG、Level Graph、Quest Flag、NPC 状态、特殊对象和大量一次性脚本。它们与装备、技能和 BD 的核心目标无直接关系，却构成完整复刻中最大的内容长尾。

## Decision

游戏从秘境营地直接进入普通秘境和大秘境。角色练级、掉落、终局挑战和层级推进全部在秘境系统完成。

## Consequences

- 删除五幕、任务和故事依赖；
- FLARE Procgen 成为关卡主路径；
- D2 Tiles/Monster/FX 可作为 Theme 迁移；
- 需要可靠的 RiftRunState、进度、守卫、计时和 Reward Cache；
- 内容生产从“重建战役”变成“扩充 Theme/Room/Monster/Guardian Pool”。
