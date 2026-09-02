# D2droidNew 正确实现方法与防回归台账

Status: **Active authority**

Date: **2026-09-01**

这份台账记录已经由源码检查、Unity 批处理和可视证据证实的方法。后续实现或修复同类问题时，必须先查本台账及其链接的 ADR；不得重复采用已证伪路径。新结论只有同时写明“适用范围、正确所有者、禁止路径、自动验收和证据”后，才算被项目记住。

## 项目级制作原则

先证明制作流程正确，再调组件参数。默认生产链是：

`目标/规则参考 -> 设计稿或权威数据 -> 结构化 Blueprint/映射 -> 成熟组件自动施工/执行 -> 固定证据验收`

场景的具体实例是：

`同布局 Concept Art + Layout Map -> Semantic Blueprint -> Gaia/GeNa -> Synty 实体场景 -> 固定 45 度截图验收`

- AI 的职责是提取约束、生成配置、调用成熟组件、编写最小 Adapter、运行验证和依据证据调参。
- AI 不得在错误或缺失的制作链上，用逐物体手摆、随机挑素材、项目自写生成器或反复视觉微调来“补结果”。
- 能由 ORK、Gaia、GeNa、Dungeon Architect、Unity 官方包或已购插件负责的能力，必须由组件负责；项目代码不能建立平行所有者。
- 如果输出持续不好，诊断顺序固定为：参考输入是否正确 -> Blueprint/映射是否表达正确 -> 组件所有权与 Preset 是否正确 -> 参数是否正确 -> 素材/材质是否准入。未排除上游问题前，不进入末端手工修饰。
- 对固定内容，Blueprint 固定宏观结构，组件自动完成施工；对随机内容，Blueprint/规则固定约束与种子体系，组件负责每次生成实例。
- 已购组件包内若包含官方 Sample、Template、Preset 或 Wizard，必须先导入并检查这些参考实现；不能因核心源码文件已存在就跳过整包，再由 AI 猜测官方资产结构。
- “已购素材都要用”按包级生产覆盖执行：每个当前版本素材包都必须登记用途、建立目录/权重池、绑定成熟组件并通过代表性集成烟测；不得把“都用”曲解为在一个场景里随机塞入每个 Prefab。旧版本、源文件和 Unreal 归档只做保留，不重复算生产依赖。

### 成熟案例优先门

- 新增或重做一项能力前，必须先检索：已购组件官方 Sample/Template/Preset -> 组件官方文档 -> Unity 官方 Sample -> 项目指定参考源码。找到直接案例时，项目实现必须说明复用了哪个流程、哪些资产/节点和生命周期。
- “参考成熟案例”不是只抄几个参数；需要复用其生产顺序、数据所有权、组件生命周期和验收方法，再把项目素材映射进去。
- 只有成熟案例确实没有覆盖的缝隙才允许增加 Adapter；Adapter 只能做数据/标记/事件映射，不能重新拥有布局、移动、战斗、生成或渲染系统。
- 没有完成成熟案例审计时，禁止开始凭经验调参或手写替代实现。

## 固定营地：Blueprint 到 GeNa

### 正确职责边界

- Blueprint 只描述营地边界、门洞、道路拓扑、功能区多边形、主锚点、建筑朝向/退界、密度范围和固定种子。
- Blueprint 不保存逐件 Synty Prefab 的世界坐标，也不实现围墙、道路、植被或道具散布算法。
- GeNa 原生 Spline Spawner 负责围墙采样、位置、贴地、沿切线转向、资源选择和对象生成。
- GeNa 受控 Role Spawner 负责功能簇内部施工；项目 Adapter 只做语义角色映射与批处理队列驱动。
- 营地是固定布局；随机秘境仍由 Dungeon Architect 使用派生种子生成，二者不得混用所有权。

### 导演式混合布局（固定营地）

