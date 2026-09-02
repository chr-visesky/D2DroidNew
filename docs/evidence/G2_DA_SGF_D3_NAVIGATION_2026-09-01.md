# G2 Dungeon Architect SnapGridFlow / Unity 6 导航证据

Date: 2026-09-01

## 成熟实现路线

- 结构参考：Dungeon Architect 官方 `DemoBuilder_SnapGridFlow_Simple`。
- 布局所有者：Dungeon Architect `SnapGridFlowBuilder`。
- 查询所有者：Dungeon Architect `SnapGridFlowQuery`。
- 导航所有者：Dungeon Architect `DungeonRuntimeNavigation`，源模式为 `Collision`。
- 项目代码只在 `Dungeon.Build()` 完成后消费 `SpawnPoint/LevelGoal/Grunt/Chest` 标记并映射到 ORK。

## 已定位并修复的 Unity 6 兼容问题

Dungeon Architect 1.23.0 的 `DungeonNavMeshSourceCollector` 能找到 Synty Collider，但对
Box/Sphere/Capsule 只写入 `shape/component`，没有写入 Unity 6 构建器所需的 Collider 中心变换和
`size`。故障证据为：

- Floor 1：`Sources=3150`、`Colliders=3150`、`NavVertices=0`。
- Floor 2：`Sources=2866`、`Colliders=2866`、`NavVertices=0`。
- `SnapGridFlowQuery` 仍确认入口属于 `SpawnRoom`，因此不是 Marker 坐标或房间分类错误。

最小迁移只修改
`Assets/CodeRespawn/DungeonArchitect/Scripts/Core/Frameworks/Navigation/DungeonNavMeshSourceCollector.cs`：
保留 DA 的 dungeon/`affectsNavigation` 筛选与构建生命周期，为 Primitive Collider 补齐中心变换和
尺寸；没有新增项目导航系统，没有给运行时房间补平行 Collider，也没有打开 Synty Mesh Read/Write。

## 修复后实测

Unity `6000.3.23f1` PlayMode：

- Floor 1：`EntranceRoom=SpawnRoom`、`Sources=3436`、`NavVertices=649`、`Near2_5m=True`。
- Floor 2：`EntranceRoom=SpawnRoom`、`Sources=2865`、累计 `NavVertices=1323`、`Near2_5m=True`。
- 两层各 12 个 SnapGridFlow Module；入口、敌人、楼层切换、守卫、奖励和返回营地的 PlayMode
  用例结果为 `Passed`。

原始证据：

- `build/unity-logs/g2-playmode.log`
- `build/unity-reports/g2-playmode-results.xml`
- `build/unity-reports/g2-sgf-synty-component-smoke.txt`

## 证明边界

本证据证明 Unity Editor PlayMode 中 DA 生成的两层 D3 大秘境式模块存在真实可采样 NavMesh，且
G2 自动闭环通过。它不等于 Android 真机导航/性能验收，也不证明最终美术密度已经通过视觉验收。
