# 门店资产匹配（STORE-001 → STORE-006）

> 对照真店 Reference ID 与工程内资产。许可证不清不入库。灰盒/纯色方块不算视觉完成。

## 1. 已落地资产

| 真店元素 | Reference ID | 工程资产 | 匹配度 | 备注 |
|----------|--------------|----------|--------|------|
| 方桌单柱 | IMG-004–006 | `Assets/Art/Models/Store/Furniture/StoreTable_SquarePedestal.prefab` | 高 | CC0；STORE-008 已入整合场景（×5） |
| 方凳软垫 | IMG-001–003 | `…/StoreStool_WoodCushion.prefab` | 中高 | STORE-008 已入景 |
| 靠墙卡座 | IMG-007–009 | `…/StoreBanquette_WoodModule.prefab` | 中 | STORE-008 已入景；**非布艺沙发** |
| 木质/塑料砧板 | IMG-041/048 | `CuttingBoard_PolyHaven` | 中高 | 已接线（视觉任务） |
| 汤勺 | IMG-031/025 | `BrothLadle_Grab3D` 等 | 中 | 已接线 |
| 青菜 | IMG-016 | `Greens_BokChoy_Mint` | 中高 | 已接线；STORE-006 去金属化（Metallic=0） |
| 番茄 | IMG-016/切配 | `TomatoWhole_Grab3D` / `TomatoDiced` | 中高 | STORE-006 去金属化 |
| 木耳 | 配菜 | `WoodEar` | 中高 | 薄片卷曲；**≠蘑菇**；STORE-006 |
| 肉片 | 选肉 | `MeatSlice_*` | 中 | STORE-006 降光滑度 |
| 不锈钢材质 | 后厨 | `M_Store_Metal_Plate` | 中高 | STORE-008 踢脚已赋 |
| 客区地面 | VID-F002 | `M_Store_Floor_LightTiles` | 中高 | 备选；整合场景现用灰砖整板 |
| 后厨地面 | IMG-016 | `M_Store_Floor_GreyTiles` | 中 | STORE-008 已赋 KitchenFloor |
| 后厨白砖墙 | 后厨照 | `M_Store_Wall_WhiteTiles` | 中 | STORE-008 后/左墙 |
| 深木墙裙 | VID-F005 | `M_Store_Wall_WoodPlank` | 中 | STORE-008 前/右墙 |
| 天花 | 客区 | `M_Store_Ceiling_Interior` | 中 | STORE-008 已赋 |
| 天花灯 | 客区筒灯 | `StoreCeilingLamp_Modern` | 中 | STORE-008 ×8；灯带仍缺 |
| 双头电磁炉台面 | IMG-025/016 | `Store/KitchenEquip/StoreInduction_DualHob.prefab` | 中高 | STORE-008 已入整合场景（S2） |
| 电磁炉柜体岛 | 后厨岛 | `StoreInductionRange_Cabinet.prefab` | 中 | STORE-008 已入景 |
| 嵌入煮槽外观 | IMG-031 | `StoreBoilVat_CounterInsert.prefab` | 中高 | STORE-008 外观；功能 NoodleBoiler |
| 不锈钢工作台 | IMG-048 | `StorePrepTable_Stainless.prefab` | 中 | STORE-008 已入景 |
| 小平底锅 | 后厨 | `StoreSaucepan.prefab` | 中高 | STORE-008 已入景 |
| 汤锅外观备选 | 后厨 | `StoreStockPot.prefab` | 中 | STORE-008 道具；功能 BrothPot |
| 双槽水池 | 后厨 | `StoreSink_Double.prefab` | 中高 | STORE-008 已入景 |
| 红/蓝周转筐 | IMG-016 | `StoreCrate_Red` / `StoreCrate_Blue` | 高 | STORE-008 已入景 |
| 钢架货架 | 后厨 | `StoreShelf_Steel.prefab` | 中高 | STORE-008 已入景 |
| 煮面槽（功能） | IMG-031 | `NoodleBoiler`（复用） | 中高 | **不重做** |
| 培训汤锅（功能） | 汤底工位 | `BrothPot` / `BrothPot_Station`（复用） | 中高 | **不重做** |

## 2. 仍缺（后续任务）

| 缺口 | 任务 | 搜索方向 | 许可 |
|------|------|----------|------|
| 线性灯带 | 后 | 自制 Emission 条 | 项目 |
| 背光菜单灯箱 | 后 | 自制+自发光 | 项目绘制 |
| 四门冰柜 | 后 | commercial fridge | CC0 |
| （食材去金属化 / 木耳≠蘑菇） | **STORE-006 Done** | 见 `Reports/Store_Ingredient_Demetal_Report.md` | — |

## 3. Art 源清单

- 家具：`G:\RestaurantVirtualTraining_Art\Source_Downloads\StoreFurniture_2026-12-10\SOURCE_MANIFEST.md`
- 环境：`…\StoreEnvironment_2026-12-10\`
- 后厨设备：`…\StoreKitchenEquip_2026-12-10\SOURCE_MANIFEST.md`
- 材质/HDRI（既有）：`…\VisualRemaster_2026-12-09\PolyHaven\`

## 4. 原则

- 真店原片只读参考，不进 GitHub / Unity Assets。
- Prefab 可导入验证；**STORE-008** 已写入整合场景（单一写入者）；详见 `Reports/Store_Scene_Restore_Report.md` / `Store_Acceptance_Checklist_Report.md`。
