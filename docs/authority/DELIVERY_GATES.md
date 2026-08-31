# Delivery gates

## G0 — Freeze v0.2

- Unity + ORK3 + Codex/MCP + libd2-item 架构进入 Authority；
- 产品范围、Rift、Item/BD、Asset、AI Workflow 文档一致；
- ADR-0007 记录 Runtime Stack 变更。

## G1 — Unity / ORK / AI bootstrap

- Unity 6 LTS 项目建立；
- ORK Framework 3 package 导入并记录版本与 SHA-256；
- Unity AI Gateway/MCP 与 Codex 连通；
- Codex 可以查询 Scene、创建 GameObject、读取 Console；
- Batchmode compile 通过；
- EditMode test baseline 通过；
- Android arm64 空壳 Build 通过；
- libd2 Native Plugin 工程目录建立。

## G2 — Rift loop with placeholder assets

- 秘境营地与方尖碑；
- 普通秘境启动；
- Seed Room Graph；
- 至少两个 Floor；
- ORK Combatant 怪物；
- 进度条与 Guardian；
- Reward Cache；
- RiftRunState 保存与恢复；
- PlayMode smoke 通过。

## G3 — D2 asset vertical slice

- 一个 D2 DT1 主题转 Unity Tile；
- 一个 DS1/Preset 转 RoomPrefab；
- Fallen Prefab + AnimationClip；
- Sorceress 基础外观；
- Fireball/Lightning/Nova 中至少一个技能表现；
- 一个 D2 物品图标；
- Android visual smoke 通过。

## G4 — libd2-item Unity bridge

- Windows Native Plugin；
- Android arm64 Native Plugin；
- C ABI contract；
- Drop + RolledStat 返回；
- Base info；
- Rune/Gem property；
- Runeword detection/property；
- Windows/Android deterministic golden tests。

## G5 — D2 item lifecycle

- ORK Inventory/Equipment instance + D2ItemPayload；
- low/normal/superior/magic/rare/unique/set；
- ethereal/socket；
- stable Instance UID；
- identify/pickup/equip/stash/vendor；
- Tooltip 与生效属性一致；
- save/load round-trip。

## G6 — Socket / Runeword / Cube

- Rune/Gem 插入；
- ordered sockets；
- Runeword；
- Spirit 类 Golden case；
- Cube 首批 Operation Family；
- 装备实例变换与保存恢复。

## G7 — Core build combat semantics

- D2StatCoverageValidator 全覆盖；
- IAS/FCR/FHR/FBR；
- AR/Defense/Block；
- Resist/Pierce/Max Resist/Absorb/DR；
- CB/DS/Critical/OW/Poison/Leech/Knockback；
- CBF；
- +Skill/Oskill/Charges/Aura/CTC；
- Tooltip、角色面板和 combat trace 一致。

## G8 — Two-class closure

### Sorceress

- Projectile；
- Nova；
- ground persistent；
- freeze；
- teleport；
- FCR/elemental/+skill build；
- 三套可区分 Build。

### Necromancer

- summon；
- curse；
- corpse consume；
- corpse explosion；
- aura/+skill/proc build；
- 三套可区分 Build。

## G9 — Standard Rift

- 多 Theme；
- 多 Floor；
- Elite/Event/Guardian pools；
- 实时掉落；
- Greater Keystone；
- 1 级到终局成长曲线；
- Android touch layout。

## G10 — Greater Rift

- Keystone；
- Rank selection；
- timer；
- death penalty；
- Guardian Reward Cache；
- Rank unlock；
- RiftRunState lifecycle recovery。

## G11 — Seven classes and content breadth

- 七职业 Ability Tree；
- 主要底材、Unique、Set、Runeword、Charm；
- 多 Rift Theme；
- 完整 Monster Family；
- 主要 Cube recipes；
- Guardian pool 与难度曲线。

## G12 — Android productization

- AAB/APK；
- 横屏 Safe Area；
- touch/gamepad；
- Android lifecycle；
- audio/storage；
- memory/performance baseline；
- save migration；
- release regression matrix。
