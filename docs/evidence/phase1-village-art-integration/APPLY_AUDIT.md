# Village Art Apply Audit

- 审计时间：2026-12-06（Asia/Shanghai，最终复核）
- 分支：`main`
- Apply 基线 HEAD：`5b7d4686c308ed018cef5fed60ae9d71263aecdb`
- Unity：`2022.3.62f3c1`
- URP：`14.0.12`
- Input System：`1.14.2`
- Change：`phase1-village-art-integration`
- OpenSpec 进度：`59 / 59`，所有 Apply 任务已完成
- 工作流状态：已实施；七张实际 Unity 截图已通过人工视觉验收；已按授权归档至 `openspec/changes/archive/2026-12-06-phase1-village-art-integration/`；本地提交获批，push 未授权

## 最终结论

Village 已完成统一 Low Poly 正式美术替换，并保留 80 × 80 米地图、既有功能区域、PlayerSpawn、场景 GUID 与 Build Settings。地图外缘新增四段不可见静态安全 Collider，边界内表面与 Ground Collider 外缘对齐，四角重叠闭合，不侵占道路、出生点、入口或空间锚点净空。

自动化验证、场景重开、资源引用、`.meta`、构建幂等性和七张截图真实性检查均已完成，人工 Scene View 与 Game View 验收结果为 `PASS`。玩家、NPC、动画、NavMesh、游戏时钟、EventBus、存档及其他后续系统未在本 Change 实施。

## 工程与验证证据

| 验证 | 实际结果 | 证据 |
|---|---|---|
| Unity batchmode 编译 | Exit 0；无 `error CS`；存在既有 API 弃用警告（`TextureImporter.normalmap`、`StaticEditorFlags.NavigationStatic`），不影响编译或验证 | `Logs/village-art-safety-boundary-compile.log` |
| 安全边界首次 Build | Exit 0；对象 `1664 → 1669`；根对象创建；四段子对象创建/复用 `4 / 0`；Collider 创建 4 | `Logs/village-art-safety-boundary-first-build-evidence.md`、`Logs/village-art-safety-boundary-first-build.log` |
| 安全边界第二次 Build | Exit 0；对象 `1669 → 1669`；`AlreadyCurrent=True`；子对象创建/复用 `0 / 4`；Collider 创建 0；前后快照一致 | `Logs/village-art-safety-boundary-second-build-evidence.md`、`Logs/village-art-safety-boundary-second-build.log` |
| 场景静态验证 | PASS，Errors 0 | `VILLAGE_VALIDATION_REPORT.md` |
| 全量 EditMode | 44 / 44 通过；失败 0；跳过 0 | `Logs/village-art-safety-boundary-editmode.xml` |
| 全量 PlayMode | 1 / 1 通过；失败 0；跳过 0 | `Logs/village-art-safety-boundary-playmode.xml` |
| 场景关闭重开 | Exit 0；加载 1669 个 Transform；缺失组件 0；空材质槽 0 | `Logs/village-art-safety-boundary-reopen-inspect.log`、`FORMAL_SCENE_INSPECTION.tsv` |
| 七张 Unity 截图 | 7 / 7 存在；均为 1920 × 1080；文件哈希与 TSV 一致；人工视觉验收通过 | `SCREENSHOT_CAPTURE.tsv`、`SCREENSHOTS.md` 与七张 PNG |
| OpenSpec strict validation | `4 passed / 0 failed`（归档后全量执行） | CLI 输出记录于本次 Apply 报告 |

## Build 幂等性

| Run | Objects | Boundary root | Segments created/reused | Collider created | Snapshot before | Snapshot after |
|---|---:|---|---|---|---|---|
| 第一次 | 1664 → 1669 | Created | 4 / 0 | 4 | `9649D78E1CD3DE6A02CC69DFD54F875E6EF88B9A6815021E4D781EA5A0ED0D90` | `12C920174EA64E3585E2B42D4A679761737C043060B42FAC7DA42A6541C8DDEC` |
| 第二次 | 1669 → 1669 | Reused | 0 / 4 | 0 | `12C920174EA64E3585E2B42D4A679761737C043060B42FAC7DA42A6541C8DDEC` | `12C920174EA64E3585E2B42D4A679761737C043060B42FAC7DA42A6541C8DDEC` |

第二次 Build 的 Prefab 创建/复用为 `0 / 265`，Primitive 创建/复用为 `0 / 15`，未删除已识别范围外对象，未更新材质或灯光/相机。连续两轮构建后场景文件 SHA-256 均为：

`0B8936AE88BE59832DCA381E7FD7FBE6B21DAACD4ED32EF6188AA53A196EFC61`

## 地图安全边界

```text
Village/Environment/SafetyBoundary
├── HV_Boundary_North
├── HV_Boundary_East
├── HV_Boundary_South
└── HV_Boundary_West
```

