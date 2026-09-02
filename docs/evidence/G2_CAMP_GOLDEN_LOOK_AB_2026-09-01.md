# G2 营地 Golden Look A/B 状态

Date: 2026-09-02

Status: `PASS / B_PROMOTED_TO_PRODUCTION`

## 冻结对照对象

- 场景快照：`Assets/D2droidNew/SceneGeneration/Generated/G2RogueEncampmentHubV1.unity`
- 房子：`Assets/Synty/PolygonFantasyKingdom/Prefabs/Buildings/Presets/SM_Bld_Preset_Blacksmith_01_Optimized.prefab`
- 树：`Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Tree_Big_01.prefab`
- 相机：固定透视 45 度；位置、朝向、FOV、裁剪范围和输出分辨率在 A/B 间锁定。
- 图形后端：Unity 6 D3D12，实际 GPU 为 NVIDIA GeForce RTX 5090 D v2。

## A：当前项目基线

- 当前固定视角候选图：`build/evidence/g2-rogue-camp.png`
- 当前报告：`build/unity-reports/g2-rogue-encampment-concept-hub-v1.txt`
- 当前报告明确为 `PostFxStatus=BLOCKED_PENDING_GOLDEN_PROFILE_MIGRATION`；不能据此宣称视觉通过。

### 2026-09-02 树色兼容结论（已冻结）

营地截图中随机树木呈荧光绿并非素材缺失、Gaia 随机染色或单个 Material 参数错误。同一场景、
同一相机、同一批 Renderer 的 A/B 证明：Unity 6 SRP Batcher 开启时，当前已购 Synty
`Synty/Generic_Basic` Shader Graph 出现批处理颜色数据串扰；关闭 SRP Batcher 后所有树木立即
恢复原始 Synty 配色。正确生产配置为：

- `Assets/Settings3D/PC_RPAsset.asset`：`SRP Batcher = Off`，`Dynamic Batching = On`；
- `Assets/Settings3D/Mobile_RPAsset.asset`：`SRP Batcher = Off`，`Dynamic Batching = On`；
- 配置由 `G2ProductionPipeline` 重复写入，不依赖人工 Inspector 状态；
- `G2SceneContractTests.ActiveUrpAssetsUseSyntyCompatibleBatching` 防止回退；
- `G2EvidenceCapture` 直接统计成片高饱和绿像素，出现即失败，不能再用逐 Renderer 隔离误报 PASS。

以后遇到同类错误必须先做“同场景开启/关闭 SRP Batcher”的锁定 A/B，再决定是否迁移 Shader；
禁止先替换素材、重画树或用全局调色掩盖错误。

## B：Unity 官方 Fantasy Kingdom Demo 配置

必须先实际导入 Unity 官方 `Fantasy Kingdom in Unity 6 | URP` Demo，再审计并映射其 Renderer
Asset、Lighting、Shadow、APV、Volume/PostFX、抗锯齿、雾与植被密度。正式项目仍只渲染自购
Synty 内容，不复制 Demo 商用资产。

2026-09-02 已按以下流程完成，不再处于登录或下载阻塞：

1. 打开 Unity 官方 Hub 深链接 `unityhub://editor/package-manager/download/298128`；
2. 在 Hub 选择 `G:\D2roidNew`，由 Hub 以账号会话启动 Editor；
3. Package Manager 中只执行 **Download**，禁止在生产项目点击 **Import**；
4. 下载完成后由 `scripts/windows/import-official-fantasy-kingdom-reference.ps1` 将 `.unitypackage`
   导入 `local/official-references/FantasyKingdomUnity6URP` 隔离工程；
5. 生产工程只读取审计出的渲染参数，不建立官方 Demo 商用资产依赖。

实际隔离工程：`local/official-references/FantasyKingdomUnity6URP`。导入报告
`build/unity-reports/g2-official-reference-import.txt` 为 `PASS`；官方包版本 `1.0.1`、Unity
`6000.3.23f1`，正式工程资产未被导入或引用。真实配置审计记录在
`build/unity-reports/g2-official-reference-look-audit.txt`：官方同时使用 APV、SSAO、Forward+、
阴影级联、ACES/Bloom/Volume、反射探针和自定义雾；不能只抄一组曝光值。

