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

## 5. 素材生成闭环

```text
DCC/DC6/DT1/DS1/COF/WAV
  → offline converter
  → Sprite/Tile/RoomPrefab/AnimationClip/Audio
  → Unity Asset Import
  → RiftTheme catalog
  → visual smoke
```

## 6. 每次提交 Gate

1. C# compile；
2. EditMode tests；
3. ORK/D2 data validation；
4. D2 gameplay stat coverage；
5. Prefab/Asset reference validation；
6. PlayMode smoke；
7. Android build smoke；
8. Git diff review。

## 7. PlayMode smoke

标准 Smoke Scene 执行：

```text
进入秘境营地
 → 开启普通秘境
 → 生成 Floor
 → Spawn Fallen
 → Sorceress 施放技能
 → Fallen 死亡
 → libd2-item 生成装备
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
- 内容编译器记录 catalog revision；
- 转换素材记录 conversion manifest。
