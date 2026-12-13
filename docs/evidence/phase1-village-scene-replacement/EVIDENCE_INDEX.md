# 证据索引

## 使用规则

本索引是本 Change 的证据路径契约。后续任务只能向下列固定路径写入实际结果；在文件尚未生成前不得把计划路径写成已通过证据。最终 `VERIFICATION_REPORT.md` 和 `REQUIREMENT_TRACEABILITY.md` 必须引用实际存在且已复核的文件。

## 基线与备份

| 证据 | 固定路径 | 内容 | 状态 |
| --- | --- | --- | --- |
| Apply 基线 | `docs/evidence/phase1-village-scene-replacement/BASELINE.md` | Git、OpenSpec、Unity/URP/Input System、GUID、Build Settings、第三方资源与授权基线 | 已生成 |
| 基线 Git 快照 | `docs/evidence/phase1-village-scene-replacement/BASELINE_GIT_STATUS.txt` | 实施前 `git status --short --branch` | 已生成 |
| 备份验证 | `docs/evidence/phase1-village-scene-replacement/BACKUP_VERIFICATION.md` | 原始/备份哈希、Runtime 绑定、Unity 导入排除与恢复入口 | 已生成 |
| 备份 Git 快照 | `docs/evidence/phase1-village-scene-replacement/BACKUP_GIT_STATUS.txt` | 备份时 Git 状态 | 已生成 |
| 旧场景快照 | `docs/evidence/phase1-village-scene-replacement/backup/Village.before-replacement.scene.txt` | 旧正式场景原文 | 已生成 |
| 旧场景元数据快照 | `docs/evidence/phase1-village-scene-replacement/backup/Village.unity.meta.before-replacement.txt` | 旧正式场景 `.meta` 原文 | 已生成 |

## 第三方资源迁移与授权

| 证据 | 固定路径 | 内容 | 状态 |
| --- | --- | --- | --- |
| 迁移前清单 | `docs/evidence/phase1-village-scene-replacement/RESOURCE_MANIFEST_BEFORE.csv` | 244 个源文件、字节数、SHA-256 与 GUID | 已生成 |
| 迁移后清单 | `docs/evidence/phase1-village-scene-replacement/RESOURCE_MANIFEST_AFTER.csv` | 目标目录文件、字节数、SHA-256 与 GUID | 已生成 |
| 迁移与引用报告 | `docs/evidence/phase1-village-scene-replacement/RESOURCE_MIGRATION.md` | 旧/新路径、Demo/FBX GUID、引用、场景独立打开和独立场景结构复核 | 已生成 |
| 资源范围审计 | `docs/evidence/phase1-village-scene-replacement/RESOURCE_GIT_AUDIT.md` | tracked/untracked、忽略规则、目录配对、体积、最大文件和受限资源状态 | 已生成 |
| 本地导入复演 | `docs/evidence/phase1-village-scene-replacement/LOCAL_IMPORT_REHEARSAL.md` | 可复现导入、路径恢复、必要 GUID 与忽略规则演练 | 已生成 |
| 替换源布局清单 | `docs/evidence/phase1-village-scene-replacement/REPLACEMENT_SOURCE_LAYOUT.tsv` | 正式场景、源 Demo、FBX、材质、纹理与依赖布局 | 已生成 |

## 正式场景替换

| 证据 | 固定路径 | 内容 | 状态 |
| --- | --- | --- | --- |
| 场景替换报告 | `docs/evidence/phase1-village-scene-replacement/SCENE_REPLACEMENT.md` | 任务 3.1 写入前检查、替换结果、场景结构、自动验证、哈希与验收边界 | 已生成 |
| 场景替换日志 | `docs/evidence/phase1-village-scene-replacement/logs/village-replacement-task-3-1.log` | Unity Editor API 安装、Single 模式重载、引用检查、退出码与成功标记 | 已生成 |

## 场景布局与空间验证

