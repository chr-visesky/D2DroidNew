# Frozen decisions

Freeze version: **0.4**

Effective date: **2026-09-01**

| ID | 冻结项 | 决策 |
|---|---|---|
| F-001 | 项目名 | `D2droidNew` |
| F-002 | 目标平台 | Android 优先，Windows 为开发与验证平台 |
| F-003 | 产品类型 | 离线单机俯视角 3D ARPG |
| F-004 | 游戏引擎 | Unity 6 LTS |
| F-005 | RPG Framework | ORK Framework 3 |
| F-006 | AI 开发入口 | Codex + Unity AI Gateway/MCP |
| F-007 | D2 规则边界 | 采用证据门控的 D2 Native Rules Kernel；能力按台账逐项取得权威，不按上游包名整体宣称完成 |
| F-008 | 关卡结构 | 普通秘境 + 大秘境 |
| F-009 | 常驻空间 | 单一秘境营地，提供方尖碑、仓库、商店、赌博、维修、鉴定、方块、洗点与训练 |
| F-010 | 世界表现 | Unity Scene、Synty POLYGON Prefab/Mesh、URP 3D、Animator、VFX、Light 与 Audio |
| F-011 | RPG 宿主 | ORK 持有 Combatant/容器/生命周期/AI 编排/Save/UI，并镜像 Native 结果；不得重复实现已接管的 D2 公式 |
| F-012 | 地图生成 | D2RiftWorldBuilder 基于 Seed、Room Graph、3D RoomPrefab 与导航数据生成连续楼层 |
| F-013 | 世界美术基线 | Synty POLYGON Fantasy Kingdom + Dungeon Realms；Fantasy Village 待本地包补齐 |
| F-014 | 角色美术基线 | Synty POLYGON Modular Fantasy Hero Characters |
| F-015 | 怪物 | D2 视觉与数值映射到 ORK Combatant、Unity Prefab 与项目 AI Archetype |
| F-016 | 职业 | 最终七职业，首批 Sorceress + Necromancer |
| F-017 | BD 目标 | D2 核心构筑语义由 BuildSnapshot、CombatState、AttackContext 和证据通过的规则能力共同实现 |
| F-018 | 装备内容 | low/normal/superior/magic/rare/unique/set、ethereal、socket、runeword、Charm |
| F-019 | 方块 | D2CubeService 使用 ItemSelector + Operation IR 执行配方事务 |
| F-020 | 背包 | 首版采用移动端单格库存布局，装备实例保留 D2 尺寸元数据 |
| F-021 | 角色外观 | Modular Fantasy Hero 组成七职业，装备槽驱动 Mesh/武器/盾牌换装 |
| F-022 | Native 边界 | libd2 通过版本化稳定 C ABI 接入；调用方持有缓冲区，显式结构大小、修订、错误码和 RNG 状态 |
| F-023 | Android ABI | `arm64-v8a` |
| F-024 | 存档 | ORK Save + D2 项目扩展数据共同保存角色、物品与 RiftRunState |
| F-025 | 秘境恢复 | RiftRunState 支持 Android 生命周期恢复 |
| F-026 | 普通秘境掉落 | 怪物实时掉落，守卫额外结算并产出大秘境钥石 |
| F-027 | 大秘境掉落 | 守卫集中结算装备与层级结果 |
| F-028 | 平衡参数 | 机制固定，层数、密度、倍率、时间与奖励由数据配置 |
| F-029 | 内容生产 | Editor Importer 批量生成 ORK/Unity 数据资产 |
| F-030 | AI 验证 | Compile + EditMode + PlayMode + Validators + Android Build 构成 Codex 开发 Gate |
| F-031 | 依赖锁定 | Unity Editor、ORK package、Synty packages、Unity MCP、libd2 均记录版本或 Hash |
| F-032 | 生产组件栈 | Dungeon Architect 负责候选秘境布局生成；FEEL 负责战斗反馈；DOTween Pro 负责 UI/表现 Tween；Unity 官方包提供 Navigation、Cinemachine、Input、Addressables、Animation Rigging、Localization、Adaptive Performance、Memory Profiler 与 URP/Shader Graph |
| F-033 | Native 能力证据 | 使用 SOURCE_ONLY/CONTRACT_ONLY/HOST_TESTED/UNITY_PROBED/ANDROID_PACKAGED/ANDROID_PROBED/GOLDEN_VERIFIED/SHIPPED 状态台账 |
| F-034 | 行为参考 | D2MOO 是带版本差异记录的二级参考，不是 1.14d 行为权威 |
| F-035 | 公式单写 | 同一个 D2 规则只能有一个计算 owner；ORK/C# 不得与 Native 双写公式 |
| F-036 | 首个 Native 门 | G1.5 先证明本地工具链、Windows Host/Unity、Android 和最薄 Golden，再扩大规则范围 |
| F-037 | D2 参考链 | 功能设计顺序固定为 `libd2 → 1.14d 原始数据 → D2MOO → 旧 OpenDiablo2/AbyssEngine → Phrozen Keep → Unity/ORK 项目映射`；先复用已验证实现或行为模式，不从功能名直接自创 |

## 变更流程

1. 新增 ADR；
2. 标注受影响 F-ID；
3. 更新 Authority 文档、Contract 与 Delivery Gate；
4. 使用独立设计提交进入 `main`。
