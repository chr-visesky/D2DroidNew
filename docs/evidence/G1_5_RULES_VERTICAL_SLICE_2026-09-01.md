# G1.5 P4 thin rules vertical-slice evidence — 2026-09-01

## Result

State: Windows host and Unity Golden `PASS`; Android `ANDROID_PACKAGED`;
device runtime and cross-target Golden `PENDING`.

The only ADB entry is `emulator-5554 offline`. It was not started or restarted,
so no Android runtime result is claimed.

## Audited capability boundary

- Item materialization reuses `properties.rollDropStats` from the pinned item
  package and starts its local RNG from the drop's `item_seed`.
- Fire Ball uses `Skills.idByName`, `castElemental` and `resolveElemental`. Its
  base damage, staged progression, synergies and Fire Mastery come from the
  pinned Skills table. The wrapper contains no Fire Ball formula constants.
- Basic attack uses `combat.resolveAttack`, but accepts AR and defense already
  computed by the host. The upstream character-AR aggregator is explicitly
  partial, so this call is not evidence for full character combat resolution.
- The pinned submodule remains unchanged. The ABI wrapper lives under
  `Native/libd2/rules-kernel`.

## Fixed vectors

### Unique item materialization

Input: The Gnasher fixture (`hax`, unique row 1, item level 60, item seed `0x42`).

Output stat/layer/value tuples:

```text
(0,   0,  8)
(135, 0, 50)
(136, 0, 20)
(18,  0, 68)
(17,  0, 68)
```

### Fire Ball

Input: Fire Ball ID 47, effective level 25, Fire Ball/Fire Bolt/Meteor hard level
20, Fire Mastery hard level 10, target fire resistance 50, seed
`high=0x29a low=0x12345678`.

Output: damage bounds `3656..4078`, rolled `3838`, applied `1919`, final seed
`high=0x0797ca94 low=0x03ba0cf2`.

### Basic attack from precomputed AR/defense

Input: AR 1200, defense 800, both level 25, weapon 20..40, enhanced damage 50%,
flat reduction 2, physical resist 25%, seed `high=0x29a low=0x12345678`.

Output: hit `1`, chance `60`, raw damage `40`, applied damage `29`, final seed
`high=0x018ded5d low=0xc437e0ce`.

## Windows and Unity verification

- project-local Zig 0.16.0 test: `1/1 PASS`;
- standalone managed host: ABI 1 and all three vectors `PASS`;
- Unity 6000.3.23f1 hidden EditMode suite: `19/19 PASS`;
- Windows plugin: `1,120,256` bytes;
- Windows SHA-256:
  `8b4067cc524ea37428df37ab5061ef32842e7cf299792f4a1cbb308b725f7383`.

Reproduction entry: `scripts/windows/native-g1_5-rules.ps1`.

## Android build and APK inspection

- source plugin: `2,279,392` bytes, ELF64/AArch64/DYN, zero DT_NEEDED;
- source SHA-256:
  `e07b8184936dd3ae740b2f8f8ab6374a3fc488f297df7e5fea5cf89808a2180e`;
- APK: `73,743,971` bytes;
- APK SHA-256:
  `4f11a494226a92aee7c8fc2e56094a6aa743c11f2a3a607f8660135792c251b7`;
- packaged `libd2rules.so`: `932,304` bytes after Unity strip;
- packaged SHA-256:
  `d4c5ad87b358c6574d9f7061f1ec3f46e659be9c6fb0b78527b21931c63d21f1`;
- APK native ABI directory: `arm64-v8a` only;
- packaged ELF has the correct SONAME and zero DT_NEEDED;
- exports retained: ABI, item materialization, elemental cast and basic attack;
- generated IL2CPP C++ contains all four P/Invoke bindings.

Reproduction entries:

- `scripts/windows/native-g1_5-rules-android.ps1`;
- `scripts/windows/verify-android-native-apk.ps1`.

## Remaining gate

`G1Bootstrap` emits a fixed Android runtime marker only after all three vectors
pass:

```text
[D2DROID_RULES_P4_PROBE] PASS abi=1 item_stats=5 fireball=3838/1919 attack=40/29 platform=Android
```

`scripts/windows/android-native-runtime-probe.ps1` requires both this marker and
the existing d2item ABI 2 marker. Until observed on an online device, the thin
capabilities remain `ANDROID_PACKAGED`, not `ANDROID_PROBED` or
`GOLDEN_VERIFIED`.
