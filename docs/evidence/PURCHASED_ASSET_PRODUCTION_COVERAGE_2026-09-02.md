# 已购素材生产覆盖审计（2026-09-02）

## 结论

“已下载/已导入”不等于“游戏已经使用”。当前 G2 能明确证明正在由成熟组件消费的核心资产是：

- `POLYGON Fantasy Kingdom`：GeNa 生成的固定营地，当前报告记录 334 个生产实例；
- `POLYGON Dungeon Realms`：营地装饰/植被 116 个生产实例，以及 Dungeon Architect 的 16 个已准入模块素材；
- `POLYGON Modular Fantasy Hero Characters`：已映射为 ORK 的 `G2_Mage_Hero`，但最新闭环测试仍待恢复；
- `POLYGON Dungeons`：已映射 ORK Skeleton 与临时 Rock Golem Guardian，仍待最新闭环验证；
- Gaia Pro、GeNa Pro、Dungeon Architect：各自持有 Terrain/Biome、固定营地施工、随机秘境拓扑，不由项目代码平行实现；
- ORK、FEEL、DOTween Pro：已经接线，最终运行证据仍须在最新 PlayMode 闭环中补齐。

机器可读权威台账为 `Packages/purchased-assets-production-coverage.json`。每项都记录导入根、成熟能力所有者、当前状态、证据和下一道门槛。

## 当前不能冒充“已经用上”的库存

| 分类 | 当前事实 | 正确下一步 |
|---|---|---|
| Adventure | 已导入并进入目录/预设流程，但当前冻结营地报告中生产实例为 0 | 通过 GeNa 受控 Prop Cluster 生成一个代表性簇并验收，禁止手摆 |
| Fantasy Rivals | 77 个 Prefab 已导入，当前 Guardian 仍是 Dungeons 的 Rock Golem | 通过 ORK Combatant 视觉映射接入一个精英/Guardian |
| Icons / 两套 Interface / Particle FX | 已导入，但没有通过 ORK UI/FEEL 的代表性生产绑定 | 分别完成一个真实物品图标、HUD/菜单、战斗 VFX 的 PlayMode smoke |
| Synty Locomotion/Idles/Sword/Bow 与 Mage | Clip 能力已审计，尚未证明当前 G2 Animator/ORK 动作实际播放 | 先建批准的 Clip/State/Event manifest，再通过 Mecanim + ORK Schematic 接入 |
| Epic Toon FX / Universal Sound FX | 已导入且代表文件存在，但没有 G2 事件绑定 | 通过 ORK/FEEL 绑定代表性击中效果、环境/战斗声音 |
| Arid Desert / Swamp Marshland | 已导入，故意不撒入当前明亮森林营地 | 留在独立 Gaia/DA 主题池，后续各做一个生成 smoke |

## 已发现的真实缺口

1. `Super Magic FX 1.8` 的锁文件写着 `active-import`，但当前 `Assets` 下没有可确认的导入根。这个状态是错误的，必须重新导入或把锁修正为缺失，不能继续宣称已经可用。
2. `POLYGON Fantasy Village` 在 Synty 锁文件中仍是 `missingFromBaseline`。它不是完成当前 G2 的硬依赖；如果用户提供授权包，再纳入 Gaia/GeNa 流程。
3. 两个 Explosive LLC 动画包保持 `catalog-only-controller-conflict` 是有意行为：只允许提取批准的 Clip，不能把它们的平行 Controller/Runtime 整包导入并覆盖 ORK/Mecanim 所有权。
4. Unity 官方 `Fantasy Kingdom in Unity 6 | URP` 只作隔离 Golden B，不进入正式项目；当前等待 Unity Editor 账号登录后通过官方下载器获取。

## 覆盖口径

一个包只有同时满足下列条件才叫“生产已使用”：

1. 已导入且来源/version/hash 可追溯；
2. 有精确目录、Prefab/Clip/VFX/UI manifest 或生成器 Catalog；
3. 明确由 Gaia、GeNa、Dungeon Architect、ORK、Mecanim、FEEL 等成熟能力消费；
4. 项目只做配置、Importer 或窄 Adapter，不建立平行 Runtime System；
5. 至少一个代表性场景或玩法 smoke 通过；
6. 视觉类还必须通过固定 45° 截图，运行类还必须通过最新 PlayMode，最终再过 Android arm64 IL2CPP。

因此，“把买的素材都用起来”落实为**包级生产覆盖**，不是把每个 Prefab 随机塞进同一张营地图。
