# Technology locks

Freeze v0.2 captured on 2026-08-31.

| Component | Lock mechanism | Role |
|---|---|---|
| Unity 6 LTS | `ProjectSettings/ProjectVersion.txt` | Engine, URP, Editor, Android build |
| ORK Framework 3 | package version + source + SHA-256 manifest | RPG framework |
| Unity AI Gateway/MCP | Unity package manifest + package lock | Codex ↔ Unity Editor bridge |
| `jaenster/libd2` | Git commit `ac4d735e57fcab6a3c356f810bb256da95a93716` | D2 item/data algorithms |
| D2 content compiler | Git commit + catalog revision | normalized game data |
| D2 asset converter | Git commit + conversion manifest | runtime visual/audio assets |

## Lock files

```text
ProjectSettings/ProjectVersion.txt
Packages/manifest.json
Packages/packages-lock.json
Packages/ork-package.lock.json
Native/libd2/upstream.lock.json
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