| Segment | Center | Size |
|---|---|---|
| North | `(0, 5, 41)` | `(84, 10, 2)` |
| South | `(0, 5, -41)` | `(84, 10, 2)` |
| East | `(41, 5, 0)` | `(2, 10, 84)` |
| West | `(-41, 5, 0)` | `(2, 10, 84)` |

- 根对象仅含 `Transform`；每个子对象仅含 `Transform + BoxCollider`。
- 四段 Collider 均启用、非 Trigger，高度 10 米；无 Renderer、Rigidbody、MonoBehaviour 或材质。
- 静态标志为 `ContributeGI | OccluderStatic | BatchingStatic | OccludeeStatic | ReflectionProbeStatic`，不启用 `NavigationStatic`。
- 内表面严格对齐 Ground Collider 的 80 × 80 米外缘，四角通过 2 米墙体厚度重叠闭合。
- 边界仅限制离开地图，不作为 NavMesh、地形或运行时寻路有效性的证明。

## 场景实测指标

| 指标 | 实测值 |
|---|---:|
| Transforms | 1669 |
| Renderers | 292 |
| Distinct Materials | 31 |
| Distinct Textures | 12 |
| Distinct Meshes | 54 |
| Distinct Mesh Triangles | 116419 |
| Instanced Scene Triangles | 681432 |
| Prefab instances | 265 |
| Generated primitives | 15 |
| Spatial anchors | 17 |
| Trees | 110 |
| Colliders | 203 |
| Safety boundary Colliders | 4 |

- Village GUID：`48d50c9e36743b5478872439d8aacf31`
- Build Settings：仅 `Assets/_Project/Scenes/Village.unity`，enabled = 1。
- 地图：80 × 80 米；主路实测净宽 4 米，支路实测净宽 3 米；建筑和大型障碍 2 米净距、出生点与空间锚点净空均按实际 Collider 验证通过。
- 外围：四边采用不规则混合树种、尺度、朝向和疏密形成森林缓冲；树冠可越过地面视觉边缘，树干 Collider 位于地面内。
- 空间锚点：17 个普通 Transform；入口、工作和交互锚点通过贴地、站立净空及朝向静态检查。
- Draw Call：未测量。
- FPS、GPU Frame Time：未测量。
- 上述未测量项不以估算值代替真实数据；静态 Collider 验证不等同于 NavMesh 或运行时寻路验证。

## `.meta` 与资源引用审计

- `Assets/` 资源与目录对象缺少同名 `.meta`：0。
- `.meta` 文件总数：228；无法解析 GUID：0；重复 GUID：0；孤儿 `.meta`：0。
- 场景检查 1669 行：缺失组件 0；Renderer 空材质槽 0。
- `Empty Mesh` 主要对应 Collider、Anchor 和空 Transform，不作为缺陷；实际 Renderer 的 Mesh、Material 与 Texture 引用均已检查。
- Village 场景关闭并重新打开后，第三方模型、纹理、Prefab、材质、灯光、摄像机和四段安全 Collider 引用保持有效。

## 第三方资源与授权

- 作者：`@Quaternius`
- 授权：CC0 1.0 Universal；三份原始 License 已随批准资源目录保留。
- 正式导入：57 FBX、13 PNG、3 TXT License，共 73 个源文件、`27,529,020` 字节。
- 含 Unity 生成 `.meta` 的落盘体积：157 个文件、`27,726,379` 字节；其中 `.meta` 84 个，共 197,359 字节。
- 扩展名实测：FBX 57；PNG 13；TXT 3；META 84。
- Ultimate Animated Character Pack：仅调查和角色选型，未导入；`Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack` 不存在。
- Nature 未导入 MTL；Fantasy 仅导入 BaseColor，ORM、Normal、Unreal Normal 未进入运行材质。
- 最大变更文件：`Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Bark_NormalTree_Normal.png`，`4,384,496` 字节（约 4.18 MiB）。
- 变更范围内无单文件达到或超过 100 MiB；未启用 Git LFS，也未新增 LFS 规则。

| 原始归档 | Bytes | Last Modified | SHA-256 | Git 状态 |
|---|---:|---|---|---|
| `Fantasy Props MegaKit[Standard].zip` | 150,213,360 | `2026-12-05 17:45:28 +08:00` | `8B6F7E806D222E585478F0E1BDC6B271BBC7BC6F84DD6AF8CA703A7C64F0CB1E` | ignored、untracked |
| `Medieval Village Pack.zip` | 8,759,271 | `2026-12-05 17:38:15 +08:00` | `BD52B3C6CFC21D3D14993EF05E6AB7F943905C8DD5EBE356513BC37120046D28` | ignored、untracked |
| `Stylized Nature MegaKit[Standard].zip` | 104,088,529 | `2026-12-05 17:44:34 +08:00` | `298F6732B872E4CF7B30E6E7ABF9641C7F6DC6B326DF37AC089533ED7E3D58C9` | ignored、untracked |
| `Ultimate Animated Character Pack.zip` | 76,506,651 | `2026-12-05 17:39:39 +08:00` | `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6` | ignored、untracked |

