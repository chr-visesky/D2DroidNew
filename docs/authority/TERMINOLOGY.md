# Terminology

| Term | Definition |
|---|---|
| Camp | 唯一常驻安全地图，包含秘境与养成入口 |
| Standard Rift | 普通秘境；无硬计时，怪物即时掉落并产出钥石 |
| Greater Rift | 大秘境；消耗钥石、选择 Rank、计时、守卫集中结算 |
| RiftRun | 一次从创建到完成/放弃的秘境实例 |
| Run Seed | 决定楼层序列、主题、怪物池和守卫选择的根 Seed |
| Floor Seed | 由 Run Seed 和 Floor Index 派生的楼层 Seed |
| Theme | Tileset、Room、Monster、FX、音乐和守卫池的内容组合 |
| RoomTemplate | Procgen 可连接的房间模块，可来自手工设计或 DS1 Preset |
| Area Level | 传给 D2 TC/ilvl 等规则的 1～99 等级输入 |
| Rank | 大秘境挑战层级，可高于 99，额外难度由项目规则倍率扩展 |
| Progress Weight | 怪物死亡对秘境进度的贡献 |
| Guardian | 进度达标后生成的秘境守卫 |
| Reward Cache | 守卫死亡后集中创建的一组 D2 掉落 Roll |
| Keystone | 开启大秘境的消耗品 |
| ItemID | ORK 物品实例宿主与 D2ItemPayload 共同维护的稳定运行时句柄 |
| Instance UID | 跨保存/加载稳定的物品实例身份 |
| Base Code | D2 Weapons/Armor/Misc 的基础物品代码 |
| RolledStat | libd2 输出的 `{stat, layer, value}` |
| Core Build Fidelity | 构筑语义可信，但不追求二进制级逐帧一致 |
