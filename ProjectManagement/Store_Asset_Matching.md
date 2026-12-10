# 门店资产匹配（STORE-001 → STORE-006）

> 对照真店 Reference ID 与工程内资产。许可证不清不入库。灰盒/纯色方块不算视觉完成。

## 1. 已落地资产

| 真店元素 | Reference ID | 工程资产 | 匹配度 | 备注 |
|----------|--------------|----------|--------|------|
| 方桌单柱 | IMG-004–006 | `Assets/Art/Models/Store/Furniture/StoreTable_SquarePedestal.prefab` | 高 | CC0 3DAssets；≈0.71 m；**未进整合场景** |
| 方凳软垫 | IMG-001–003 | `…/StoreStool_WoodCushion.prefab` | 中高 | PH stool + 深棕垫 |
| 靠墙卡座 | IMG-007–009 | `…/StoreBanquette_WoodModule.prefab` | 中 | PH 木凳模块拼接；**非布艺沙发** |
| 木质/塑料砧板 | IMG-041/048 | `CuttingBoard_PolyHaven` | 中高 | 已接线（视觉任务） |
| 汤勺 | IMG-031/025 | `BrothLadle_Grab3D` 等 | 中 | 已接线 |
| 青菜 | IMG-016 | `Greens_BokChoy_Mint` | 中高 | 已接线；STORE-006 去金属化（Metallic=0） |
| 番茄 | IMG-016/切配 | `TomatoWhole_Grab3D` / `TomatoDiced` | 中高 | STORE-006 去金属化 |
| 木耳 | 配菜 | `WoodEar` | 中高 | 薄片卷曲；**≠蘑菇**；STORE-006 |
| 肉片 | 选肉 | `MeatSlice_*` | 中 | STORE-006 降光滑度 |
| 不锈钢材质 | 后厨 | `M_Store_Metal_Plate` | 中高 | STORE-004；未赋场景 |
| 客区地面 | VID-F002 | `M_Store_Floor_LightTiles` | 中高 | PH floor_tiles_08 |
| 后厨地面 | IMG-016 | `M_Store_Floor_GreyTiles` | 中 | PH floor_tiles_06 |
| 后厨白砖墙 | 后厨照 | `M_Store_Wall_WhiteTiles` | 中 | PH rounded_square_tiled_wall |
| 深木墙裙 | VID-F005 | `M_Store_Wall_WoodPlank` | 中 | PH wood_plank_wall |
| 天花 | 客区 | `M_Store_Ceiling_Interior` | 中 | PH ceiling_interior |
| 天花灯 | 客区筒灯 | `StoreCeilingLamp_Modern` | 中 | 灯带仍缺 |
| 双头电磁炉台面 | IMG-025/016 | `Store/KitchenEquip/StoreInduction_DualHob.prefab` | 中高 | STORE-005 DIY；未进场景 |
| 电磁炉柜体岛 | 后厨岛 | `StoreInductionRange_Cabinet.prefab` | 中 | DIY；可与 DualHob 组合 |
| 嵌入煮槽外观 | IMG-031 | `StoreBoilVat_CounterInsert.prefab` | 中高 | DIY；功能煮槽仍用 NoodleBoiler |
| 不锈钢工作台 | IMG-048 | `StorePrepTable_Stainless.prefab` | 中 | DIY |
| 小平底锅 | 后厨 | `StoreSaucepan.prefab` | 中高 | 3DAssets CC0 |
| 汤锅外观备选 | 后厨 | `StoreStockPot.prefab` | 中 | CC0；功能用 BrothPot |
| 双槽水池 | 后厨 | `StoreSink_Double.prefab` | 中高 | 3DAssets CC0 |
| 红/蓝周转筐 | IMG-016 | `StoreCrate_Red` / `StoreCrate_Blue` | 高 | Poly Haven CC0 |
| 钢架货架 | 后厨 | `StoreShelf_Steel.prefab` | 中高 | Poly Haven CC0 |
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
- Prefab 可导入验证；整合场景摆放须布局确认 + 场景写权限错开。