四个摘要与 Proposal 调查记录和 Apply 基线一致；原始 ZIP 未删除、移动、改名、重打包或暂存。

## 截图与人工视觉验收

- 截图目录：`docs/evidence/phase1-village-art-integration/`。
- 文件：`village-overview.png`、`market.png`、`farm.png`、`smithy.png`、`tavern.png`、`residences.png`、`woodland-and-roads.png`。
- 来源：当前 Unity 工程实际场景，通过临时验收 Camera 与 `Camera.Render` 输出；不是概念图、网络图片或生成图。
- 分辨率：全部 1920 × 1080；逐图 SHA-256 记录在 `SCREENSHOT_CAPTURE.tsv`。
- 人工已于 2026-12-06 确认暖亮 Low Poly 风格、六区辨识度、道路连通、外围植被缓冲和主要空间表现通过。
- 安全边界无 Renderer 或材质，添加后不改变已验收截图的可见内容，因此不需要重拍。

## Git 变更范围与体积

- 暂存范围审计：`424` 项工作区变更全部落在批准白名单，范围外 `0` 项；`download/` 被跟踪文件 `0`。
- `git diff --cached --shortstat`：`424 files changed, 59979 insertions(+), 13982 deletions(-)`。
- 暂存文件：`424` 个，其中新增 `414` 个、修改 `10` 个。
- 暂存文件当前内容合计：`36,097,089` 字节。
- 相对基线 HEAD 的未压缩内容净增量：`35,580,179` 字节（414 个新增文件内容 `35,071,676` 字节，10 个修改文件内容净变化 `508,503` 字节）。
- `Assets/ThirdParty/`：`157` 个文件、`27,726,379` 字节；最大文件 `4,384,496` 字节，未达到 100 MiB。
- 自研资源：`Assets/_Project/Art/` `66` 个文件、`127,520` 字节；`Assets/_Project/Editor/` `29` 个文件、`320,074` 字节；`Assets/_Project/Prefabs/` `113` 个文件、`449,205` 字节。
- `docs/evidence/phase1-village-art-integration/`：`27` 个文件、`6,278,244` 字节。
- 暂存范围未包含 `download/`、Unity 缓存、日志、用户设置、ZIP、临时文件或单文件达到 100 MiB 的资源。
- 以上为暂存文件和工作区内容的实测值，不是 Git 压缩对象体积，也不是远端仓库最终传输体积。
## OpenSpec 任务与规格兼容性

- 当前 Change 的 Proposal、Design、Specs 与 Tasks 均已完成；Apply 任务为 `59 / 59`。
- `village-greybox` 的灰盒材质、区域呈现和灯光/摄像机要求已通过 RENAME/MODIFIED 处理为正式村庄等价约束；未修改历史归档。
- `village-presentation` 已包含正式 Low Poly、Prefab 结构、URP 资源、空间锚点、实测验证、实际截图和不可见地图安全边界要求。
- 道路 4 / 3 米、建筑与大型障碍 2 米、出生点净空、场景加载、资源完整性与 URP 有效性回归检查均保留。
- 灰盒专属测试已重写为正式场景等价断言，未通过删除有效测试、放宽无关约束或硬编码结果获得通过。
- 最终 `openspec validate --all --strict`：`4 passed / 0 failed (4 items)`。
- 当前 Active changes 为空；归档任务保持 `59 / 59` complete。

## 人工验收记录

1. 2026-12-06 已在 Unity Scene View 与 Game View 完成人工视觉验收，结果为 `PASS`。
2. 接受当前场景美术完成度、地图布局、资源选型、Prefab 结构和四段 `SafetyBoundary` 空气墙设计。
3. 已核对 `Village/Environment/SafetyBoundary` 的 Collider 参数、闭合性、静态标志，以及不含 Renderer、Rigidbody、MonoBehaviour 的结构。
4. 已核对 Village GUID、Build Settings、第三方授权、原始 ZIP 哈希、`.meta`、EditMode/PlayMode 结果和两次 Build 证据。
5. 已记录本地提交批准；push 未授权。

## 已知限制与遗留事项

- 外围部分视角仍可看到经过植被弱化的方形地面边缘；人工视觉验收已接受当前效果。
- 地面表现相对单调，建筑在全局摄像机下显得较小；人工视觉验收已将两者视为非阻塞限制并冻结场景美术。
- 当前只验证静态物理几何与空间净距，不代表已烘焙或验证 NavMesh 寻路。
- Draw Call、GPU Frame Time、FPS 未在真实测量条件下采集，明确标记为未测量。
- Ultimate Animated Character Pack 未导入；玩家、NPC 角色及动画留待后续 Change。
- 玩家控制、摄像机控制、游戏时钟、EventBus、NPC、NavMesh、LLM、RAG、SQLite、存档与后续玩法系统均未实施。