- 固定营地禁止使用 GeNa Map Builder 自由决定整体构图；它只保留为自动化上限基准，不是 production 布局来源。
- Concept/Layout Blueprint 固定中央广场、道路拓扑、围墙/门洞、功能区、大型建筑/帐篷/马车/守卫塔锚点、入口朝向、占地退界和 45 度相机遮挡预算。
- “固定大件”不等于项目代码直接实例化 Prefab：Blueprint 提供语义 Anchor，GeNa 调用单角色受控 Preset 在锚点施工并朝向中央道路或功能区入口。
- 小件只允许由 GeNa 在功能区的允许 Spline/Polygon 内生成。GeNa SpawnCall 必须先经过 Blueprint 道路/入口 Mask；生成后再用非 Trigger Collider 占地复核道路净空。
- 没有 Collider 的旗绳等视觉资产不能用整件 Renderer Bounds 冒充导航阻挡；它们仍需通过固定 45 度截图的遮挡/构图门槛。
- 功能簇密度是下限/上限门槛，不是为了凑数量的目标。道路 Mask 后若数量下降，应先扩大正确的允许区或修 Blueprint；不得把被拒绝物件塞回道路。

### 围墙已验证参数

- 两条 Blueprint 边界 Spline 的端点显式留下南门。
- `AlignToSpline=true`、`AlignChildrenToSpline=true`。
- `SnapToGround=true`、`SnapChildrenToGround=true`。
- `FlowRate=2.8m`。
- `OffsetRotation=(0,90,0)`：已准入 Fantasy Kingdom 刺墙长轴是本地 X，而 GeNa 切线方向是本地 Z。
- 受控 Preset 禁止随机全局 Y 旋转，缩放固定为 `1`。
- Unity batchmode 中必须驱动 GeNa 自己的 `SpawnEntryQueue` 到空；SpawnCall、切线和实体创建仍由 GeNa 所有。

### 禁止重复的错误方法

- 禁止用项目循环逐段计算围墙位置/旋转并直接摆 Prefab。
- 禁止用低层 `Spawner.Spawn(location)` 代替 Spline Spawner；实测其生成根节点保持零旋转，形成“横向梳子”。
- 禁止只关闭随机旋转后就宣称朝向正确；必须检查生成场景中的实际旋转与固定视角截图。
- 禁止用过密采样掩盖连续性；`1.55m` 已证实会在转角形成重叠扇面。
- 禁止为躲开重叠手移单个物体；应调整 Blueprint 区域退界、门洞或 GeNa 受控资源尺度。

### 固定营地发布生命周期

- `G2RogueEncampmentHubV1` 是可重复生成的 authoring/source 场景；`G2RogueCamp` 是从该场景复制、绑定并冻结的 production 场景。正式游戏不得直接运行 source 场景的施工逻辑。
- Production 绑定只消费 Blueprint 语义锚点并连接 ORK、Cinemachine、Unity AI Navigation、FEEL/DOTween；不得重新决定建筑、围墙、道路或 Prop 坐标。
- 固定 Hub 的 GeNa Spawner、Spline、Spline Extension、Decorator、Map Builder 只在编辑期启用。生成实体完成后，production 副本必须禁用这些 authoring 组件，但保留 Gaia Terrain、道路、生成的 Synty Renderer/Collider 与灯光结果。
- 固定 Hub 的 `NavMeshSurface` 由 Unity AI Navigation 在编辑期烘焙并序列化；运行时只加载 `NavMeshData`。不能在 `Awake` 重新收集 Synty 树的 MeshCollider，否则移动端/Player 会因 Mesh Read/Write 关闭而出现 unreadable-mesh 错误。
- 自动门槛必须证明：production 中 GeNa authoring 组件启用数为 `0`、source 中生成器仍可用、冻结前后 Renderer/Collider 数量不变、`NavMeshData != null`、门口玩家锚点可采样。

### 必过自动验收

