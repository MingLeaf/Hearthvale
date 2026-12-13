# 正式场景替换（任务 3.1）

## 结论

执行日期：`2026-12-09`

任务 `3.1` 已通过 Unity Editor API 完成。正式场景 `Assets/_Project/Scenes/Village.unity` 保留了原路径、GUID、Build Settings 首位与单场景策略，并建立了唯一的作者完整场景实例 `Village/AuthorLayout/Visual/FullScene`。

本次结论来自 Unity 自动加载、保存后 Single 模式重载和序列化引用检查，不代表后续功能区域、PlayerSpawn、17 个锚点、碰撞代理、安全边界、World Runtime 适配或人工视觉验收已经完成。

## 执行入口

- Editor 菜单：`Hearthvale/Village Replacement/3.1 Install Approved Full Scene`
- Batch Mode 入口：`Hearthvale.Editor.VillageReplacement.VillageReplacementSceneInstaller.InstallFromCommandLine`
- 实现文件：`Assets/_Project/Editor/VillageReplacement/VillageReplacementSceneInstaller.cs`
- 实现文件 GUID：`0ab8dd1c603365d4a823a94f02d7e737`
- 实现文件 SHA-256：`E5F49F231B28EBC524DDDCBE45264E78B4C96F0494C9E7803ECE0B466A4091D3`

## 写入前检查

安装器在任何场景保存前校验：

- 正式场景路径与 GUID 分别为 `Assets/_Project/Scenes/Village.unity` 和 `48d50c9e36743b5478872439d8aacf31`。
- 源 FBX 路径为 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.fbx`，GUID 为 `8e590819e6512cd4687400d3587d8f0e`。
- 源 Demo Scene 路径为 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.unity`，GUID 为 `a6c782db10356fe4a93dd4985d7c143a`。
- 正式场景只有唯一 `Village` 根，并保留唯一的 `Camera`、`Lighting`、`WorldRuntime`、`DebugCanvas` 与 `EventSystem` 直接子节点。
- 已存在批准 `FullScene` 实例不超过一个；若已存在，只执行重载校验，不重复实例化。
- Build Settings 只包含正式 Village，且正式场景位于首位。

## 实际迁移结果

安装器在 `Village/AuthorLayout/Visual/FullScene` 中通过 Unity Prefab API 只实例化一次批准 FBX，并移除替换前明确归属旧地图美术的直接子节点 `Environment` 与 `Landmarks`。替换前直接子节点为：

```text
Camera|DebugCanvas|Environment|EventSystem|Landmarks|Lighting|Markers|WorldRuntime
```

替换后保留项目自有 `Camera`、`DebugCanvas`、`EventSystem`、`Lighting`、`Markers` 与 `WorldRuntime`，新增正式作者布局包装。当前正式场景结构为：

```text
Village
  AuthorLayout
    Visual
      FullScene
  Camera
  DebugCanvas
  EventSystem
  Lighting
  Markers
  WorldRuntime
```

`FullScene` 内部节点、比例、布局与作者资源保持原样；本任务不向第三方 Demo Scene 写入内容，也不复制 Demo 相机或灯光。

## 自动验证摘要

| 检查项 | 实际结果 |
| --- | --- |
| 正式场景路径 | `Assets/_Project/Scenes/Village.unity` |
| 正式场景 GUID | `48d50c9e36743b5478872439d8aacf31` |
| 加载场景数 | `1` |
| 正式场景根节点数 | `1` |
| 批准 `FullScene` 实例数 | `1` |
| 作者内容 Transform 数 | `1,174` |
| 作者内容 Renderer 数 | `1,173` |
| 作者内容 Collider 数 | `1,173` |
| 场景依赖数 | `30` |
| FBX 依赖 | 存在，GUID `8e590819e6512cd4687400d3587d8f0e` |
| Demo Scene 依赖 | 不存在，GUID `a6c782db10356fe4a93dd4985d7c143a` 未序列化进正式场景 |
| Build Settings 场景数 | `1` |
| Build Settings 首位 | `Assets/_Project/Scenes/Village.unity` |

保存后安装器以 `OpenSceneMode.Single` 重新打开正式场景，并检查：

- 唯一正式根与唯一 `Village/AuthorLayout/Visual/FullScene`。
- 正式场景已持久化批准 FBX 依赖，且没有持久化 Demo Scene 依赖。
- 场景序列化文本包含批准 FBX GUID，不包含 Demo Scene GUID。
- 没有缺失脚本、悬空序列化引用、空 Mesh、空 Material 或空 MeshCollider 引用。

本任务没有验证 Game View 视觉效果、功能区可辨识性、PlayerSpawn、17 个锚点、简化玩法碰撞、安全边界或 CharacterController/NavMesh；这些属于后续任务。

作者 FBX 实例当前包含 `1,173` 个 Collider。它们尚未被替换为项目拥有的静态碰撞代理，任务 `4.1` 才开始处理；本报告不得把该计数解释为玩法碰撞已经验收。

## 文件与证据哈希

| 文件 | 大小（bytes） | SHA-256 |
| --- | ---: | --- |
| `Assets/_Project/Scenes/Village.unity` | `132,534` | `7FC083CAB6364B4FF7BFBD0BE8DF5DE30391C377D506B1C793F9EBAB8ACF316B` |
| `Assets/_Project/Scenes/Village.unity.meta` | `155` | `7F1896D4AB6ACEEAF446B1BAD2B1EC3071B731314079CE42D0E7AB5CB891D511` |
| `docs/evidence/phase1-village-scene-replacement/backup/Village.before-replacement.scene.txt` | `1,045,883` | `FC196BB3F2AB4D95660857FAA1B1361CE33A7C5F712DB287B8E3901DDAA58CB5` |
| `docs/evidence/phase1-village-scene-replacement/logs/village-replacement-task-3-1.log` | `80,369` | `5E4C08AB05814E6E1D2A0B5A0C9E639CCA7B450B1242D21E1AA97B496046DE07` |

证据日志与源日志 `Logs/village-replacement-task-3-1.log` 内容哈希一致。日志包含 `VILLAGE_REPLACEMENT_INSTALL_OK` 和 `Exiting batchmode successfully now!`，Unity 退出码为 `0`，未出现 `error CS` 或 `VILLAGE_REPLACEMENT_INSTALL_FAILED`。

## 验收边界

- 本任务通过自动 Unity 场景加载与引用完整性验证。
- 人工 Unity 视觉检查尚未执行，不能把自动验证视为用户已批准新场景呈现。
- 旧场景原文仍保留在备份中，可恢复路径见 `ROLLBACK.md`。
- 本轮停在任务 `3.1`；未进入 `3.2` 或任何后续区域、运行时、昼夜、碰撞与锚点实现。
