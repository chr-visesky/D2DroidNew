# ADR-0003: Convert D2 assets into rift themes

- Status: Accepted
- Date: 2026-08-31
- Affects: F-009, F-010, F-011, F-017

## Decision

DCC/DC6/DT1/DS1/COF/TBL/TXT 只在 PC 离线编译器读取。输出为 FLARE 直接加载的标准资源。DT1 形成 Tileset，DS1 形成 RoomTemplate，怪物形成 AnimationSet；不导入五幕世界拓扑。

玩家职业首版使用扁平化外观和少量预烘焙武器动画，不实现完整 COF 动态换装。

## Consequences

- Android Runtime 简化；
- D2 视觉可以高比例复用；
- 地图布局由 FLARE 控制；
- 装备外观与数值在首版解耦；
- Asset Compiler 成为关键可测试工具，而不是运行时代码。
