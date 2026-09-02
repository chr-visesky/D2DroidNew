# G2 GeNa Map Builder smoke — 2026-09-01

## Result

PASS under Unity `6000.3.23f1` using the installed GeNa Pro `3.5.11` implementation:

- 39 controlled, one-structure GeNa lot Presets loaded;
- GeNa `FindAllAreas` found one valid Gaia terrain area;
- GeNa `AreaSpawnBuilder` built that area;
- GeNa generated 188 purchased Synty objects from 37 distinct building prefab types;
- GeNa generated 18 internal road curves.

No building coordinate or road path was supplied by project code. The batch adapter only redirects
GeNa's own coroutine callback while Unity is running in command-line mode, then restores the callback.

## Evidence

- Report: `build/unity-reports/g2-gena-map-builder-smoke.txt`
- Log: `build/unity-logs/g2-gena-map-builder-smoke.log`
- Scene: `Assets/D2droidNew/SceneGeneration/Smoke/G2GeNaMapBuilderSmoke.unity`
- Image: `build/evidence/g2-gena-map-builder-smoke.png`
- Lot manifest: `Assets/D2droidNew/SceneGeneration/GeNaPresets/v1/MapBuilderLots/g2-gena-map-builder-lot-manifest-v1.csv`

## Boundary

The smoke image is deliberately diagnostic. Blue road surfaces and remaining pink materials are
failures for the visual gate, not accepted art. The next Hub build must execute Gaia's actual biome
spawner stack, configure GeNa road material/profile and apply the project Golden Look before fixed-camera
review.