- `PalisadeGenerationOwner=GeNaNativeSplineSpawner`。
- 围墙 SpawnCall 和生成对象数量处于准入范围；当前基线为 `62 / 51`。
- 围墙与建筑、帐篷、商铺和车辆的 Renderer Bounds 相交数必须为 `0`。
- 所有 GeNa 功能区装饰与 Blueprint 道路的非 Trigger Collider 占地相交数必须为 `0`。
- 固定 45 度游戏相机必须分别覆盖入口、中央和铁匠区；不能只看俯视总览。
- 最新可复核证据见 `docs/evidence/G2_FIXED_HUB_BLUEPRINT_GENA_2026-09-01.md`。

### 营地 Golden Look A/B

- A/B 只比较渲染配置，不允许同时更换内容：同一栋已准入 Synty 房子、同一棵已准入
  Synty 树、同一营地场景快照、同一固定 45 度游戏相机、同一构图/分辨率/GPU 后端。
- `A` 固定为当前项目 URP 基线；`B` 必须来自已经实际导入并审计的 Unity 官方
  `Fantasy Kingdom in Unity 6 | URP` Demo 配置，再映射到项目自己的 Synty 内容。
- 对照报告必须逐项记录 Renderer Asset、主光、环境光、阴影、APV、Volume/PostFX、抗锯齿、
  雾和植被密度差异，并输出 A、B 原图及并排联系表；只看一张漂亮截图不算 A/B。
- 官方 Demo 尚未导入本机时，报告必须明确写 `B=BLOCKED_REFERENCE_NOT_IMPORTED`；禁止用手调
  色温、曝光或另一个项目自制配置伪装成官方 B。
- Unity Personal 许可证激活、Unity 网页登录和 Unity Editor 的 Asset Store 登录是三个不同状态。
  官方 Demo 的正确获取流程是：同一 Unity ID 将免费包加入 `My Assets` 并接受其非标准 EULA
  -> Unity 6000.3 Editor 登录该账号 -> 使用 Unity 自带 Asset Store Download Manager 下载
  -> 导入独立 reference 项目 -> 审计后只迁移渲染设置。禁止抓取非官方镜像，也禁止把网页登录
  或许可证激活误报为包已可下载。
- A/B 结果只决定项目渲染基线，不改变 Gaia/GeNa 的场景所有权，也不能通过全局后处理掩盖
  单个素材的 Shader、透明模式或材质错误。

## 素材与材质准入

### 正确方法

- 先对单个 Prefab 做 Renderer -> Material -> Shader -> Surface/Alpha/Queue/LOD 审计，再允许进入 Gaia/GeNa Preset。
- 旧管线素材只创建项目本地 URP Material/Prefab Variant，禁止修改已购素材源文件。
- 先看中性、无雾、无 PostFX 的单体预览，再看固定相机场景；全局调色不能修复单一树种或材质。
- 技术准入不等于场景角色准入。材质/Shader 合格但在固定视角中颜色、尺度或语义不合适的资产（例如过亮营地地毯、教堂长椅进入中央火堆池）必须从对应 Role Preset 排除；不能修改原素材，也不能靠后处理掩盖。
- GeNa 角色素材池必须配置为“每个 SpawnCall 随机选择一个 Prototype 备选”。`AddGameObject` 会为每个 Prefab 建一个 Prototype；若沿用模板的全量/结构模式，会把车辆、武器和道具叠放在同一点，属于错误配置。真正的复合结构必须使用明确制作并审计过的 Cluster Preset，不能靠多 Prototype 意外堆叠形成。
- Unity 6 D3D12 批处理证据必须先丢弃一次预热帧，再采正式帧，并与同场景中性帧做颜色漂移门槛比较。
- Shader 准入不能靠名称是否含 `Universal Render Pipeline` 判断。Synty 的跨管线
  `Generic_Basic` Shader Graph 名称不含该字样但在 URP 中受支持；正确门槛是
  `Shader.isSupported`，并明确拒绝 `Standard`、`Legacy Shaders/*`、错误 Surface/Alpha/Queue。
