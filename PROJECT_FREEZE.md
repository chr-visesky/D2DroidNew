# D2droidNew Freeze v0.2

冻结日期：2026-08-31

## 产品定义

D2droidNew 是 Android 优先、Windows 开发验证的离线单机 2D ARPG。玩法核心由 D2 七职业、技能树、装备、词缀、暗金、套装、符文之语、方块与 BD 构筑组成，长期循环采用普通秘境和大秘境。

## 技术定义

- 游戏引擎：**Unity 6 LTS**。
- RPG Framework：**ORK Framework 3**。
- AI 开发入口：**Codex + Unity AI Gateway/MCP**。
- D2 物品算法：**libd2-item 定制 C ABI**。
- 渲染：Unity URP 2D、Sprite、Tilemap、Animator、Particle、Shader、2D Light。
- Android：Unity Android Build Pipeline，首发 ABI `arm64-v8a`。
- 数据生产：D2 Content Importer 将 Skills、MonStats、Item 数据编译为 Unity/ORK 可加载资产。
- 素材生产：DCC/DC6/DT1/DS1/COF/TBL/WAV 经 PC 工具链转换为 Unity Sprite、Tile、Prefab、AnimationClip、Audio 与 Catalog。

## 运行时权威

- Unity 持有 Scene、GameObject、渲染、动画、输入、物理/导航、音频与平台生命周期。
- ORK3 持有 Combatant、Class、Status、Ability、Ability Tree、Inventory、Equipment、Status Effect、Battle AI、Save 与 RPG UI。
- libd2-item 持有 D2 掉落与物品随机算法。
- D2droid Runtime 持有 Rift、D2 Combat Transaction、Socket/Runeword 生命周期、Cube 与项目专属规则。

## 开发权威

Codex 通过 Unity MCP 操作 Editor，通过 C# Editor Tool 批量生成 ORK 数据，通过 Unity Batchmode 与 Test Framework 形成编译、验证、PlayMode、Android Build 闭环。

## 玩法定义

- 秘境营地是常驻中心。
- 普通秘境承担升级、常规掉落和钥石产出。
- 大秘境承担计时挑战、层级推进和集中奖励。
- RiftRunState 记录 Seed、Mode、Rank、Theme、Floor、Progress、Timer、Deaths 与结算状态。
- Sorceress 与 Necromancer 作为首批架构闭环职业。
- 七职业作为完整内容范围。
