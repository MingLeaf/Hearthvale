# Proposal

## Why

当前 Village 仍是用于验证工程基线的 80 × 80 米灰盒场景，虽然区域和道路结构已稳定，但无法为下一阶段的玩家控制、NPC 寻路、职业生产与社会交互提供具有统一视觉语言和空间辨识度的正式空间基础。`download/` 中已具备四套可静态核查的 CC0 Low Poly 资源，适合现在以有限 Change 完成受控导入、正式村庄替换与可重复验证，避免后续玩法系统建立在临时的灰盒表现之上。

本提案只完成规划与静态资源调查；第三方资源的正式导入、场景替换、Prefab 生成、测试修改和视觉验收均须人工批准后进入 Apply。

## What Changes

- 保持 Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2`、现有 Village GUID `48d50c9e36743b5478872439d8aacf31`、Build Settings 场景顺序和 `PlayerSpawn` 的基线不变。
- 按实际场景需求，从 Medieval Village Pack、Stylized Nature MegaKit 和 Fantasy Props MegaKit 中选择性导入 FBX、所需纹理与授权文件到 `Assets/ThirdParty/Quaternius/`；不导入 Ultimate Animated Character Pack，仅保留其静态调查与未来角色选型结论。
- 保留原始 `download/` 压缩包为 Git ignored、只读来源，不删除、不修改；新增 `docs/THIRD_PARTY_ASSETS.md` 记录来源、作者、CC0 1.0 授权、压缩包 SHA-256、选用文件、版本标识和使用范围。
- 在现有 80 × 80 米布局上完成温暖、明亮、自然的中世纪村庄基础美术：中央集市、农场、铁匠铺、酒馆、住宅区、林地与连接道路均具有可由斜俯视视角清楚识别的 Low Poly 特征。
- 保留主路净宽不少于 4 米、支路净宽不少于 3 米、建筑和大型障碍边界净距不少于 2 米的通行约束；优先复用现有地面、道路和区域位置，禁止装饰物阻塞核心路线。
- 在 80 × 80 米地面外缘设置仅由非 Trigger BoxCollider 组成、无 Renderer 和运行时脚本的静态安全边界，防止玩家或 NPC 离开地图；边界只在地面边缘外侧闭合，不侵占道路、出生点、入口或锚点净空。
- 为建筑和主要交互场所建立复用 Prefab，固定分离 `Visual`、`Collision`、`Anchors`；锚点仅为普通 `Transform`，不引入交互框架或运行时业务组件。
- 使用 Unity Editor API 提供范围有限的 `Tools/Hearthvale/Build Art Village` 与 `Tools/Hearthvale/Validate Village`。构建工具须幂等并以显式所有权记录保护手工修改；验证工具报告场景、Renderer、材质、纹理与三角形计数，且只报告实际测量结果。
- 将正式场景的 URP 材质、纹理、Prefab 引用完整性、区域辨识度、碰撞与锚点、人工 Game View/Scene View 截图纳入验收；不承诺或虚构 FPS、Draw Call 数据。
- 修改 `village-greybox` 中与正式美术直接冲突的 Requirements：道路净宽、灰盒材质、临时灯光/摄像机、区域呈现和资源重开检查。保留主场景、区域结构、出生点、无玩法系统与工程引用回归语义；更新灰盒专属测试，不删除有效回归约束。
- 新增有限的资源许可/导入治理、Village 正式呈现、Prefab 契约和编辑器构建验证测试。已有 `unity-project-foundation` 的引擎、依赖、URP、输入与缓存约束保持不变。
- 不升级 Unity 或渲染管线，不安装 AI Navigation，不烘焙 NavMesh，不实现玩家控制、角色动画、NPC、Utility AI、行为树、游戏时钟、昼夜循环、双模式摄像机、EventBus、LLM、RAG、SQLite、经济、委托、对话、社交、最终 UI、音效或存档系统。

兼容性与回滚：

- 第三方资源在 Apply 导入前必须再次核对压缩包 SHA-256、License 与选用清单；若发现授权或来源不一致，停止导入并回到人工审核。
- 优先使用 Unity 可直接导入的 FBX，Blend 仅作为来源保留，不将 Blender 设为必需依赖。模型尺寸、Pivot、朝向、材质通道、透明排序和三角形数量以 Apply 的 Unity 导入结果为准。
- 若导入或 URP 材质适配失败，可在不改变验收行为的前提下缩减到已正确导入的模型，或恢复 Village、Prefab、材质、测试和项目资源到批准的 Apply 前基线；不得以占位模型或伪结果掩盖失败。
- 预计选定 57 个 FBX、13 个纹理和 3 份 License，共 73 个源文件、27,529,020 字节（约 26.25 MiB）；连同 `.meta`、自研材质、Prefab、工具、测试、文档与 7 张验收截图，Git 净新增体积预计约 35–55 MB。所有单个选定文件均低于 100 MB，本 Change 不启用 Git LFS；Apply 后须根据真实 Git 增量复核。

## Capabilities

### New Capabilities

- `third-party-art-assets`: 规定第三方美术资源的来源、授权、选择性导入、目录归属、原始归档保护、引用完整性及仓库体积审查行为。
- `village-presentation`: 规定 Village 正式 Low Poly 区域呈现、建筑与交互场所的 Visual/Collision/Anchors Prefab 契约、URP 材质完整性、幂等 Editor 构建验证与视觉证据行为。

### Modified Capabilities

- `village-greybox`: 将只适用于灰盒阶段的道路宽度、材质、灯光/摄像机、区域辨识和资源重开 Requirements 更新为正式村庄等价约束，同时保留稳定场景、出生点、无玩法系统和引用完整性要求。

## Impact

- 资源与文档：选择性新增 `Assets/ThirdParty/Quaternius/` 源资源、`Assets/_Project/Art/`、`Assets/_Project/Prefabs/Village/`、`Assets/_Project/Editor/VillageArt/`、`docs/THIRD_PARTY_ASSETS.md` 与 `docs/evidence/phase1-village-art-integration/`。
- 场景：修改 `Assets/_Project/Scenes/Village.unity` 的静态美术、灯光、碰撞与相机取景，保持文件 GUID、Build Settings 和功能区域稳定。
- 测试：修改灰盒专属 EditMode/PlayMode 断言并新增资源、Prefab、材质和场景验证；不通过删除测试或放宽无关约束绕过失败。
- 工程：不修改 Unity/URP/Input System 版本或渲染管线架构；可能新增有限的 Editor 测试或验证代码，不新增运行时业务模块或 Assembly Definition。
- Git：继续忽略 `/download/`、缓存、日志和 Unity 生成目录；纳入选定第三方源资源、License、完整 `.meta`、自研资源、文档和截图。未经批准不启用 LFS、不提交或推送。
