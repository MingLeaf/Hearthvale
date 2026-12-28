# phase2-npc-roster-behavior — Deletion List

## 文件删除
- Assets/_Project/Scripts/Presentation/Npc/NpcStaticResident.cs
- Assets/_Project/Scripts/Presentation/Npc/NpcStaticResident.cs.meta
- Assets/_Project/Editor/Navigation/AnchorGroundDiag.cs（一次性诊断，2026-12-28 清理）
- Assets/_Project/Editor/Navigation/AnchorGroundDiag.cs.meta
- `CommandLineBuild.RunAnchorGroundDiag` / `RunVillageNpcInstaller` 临时入口（恢复移除）

## 残留引用清理
- NpcRosterView.staticResidents 字段 / StaticResidentCount / RefreshStaticDetail / RefreshMiraDetail 已删除
- RuntimeScenePolicy NpcStaticResident 条目已移除
- VillageNpcRosterInstaller NpcStaticResident 创建与 SerializedObject 写入已删除
- VillageNavigationValidator 改为负向断言（场景无 NpcStaticResident）
- NpcRosterContractTests / NpcRosterPlayModeTests 改为负向断言
