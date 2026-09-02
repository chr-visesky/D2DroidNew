# Rift gameplay

## 1. 秘境营地

营地是唯一常驻安全地图，最少包含：

- 秘境方尖碑：打开普通秘境或大秘境；
- 私人/共享仓库；
- 商人：买卖、赌博、维修、鉴定；
- 赫拉迪克方块入口；
- 技能与属性重置入口；
- 训练木桩与伤害统计；
- 返回当前未结束秘境的传送门。

营地不承担剧情推进，不建立复杂 NPC 对话依赖。

## 2. RiftRun 标识

一次秘境由以下稳定输入定义：

```text
run_uid
mode              Standard / Greater
run_seed
rank
hero_level_at_start
theme_sequence
ruleset_revision
content_revision
```

相同内容版本和输入应生成相同楼层序列、怪物池和守卫选择；战斗随机不要求逐帧完全回放。

## 3. 普通秘境

### 目的

- 从 1 级开始承担全部练级；
- 提供实时掉落与装备迭代；
- 产生大秘境钥石；
- 测试新 BD 与新技能。

### 规则

- 无硬计时失败；
- 每个楼层使用同一 Run Seed 派生 Floor Seed；
- 普通怪、精英、箱子均可即时掉落；
- 击杀根据 `progress_weight` 增加进度；
- 进度达到目标后停止自然刷怪，并在当前楼层有效位置生成守卫；
- 守卫掉落额外 Reward Cache 和至少一个钥石（具体概率/数量数据驱动）；
- 击杀守卫后出现回营地传送门；
- 玩家可主动退出，未击杀守卫则不获得完成奖励。

## 4. 大秘境

### 入口

- 消耗一枚钥石；
- 选择已解锁 Rank；
- 数值解锁条件数据驱动；
- 创建 Run 后立即持久化，避免 Android 进程回收造成钥石丢失。

### 规则

- 默认有倒计时，基准值由配置提供；
- 普通怪与精英默认不掉装备和金币，避免中途拾取破坏节奏；
- 仍可产生生命/法力恢复类即时资源，但由 Rift 规则而非 TC 装备掉落生成；
- 死亡后在安全点复活并施加累计时间惩罚；
- 进度达到目标后生成守卫；
- 守卫死亡后一次性生成 Reward Cache；
- 计时内完成决定 Rank 解锁；超时仍允许击杀守卫并获得较低级别完成奖励，具体倍率数据驱动；
- 首版不做在线排行榜。

## 5. 楼层生成

### ThemeDefinition

```text
id
weight
min_rank / max_rank
tileset_pack
room_template_pool
monster_family_pool
elite_modifier_pool
ambient_fx
music
floor_count_range
density_range
hazard_pool
guardian_pool
```

### FloorDefinition

```text
floor_seed
theme_id
layout_template
entry_anchor
exit_anchor
spawn_budget
progress_budget
optional_event_slots
```

D2RiftWorldBuilder 负责连接 Synty 3D RoomPrefab、烘焙/更新导航并生成可行走地图。布局由 Seed 和项目 Room Graph 决定，不导入 D2 原版五幕 Level Graph。

## 6. 怪物与进度

- 普通怪：低权重；
- Champion/Elite：高权重并拥有 Modifier；
- 特殊事件怪：按事件定义；
- Summon 默认不重复提供进度，防止无限刷取；
- 玩家召唤物不提供进度；
- 同一怪物的进度只结算一次；
- 守卫不计入进度。

## 7. 难度与层级

- `area_level` 负责 D2 TC/ilvl/qlvl 相关输入，建议限制在 1～99；
- `rank` 可无限或高于 99；超过 D2 数据等级范围后的难度通过项目规则配置 HP、伤害、密度、精英和 Modifier 倍率继续扩展，且不得覆盖证据通过的 D2 机制公式；
- 普通秘境以角色等级和选择难度计算 area level；
- 大秘境以 rank 计算 area level 与额外倍率；
- 具体曲线属于 Balance Data，不硬编码在 C++。

## 8. 恢复与存档

RiftRun 至少在以下时机保存：

- 创建 Run；
- 进入新楼层；
- 守卫生成；
- 守卫死亡；
- 应用死亡惩罚；
- Android 进入后台；
- 周期性检查点。

恢复时允许重新生成当前楼层并恢复已完成目标集合，不要求序列化每只普通怪的精确位置。必须防止重复结算守卫、Reward Cache 和钥石。

## 9. MVP 不做

- Challenge Rift 固定 BD；
- 赛季；
- 在线排行榜；
- 多人进度合并；
- Pylon 的完整 D3 复制；
- Legendary Gem 系统。

这些可以后续作为独立产品决策加入，不属于首版主路径。
