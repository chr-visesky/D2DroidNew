# Delivery gates

Gate 必须按依赖顺序通过。完成部分代码不等于通过 Gate；只有端到端验收成立才可进入下一主阶段。

## G0 — Repository and domain freeze

- 权威文档、ADR、合同与上游 Pin 入库；
- C++98 领域骨架可编译；
- ItemInstance 和 RiftRunState smoke test 通过；
- 无需 FLARE、libd2 和 D2 素材。

## G1 — Upstream and platform bootstrap

- 三个子模块按 Pin 初始化；
- Windows FLARE 构建运行；
- Android `arm64-v8a` FLARE 构建运行；
- 升级 Android SDK/Gradle/NDK 后仍可启动 `fantasycore`；
- CI 固定编译器与依赖版本。

## G2 — Rift loop with placeholder assets

- 营地、方尖碑、普通秘境入口；
- Seed 生成至少两个楼层；
- 怪物进度、100% 生成守卫；
- 守卫死亡、Reward Cache、返回营地；
- RiftRunState 在桌面和 Android 可恢复；
- 尚不要求 D2 素材和 libd2 掉落。

## G3 — D2 asset vertical slice

- 从本地安装读取并转换一个 Act I Tileset；
- 一个 DS1/Preset 转成 RoomTemplate；
- Fallen 动画完整跑通；
- Sorceress 基础外观与一个技能特效；
- 一个 D2 物品图标；
- Android Runtime 不读取任何旧格式。

## G4 — libd2-item ABI v3

- Android/Windows 静态链接；
- 独立 drop seed 与 game seed；
- `Drop + RolledStats` 一次返回；
- Base info、Rune/Gem、Runeword API；
- C ABI 尺寸、偏移、错误码和确定性测试；
- 相同输入在 Windows/Android 结果一致。

## G5 — D2 item lifecycle

- 杀怪 → TC/MF → 地面装备；
- 普通、魔法、稀有、暗金、套装、无形、有孔；
- 稳定 Instance UID；
- 鉴定、拾取、穿戴、仓库、商店；
- Tooltip 与生效属性一致；
- 保存/加载 round-trip；
- 动态 Item 可按 BaseCode/Type/Quality 查询。

## G6 — Socket, Runeword and Cube

- Rune/Gem 按目标类型产生属性；
- 有序孔位与 Runeword 检测；
- Spirit 类 Golden 测试；
- Cube 支持六个首批 Operation Family；
- 所有事务失败时不复制、不吞物品；
- 保存/加载保持孔位顺序和变换结果。

## G7 — Core build combat semantics

- Stat 覆盖报告无 shipped `UNSUPPORTED`；
- IAS/FCR/FHR/FBR；
- AR/Defense/Block；
- Resist/Pierce/Max Resist/Absorb/DR；
- CB/DS/Critical/OW/Poison/Leech/Knockback；
- CBF；
- Tooltip/角色面板/战斗日志一致。

## G8 — Two-class BD validation

### Sorceress

- 投射物、Nova、地面持续、冰冻、传送；
- FCR、元素伤害、减抗、+技能、Oskill/Charges；
- 至少三套可区分构筑。

### Necromancer

- 召唤、尸体消费、诅咒、尸爆；
- 召唤上限、光环、+技能和装备触发；
- 至少三套可区分构筑。

两职业通过后证明 Skill/Stat/Combat/Asset 架构可扩展。

## G9 — Complete Standard Rift

- 多 Theme、多 Floor、Elite、事件与 Guardian Pool；
- 正常即时掉落；
- 守卫奖励与 Greater Keystone；
- 从 1 级到终局均可通过普通秘境成长；
- Android 触屏不依赖鼠标操作。

## G10 — Complete Greater Rift

- 钥石、Rank 选择、计时、死亡惩罚；
- 普通怪掉落抑制；
- 集中 Reward Cache；
- Rank 解锁；
- 超时与完成状态；
- 后台恢复不重复结算。

## G11 — Seven classes and content breadth

- 七职业技能树；
- 主要 D2 底材、Unique、Set、Runeword、Charm；
- 多个 Rift Theme 和完整 Monster Family；
- 主要 Cube recipe；
- 大秘境守卫池和难度曲线。

## G12 — Android productization

- 安装包、首次启动、数据包与版本迁移；
- 横屏安全区、触控布局、手柄；
- 前后台、音频、存储、崩溃恢复；
- 中端 Android 性能与内存基线；
- Release 签名、AAB/APK 和回归矩阵。
