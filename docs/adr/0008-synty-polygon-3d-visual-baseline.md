# ADR-0008: Synty POLYGON Fantasy 3D visual baseline

Status: **Accepted**

Date: **2026-08-31**

Supersedes: the 2D presentation clauses of Freeze v0.2, ADR-0007, F-003, F-010, F-012, F-013, F-014 and F-021.

## Context

The project owner selected Synty Studios `POLYGON Fantasy` as the production art line and supplied licensed local Unity packages. These are stylized 3D assets and are not compatible with the frozen URP 2D/Sprite/Tilemap presentation as a primary runtime.

## Decision

- The game remains an Android-first offline ARPG with D2 build and item semantics.
- Presentation changes to a top-down/isometric Unity URP 3D game.
- Fantasy Kingdom supplies the camp, overworld, town and castle baseline.
- Dungeon Realms supplies caves, dungeons, undead, demon and endgame spaces.
- Modular Fantasy Hero Characters supplies the seven-class modular character/equipment baseline.
- The locally supplied Dungeons pack may supplement props and provides the newest shared `PolygonGeneric` payload among the installed packages.
- Fantasy Village remains a planned baseline package but is not considered installed until its local package and hash are present.
- Licensed asset payloads stay local and Git-ignored. Versions, hashes and deterministic merge order are recorded in `Packages/synty-packages.lock.json`.

## Consequences

- Rift generation composes 3D RoomPrefab modules and NavMesh/navigation data rather than Tilemaps.
- D2 data, combat, item and build semantics remain unchanged.
- D2 source visuals are optional reference/icon/audio inputs, not the main world or character presentation.
- Visual acceptance requires an Android representative scene with URP lighting, shadows, post-processing and VFX, not asset-store demo scenes.
