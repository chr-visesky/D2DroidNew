# Frozen decisions

Freeze version: **0.2**

Effective date: **2026-08-31**

| ID | 冻结项 | 决策 |
|---|---|---|
| F-001 | 项目名 | `D2droidNew` |
| F-002 | 目标平台 | Android 优先，Windows 为开发与验证平台 |
| F-003 | 产品类型 | 离线单机 2D ARPG |
| F-004 | 游戏引擎 | Unity 6 LTS |
| F-005 | RPG Framework | ORK Framework 3 |
| F-006 | AI 开发入口 | Codex + Unity AI Gateway/MCP |
| F-007 | 物品算法 | libd2-item 定制 C ABI 是 D2 掉落/词缀/品质权威 |
| F-008 | 关卡结构 | 普通秘境 + 大秘境 |
| F-009 | 常驻空间 | 单一秘境营地，提供方尖碑、仓库、商店、赌博、维修、鉴定、方块、洗点与训练 |
| F-010 | 世界表现 | Unity Scene、Prefab、Tilemap、URP 2D、Animator、Particle 与 Audio |
| F-011 | RPG 状态 | ORK Combatant、Class、Status、Ability、Ability Tree、Inventory、Equipment、Status Effect、Battle AI、Save |
| F-012 | 地图生成 | D2RiftWorldBuilder 基于 Seed、Room Graph、Unity Tilemap/Prefab 生成连续楼层 |
| F-013 | D2 DS1 | 转换为可拼接 RoomPrefab/Preset |
| F-014 | D2 DT1 | 转换为 Unity Tile/Atlas 与碰撞元数据 |
| F-015 | 怪物 | D2 视觉与数值映射到 ORK Combatant、Unity Prefab 与项目 AI Archetype |
| F-016 | 职业 | 最终七职业，首批 Sorceress + Necromancer |
| F-017 | BD 目标 | D2 核心构筑语义与移动端战斗表现 |
| F-018 | 装备内容 | low/normal/superior/magic/rare/unique/set、ethereal、socket、runeword、Charm |
| F-019 | 方块 | D2CubeService 使用 ItemSelector + Operation IR 执行配方事务 |
| F-020 | 背包 | 首版采用移动端单格库存布局，装备实例保留 D2 尺寸元数据 |
| F-021 | 角色外观 | 首版每职业预烘焙基础外观，武器/盾牌支持分层表现 |
| F-022 | Native 边界 | libd2 通过稳定 C ABI 接入 Unity Native Plugin |
| F-023 | Android ABI | `arm64-v8a` |
| F-024 | 存档 | ORK Save + D2 项目扩展数据共同保存角色、物品与 RiftRunState |
| F-025 | 秘境恢复 | RiftRunState 支持 Android 生命周期恢复 |
| F-026 | 普通秘境掉落 | 怪物实时掉落，守卫额外结算并产出大秘境钥石 |
| F-027 | 大秘境掉落 | 守卫集中结算装备与层级结果 |
| F-028 | 平衡参数 | 机制固定，层数、密度、倍率、时间与奖励由数据配置 |
| F-029 | 内容生产 | Editor Importer 批量生成 ORK/Unity 数据资产 |
| F-030 | AI 验证 | Compile + EditMode + PlayMode + Validators + Android Build 构成 Codex 开发 Gate |
| F-031 | 依赖锁定 | Unity Editor、ORK package、Unity MCP、libd2 均记录版本或 Hash |

## 变更流程

1. 新增 ADR；
2. 标注受影响 F-ID；
3. 更新 Authority 文档、Contract 与 Delivery Gate；
4. 使用独立设计提交进入 `main`。
