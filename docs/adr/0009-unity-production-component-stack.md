# ADR-0009: Unity production component stack

## Status

Accepted on 2026-08-31.

ORK/Native formula ownership is amended by ADR-0010.

## Context

The Unity/ORK baseline needs mature solutions for procedural Rift layout, combat feedback, presentation animation, navigation, camera, mobile input, asynchronous asset loading, animation correction, localization and Android performance control.

## Decision

- ORK Framework 3 remains the RPG host; evidence-gated Native capabilities own accepted D2 calculations.
- Dungeon Architect is the selected candidate for procedural dungeon layout and authoring behind a project-owned D2RiftWorldBuilder Adapter.
- FEEL renders combat feedback; DOTween Pro executes UI and presentation tweens.
- Unity official packages provide AI Navigation, Cinemachine, Input System, Addressables, Animation Rigging, Localization, Adaptive Performance, Memory Profiler, URP and Shader Graph.
- Pinned libd2 item code is the candidate implementation for drop/quality/affix capabilities; product authority follows the ADR-0010 capability ledger.

The G1 package baseline is pinned in `Packages/manifest.json`:

| Capability | Package | Version |
|---|---|---|
| Runtime NavMesh | `com.unity.ai.navigation` | `2.0.9` |
| Camera | `com.unity.cinemachine` | `3.1.5` |
| Mobile input | `com.unity.inputsystem` | `1.20.0` |
| Async content | `com.unity.addressables` | `2.7.6` |
| Character IK | `com.unity.animation.rigging` | `1.3.0` |
| Localization | `com.unity.localization` | `1.5.9` |
| Thermal/performance control | `com.unity.adaptiveperformance` | `6.0.0` |
| Memory inspection | `com.unity.memoryprofiler` | `1.1.9` |
| Rendering and Shader Graph | `com.unity.render-pipelines.universal` | `17.3.0` |
| Android JNI bridge | `com.unity.modules.androidjni` | `1.0.0` |

Third-party components do not own gameplay outcomes. The project adapters own seeds, deterministic manifests, event semantics, save/resume and Android performance budgets.

## Consequences

- All package and asset versions are pinned in project-local manifests.
- Dungeon Architect adoption waits for G1 compile and enters through a G2 integration gate.
- FEEL and DOTween Pro must pass compile, IL2CPP and Android smoke checks before presentation code depends on them.
- The Android JNI built-in module is explicit because Localization and FEEL haptics reference Unity's Java bridge; the G1 arm64 build verifies that dependency.
- Addressables groups, navigation builds and Adaptive Performance quality changes require deterministic project-owned policies and tests.
