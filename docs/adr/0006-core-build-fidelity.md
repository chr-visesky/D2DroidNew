# ADR-0006: Target core build fidelity, not binary fidelity

- Status: Accepted
- Date: 2026-08-31
- Affects: F-013

## Decision

装备、技能与核心战斗属性必须形成真实、可验证的 BD 差异；允许调整 FLARE 动画 breakpoint、怪物 AI、数值曲线和移动端手感。不要求 1.14d 全局 RNG、逐帧 active frame 和所有特殊函数完全一致。

## Consequences

- 优先实现高构筑价值 Stat；
- 所有 Tooltip 必须与实现一致；
- 未支持 Gameplay Stat 阻止内容发布；
- 可用有限行为族覆盖大多数技能；
- 长尾技能和怪物 AI 按玩家辨识度排序。
