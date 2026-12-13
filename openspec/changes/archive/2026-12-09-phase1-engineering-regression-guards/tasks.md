# Tasks

## 1. Experience Library Foundation

- [x] 1.1 创建 `docs/ENGINEERING_LESSONS.md`，写明正式 Specs 优先、`Closed`/`Open` 定义、适用范围、最后验证基线及“症状、根因、修复、验证、防回归规则、Spec 映射、限制”模板；用文档目录审计确认每个条目具备必需字段。
- [x] 1.2 建立按空间规则、资产/材质、Editor 批处理、测试夹具和 World Runtime 开放问题分类的稳定 ID 索引；逐项打开索引链接，确认目标标题与 ID 存在。
- [x] 1.3 规定证据引用格式为仓库相对路径，并同时记录实际命令或菜单操作、结构化结果路径、关键计数或 SHA-256；逐条确认没有无证据的 `Closed` 结论或把“未测量”写成已通过。

## 2. Closed Village Spatial Lessons

- [x] 2.1 记录 Village Art 初始 EditMode `28/33`、5 个失败项及最终 EditMode `44/44`、PlayMode `1/1` 的修复轨迹；对照 `Logs/village-art-current-editmode.xml`、`Logs/village-art-safety-boundary-editmode.xml` 和 `Logs/village-art-safety-boundary-playmode.xml` 核验计数与最终基线。
- [x] 2.2 记录道路净距必须分别依据实际 Collider 和视觉 Bounds 检查，禁止以 Visual Bounds 代替通行空间验收；对照 `VillageLayoutTests` 与场景证据确认主路、支路及大型障碍检查存在且无放宽。
- [x] 2.3 记录 PlayerSpawn、灯光、摄像机取景等失败项的根因、修复与限制，并明确 FPS、Draw Call、NavMesh 与运行时碰撞未测量或未验证；对照最终 PlayMode 证据和验收记录确认表述不越界。
- [x] 2.4 记录四段 SafetyBoundary 的位置、尺寸、高度覆盖、闭合性、owner、幂等行为和测试映射；对照场景层级、`VillageArtToolingTests` 与最终 EditMode 结果确认四段墙均有可定位验证。

## 3. Closed Asset, Material, and Editor Lessons

- [x] 3.1 记录第三方模型的尺度、Bounds、Pivot、朝向、落地和材质槽检查方法及关键实测事实，包括 Medieval 正面朝负 Z、`Stable` Pivot/Bounds 偏移约 `1.307 m`、`House_4` 高约 `1.073 m` 被排除、Fantasy `Barrel` 原始高度约 `0.204 m` 采用受控实例缩放；对照 Model Check 证据确认数值与使用方式一致。
- [x] 3.2 记录 Fantasy 材质仅映射已确认 BaseColor，ORM/Unreal 法线不得直接接入 URP Lit，树叶草花使用经验证的 Alpha Clipping 与 Render Face；对照 Material Check、材质资产和场景截图确认没有语义错接或粉色/缺失纹理。
- [x] 3.3 记录 Editor 构建首次 `1664 → 1669`、第二次 `1669 → 1669`、构建前后 SHA `12C920174EA64E3585E2B42D4A679761737C043060B42FAC7DA42A6541C8DDEC`，以及未知所有权冲突必须中止；对照 `BUILD_EVIDENCE.md` 和 `VillageArtToolingTests` 确认幂等与冲突路径均有证据。
- [x] 3.4 记录 `-nographics` 下 Null GfxDevice、探针或视频解码提示属于环境诊断，业务结论以编译结果、结构化 XML 和进程退出码为准；用最终 EditMode/PlayMode XML 与对应日志复核分类规则，不采用全局 `error` 关键词忽略。

## 4. Open World Runtime Lessons

- [x] 4.1 将 `Assert.Throws<ArgumentOutOfRangeException>` 编译问题、NUnit `SelectListIterator`/数组物化比较问题、`StringAssert.Contains` 参数或类型问题标记为 `Open / phase1-world-runtime`，记录症状、候选根因、当前修复和证据路径；对照 `Logs/world-runtime-tests-compile.log` 及相关 XML 确认未写成 `Closed` 或本 Change 验收结论。
- [x] 4.2 将初始化断言不稳定、第二个 active scene 导致 `active scene count=2`、未保存 additive Scene 操作限制和清理恢复边界标记为 `Open / phase1-world-runtime`；对照 lifecycle XML 记录当前观察，并声明本 Change 不修改或替代该活动 Change。
- [x] 4.3 将 TypedEventBus 发布期间新增订阅的语义、午夜连续性及重入异常类型标记为 `Open / phase1-world-runtime`，只记录已验证事实与待确认语义；对照对应测试 XML 确认每条都有状态、所属 Change 和下一步验证条件。
- [x] 4.4 记录 `owner=<none>` 诊断缺口及其他尚无定位信息的失败情形，说明为何不能计为完整诊断；检查所有开放条目均包含证据路径、已知限制、升级为 `Closed` 的条件，并明确不构成当前 Change 的自动化验收证据。

## 5. Specification and Test Traceability

- [x] 5.1 建立 Requirement → 自动化测试或人工证据 → 已知限制 的追踪矩阵，覆盖 `engineering-verification` 全部 Requirement 与 Scenario，以及 `village-presentation` 新增的模型和 URP 材质 Requirement；逐行确认映射证据存在且语义对应。
- [x] 5.2 审计 `VillageLayoutTests`、`VillagePrefabContractTests`、`VillageArtImportContractTests`、`VillageArtToolingTests` 和 Village PlayMode 测试，逐项列出覆盖的道路、Collider、Prefab、锚点、资源、幂等、场景加载及夹具恢复检查，并确认测试实际断言而非占位通过。
- [x] 5.3 对追踪矩阵中确认为空的自动化护栏，先记录缺口与是否值得自动化；仅当存在可由 EditMode 稳定验证的真实契约时新增最小测试，并运行目标测试确认失败路径可诊断、通过结果可复现。
- [x] 5.4 审计正式 Specs、经验库和测试之间不存在互相矛盾的要求：Visual Bounds 不得代替道路净距，ORM/Unreal 法线不得直连 URP Lit，Alpha Clipping 与 Collider/Anchor 约束保持一致；用文本检索与人工逐项复核记录结果。

## 6. Integration Verification

- [x] 6.1 复核经验库引用的全部证据路径、测试名称、计数和 SHA-256，确认关键截图、授权文件、场景及 XML 证据均存在且与最终实施基线一致；把任何失效引用保持为未完成并报告。
- [x] 6.2 使用记录的 Unity 批处理命令运行适用 EditMode 与 PlayMode 测试并保存新的 XML；确认编译无错误、所有测试通过，且测试前后 active scene 与场景集合恢复符合新增 Requirement。
- [x] 6.3 运行 `openspec validate "phase1-engineering-regression-guards" --strict` 与 `openspec validate --all --strict`，确认当前 Change 与全部正式 Specs 均通过；如有与本 Change 无关的活动 Change 失败，单独报告而不得修改其文件。
- [x] 6.4 记录 Apply 前已有 Git 脏文件清单并对照最终 diff，确认本 Change 未修改 `Village.unity`、Prefab、材质、第三方资源、`download/`、历史归档或其他 `phase1-world-runtime` 文件，仅包含批准范围内的经验文档、Delta Specs 和必要测试。

## Workflow follow-up

- 等待人工审核本 Proposal；未获明确 Apply 授权前不得执行上述任务。
- Apply 完成后由人工复核证据与规格映射，再单独决定是否 Archive 或提交。
