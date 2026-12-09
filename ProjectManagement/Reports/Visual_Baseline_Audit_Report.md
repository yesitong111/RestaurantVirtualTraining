# VISUAL-001 视觉现状基线审计报告（T-24）

- **时间**：2026-12-09
- **Worker**：yesitong Windows（本机，非 Cloud）
- **Unity**：6000.4.9f1 · `G:\unity_project\RestaurantVirtualTraining`
- **分支**：`feature/full-workflow-development`
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **性质**：**只读审计**（未改场景 / Prefab / 业务脚本）
- **渲染管线**：URP（`PC_RPAsset`）— 未切换管线

---

## 1. 结论（一句话）

整合场景已具备可玩骨架与部分 FBX 食材/锅具，但整体仍呈**后厨灰盒 + 程序员 UI**：墙地纯色 Blockout、大量内建图元液体/香料/整鸡、英文 HUD 残留、汤底锅把手朝向操作者对侧；视觉重制与游戏级 UI 均未达标。

---

## 2. 写冲突检查

| 项 | 结果 |
|----|------|
| 本 Agent | `bc-81de65df-1ef8-5e02-9795-98cd25f39c8c`（RUNNING，唯一写者） |
| 其他 self-hosted Agent | 均为 IDLE（番茄切配 / 工位接线 / 合并打磨等） |
| 场景脏写 | **无**；本任务仅 `scene open` + Play Mode 截图 + `script eval` 只读 |
| Git | 在 `feature/full-workflow-development`；字体 `TMP_MSYH_Dynamic.asset` 仍脏且未暂存 |

**裁定**：同一整合场景当前仅本 Worker 写入资格；后续 VISUAL-002+ 可安全替换占位。

---

## 3. 基线截图清单

目录：`ProjectManagement/Reports/screenshots/visual-baseline/`  
Store 副本：`media/visual-baseline/`（Agent Store）

| 文件 | 视角 | 观察摘要 |
|------|------|----------|
| `01_play_mainmenu.png` | Play · 主菜单 | 深色居中卡片、简体中文按钮齐全；介绍文紧行叠字风险；背景暗虚化；非游戏化主菜单 |
| `02_kitchen_overview.png` | FPS 总览 | 白墙灰地 Blockout；工位浮空中文标签；锅炉/碗/货架可见；Cursor Unlocked 英文遮罩 |
| `03_pot_handle_fps.png` | FPS 对锅 | 汤底锅在电磁炉区；**把手偏向操作者对侧/侧向**；货架空槽观感强 |
| `04_ingredients_toppings.png` | FPS 配菜区 | 砧板为 **Cube 占位**；汤勺/盘白圆柱体感强；锅把手偏左 |
| `05_liquids_boiler.png` | FPS 米线锅炉 | 六孔锅炉+篮网较完整；水面静态半透明；无蒸汽气泡观感；英文 Cursor 遮罩 |
| `06_chicken_stock_blockout.png` | FPS 鸡汤机 | 机体外形可用；香料/整鸡仍为 TEMP 图元块；标签「鸡汤底」 |
| `07_scene_view_overview.png` | Scene View | 灰盒壳体与设备布局总览 |

> Play 截图中心「Cursor Unlocked…」来自 `HUD_Canvas/PauseHintPanel`（英文），属基线 UI 问题证据，非验收通过。

---

## 4. 层级与资产盘点（script eval）

| 指标 | 数值 |
|------|------|
| MeshFilter | 137 |
| 内建图元网格（Cube/Sphere/Cylinder/Capsule…） | **63** |
| 灯光 | Directional×1（intensity 0.35）+ Point×5（约 1.6–2.2） |
| TMP_Text | 57（约 48 条含中文，**8 条偏英文**） |
| Canvas | `TrainingUI_Canvas` + `HUD_Canvas` |

### 4.1 灰盒 / Blockout

- `KitchenEnvironment/*`：墙、地、天花、踢脚、灯具壳体均为 **Cube + `M_Blockout_*`**。
- `AromaticsIngredientSet_Blockout`：姜/蒜/葱 = Cylinder/Sphere/Capsule + `M_TEMP_*`。
- `WholeChicken_Blockout_01`：球体/胶囊拼整鸡 + `M_TEMP_WholeChicken_Flesh`。
- `_TempStationLabels`：世界空间工位大字（中文，占位标签）。

### 4.2 已有「正式」网格（仍偏原型观感）

