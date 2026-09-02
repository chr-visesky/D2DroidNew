# Delivery gates

## G0 — Freeze v0.4

- Unity + ORK3 + Codex/MCP + evidence-gated D2 Native Rules Kernel 进入 Authority；
- 产品范围、Rift、Item/BD、Asset、AI Workflow 文档一致；
- ADR-0007 记录 Runtime Stack，ADR-0008 记录 Synty POLYGON 3D 表现，ADR-0010 记录 Native Rule ownership 与证据门。

## G1 — Unity / ORK / AI bootstrap

- Unity 6 LTS 项目建立；
- ORK Framework 3 package 导入并记录版本与 SHA-256；
- 首批 Synty package 导入并记录版本、SHA-256 与合并顺序；
- Unity AI Gateway/MCP 与 Codex 连通；
- Codex 可以查询 Scene、创建 GameObject、读取 Console；
- Batchmode compile 通过；
- EditMode test baseline 通过；
- Android arm64 空壳 Build 通过；
- libd2 Native Plugin 工程目录建立。

## G1.5 — Native feasibility

### P1 — Windows host boundary

- Zig 0.16.0 固定在项目本地工具目录并校验官方 SHA-256；
- `third_party/libd2` HEAD 与 lock commit 一致；
- libd2 item upstream tests 通过；
- Windows x64 `d2item.dll` 以 ReleaseFast 构建；
- Managed host 真实加载 DLL、读取 ABI 2；
- managed/native `D2ItemDrop` 均验证 52-byte layout；
- Build/Combat/Attack 三类 POD contract 分离。

### P2 — Unity Editor boundary

- Windows PluginImporter 平台设置正确；
- Unity EditMode 真实加载 DLL 并读取 ABI；
- Native 缺失/ABI mismatch 产生可诊断错误；
- C# compile 与既有 EditMode suite 通过。

### P3 — Android boundary

- Android arm64 Native Plugin 构建；
- IL2CPP P/Invoke 绑定；
- APK/AAB 打包包含正确 `.so`；
- Android runtime probe 通过。

### P4 — Thin rules Golden

- 一个真实物品物化 Stat Atom；
- 一个 Fireball 计算；
- 一次攻击结算；
- Windows/Android 固定输入输出一致；
- 保存重放包含 ruleset/catalog/source/RNG 修订。

## G2 — Rift loop with Synty baseline

- 秘境营地与方尖碑；
- 普通秘境启动；
- Seed Room Graph；
- 至少两个 Floor；
- ORK Combatant 怪物；
- 进度条与 Guardian；
- Reward Cache；
- Reward Cache 真实调用 `libd2-item`，保存掉落身份并以稳定 GUID 进入 ORK Inventory；
- 重复开箱、场景返回和保存恢复不重复发放；
- RiftRunState 保存与恢复；
- PlayMode smoke 通过。

## G3 — POLYGON visual vertical slice

- Fantasy Kingdom 秘境营地；
- Dungeon Realms 3D RoomPrefab 主题；
- 一个怪物 Prefab + Animator；
- Modular Fantasy Hero Sorceress 基础外观与换装；
- Fireball/Lightning/Nova 中至少一个技能表现；
- 一个 D2 物品图标；
- Android visual smoke 通过。

## G4 — Item ABI v3 and Unity lifecycle bridge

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

## G7 — Native core build and combat semantics

- D2StatCoverageValidator 全覆盖；
- 对应 Native capability 达到 `GOLDEN_VERIFIED`；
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
