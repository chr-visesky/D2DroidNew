# ADR-0012: Asset and material admission gate

Status: **Accepted**

本 ADR 的准入方法与禁止路径已汇总到
`docs/authority/IMPLEMENTATION_CORRECTNESS_LEDGER.md`，作为后续资产导入和生成器配置的必查项。

Date: **2026-09-01**

## Problem

An asset being present in the project, or its Shader compiling, does not prove that it is visually
correct in the active Unity 6 URP scene. The first Hub pass mixed broad name-based selection with
unreviewed materials. Global post-processing then obscured the distinction between a broken Shader
and a wrong art palette. This produced magenta assets first and dull grey/olive trees afterwards.

## Decision

Every asset consumed by Gaia, GeNa, Dungeon Architect, ORK or an Addressables group passes the same
Editor-only admission route. This is a build/import rule, not a Runtime system.

1. **Inventory** - resolve the exact Prefab, Renderer, Material, Shader, texture and asset GUID.
2. **Immutable source** - never edit a purchased package in place.
3. **Pipeline migration** - when a source Material is Built-in/legacy, create a project-local URP
   Material and Prefab variant that keeps the vendor mesh, UVs and atlas.
4. **Neutral preview** - render every candidate alone with the fixed audit camera, neutral ambient
   light, no fog and no post-processing.
5. **Technical gate** - reject missing Renderers/Materials, unsupported Shader, Built-in/legacy Shader
   under URP, accidental transparency, wrong render queue and unintended alpha clipping.
6. **Visual gate** - review colour, silhouette, scale and style in the isolated preview. Record an
   explicit admitted palette; a technically valid but visually wrong asset remains rejected.
7. **Generator binding** - Gaia/GeNa/DA/ORK presets may reference only admitted source assets or
   admitted project-local variants. The Editor importer fails closed for technical violations.
8. **Golden-scene gate** - regenerate the fixed-camera Hub image and compare it with the approved
   concept/Golden Look. A global Volume may establish the scene look, but may not repair one asset.
9. **Platform gate** - the final palette still requires an Android representative build and capture.

### Deterministic capture rule

Unity 6 with D3D12 may return a partially uploaded first batch-mode frame for a large Synty scene.
The observed failure was a grey/blue, glass-like frame accompanied by:
`d3d12: upload buffer was too small for requested resource`. The same scene's immediately following
render was correct. Therefore a single first batch render is not valid visual evidence.

Every fixed-camera evidence capture must:

1. render once and discard the warm-up frame;
2. render again into the evidence texture;
3. capture a same-scene neutral reference with identical camera and lighting;
4. compute mean RGB drift on an 8-pixel sample grid;
5. fail when mean RGB drift is greater than `0.035`.

Diagnosis order is fixed: isolated neutral Prefab preview, then two consecutive neutral scene renders,
then Volume/PostFX comparison. This prevents a D3D12 upload warm-up fault from being misdiagnosed as
a source Material problem, while still preventing post-processing from hiding real palette errors.

The current Hub capture deliberately keeps PostFX disabled. PostFX is not considered repaired or
approved until the official Golden Look camera/profile has been migrated and passes the drift gate.

## Error classification

| Symptom | Correct owner | Correct repair |
|---|---|---|
| Magenta | Material/Shader compatibility | project-local URP migration |
| Glass/see-through | Surface, alpha, queue or wrong variant | restore intended opaque/cutout semantics |
| Whole scene grey/yellow/blue | Lighting/Volume/tonemapping | fix scene profile, then repeat neutral previews |
| One family has the wrong colour | Palette selection or atlas mapping | reject that family; select/migrate a better purchased family |
| Correct alone, wrong at distance | LOD/billboard/terrain tree settings | fix Gaia/LOD configuration and recapture |
| Only the first batch frame is grey/blue | D3D12 resource-upload warm-up | discard one warm-up render, then capture and compare |

## Prohibited shortcuts

- No broad filename match goes directly into a production Spawner.
- No random use of the complete Synty catalog.
- No editing vendor Materials or Prefabs in place.
- No global tint, white balance or tonemapping adjustment to hide a per-asset defect.
- No `PASS` claim from compilation or a generated object count alone.
- No visual `PASS` from the first batch-mode render or from only one screenshot.

## Evidence

- Tree audit: `build/unity-reports/g2-tree-material-audit.csv`
- Active GeNa palette audit: `build/unity-reports/g2-concept-material-audit.csv`
- Isolated previews: `build/evidence/g2-asset-palette/`
- Fixed-camera scene capture: `build/evidence/g2-rogue-encampment-concept-hub-v1.png`
- Same-scene neutral capture: `build/evidence/g2-rogue-encampment-concept-hub-v1-no-postfx.png`
- Fixed-camera report and colour-drift result:
  `build/unity-reports/g2-rogue-encampment-concept-hub-v1.txt`
- Exact admission manifest:
  `Assets/D2droidNew/AssetAdmission/g2-hub-environment-admission-v1.csv`

The previously selected Fantasy Kingdom trees are technically compatible but visually rejected for
the bright Hub because their olive palette does not meet the target. Adventure tree source Prefabs
use a Built-in `Standard` atlas Material and therefore cannot be used directly; the admission tool
creates local URP variants for review instead.
