# 正式场景实施前备份验证

## 结论

任务 1.3 已完成。当前正式场景及其 `.meta` 已备份到 `Assets/` 之外，内容与备份逐字节一致；备份使用非 `.unity` 扩展名，没有相邻 `.meta`，未被 Build Settings 引用，也未出现在 Unity `Library/SourceAssetDB` 的路径索引文本中。该备份可作为后续替换失败时的恢复来源。

## 实施前身份

- Git HEAD：`816cb580b03eba700c841f6eda7dcd1050334083`
- 分支：`main...origin/main`
- Git 状态快照：`docs/evidence/phase1-village-scene-replacement/BACKUP_GIT_STATUS.txt`
- Git 状态快照行数：62
- Git 状态快照 SHA-256：`D0DD234FBDC21C6712EDBA2D6C946A512FD17E56D09B08CCC2BFD7A249537D57`
- 正式场景：`Assets/_Project/Scenes/Village.unity`
- 正式场景 GUID：`48d50c9e36743b5478872439d8aacf31`

## 文件与哈希

| 项目 | 原始文件 | 备份文件 | 字节数 | SHA-256 | 结果 |
| --- | --- | --- | ---: | --- | --- |
| 场景 | `Assets/_Project/Scenes/Village.unity` | `docs/evidence/phase1-village-scene-replacement/backup/Village.before-replacement.scene.txt` | 1,045,883 | `FC196BB3F2AB4D95660857FAA1B1361CE33A7C5F712DB287B8E3901DDAA58CB5` | 哈希与字节数一致 |
| 场景元数据 | `Assets/_Project/Scenes/Village.unity.meta` | `docs/evidence/phase1-village-scene-replacement/backup/Village.unity.meta.before-replacement.txt` | 155 | `7F1896D4AB6ACEEAF446B1BAD2B1EC3071B731314079CE42D0E7AB5CB891D511` | 哈希与字节数一致 |

验证命令实际读取了原始文件与备份文件，并分别计算 SHA-256。原始场景和备份场景在 1.3 完成时相同；后续正式场景替换会使原始路径内容按设计变化。

## Unity 导入排除

- 备份目录绝对路径位于仓库 `docs/` 下，不在 `Assets/` 下：`InAssets=False`。
- 备份目录中没有 `.unity` 文件：`0`。
- 备份目录中没有 `.meta` 文件：`0`。
- 备份目录共有 2 个文件。
- `ProjectSettings/EditorBuildSettings.asset` 只包含 `Assets/_Project/Scenes/Village.unity`，GUID 为 `48d50c9e36743b5478872439d8aacf31`；没有备份路径。
- 对 `Library/SourceAssetDB` 的文本索引进行只读搜索，`Village.before-replacement`、`phase1-village-scene-replacement` 和备份目录路径均未命中。
- 因备份位于 Unity 资源根之外且没有 Unity 资源扩展名，Unity 不会把它导入为场景或参与 AssetDatabase、Build Settings、播放和构建集合。

## 实施前 Runtime 绑定摘要

| 对象 | 证据 |
| --- | --- |
| `WorldBootstrap` | `WorldRuntime` 上的脚本 GUID `78f0c10ed27241f4d84fb59dbcc8d784`；配置引用 GUID `22c0587ea65229b4895fc801f43ab3e3`；`dayNightCycle` fileID `929440841`；`runtimeDebugView` fileID `1679290018` |
| `DayNightCycle` | 脚本 GUID `b2e4b638f8f087d44b001c29809ff27a`；`directionalLight` fileID `1387949576`；`nightFillLight` fileID `925655572`；`localLights` fileID `638418298`、`611260674` |
| `RuntimeDebugUI` | 脚本 GUID `e87d5bf17622e4844b04f52a99896895`，组件 fileID `1679290018` |
| `WorldTimeConfig` | 资产 `Assets/_Project/Configs/WorldTimeConfig.asset`，GUID `22c0587ea65229b4895fc801f43ab3e3` |
| 旧局部灯来源 | `Village/Landmarks/Market/Art/HV_Market_Bonfire` 与 `Village/Landmarks/Tavern/Art/HV_Tavern_Lantern` 仍按旧美术局部灯 fileID 绑定；替换阶段将迁移到新 `Village/Lighting/NightSockets` |

## 恢复方法

1. 在 Unity Editor 外，把 `Village.before-replacement.scene.txt` 的完整内容复制回 `Assets/_Project/Scenes/Village.unity`。
2. 把 `Village.unity.meta.before-replacement.txt` 的完整内容复制回 `Assets/_Project/Scenes/Village.unity.meta`，不得改变扩展名或 GUID。
3. 在 Unity 中重新导入并打开正式场景，确认 GUID 仍为 `48d50c9e36743b5478872439d8aacf31`，Build Settings 首位未改变。
4. 撤销本 Change 后续对场景、`WorldTimeConfig`、安装器、Validator、Builder、测试和文档的窄改动；不触碰已归档 Change、作者 Demo Scene、第三方源资源或用户既有未提交成果。
5. 重新运行 Unity 编译、EditMode/PlayMode 测试与 Village Validator，确认恢复后的 Runtime 绑定和旧场景行为一致。

