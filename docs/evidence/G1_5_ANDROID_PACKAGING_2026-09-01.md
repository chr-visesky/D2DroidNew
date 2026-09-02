# G1.5 Android packaging evidence — 2026-09-01

## Result

State: `ANDROID_PACKAGED`. Device/runtime call remains pending because ADB has no online device; the only listed emulator is offline and was not started or restarted.

## Native build

- target: `aarch64-linux-android`;
- source plugin: ELF64, AArch64, DYN, SONAME `libd2item.so`;
- source plugin bytes: 2,361,536;
- source plugin SHA-256: `31c74e65d03f7ee1ffe0bb909f69c4a6b45d4c3b853df7e22efc71dbb65ea9ca`;
- DT_NEEDED entries: 0.

Reproduction entry: `scripts/windows/native-g1_5-android.ps1`.

## Unity/IL2CPP build

- Unity: `6000.3.23f1`;
- scripting backend: IL2CPP;
- target architecture: ARM64 only;
- hidden EditMode suite after Android binding: PASS;
- generated IL2CPP C++ contains `d2item_abi_version` resolution through library `d2item`;
- Android APK build: PASS.

## APK inspection

- APK: `build/unity-artifacts/android/D2droidNew-G1.apk`;
- APK bytes: 73,743,971;
- APK SHA-256: `4f11a494226a92aee7c8fc2e56094a6aa743c11f2a3a607f8660135792c251b7`;
- native ABI directories: `arm64-v8a` only;
- packaged entry: `lib/arm64-v8a/libd2item.so`;
- packaged bytes after Unity strip: 929,512;
- packaged SHA-256: `4f995ab45e95210471ff1e49967fbf507b7b7343cb382c7e24052b2b3c6c6fbd`;
- packaged ELF: ELF64/AArch64/DYN, correct SONAME, no DT_NEEDED;
- exported probe retained: `d2item_abi_version`;
- `libil2cpp.so` present.

The current APK also contains the P4 `libd2rules.so`. Its separate capability
and Golden evidence is recorded in `G1_5_RULES_VERTICAL_SLICE_2026-09-01.md`.

The source and packaged hashes differ because Unity strips the library. Both hashes are recorded; the packaged ELF was independently revalidated after extraction.

Reproduction entry: `scripts/windows/verify-android-native-apk.ps1`.

## Runtime contract

`G1Bootstrap.Awake()` calls `D2ItemNative.TryGetAbiVersion` on Android and emits:

```text
[D2DROID_NATIVE_PROBE] PASS abi=2 platform=Android
```

This marker has not yet been observed on a running Android device, so `ANDROID_PROBED` is not granted.