## APV 与 GPU 烘焙结论

营地间接光通过 Unity 官方 Adaptive Probe Volumes 实现，不新增 Runtime Lighting Manager：

1. `G2GoldenLookAPV` 从既有 Blueprint 的 6 个功能区和营地边界生成 1 个 Global、1 个 Mid Range、
   6 个 High Detail `ProbeVolume`；没有自由手摆探针体积。
2. 957 个静态 Renderer 与 Gaia Terrain 标记为 GI Contributor；唯一方向光为 Mixed。
3. `G2RogueCamp APV Baking Set` 沿用官方 Demo 的 `simplificationLevels=3`、
   `minDistanceBetweenProbes=4`、Virtual Offset 与无 Dilation 配置。
4. 批处理必须先做一次固定相机 URP warm-up render，确认 `ProbeReferenceVolume` 已由当前 SRP
   初始化，再调用 Unity 的 `AdaptiveProbeVolumes.BakeAsync`。否则同一启动周期内会假失败。
5. 实际烘焙使用 `NVIDIA GeForce RTX 5090 D v2` 的 Progressive GPU Lightmapper，生成 6 个
   APV 数据文件、共 3,959,264 bytes；`HasBakedData=True`、`PerSceneData=1`。

证据：`build/unity-reports/g2-camp-apv-bake.txt`。

## A/B 实测与推广

旧实验还有一个会造成假结论的错误：项目批处理实际活动管线是 `Mobile_RPAsset`，但旧脚本只改
`PC_RPAsset`。最终 A/B 强制验证 `GraphicsSettings.currentRenderPipeline`，A、B 都使用同一活动
Mobile URP、同一 D3D12/RTX 5090 D、同一 1600x900 固定 45 度相机和同一营地内容。

- A：当前营地 + 已烘焙 APV。
- B：A 的内容不变，加入官方 Mobile High 的 Forward+、Forced Depth Priming、Unity SSAO、
  4096 主阴影、3 Cascades、ACES/Bloom/Vignette/WhiteBalance 和 APV Probe Bias。
- 直接复制官方主光强度 `35` 会过曝；同时用主光硬拟合 P99 又会使全场过暗，两者均已拒绝。
- 最终保留 Gaia 主光强度 `1.45` 与方向，只校准 Post Exposure 到 `0.75`，使最终重生成营地的
  B 平均亮度 `0.13031` 接近官方参考 `0.13055`，P99 为 `0.43647`，高光裁切率为 `0`。
- B 已推广到正式 `Mobile_RPAsset`、`Mobile_Renderer`、
  `Assets/D2droidNew/Lighting/G2 Camp Golden Look Mobile.asset` 和生产营地场景。

中央火焰不再使用 Fantasy Kingdom 的 Legacy Particle 材质。项目已按固定 SHA-256 导入 Epic Toon
FX 随包官方 URP Upgrade，并通过受控 GeNa `CentralFireFx` Preset 使用环境用
`ToonRadialFireRed`；固定截图前确定性预演 1.5 秒，避免零时刻粒子缺失造成假失败。

报告：

- `build/unity-reports/g2-camp-golden-look-ab.txt`
- `build/unity-reports/g2-camp-golden-look-promotion.txt`
- `build/evidence/g2-camp-golden-ab-contact-sheet.png`
- `build/evidence/g2-camp-golden-promoted.png`

以后重新生成 Hub 必须按顺序执行：

`Configure -> ConfigureGoldenAPV -> CaptureGoldenAB -> PromoteGoldenLook -> Tests/Evidence/Android`

不得在重新生成场景后沿用旧 APV/Golden 截图声称通过。
`BuildAndroid` 只验证并打包已经提升的生产场景，禁止在打包阶段再次调用 `Prepare/Configure`。

## 通过条件

1. A/B 使用上面锁定的同一场景快照、房子、树、45 度相机、构图、分辨率和 D3D12 后端。
2. 报告逐项列出 A/B 的真实渲染设置差异。
3. 输出 A、B 原图和并排联系表，并记录像素/亮度/颜色统计但不以统计替代人工视觉验收。
4. 材质准入仍独立执行；A/B 不得用全局调色掩盖单个树或建筑的 Shader/透明错误。

B=PASS
Result=PASS
