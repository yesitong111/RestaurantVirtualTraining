# 门店资产匹配（STORE-001）

> 对照真店 Reference ID 与工程内已有资产；缺口只给**搜索方向**，不假装已下载。许可证不清仍不入库。

## 1. 已有资产可对齐（候选）

| 真店元素 | Reference ID | 工程内候选 | 匹配度 | 备注 |
|----------|--------------|------------|--------|------|
| 木质/塑料砧板 | IMG-041/048 | `CuttingBoard_PolyHaven` | 中高 | 木色接近；白塑料板需另做或换材质 |
| 汤勺/长柄勺 | IMG-031/025 | `BrothLadle` / `BrothLadle_Grab3D` | 中 | 真店多见金属长柄；Grab3D 勺形可先用 |
| 青菜 | IMG-016 | `Greens_BokChoy_Mint` / `Greens` | 中 | 红筐青菜观感接近小白菜类 |
| 配菜容器 | IMG-016/025 | `GarnishContainer_Plastic` | 中低 | 真店多为小白碗/GN 钢盆，塑料盒仅部分场景 |
| 番茄相关 | — | `TomatoWhole_Grab3D` 等 | 低 | **本批照片未确认番茄专台**；勿强行说已对齐 |
| 煮面设备 | IMG-031 槽 | `NoodleBoiler*` | 中低 | 真店见嵌入方槽；与现煮面炉造型可能不一致，需 STORE-002 定方案 |
| 鸡汤机 | — | `ChickenBrothMachine` | **低/未确认** | 照片**无法确认**同构设备 |
| 不锈钢台面材质 | 后厨大量 | Poly Haven `metal_plate`（Art 已下、登记暂不入库） | 中 | 可作 VISUAL 材质方向 |
| 地面瓷砖 | 客区/后厨 | Poly Haven `floor_tiles` | 中 | 客区浅灰大砖 vs 后厨深灰小砖需两套 |

## 2. 缺口与搜索方向（候选关键词）

> **STORE-003 焦点**：下列前三项（桌/凳/卡座）。真店为**靠墙木卡座**，不是布艺沙发——搜索勿偏。布局确认前可只建候选表，不写场景。

| 缺口 | 建议搜索 | 许可优先 |
|------|----------|----------|
| 方桌+单柱黑脚 | “cafe pedestal table wood top”, Poly Haven / Kenney adjacent | CC0 |
| 方凳软垫 | “wooden stool cushion square” | CC0 |
| 靠墙卡座模块 | “restaurant banquette bench wood” | CC0/自制 |
| 背光菜单灯箱 | 自制平面+自发光贴图（用门店菜品照需授权；或重绘） | 项目自有绘制更稳 |
| 四门商用冰箱 | “commercial four door fridge stainless” Sketchfab/CGTrader 滤 CC0 | CC0 |
| 双头商用电磁炉台 | “induction cooktop commercial stainless station” | CC0/自制 |
| GN 盆调料架 | “gastronorm pan rack” | 自制更快 |
| 不锈钢烟罩 | “kitchen exhaust hood stainless” | 简化自制 |
| 红/蓝周转筐 | “plastic crate red nestable” | CC0 |
| 开水机 | “commercial water boiler dispenser” | 低模自制 |
| 门头字与绿标 | 矢量重绘「蒙自源」logo（**勿未经授权直接商用原摄影**） | 项目重绘 |

## 3. 贴图/材质优先级

1. 拉丝不锈钢（台/架/烟罩/冰柜）
2. 白瓷砖深缝（后厨墙）
3. 浅木纹（桌凳）+ 深棕木纹（柜/墙裙）
4. 浅灰大砖（客区地）/ 深灰防滑砖（后厨地）
5. 菜单灯箱菜品图（自制或授权）

## 4. 不匹配时的处理

- 灰盒/纯色方块**不算**视觉完成（项目偏好）。
- 无法取得许可的真店原片：**只作本地参考**，不进 Unity Git。
- 设备造型冲突时：优先「功能等价 + 外观接近 Reference ID」，并在登记表写明差异。
