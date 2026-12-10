# STORE-008 整合场景门店还原报告

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development`
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`（**未**另建 `*_StoreRestore` 副本；视觉 Agent 已 idle，本任务为单一场景写入者）
- **对照**：STORE-002 布局（Z-FOH-B / S1–S4 / 通行）；STORE-003～005 合格 Prefab/材质
- **测试等级**：**B**（Play 截图 + 碰撞净空脚本；Console 无新增 Error）

## 1. 落位策略

现有整合场景为约 **7.4×4.8 m** 教学灰盒（非真店窄长开间 1:1）。在**不破坏**既有培训工位（NoodleBoiler / BrothPot / SharedToppings / RiceNoodle / ServingCounter 等）前提下，按分区语义落位：

| 区码 | 落位 | 资产 |
|------|------|------|
| Z-FOH-B | 前区 z≈−2.35 一线 5 桌+凳；靠前墙 4 段卡座 | `StoreTable` / `StoreStool` / `StoreBanquette` |
| Z-BOH-G (S2) | 左后角电磁炉柜+双头灶+小锅 | `StoreInductionRange_Cabinet` + `DualHob` + `Saucepan` |
| Z-BOH-E (S1) | 煮槽**外观**偏左（功能仍用 NoodleBoiler） | `StoreBoilVat_CounterInsert` |
| Z-BOH-TOP/S3 | 右墙 Prep 台 + 红蓝筐 | `StorePrepTable` / `StoreCrate_*` |
| Z-BOH-H (S4) | 左后双槽水池 | `StoreSink_Double` |
| Z-BOH-I | 右后钢架+蓝筐 | `StoreShelf_Steel` |
| 环境 | 地/天花/墙/踢脚赋 STORE-004 材质；天花下 8 盏灯 | `M_Store_*` + `StoreCeilingLamp_Modern` |

根节点：`StoreRestore_Root`（子：`Z_FOH_Dining` / `Z_BOH_Equip` / `Z_Lighting`）。

**复用未替换**：`NoodleBoiler`、`BrothPot`、`ChickenBrothMachine`（吊汤仍不确定，仅保留逻辑机）。

## 2. 通行 / 穿模 / 工位可达

| 检查 | 结果 |
|------|------|
| 客区凳沿 → 工位带净距 | ≈1.7 m（目标 ≥1.0 m） |
| 玩家出生点沿 x=0 走向工位采样 | `PATH_BLOCK_SAMPLES=0` |
| Store 碰撞体 vs 关键工位硬相交 | `HARD_INTERSECT=0`（`Physics.SyncTransforms` 后） |
| 灯具穿屋顶 | 初值 y=2.85 偏高；已压至 **y=2.55**（天花下） |
| Console Error | **0**（Play 截图前后） |

脚本：`Automation/STORE008_ValidateClearance.cs` → `CLEARANCE_OK`。

## 3. 截图

目录：`ProjectManagement/Reports/Store008_Screenshots/`

| 文件 | 说明 |
|------|------|
| `01_scene_overview.png` | Scene View 总览 |
| `02_play_spawn.png` | Play 出生朝向工位（已隐藏主菜单） |
| `03_play_dining.png` | Play 客区桌椅 |
| `04_play_stations.png` | Play 煮面/装碗工位带 |
| `05_play_boh_island.png` | Play 电磁炉岛 |

## 4. 已知限制

1. 灰盒壳体 ≠ 真店窄长铺；布局为**语义压缩**，非施工尺寸。  
2. 前墙门洞仍通外景灰平面（原场景开口，本任务未封门）。  
3. 木纹墙裙在外侧观察偏深；进场景后可调 Tiling。  
4. 未 Apply 任何源 Prefab；仅场景实例。

## 5. 下一步

STORE-010 对照验收（T-44）。
