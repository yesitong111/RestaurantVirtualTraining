# 门店资产匹配（STORE-001 → STORE-003）

> 对照真店 Reference ID 与工程内资产。许可证不清不入库。灰盒/纯色方块不算视觉完成。

## 1. 已落地资产

| 真店元素 | Reference ID | 工程资产 | 匹配度 | 备注 |
|----------|--------------|----------|--------|------|
| 方桌单柱 | IMG-004–006 | `Assets/Art/Models/Store/Furniture/StoreTable_SquarePedestal.prefab` | 高 | CC0 3DAssets；≈0.71 m；**未进整合场景** |
| 方凳软垫 | IMG-001–003 | `…/StoreStool_WoodCushion.prefab` | 中高 | PH stool + 深棕垫 |
| 靠墙卡座 | IMG-007–009 | `…/StoreBanquette_WoodModule.prefab` | 中 | PH 木凳模块拼接；**非布艺沙发** |
| 木质/塑料砧板 | IMG-041/048 | `CuttingBoard_PolyHaven` | 中高 | 已接线（视觉任务） |
| 汤勺 | IMG-031/025 | `BrothLadle_Grab3D` 等 | 中 | 已接线 |
| 青菜 | IMG-016 | `Greens_BokChoy_Mint` | 中 | 已接线 |
| 不锈钢材质 | 后厨 | Art `metal_plate` | 中 | STORE-004 候选 |
| 客区地面 | VID-F002 | Art `floor_tiles_06/08` | 中 | STORE-004 候选 |

## 2. 仍缺（后续任务）

| 缺口 | 任务 | 搜索方向 | 许可 |
|------|------|----------|------|
| 白瓷砖墙 / 深木墙裙 | STORE-004 | Poly Haven ceramic wall / wood planks | CC0 |
| 天花+筒灯/灯带 | STORE-004 | recessed light CC0 或自制 | CC0/自制 |
| 背光菜单灯箱 | 后 | 自制+自发光 | 项目绘制 |
| 四门冰柜 / 电磁炉岛 | 后 | commercial fridge / induction | CC0 |
| 嵌入煮槽 | 后 | 自制或改 NoodleBoiler | 项目 |
| 红/蓝周转筐 | 后 | plastic crate | CC0 |

## 3. Art 源清单

- 家具：`G:\RestaurantVirtualTraining_Art\Source_Downloads\StoreFurniture_2026-12-10\SOURCE_MANIFEST.md`
- 材质/HDRI（既有）：`…\VisualRemaster_2026-12-09\PolyHaven\`

## 4. 原则

- 真店原片只读参考，不进 GitHub / Unity Assets。
- Prefab 可导入验证；整合场景摆放须布局确认 + 场景写权限错开。
