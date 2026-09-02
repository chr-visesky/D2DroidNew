# libd2 Unity native plugin boundary

This directory is the Unity-facing native plugin project boundary required by
Freeze v0.4. The authoritative upstream source remains the pinned
`third_party/libd2` submodule. Each exposed capability must advance through the
evidence ledger in `docs/authority/NATIVE_RULES_KERNEL.md`.

Do not copy or fork upstream sources into this directory. Keep the upstream
commit in `upstream.lock.json` and add only the D2droidNew C ABI wrapper,
platform build files, and produced-plugin manifests here.

G1.5-P1 builds upstream `d2item` ABI v2 into the ignored Unity plugin artifact
path and proves a managed-host load. G1.5-P2 proves the same DLL through Unity
EditMode. Neither proves Android, materialized stats, skills, combat, Runeword
lifecycle or Cube behavior.

G1.5-P3 now proves Android arm64 cross-build, IL2CPP binding and APK packaging.
It remains `ANDROID_PACKAGED`, not `ANDROID_PROBED`, until the runtime marker is
captured from an online device.

G1.5-P4 adds the project-owned `rules-kernel`/`d2rules` ABI v1 without changing
the pinned submodule. Its accepted thin slice is intentionally narrower than
the general contracts: materialize stats from an existing d2item v2 drop,
calculate a table-driven elemental cast, and resolve a basic attack from AR and
defense already computed by the caller. Zig, .NET and Unity Goldens pass;
Android arm64 build/IL2CPP/APK packaging pass, while device runtime is pending.

This does not implement the full D2Item ABI v3, full character AR aggregation,
all combat mechanics, skill behavior, Runewords or Cube transactions.
