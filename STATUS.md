# Project status

| Gate | Status | Evidence |
|---|---|---|
| G0 v0.4 architecture refresh | **PASS** | ADR-0010; evidence-gated Native Rules Kernel; ORK host/Native formula ownership; split Build/Combat/Attack contracts |
| G1 Unity/ORK/AI bootstrap | **IN PROGRESS** | Unity 6000.3.23f1 Personal activated; URP/official packages resolved; ORK 3.24.0 + 16 Synty packages + Mage/Sword/Bow + two VFX libraries + Universal Sound FX + FEEL/DOTween imported; latest hidden batchmode EditMode 19/19 PASS; Android arm64 IL2CPP APK PASS (`73,743,971` bytes, SHA-256 `4f11a494226a92aee7c8fc2e56094a6aa743c11f2a3a607f8660135792c251b7`); Dungeon Architect catalogued for G2; live Codex ↔ Unity Pipeline/MCP Scene/GameObject/Console evidence remains pending |
| G1.5-P1 Native Windows host boundary | **PASS** | Project-local Zig 0.16.0 SHA-verified; pinned libd2 item tests PASS; ReleaseFast `d2item.dll` built; managed host loaded ABI 2; 52-byte item layout and rules POD sizes PASS; DLL SHA-256 `2d363f05c15283ab768b52dff1227707e2aa5f816b9ce5cb554857065f55c03c` |
| G1.5-P2 Unity Native probe | **PASS** | Hidden Unity batchmode under the activated Windows user completed the current 19/19 EditMode suite; Native ABI loads, upstream layout and split rule POD contracts all PASS |
| G1.5-P3 Android Native probe | **PACKAGING PASS / RUNTIME PENDING** | ELF64 AArch64 `.so` built with no DT_NEEDED; Unity IL2CPP binding generated; APK contains only arm64-v8a native ABI and exports `d2item_abi_version`; no online device, so runtime call is not claimed |
| G1.5-P4 Thin rules Golden | **WINDOWS/UNITY PASS · ANDROID PACKAGED · RUNTIME PENDING** | project-owned `d2rules` ABI v1; The Gnasher stat materialization, table-driven Fire Ball and precomputed-AR basic attack fixed vectors pass in Zig, .NET host and Unity; AArch64 ELF, IL2CPP bindings and APK exports pass; offline emulator prevents Android runtime/cross-target Golden claim |
| G2 Rift loop with Synty baseline | **PASS** | Fixed Blueprint→Gaia→GeNa POLYGON camp; 45° Cinemachine view; obelisk→two seeded Dungeon Architect SnapGridFlow floors; DA runtime navigation; ORK combat/progress/guardian; libd2 reward→ORK inventory; return and `.tmp`/`.bak` recovery; EditMode 29/29 + PlayMode 1/1 + completion audit PASS; Android ARM64 IL2CPP APK `479,845,992` bytes, SHA-256 `2f2558797d1ca06711a080f7e052ecb333386f33e9d6eedfcb06f54b60aaa28b` |
| G3 POLYGON visual vertical slice | QUEUED | Kingdom camp, Dungeon Realms room, Modular Hero Sorceress, FX, item icon |
| G4 Item ABI v3 and lifecycle bridge | QUEUED | materialized stats, buffer/error contract, Windows/Android Goldens, ORK item lifecycle |

Current development target: **install the G2 APK on a physical Android device for native-call, touch, frame-time and thermal acceptance, then enter G3 visual/gameplay polish without expanding G2's ownership boundaries**.

The existing C++98/FLARE scaffold records Freeze v0.1 history. Freeze v0.4 is the active authority for the Unity/ORK/Synty implementation line.
