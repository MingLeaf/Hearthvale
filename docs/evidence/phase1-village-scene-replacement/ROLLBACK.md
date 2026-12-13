# 回滚说明

## 目标

在不破坏已归档 Change、作者 Demo Scene、第三方源资源或用户既有未提交成果的前提下，恢复本 Change 实施前的正式 Village 与其窄运行时接线。

## 触发条件

- 正式场景加载失败或出现不可接受的缺失引用、重复 Runtime 根、主相机/EventSystem/灯光冲突。
- 新作者布局无法满足功能区域、碰撞、安全边界或 17 个锚点规格，且无法在批准范围内修正。
- 固定主光方向下的暖橙黄色白天、深蓝色午夜和最低可见度无法通过配置及最小实现修正达到规格。
- 人工 Unity 视觉验收不通过，或发现资源 GUID、Demo Scene、工程版本或 Git 范围发生未批准变化。

## 恢复正式场景

1. 停止 Play Mode，关闭正式场景，确保没有 Unity 进程继续写入场景。
2. 读取 `backup/Village.before-replacement.scene.txt` 与 `backup/Village.unity.meta.before-replacement.txt`，复核 `BACKUP_VERIFICATION.md` 中的 SHA-256。
3. 把场景原文恢复到 `Assets/_Project/Scenes/Village.unity`，把元数据原文恢复到 `Assets/_Project/Scenes/Village.unity.meta`。
4. 保持路径、扩展名与 GUID `48d50c9e36743b5478872439d8aacf31` 不变，等待 Unity 重新导入。
5. 打开 `Village.unity`，确认 Build Settings 只包含正式 Village 且位于首位，场景不存在缺失脚本或资源。

## 撤销本 Change 窄改动

- 场景与配置：撤销本 Change 对 `Assets/_Project/Scenes/Village.unity`、`Assets/_Project/Configs/WorldTimeConfig.asset` 及对应 `.meta` 的新增修改。
- Editor 工具：撤销 `WorldRuntimeVillageInstaller`、`VillageArtVillageBuilder`、`VillageArtVillageValidator` 及本 Change 新增的场景集成工具，恢复实施前可运行版本。
- 测试：撤销本 Change 新增或修改的场景适配测试，仅保留实施前有效的通用测试；不得删除或改写已归档 Change 的测试证据。
- 文档：撤销本 Change 对 `README.md`、`docs/ROADMAP.md`、`docs/TDD.md`、`docs/DECISIONS.md`、`docs/THIRD_PARTY_ASSETS.md` 与证据文件的增量；历史归档保持不变。

## 第三方资源处理

- 作者 Demo Scene、FBX、材质、纹理、Prefab 和源 `.meta` 只保留作者原样，不做反向改写。
- 若资源已通过 Unity Editor 从 `Assets/Low Poly Fantasy Village/` 迁移到规范 ThirdParty 路径，回滚时按资源审计记录决定是否迁回；不得手工拼接 YAML 或破坏 GUID。
- 受限原始资源继续遵循未跟踪和可复现本地导入策略，不因回滚启用 LFS、暂存或提交。

## 恢复后验证

1. Unity 编译无错误，Console 无缺失引用。
2. 正式场景可加载，Build Settings 与 GUID 恢复实施前状态。
3. 运行完整 EditMode/PlayMode 测试及 Village Validator，确认旧场景时代仍有效的通用行为通过。
4. 更新 `VERIFICATION_REPORT.md`，记录回滚原因、实际恢复的文件、命令、日志和遗留风险。

## Git 边界

回滚文档只描述操作，不授权自动执行破坏性 Git 命令。不得使用 `git reset --hard`、宽泛 `git checkout` 或删除用户已导入资源覆盖无关工作树改动。若需要保留可恢复状态，应先报告明确的文件范围并取得人工授权。

