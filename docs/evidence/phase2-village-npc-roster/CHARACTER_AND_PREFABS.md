# phase2-village-npc-roster — 角色与静态居民清单

- Change: `phase2-village-npc-roster`
- 日期: 2026-12-25 (Asia/Shanghai)
- 说明: 记录四名静态居民的最终模型选型、定义资产、锚点实测坐标与 Prefab 结构。坐标为导航 Validator 与安装器实测输出，非规划估算。

## 1. 五名 NPC 总表

| # | 中文名 | 职业 | NpcId | 模型 FBX | 初始锚点 AnchorId | 锚点世界坐标 (x,y,z) / yaw | 运行时角色 |
|---|---|---|---|---|---|---|---|
| 1 | 米拉 | 农夫 | `npc.farmer.mira` | `Worker_Female.fbx`（既有） | `anchor.farm.field_work` | (-45.000, 0.000, -29.000) / 90.0 | 唯一 `NpcRuntimeAgent`（Needs/Utility/日程/移动全部真实） |
| 2 | 布兰 | 铁匠 | `npc.blacksmith.bran` | `Viking_Male.fbx` | `anchor.smithy.anvil_work` | (6.875, 0.029, -9.724) / 170.037 | 轻量静态居民 `NpcStaticResident` |
| 3 | 塞拉 | 商人 | `npc.merchant.sela` | `OldClassy_Female.fbx` | `anchor.market.stall_02` | (14.044, 0.000, 39.325) / 172.488 | 轻量静态居民 `NpcStaticResident` |
| 4 | 欧文 | 酒馆老板 | `npc.tavernkeeper.owen` | `Chef_Male.fbx` | `anchor.tavern.keeper_post`（本 Change 新增） | (2.000, 0.091, 2.000) / 180.0 | 轻量静态居民 `NpcStaticResident` |
| 5 | 托马斯 | 樵夫 | `npc.woodcutter.tomas` | `Casual2_Male.fbx` | `anchor.woodland.edge_work` | (-25.000, 0.000, -1.000) / 90.0 | 轻量静态居民 `NpcStaticResident` |

## 2. 模型选型与许可（Quaternius Ultimate Animated Character Pack，CC0 1.0）

| NPC | FBX | 字节 | SHA-256 | 选型理由 | 替代 |
|---|---|---|---|---|---|
| 布兰 | `Viking_Male.fbx` | 2,365,580 | `022D068D0308F485E372398C73C9D8A90A76B1603B3DD36DC09B29572C005DB5` | 粗犷体态/长发胡须感，深色厚重装束最贴近铁匠，与 Worker_Male/Female 轮廓差异大 | `Soldier_Male`、`OldClassy_Male` |
| 塞拉 | `OldClassy_Female.fbx` | 2,382,988 | `F996C724869C8A74AE48314D9DC8E610CFBD8F8191696D7F177E9AAC6442794D` | 帽装+衬衫/裤装，整洁商人气质，与米拉及三名男性 NPC 形成轮廓/配色差异 | `OldClassy_Male`、`Suit_Female` |
| 欧文 | `Chef_Male.fbx` | 2,340,092 | `50B2FC0DD7337E91F574639A4EB74047F77F351E649D010A53E88F66CE35C919` | 厨师/经营者装束辨识度高，颜色与轮廓均区别于其他角色 | `Chef_Female`、`Casual2_Male` |
| 托马斯 | `Casual2_Male.fbx` | 2,280,652 | `64EE3DFF2EB56DE489F09437CF95E255398846537B2ECC35141B8A4EC79E9962` | 朴素日常衬衫/裤装，适合户外劳动，与 Worker_Male/Female 均不同模，配色可调土褐/苔绿 | `Worker_Male`、`Casual3_Male` |

- 每个 FBX 独立 `ModelImporter`：`animationType=Generic`、`avatarSetup=CreateFromThisModel`、`materialImportMode=None`、`importAnimation=true`、`importCameras=false`、`importLights=false`；不跨骨架 retarget；每角色 Avatar `isValid=true`（Generic）。
- Idle：从各自 `|Idle` 片段生成项目自有循环副本 `Blacksmith_Idle.anim`/`Merchant_Idle.anim`/`TavernKeeper_Idle.anim`/`Woodcutter_Idle.anim`，配最小 `*Idle.controller`（仅 Idle 循环、无移动 Blend Tree、不依赖 Speed 参数）。
- 材质：关闭 FBX 自动材质，按 FBX 槽名映射到项目自有 URP Lit 材质 `Assets/_Project/Materials/Npc/<Role>_*.mat`（布兰 6 槽、塞拉 8 槽、欧文 6 槽、托马斯 6 槽）；不使用第三方纹理。曾出现欧文（Chef_Male）面部串色/红脸，改用槽名精确映射后修复并逐张确认。
- 视觉适配：`Visual` 子节点按原始 renderer bounds 均匀缩放至约 1.8 m 目标身高并加脚底 Y 偏移（与米拉同一算法）；朝向经目视确认与锚点朝向一致，无躺倒/悬空。

## 3. Prefab 与定义资产结构

- Prefab：`Assets/_Project/Prefabs/Npcs/Npc_<Occupation>_<Name>.prefab`，根节点挂 `NpcStaticResident`（持 `NpcDefinitionAsset` 与初始疲劳/社交初值），子节点 `Visual`（模型 + 材质 + `Animator` 循环 Idle）。根节点**不含** `CharacterController`/`NpcMotor`/`NpcAnimationDriver`/`NpcNavigationRuntime`/`NpcRuntimeAgent`/`NpcRoutineDriver`，也不含 Collider。
- 定义资产：`Assets/_Project/Configs/Npcs/Npc_<Occupation>_<Name>.asset`，字段：`npcId`、`displayName`、`occupation`、`initialAnchorId`、`placeholderModelPrefab`、`initialFatigue`、`initialSocial`。四名静态居民 `initialFatigue=10.00`、`initialSocial=60.00`。
- 场景实例：`Village/Npcs/<ObjectName>`（`BlacksmithBran`/`MerchantSela`/`TavernKeeperOwen`/`WoodcutterTomas`），由安装器按初始锚点 Transform 的位置与朝向放置，此后不写 Transform、不随时间变化。

## 4. 锚点实测（VillageNavigationValidator，21 锚点全部 COMPLETE）

- 新增 `anchor.tavern.keeper_post`：路径 `Village/Landmarks/Tavern/Anchors/TavernKeeperPost`，`location.tavern`，`WorkPoint`，坐标 (2.000, 0.091, 2.000)，yaw 180，室外可达/NavMesh 合法站立/1m 站立半径/2m 净空，COMPLETE。
- 新增 `anchor.tavern.keeper_door`：路径 `Village/Landmarks/Tavern/Anchors/TavernKeeperDoor`，`location.tavern`，`Entrance`，坐标 (6.000, 0.091, -8.000)，yaw 0，室外可达/NavMesh 合法站立/1m 站立半径/2m 净空，COMPLETE。
- 双桥 `bridge`/`bridge2` 双向 `PathComplete crossesOwnBridge=True`。未重烘焙 NavMesh（21 锚点未导致必须重建）。