| 证据 | 固定路径 | 内容 | 状态 |
| --- | --- | --- | --- |
| 功能区域映射 | `docs/evidence/phase1-village-scene-replacement/LAYOUT_MAPPING.md` | 六区与 PlayerSpawn 路径、视觉依据、语义映射、限制和坐标范围 | 已生成；任务 3 布局证据 |
| Collider/锚点测量 | `docs/evidence/phase1-village-scene-replacement/COLLISION_ANCHOR_MEASUREMENTS.tsv` | Spawn 与 17 锚点坐标、朝向、承载面和静态净空 | 已通过；Unity 安装器重新生成并保存 |
| Collision 静态验证报告 | `docs/evidence/phase1-village-scene-replacement/COLLISION_VALIDATION_REPORT.md` | 作者 Collider 隔离、项目代理、双桥、水面/河床、安全边界和锚点静态结果 | 已通过；仅代表静态碰撞、地面和净空，不代表实际移动或寻路 |
| 实施检查点 | `openspec/changes/phase1-village-scene-replacement/IMPLEMENTATION_CHECKPOINT.md` | 全部 40 项完成状态、最终测试与证据入口 | 已更新为 40/40 |
| Scene View 截图目录 | `docs/evidence/phase1-village-scene-replacement/sceneviews/` | Collider、安全边界和 17 锚点静态视图 | 最终人工截图已生成并验收 |
| Scene View 清单 | `docs/evidence/phase1-village-scene-replacement/SCENEVIEW_MANIFEST.md` | Scene View 的路径、对象、哈希、来源和限制 | 已生成最终清单 |

## 视觉与 Runtime 证据

| 证据 | 固定路径 | 内容 | 状态 |
| --- | --- | --- | --- |
| Game View 截图目录 | `docs/evidence/phase1-village-scene-replacement/screenshots/` | 全景、近地、六区、五个时间点、夜间局部灯与 UI | 最终截图已生成并人工验收 |
| 截图清单 | `docs/evidence/phase1-village-scene-replacement/SCREENSHOT_MANIFEST.md` | 分辨率、采集时间、时间状态、人工验收和来源声明 | 已生成最终清单 |
| Runtime 证据 | `docs/evidence/phase1-village-scene-replacement/RUNTIME_EVIDENCE.md` | 初始化、推进、暂停、四档倍率、Preview、固定光向、颜色、局部灯和生命周期 | 最终自动与人工验收通过 |
| 测试结果 | `docs/evidence/phase1-village-scene-replacement/TEST_RESULTS.md` | EditMode 98/26、PlayMode 7/0 与交互式 Test Runner 记录 | 已生成；用户明确免去 XML 导出 |

## 工程重开与最终审计

| 证据 | 固定路径 | 内容 | 状态 |
| --- | --- | --- | --- |
| 工程重开报告 | `docs/evidence/phase1-village-scene-replacement/PROJECT_REOPEN.md` | 重开后的 GUID、Build Settings、资源引用、Runtime 绑定、版本和 Console | 用户确认通过 |
| Git 范围审计 | `docs/evidence/phase1-village-scene-replacement/GIT_AUDIT.md` | 文件范围、staged/unstaged/untracked、LFS、Packages/ProjectSettings 与禁止提交资源 | 最终审计通过 |
| 验证汇总 | `docs/evidence/phase1-village-scene-replacement/VERIFICATION_REPORT.md` | 实际执行项、真实结果、测试总数、限制、风险和回滚入口 | 最终报告已生成 |
| Requirement/Scenario 追踪 | `docs/evidence/phase1-village-scene-replacement/REQUIREMENT_TRACEABILITY.md` | Proposal、Design、Delta Specs 到可复核证据的映射 | 已按最终证据复核 |

## 路径一致性检查

- 所有记录级产物使用本索引中的唯一固定名称，不在其他目录生成同名替代证据。
- 图像文件放在 `screenshots/` 或 `sceneviews/`，由对应清单逐项登记；清单中的每个路径必须实际存在后才能标记通过。
- 机器日志和 XML 放在 `logs/`；最终报告引用文件 SHA-256、Unity 退出码和测试汇总。
- 任何待 Apply 路径在生成前保持“待 Apply”，不得用计划、示例或旧 Change 截图冒充验收结果。

