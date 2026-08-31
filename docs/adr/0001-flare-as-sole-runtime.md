# ADR-0001: FLARE is the sole gameplay runtime

- Status: Accepted
- Date: 2026-08-31
- Affects: F-004, F-005, F-027

## Context

Riiablo、libd2 和 Dark Magic 均包含自己的 Unit/World/Combat 概念。把两个完整 Runtime 拼接会引入双 Authority、跨语言逐帧同步和长期状态漂移。

## Decision

FLARE 持有所有运行时实体和状态。libd2-item 只在物品生成/变换事件被粗粒度调用。不得引入第二套持续运行的世界模拟。

## Consequences

- 可以直接复用 FLARE 完整游戏壳和 Android；
- D2 规则要通过 Adapter 进入 FLARE；
- 不追求完整 D2 Runtime 兼容；
- 测试重点从双 Runtime 同步转为 Stat/Combat 语义覆盖。
