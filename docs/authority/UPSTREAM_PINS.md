# Technology locks

Freeze v0.4 captured on 2026-09-01.

| Component | Lock mechanism | Role |
|---|---|---|
| Unity 6 LTS | `ProjectSettings/ProjectVersion.txt` | Engine, URP, Editor, Android build |
| ORK Framework 3 | package version + source + SHA-256 manifest | RPG framework |
| Synty POLYGON Fantasy | `Packages/synty-packages.lock.json` | licensed local 3D art baseline |
| Licensed animation packs | `Packages/animation-packages.lock.json` | Sword, Bow and Mage animation sources |
| Licensed VFX packs | `Packages/vfx-packages.lock.json` | cartoon combat and spell VFX libraries |
| Licensed audio packs | `Packages/audio-packages.lock.json` | game SFX source library |
| Dungeon Architect | `Packages/dungeon-architect-package.lock.json` | candidate procedural Rift layout component |
| FEEL + DOTween Pro | `Packages/presentation-components.lock.json` | combat feedback and presentation tween components |
| Unity AI Gateway/MCP | Unity package manifest + package lock | Codex ↔ Unity Editor bridge |
| `jaenster/libd2` | Git commit `ac4d735e57fcab6a3c356f810bb256da95a93716` | pinned candidate D2 item/data/rules source; capability-gated |
| `ThePhrozenKeep/D2MOO` | Git commit `44a0777aa1b0854912454ee5a19d9fbc3a9dd2fc` | secondary 1.10f behavior reference only; no product authority |
| `OpenDiablo2/OpenDiablo2` | Git commit `7f92c571bf04057a7fbdfb5d25a486f7d775e3c3` | archived modern-engine organization reference; no product authority |
| `AbyssEngine/AbyssEngine` | Git commit `885eea067f0d41a4fb75de2e88b3704215859a58` | D2 resource/animation/scene/entity/data-reader reference; no product authority |
| Zig | `tools/zig-toolchain.lock.json` | project-local Native build toolchain; never added to global PATH |
| D2 content compiler | Git commit + catalog revision | normalized game data |
| D2 asset converter | Git commit + conversion manifest | runtime visual/audio assets |

## Lock files

```text
ProjectSettings/ProjectVersion.txt
Packages/manifest.json
Packages/packages-lock.json
Packages/ork-package.lock.json
Packages/synty-packages.lock.json
Packages/animation-packages.lock.json
Packages/vfx-packages.lock.json
Packages/audio-packages.lock.json
Packages/dungeon-architect-package.lock.json
Packages/presentation-components.lock.json
Native/libd2/upstream.lock.json
Native/d2moo-reference.lock.json
Native/opendiablo2-reference.lock.json
Native/abyssengine-reference.lock.json
tools/zig-toolchain.lock.json
Content/catalog-revision.json
Assets/D2droidNew/Generated/conversion-manifest.json
```

## Upgrade flow

1. 创建升级 ADR；
2. 更新单一依赖版本；
3. 执行 Compile、EditMode、PlayMode、Content Validation、Native Golden、Android Build；
4. 记录新版本、Hash 与 catalog revision；
5. 建立升级标签。

## ORK package manifest

`Packages/ork-package.lock.json` 记录：

```json
{
  "name": "ORK Framework 3",
  "version": "<imported-version>",
  "source": "local-unitypackage",
  "sha256": "<package-sha256>",
  "imported_at": "<timestamp>"
}
```

实际导入后以该文件作为 ORK 版本权威。
