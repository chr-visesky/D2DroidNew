# D2 Native Rules Kernel authority

## 1. Capability evidence states

| State | Meaning |
|---|---|
| `SOURCE_ONLY` | Relevant upstream code/data exists; no D2droidNew host proof. |
| `CONTRACT_ONLY` | Project ABI/data contract exists; implementation is not accepted. |
| `HOST_TESTED` | Pinned source builds and a project-managed host loads/calls it. |
| `UNITY_PROBED` | Unity Editor/IL2CPP-compatible managed bridge loads and calls it. |
| `ANDROID_PACKAGED` | Android arm64 ELF, IL2CPP binding and APK inclusion pass; no runtime claim. |
| `ANDROID_PROBED` | Android arm64 build and device/runtime call pass. |
| `GOLDEN_VERIFIED` | Deterministic Golden Cases match the defined reference on all required targets. |
| `SHIPPED` | Capability is enabled in the shipped Catalog and covered by regression gates. |

States are not automatically cumulative across subsystems. An item ABI result cannot prove combat, skill behavior or Android compatibility.

## 2. Current ledger

Snapshot date: 2026-09-01.

| Capability | State | Current evidence | Missing before ship |
|---|---|---|---|
| `item.drop.identity.v2` | `ANDROID_PACKAGED` | Windows host/Unity probes pass; AArch64 ELF and IL2CPP binding verified; APK contains stripped `libd2item.so` with ABI export | online device runtime probe and cross-target Golden |
| `item.materialized_stats.slice.v1` | `ANDROID_PACKAGED` | The Gnasher fixed vector passes Zig/.NET/Unity; `libd2rules.so` and its IL2CPP call are present in the arm64 APK | online-device same-vector proof; Rare/Spirit/full v3 remain separate |
| `item.materialized_stats.v3` | `CONTRACT_ONLY` | `contracts/D2ITEM_ABI_V3.md` | implementation, buffer tests, real item Goldens |
| `build.stat_atoms.v1` | `CONTRACT_ONLY` | C# POD contracts and `contracts/D2RULES_ABI_V1.md` | Native aggregation and layered-stat Goldens |
| `skill.elemental_cast.fireball.v1` | `ANDROID_PACKAGED` | table-driven Fire Ball fixed vector passes Zig/.NET/Unity; Android ELF/APK/IL2CPP exports verified | online-device same-vector proof and independent reference acceptance |
| `skill.calc` | `SOURCE_ONLY` | partial libd2 calculation VM | deferred opcodes, C ABI, Fireball Golden |
| `combat.basic_attack.precomputed.v1` | `ANDROID_PACKAGED` | precomputed-AR/defense fixed vector passes Zig/.NET/Unity; Android ELF/APK/IL2CPP exports verified | online-device same-vector proof; broader combat mechanics remain out of scope |
| `combat.resolve` | `SOURCE_ONLY` | partial libd2 combat implementation | missing mechanics, C ABI, attack Goldens |
| `skill.behavior` | `SOURCE_ONLY` | libd2/D2MOO references | behavior IR, per-skill evidence, Unity execution |
| `socket.runeword` | `SOURCE_ONLY` | libd2 item helpers | v3 API, lifecycle and Spirit Golden |
| `cube.transaction` | `CONTRACT_ONLY` | D2CubeService/Operation IR design | implementation and rollback Goldens |

## 3. Source interpretation

- `third_party/libd2` is pinned source, not an automatically trusted runtime.
- The current upstream item C ABI is v2 and does not return materialized stat atoms.
- The current upstream core stores a flat stat array rather than the complete layered stat chain required by this project.
- The current game package has partial calculations and behavior but no accepted D2droidNew product C ABI.
- D2MOO mappings require a pinned commit, source function, 1.10f→1.14d delta note and Golden status.
- Old OpenDiablo2 and AbyssEngine mappings require a pinned commit and source path/symbol. They provide
  implementation organization and corroborating behavior, not numeric or runtime authority.
- Feature discovery follows `libd2 → 1.14d original data → D2MOO → old OpenDiablo2/AbyssEngine →
  Phrozen Keep → Unity/ORK mapping`; project code must record why an existing implementation was reused,
  adapted or rejected before introducing a new behavior.

## 4. Ownership rule

For any rule identifier, exactly one calculation owner is allowed:

```text
Native accepted capability → Native calculates; ORK/D2droid mirrors and commits
Capability below gate      → not shippable; fixture may exist only in tests
Project-only Rift rule     → D2droid Runtime calculates
Presentation/physics       → Unity executes without altering rule outcome
```

## 5. G1.5 progression

- P1: project-local toolchain, pinned source, upstream item test, Windows DLL, managed host ABI probe.
- P2: Unity EditMode plugin probe and PluginImporter verification. **PASS (17/17 complete EditMode suite).**
- P3: Android arm64 library, IL2CPP binding and device/runtime probe. Packaging is complete; runtime is pending an online device.
- P4: one item stat, one Fireball calculation and one attack Golden across Windows/Android. **Windows Zig/.NET/Unity PASS; Android packaging PASS; device runtime pending.**

Only P4 can promote the corresponding thin vertical-slice capabilities to `GOLDEN_VERIFIED`.
