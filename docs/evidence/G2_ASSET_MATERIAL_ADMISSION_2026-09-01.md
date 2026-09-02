# G2 Asset and Material Admission Evidence — 2026-09-01

## Outcome

The Hub environment and controlled GeNa palette now use a fail-closed asset admission route. Broad
folder/name selection is no longer a production input. Purchased source packages remain immutable;
legacy assets are represented by project-local URP Prefab variants.

This closes the previously repeated magenta, grey/blue glass-like and uniform olive tree failures at
the import/generation boundary. It does not approve the final Hub composition or final PostFX look.

## Audited inventory

- Synty tree candidates scanned: `110`
- Tree candidates passing technical checks or alpha-clip review: `81`
- Exact admitted Gaia tree candidates: `13`
- Complete admitted Hub environment manifest: `17` assets (`13` trees, `2` bushes, `2` rocks)
- Controlled GeNa role presets: `15`
- Unique controlled GeNa prototypes: `159`
- Controlled GeNa technical failures: `0`

Tree-family findings:

| Source | Candidates | Technical failures | Admitted for Hub | Decision |
|---|---:|---:|---:|---|
| Adventure source | 23 | 23 | 0 direct | Built-in `Standard`; never use directly in URP |
| Adventure local URP variants | 23 | 0 | 11 | selected by isolated preview |
| Dungeon Realms | 6 | 0 | 2 | big trees 01/02 admitted |
| Fantasy Kingdom | 25 | 0 | 0 trees | reviewed trees rejected for uniform olive palette |
| Fantasy Rivals | 2 | 0 | 0 | unsuitable scale/role |
| Nature Biomes | 20 | 0 | 0 | swamp/yellow palette does not fit bright Hub |
| Other Synty | 5 | 0 | 0 | not admitted for this role |
| Polygon Generic | 6 | 6 | 0 | unsupported Shader path |

The exact allow/reject list is the source of truth:
`Assets/D2droidNew/AssetAdmission/g2-hub-environment-admission-v1.csv`.

## Correct material workflow

1. Resolve exact Prefab → Renderer → Material → Shader → textures and GUID.
2. Keep vendor files unchanged.
3. When a vendor material is Built-in/legacy, create a project-local URP material and Prefab variant
   while retaining the purchased mesh, UV and atlas.
4. Render every candidate alone under neutral lighting with fog and PostFX disabled.
5. Reject technical failures before any generator can reference the asset.
6. Make a separate visual decision for colour, silhouette, scale and role.
7. Bind Gaia/GeNa only to the exact admitted manifest; no directory-wide or fuzzy-name production
   selection is allowed.
8. Regenerate the fixed Hub and run the deterministic scene-colour gate.
9. Require an Android representative capture before final palette acceptance.

The old central fire FX was also removed from the role preset because it used an obsolete particle
path. The admitted role now uses
`Assets/Synty/PolygonFantasyKingdom/Prefabs/FX/FX_CandleFlame_Single.prefab`.

## Grey/blue first-frame diagnosis and prevention

The blue-grey, glass-like large-scene capture was not reproduced in isolated tree previews. Unity's
batch log reported `d3d12: upload buffer was too small for requested resource`, and the immediately
following render of the same scene was correct. The evidence pipeline therefore treats this as a
D3D12 first-frame resource-upload warm-up fault, not as proof that the vendor tree material is bad.

The fixed camera now renders and discards one warm-up frame before reading the second frame. It also
compares the production evidence image with a same-camera neutral capture on an 8-pixel grid and
fails if mean RGB drift exceeds `0.035`.

Latest fixed-scene result:

- `PostFxMeanRgbDrift=0.0000`
- threshold: `0.0350`
- purchased Synty objects generated: `888`
- direct purchased Prefab placement: `false`
- result: `PASS`

PostFX remains disabled and explicitly marked
`BLOCKED_PENDING_GOLDEN_PROFILE_MIGRATION`. No final-look approval is claimed until the official
Golden Look profile is migrated and passes the same gate.

## Evidence paths

- `build/unity-reports/g2-tree-material-audit.txt`
- `build/unity-reports/g2-tree-material-audit.csv`
- `build/unity-reports/g2-concept-material-audit.txt`
- `build/unity-reports/g2-concept-material-audit.csv`
- `build/evidence/g2-asset-palette/tree-previews/`
- `build/evidence/g2-asset-palette/concept-previews/`
- `build/evidence/g2-rogue-encampment-concept-hub-v1.png`
- `build/evidence/g2-rogue-encampment-concept-hub-v1-no-postfx.png`
- `build/unity-reports/g2-rogue-encampment-concept-hub-v1.txt`

The governing decision is `docs/adr/0012-asset-material-admission-gate.md`.
