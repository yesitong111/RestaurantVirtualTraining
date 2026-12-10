# STORE-005 后厨主设备匹配报告

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development`
- **对照**：IMG-016/025/031/048；后厨不锈钢岛、嵌入煮槽、红蓝筐
- **范围**：许可核验→Art 下载/自制→Blender 5.2.5→Unity Prefab；**未写入整合场景**

## 1. 选型结论

| Prefab | 来源 | 许可 | Reference | 匹配度 | 备注 |
|--------|------|------|-----------|--------|------|
| `StoreInduction_DualHob` | 项目 DIY | 项目自有 | IMG-025/016 双头电磁炉 | **中高** | 黑晶玻璃+双灶圈；Innerscene GLB 下载失败后自制 |
| `StoreInductionRange_Cabinet` | 项目 DIY | 项目自有 | 电磁炉岛柜体 | **中** | 可与 DualHob 组合 |
| `StoreBoilVat_CounterInsert` | 项目 DIY | 项目自有 | IMG-031 嵌入方槽 | **中高** | **不替代** 已合格 `NoodleBoiler` |
| `StorePrepTable_Stainless` | 项目 DIY | 项目自有 | IMG-048 等不锈钢台 | **中** | 简易工作台 |
| `StoreSaucepan` | 3DAssets.dev saucepan | CC0 | 后厨小锅 | **中高** | |
| `StoreStockPot` | 3DAssets.dev stock pot | CC0 | 汤锅外观备选 | **中** | 功能汤锅仍用 `BrothPot` |
| `StoreSink_Double` | 3DAssets.dev double sink | CC0 | 后厨洗槽 | **中高** | |
| `StoreCrate_Red` / `_Blue` | Poly Haven plastic_crate_01/02 | CC0 | IMG-016 红蓝周转筐 | **高** | |
| `StoreShelf_Steel` | Poly Haven steel_frame_shelves_01 | CC0 | 后厨钢架 | **中高** | |

### 复用（不重做）

| 已有资产 | 角色 |
|----------|------|
| `NoodleBoiler` / `NoodleBasket` | 煮槽/筛篮主功能 |
| `BrothPot` / `BrothPot_Station` | 培训汤锅 |
| `BrothLadle_Grab3D`、`CuttingBoard_PolyHaven`、`GarnishContainer_Plastic` | 已接线道具 |
| `RiceNoodle_Workstation` | 既有工作站 |

## 2. 路径

- Art 源：`G:\RestaurantVirtualTraining_Art\Source_Downloads\StoreKitchenEquip_2026-12-10\`（`SOURCE_MANIFEST.md`、`REUSE_EXISTING.md`）
- Blender / FBX / 预览：`Blender_Project/StoreKitchenEquip_STORE005/`、`Export_FBX/Store/KitchenEquip/`、`StoreReference/Analysis/KitchenEquipPreviews/`
- Unity：`Assets/Art/Models/Store/KitchenEquip/*.{fbx,prefab}`
- 导入：`Automation/STORE005_ImportKitchenEquipPrefabs.cs` → `STORE005_IMPORT_OK`（10 Prefab + BoxCollider）

## 3. 许可

主资产均为 **CC0** 或项目自制；不明许可未采用。第三方通知：`ThirdPartyNotices/3DAssets_StoreKitchenEquip_CC0.txt`、`PolyHaven_StoreKitchenEquip_CC0.txt`。

## 4. 场景策略

**未**实例化进整合场景；视觉 PR 栈仍持有该场景写权限。布局确认后在独立副本摆放。

## 5. 下一步

- STORE-006：食材去金属化（青菜/番茄/木耳/肉；木耳≠蘑菇）