- 已购 VFX 若随包提供官方 URP Upgrade，必须先校验固定 SHA-256 并使用厂商升级层，再做单体
  技术/视觉准入；只有厂商没有升级路径时，才创建项目本地 Material/Prefab Variant。Epic Toon FX
  1.81 的固定入口为 `ETFX URP Upgrade (2020.3.45f1).unitypackage`，中央火焰使用其
  `Environment/Fire/Cartoon/Radial/ToonRadialFireRed`，禁止退回 Fantasy Kingdom 旧 Legacy 粒子
  或把过曝色块当作通过。
- 编辑态批处理截图必须先对场景 ParticleSystem 做固定时间、restart=true 的确定性预演；零时刻截图
  没有粒子，不能据此判断火焰缺失。当前固定预演时间为 1.5 秒。
- Android 打包属于非 authoring 阶段：只能校验并打包已完成 `Configure -> APV -> A/B -> B提升 -> Tests`
  的生产场景，禁止在 `BuildAndroid` 内再次调用 `Prepare/Configure`，否则会覆盖 B 光照并使全部测试
  与截图证据陈旧。

### Dungeon Architect Runtime Navigation

- 已购 Synty 环境 Mesh 为移动端内存预算保持 `Read/Write` 关闭。
- Synty SnapGridFlow 模块的 `DungeonRuntimeNavigation` 固定使用 `Collision` 源；准入模块本身已有 Collider。
- Dungeon Architect 1.23.0 的 `meshSourceType` 默认未序列化；Unity 6 兼容补丁只增加 `[SerializeField]`，不改变导航算法或所有权。
- Dungeon Architect 1.23.0 的 Primitive Collider 采集器在 Unity 6 下还必须给
  `NavMeshBuildSource` 填入 Collider 中心变换和 `size`。只设置 `shape/component` 会收集到数千
  个源却生成 `NavVertices=0`；正确修复位于组件的源采集适配点，不是在项目 Runtime 另建
  `NavMeshSurface` 或导航 Manager。
- 兼容补丁必须保留 DA 的对象筛选、`affectsNavigation` 和 Build 生命周期，只补
  Box/Sphere/Capsule 的 Unity 6 源描述；PlayMode 需证明 `SpawnRoom` 查询有效、入口 2.5m 内
  可采样且两层 NavMesh 顶点数均大于 0。
- 禁止为了适配默认 `MeshData` 模式开启全部 Mesh Read/Write，也禁止在运行时补平行 BoxCollider。
- 验收必须同时证明 DA 导航组件、`Collision` 模式及 PlayMode 无 unreadable-mesh 错误。
- 已验证证据见 `docs/evidence/G2_DA_SGF_D3_NAVIGATION_2026-09-01.md`。

### G2 Reward Cache：libd2 身份到 ORK Inventory

- G2 不允许用 `rewardCacheCount += 1` 冒充掉落。Reward Cache 必须真实调用 pinned
  `libd2-item` ABI 2 的 `d2item_create/d2item_roll/d2item_destroy`。
- G2 只接入 ABI 2 已证明的掉落身份，不越权实现 G4/G5 的完整 RolledStat、装备生效或物品生命周期。
  Treasure Class、MF、怪物等级和派生 Seed 是持久化输入；base code、quality、affix/unique/set id、
  item level、ethereal、socket 和 item seed 是持久化输出。
- ORK 继续拥有 Inventory。项目只允许一个窄 `G2OrkRewardInventoryAdapter`：把持久化的 native
  payload 写入 ORK `ItemShortcut.Variables`，并使用 `runUid` 派生稳定 GUID。
- `ItemShortcut.Variables` 与恢复身份比较必须覆盖完整 ABI 2 payload：roll 输入、base/quality、
  normal/rare affix 组、rare name、unique/set/quality/low-quality/auto-prefix id、socket、ethereal、
  quantity、item level 和保留无符号位的 item seed。只比 base code、quality 或普通前后缀属于错误恢复。
