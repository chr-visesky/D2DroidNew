# AI development workflow

## 1. 开发模型

D2droidNew 采用 **Codex 主开发 + Unity Editor 可观测执行 + 自动 Gate** 的工程模式。

```text
Codex
  ├─ C# source
  ├─ Tests
  ├─ Importers
  ├─ Validators
  ├─ Build scripts
  └─ Git
        │
        ▼
Unity AI Gateway / MCP
        │
        ▼
Unity Editor
Scene / Prefab / Inspector / Console / PlayMode
        │
        ▼
Compile → Tests → Validation → Android Build
```

## 2. Unity MCP 职责

- 查询 Scene Hierarchy；
- 创建和调整 GameObject；
- 创建与修改 Prefab；
- 设置 Component 与序列化字段；
- 查看 Console；
- 进入 PlayMode；
- 检查运行时对象；
- 驱动 Editor 自动化。

## 3. Editor Automation

项目提供统一 Editor API：

```text
Assets/D2droidNew/Editor/
  Importers/
    D2SkillImporter.cs
    D2ItemImporter.cs
    D2MonsterImporter.cs
    D2RiftThemeImporter.cs
  Validators/
    D2StatCoverageValidator.cs
    D2ReferenceValidator.cs
    D2ContentValidator.cs
  Build/
    D2Build.cs
    D2SmokeRunner.cs
```

Codex 通过这些入口批量生成 ORK/Unity 资产，并以确定性报告作为验收依据。

## 4. 内容生成闭环

```text
D2 TXT/TBL
  → D2 Content Compiler
  → normalized catalog
  → Unity Editor Importer
  → ORK Ability/Class/Equipment/Combatant
  → ScriptableObject/Prefab
  → Validator report
```

## 4.1 D2 功能参考与映射门

任何技能、战斗、背包、装备、投射物、实体、资源动画或数据读取功能，在写项目实现前先建立
reference mapping：

```text
libd2 → 1.14d 原始数据 → D2MOO → 旧 OpenDiablo2/AbyssEngine → Phrozen Keep → Unity/ORK
```

mapping 至少记录上游 commit、文件/符号、版本差异、可复用部分、ORK/Unity owner 和 Golden/测试。
旧 OpenDiablo2 重点覆盖 Skill Tree、Inventory、Equipment、Projectile/Entity 与现代引擎数据组织；
AbyssEngine 重点覆盖 D2 资源、动画、场景/实体与数据读取。未完成这一步时不得仅凭功能名自行设计。
参考引擎不进入运行时，不能产生第二套 Gameplay Authority。


## 5. 素材生成闭环

```text
Synty package lock + authorized D2 UI/Icon/Audio inputs
  → deterministic local package merge / offline converter
  → 3D Prefab/Material/Animator/VFX/Audio
  → Unity Asset Import and visual bindings
  → RiftTheme catalog
  → visual smoke
```

## 6. 每次提交 Gate

1. C# compile；
2. Native pinned-source/toolchain/build tests（发生 Native 变更时）；
3. Managed→Native ABI layout/load probe；
4. EditMode tests；
5. ORK/D2 data validation；
6. D2 gameplay capability/stat coverage；
7. Prefab/Asset reference validation；
8. PlayMode smoke；
9. Android build/runtime smoke；
10. Git diff review。

## 7. PlayMode smoke

标准 Smoke Scene 执行：

```text
进入秘境营地
 → 开启普通秘境
 → 生成 Floor
 → Spawn Fallen
 → Sorceress 施放技能
 → Fallen 死亡
 → D2 Native Rules Kernel 生成装备（仅调用已通过 Gate 的能力）
 → 拾取
 → 穿戴
 → 属性变化
 → 保存
 → Reload
 → 装备与属性恢复
```

## 8. 版本锁定

- Unity Editor revision 写入 `ProjectSettings/ProjectVersion.txt`；
- Unity Package 写入 `Packages/manifest.json` 与 `packages-lock.json`；
- ORK package 记录版本、来源与 SHA-256；
- libd2 记录 Git commit；
- Zig 记录版本、下载地址、SHA-256 和项目本地安装范围；
- 内容编译器记录 catalog revision；
- 转换素材记录 conversion manifest。
