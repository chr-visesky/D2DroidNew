# ADR-0006: Target core build fidelity, not binary fidelity

- Status: Accepted
- Date: 2026-08-31
- Affects: F-017

Amended by ADR-0007, ADR-0008 and ADR-0010 for the Unity/ORK/Native implementation line.

## Decision

装备、技能与核心战斗属性必须形成真实、可验证的 BD 差异；允许调整 Unity 动画节奏、怪物 AI、数值曲线和移动端手感。不要求逐帧复制 1.14d 表现层，但任何宣称为 D2 机制的规则都必须通过 ADR-0010 的能力证据门。

## Consequences

- 优先实现高构筑价值 Stat；
- 所有 Tooltip 必须与实现一致；
- 未支持 Gameplay Stat 阻止内容发布；
- 可用有限行为族覆盖大多数技能；
- 长尾技能和怪物 AI 按玩家辨识度排序。