- 正确事务顺序是：native 确定性 roll -> payload 写入 `RiftRunState` -> 原子保存 -> ORK 投影。
  如果 ORK 投影前退出，恢复时按稳定 GUID 补回；如果物品已存在则核对变量后复用，禁止再次发放。
- 自动门槛必须同时证明：同 Seed 两次 native identity 完全一致、保存恢复保留无符号 item-seed 位、
  ORK Inventory 中该 run GUID 数量恒为 `1`、重复开箱和回营恢复后仍为 `1`。
- 禁止新增 LootManager、InventorySystem 或项目自有平行库存；禁止把 G2 的 generic ORK host item
  宣称为已完成 G5 装备/仓库/商店生命周期。
- 存档写入采用同目录 `primary/.tmp/.bak` 三候选：先完整写入并 flush `.tmp`，再把旧 primary
  移为 `.bak`，最后把 `.tmp` 提升为 primary。加载时验证三个候选并选择最高 checkpoint；恢复完成前
  不删除被选候选。禁止“删除 primary 后再移动临时文件”这种崩溃窗口。

### D3 大秘境式随机地图

- 目标不是 Maze Builder 或细长走廊迷宫，而是宽阔战斗房间/战斗场之间由短而宽的过渡区连接。
- 结构 Golden Reference 固定为已导入的 Dungeon Architect 官方 `DemoBuilder_SnapGridFlow_Simple`，不是项目自拟布局算法。
- 官方样例基线包含 `40 x 20 x 40` Chunk、`1x1`、`2x1`、`2x2` Room、独立 `SpawnRoom` 和 `2x2x2 GoalRoom`；项目应复用其 Module Bounds、分类约束、Module Database 编译和 Flow 生命周期，再将美术替换为已购 Dungeon Realms。
- Flow 使用官方 `Create Grid -> Create Main Path -> Spawn Items -> Finalize -> Result` 任务；起点/终点用 `StartEndNode` 分类约束绑定 `SpawnRoom/GoalRoom`，随机拓扑仍由 SnapGridFlow 与种子所有。
- 玩家/怪物生成必须发生在 `Dungeon.Build()` 完成、Placeable Marker 和 `DungeonRuntimeNavigation` 已生成之后；遵循官方 Sample 的构建后消费时序，禁止靠 Unity `Awake/Start` 的偶然执行顺序抢跑。
- 禁止选用 `DemoBuilder_SnapGridFlow_Maze` 作为模板；禁止用一串 `1x1` 小房间或窄曲折 Corridor 冒充大秘境。
- 自动验收至少检查：多尺寸 Module 分类存在、普通战斗区最小可行走宽度、Boss 区面积、同种子确定性、异种子差异、无模块重叠、玩家/敌人均在 DA NavMesh 上。

### 禁止重复的错误方法

- 禁止用文件名模糊匹配后直接把整套 Synty 素材灌入生成器。
- 禁止用全局白平衡、色调或 PostFX 掩盖透明、错误 Shader、错误图集或错误树种。
- 禁止把编译成功、对象数量正常或首张批处理截图当成材质视觉通过。
- 禁止仅凭 Shader 名称猜测渲染管线并迁移或拒绝素材。

完整规范及故障分类见 `docs/adr/0012-asset-material-admission-gate.md`。

## 新问题如何入账

每次确认正确修复后，必须同时完成：

1. 在对应 ADR/本台账写明组件所有者和适用边界。
2. 记录已证伪方案及其可观察症状，防止以后再次尝试。
3. 增加可自动失败的门槛，而不是只保存一张“看起来正常”的图。
4. 保存原始报告、Unity 日志、生成场景和固定视角证据路径。
5. 明确这次证据证明了什么、还没有证明什么。