| 对象 | 网格 | 备注 |
|------|------|------|
| 汤底锅 | `BrothPot_Body` / `BrothPot_Handle` | 不锈钢材质名有，反射弱 |
| 汤勺 | `BrothLadle` | 自制 FBX；勺内液为 Sphere |
| 番茄整/丁 | `TomatoWhole` / `TomatoDiced` | Kenney colormap / 自制切块 |
| 青菜 | `Greens` | Quaternius Lettuce，非小白菜 |
| 木耳/鹌鹑蛋/肉片/料包 | 自制或 Kenney 衍生 | 已接线 Visual_* 节点 |
| 鸡汤机 / 锅炉 / 工作台 | 既有 FBX Prefab | 半成品写实度不够 |
| 米线/碗 | NoodlePortion / RiceNoodle_Bowl | 相对完整 |

**判定**：有 FBX ≠ 视觉验收通过；截图仍读作灰盒/低保真。

### 4.3 液体 / FX

| 区域 | 表现 | 问题 |
|------|------|------|
| 米线锅炉 | Cylinder 水体 + Surface；`HotWaterSteam_PS` / `HotWaterBubbles_PS` | 静态感强，截图难见蒸汽气泡 |
| 汤底锅 | `BrothLiquidSurface`=Cylinder；`FX_Steam`/`FX_Bubbles` | **材质 null** |
| 鸡汤槽 | Cube Volume + Cylinder Surface；Stream=Cylinder | 清水/鸡汤切换可读性弱 |
| 勺内液 | Sphere + `M_BrothPrep_Liquid` | 图元感 |

无实时流体；倒汤水流仍依赖简易柱体/粒子，未达 VISUAL-006 口味/蒸汽目标。

### 4.4 汤底锅把手朝向（度量）

| 项 | 值 |
|----|----|
| Player 默认 | pos≈`(0,0.02,-0.95)`，面向 +Z |
| `BrothPot_Model` | pos=`(1.265, 0.840, -0.115)`，euler=`(270,90,0)`（轴向转换后 forward 异常朝上） |
| `BrothPot_Handle` 包围盒中心 | ≈`(1.265, 0.959, **0.121**)` |
| 相对锅体 | 把手中心在锅体 **+Z 侧（远离操作者）** |
| FPS 截图 | 把手偏侧/对侧，**未朝向操作者** |

→ **VISUAL-005 必改**：旋转/重摆把手，并以第一人称截图复验。

### 4.5 UI / 文案

| 层 | 状态 |
|----|------|
| `TrainingUI_Canvas` 主菜单/模块/订单/暂停/结果 | **简体中文**为主；布局程序员卡片；介绍文行距风险 |
| `HUD_Canvas` | **英文**：`WASD: Move…`、`Cursor Unlocked…`、`Guide: Aim at the Faucet…`、`[E] Lift Basket`、`Noodle Basket 01` |
| 料包世界 TMP | `Original` / `Tomato` / `Spicy`（英文） |
| 游戏化 | 无卡片动效、无订单 SO 驱动视觉卡风格、无考核成绩卡打磨 |

→ **UI-001～004** 需复用现有控制器逻辑，重做表现与中文化 HUD。

---

## 5. Art 仓外已有下载（审计期可复用）

`G:\RestaurantVirtualTraining_Art\Source_Downloads\BrothIngredients_2026-12-09\`

| 包 | 许可 | 用途备注 |
|----|------|----------|
| Kenney Food Kit（OGA 镜像） | CC0 | 已有番茄等；风格偏低模卡通 |
| Quaternius Ultimate Food | CC0 | Greens←Lettuce |
| Poly Haven Wooden Spoon 1k | CC0 | **仅参考**，不作长柄汤勺 |

下一任务 VISUAL-002 将另寻 **Grab3D Tomato（CC0）**、**Mint Bok Choy（CC0）**、**Poly Haven 不锈钢/瓷砖/地面/HDRI**，禁止虚构下载。

---

## 6. 缺口 → 后续任务映射

| 缺口 | 任务 |
|------|------|
| 真实食材替换（番茄/青菜等观感） | **VISUAL-002** |
| 汤勺/料包/容器/砧板（砧板仍为 Cube） | **VISUAL-003** |
| 墙地不锈钢瓷砖灯光半写实 | **VISUAL-004** |
| 锅居中贴合炉面 + 把手朝操作者 | **VISUAL-005** |
| 清水/鸡汤/三口味、倒汤、气泡蒸汽 | **VISUAL-006** |
| 游戏化中文主菜单/模块订单卡/HUD/暂停成绩 | **UI-001～004** |
| 全流程 Play + 全套对比截图 + AutoTest | **QA-001** |

---

## 7. Git / 交付

| 项 | 内容 |
|----|------|
| 入库 | 本报告 + `screenshots/visual-baseline/*` + `TASK_BOARD` VISUAL 条目 |
| 排除 | 两字体脏文件；`Automation/`；Art 仓外源文件 |
| Store | `docs/Visual_Baseline_Audit_Report.md`；`media/visual-baseline/*` |

**T-24 / VISUAL-001 状态：Done（只读基线完成）。**
