# 受保护培训设备锚点锁定表（阶段 A）

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-14 |
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 场景 | `Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity` |
| Unity | 6000.4.9f1 |
| JSON 快照 | `ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PreSpatialRemaster_20261214.json` |
| 锁定策略 | **禁止**改世界/本地 Position·Rotation·Scale、Mesh、父级导致的世界变换、Collider、交互锚点、状态机脚本逻辑、Prefab 源资产 |

> 房间太小 → **扩房子**。设备互撞 → **改建筑**，不许挪下表根对象。解不了 → 记入验证报告并暂停该项。

---

## 1. 锁定根对象一览

| 名称 | 功能 | Hierarchy | Prefab | Local Pos / Euler / Scale | World Pos / Euler / Lossy | Bounds Min→Max (world) | Mesh（节选） | Material（节选） | Collider | Interaction / 状态机 | 锁定 |
|------|------|-----------|--------|---------------------------|---------------------------|------------------------|--------------|------------------|----------|----------------------|------|
| `NoodleBoiler_AxisCorrected_TEST` | 米线煮制台 | 场景根 | `…/NoodleBoiler_AxisCorrected_TEST.prefab` | (0,0,0)/(0,0,0)/(1.15,1.15,1.15) | 同左 | (-0.26,0.00,-0.37)→(0.26,1.24,0.45) | CookingWell_* / Basket | M_Boiler_* / Water | 8 | 子级 `NoodleBasketCookingController` | **LOCKED** |
| `ServingBowl_Root` | 装碗 | 场景根 | —（场景实例） | (0.52,0.84,-0.08)/(0,0,0)/(1,1,1) | 同左 | (0.41,0.83,-0.19)→(0.63,1.05,0.03) | Bowl / NoodlePortion | Ceramic / Noodle | 1 | `NoodleServingController` | **LOCKED** |
| `ChickenBrothMachine` | 鸡汤熬制 | 场景根 | `…/ChickenBrothMachine.prefab` | (2.90,0,0.03)/(0,180,0)/(1.3,1.3,1.3) | 同左 | (-0.04,-0.12,-0.71)→(3.28,1.34,0.38) | Tank / Basket / Panel | Chrome / Water | 6 | 逻辑在 `ChickenStock_GateSkeleton`→V2 | **LOCKED** |
| `BrothPot_Station` | 汤底锅/大型煮制 | 场景根 | — | (1.27,0.84,-0.11)/(0,0,0)/(1,1,1) | 同左 | (0.00,0.00,-0.34)→(1.47,1.14,0.24) | BrothPot / toppings | Stainless / Liquid | 3 | `BrothPotVisualController`；流程 `BrothPreparationController` | **LOCKED** |
| `BrothLadle_Station` | 汤勺 | 场景根 | 子级 Grab3D prefab | (2.55,0.95,-0.35)/(0,0,0)/(1,1,1) | 同左 | (2.40,0.55,-0.58)→(2.70,1.08,-0.13) | ladle_body | M_BrothLadle_Grab3D | 2 | `BrothLadleController` | **LOCKED** |
| `SeasoningPacks` | 调料盒 | 场景根 | — | (1.55,1.05,-0.45)/(0,0,0)/(1,1,1) | 同左 | (1.39,0.98,-0.47)→(1.71,1.14,-0.43) | Pack meshes | Mat_SeasoningPack_* | 3 | Broth 调味交互 | **LOCKED** |
| `SharedToppingsStation` | 共享浇头 | 场景根 | — | (1.90,0.95,-0.50)/(0,0,0)/(1,1,1) | 同左 | 见 JSON | Tomato / Visual | — | 含 Trigger | Broth 浇头/番茄切丁 | **LOCKED** |
| `MeatChoices` | 肉类选择 | 场景根 | — | (2.25,0.95,-0.50)/(0,0,0)/(1,1,1) | 同左 | (2.05,0.93,-0.54)→(2.45,0.97,-0.46) | MeatSlice_* | Mat_MeatSlice_* | 3 | Broth 加肉 | **LOCKED** |
| `WorkflowIntegration_Skeleton` | 流程骨架宿主 | 场景根 | — | (0,0,0)/(0,0,0)/(1,1,1) | 同左 | 无渲染 Bounds | — | — | 0 | 挂 `BrothPreparationController` 等 | **LOCKED**（逻辑宿主） |
| `ChickenStock_GateSkeleton` | 鸡汤状态机宿主 | `WorkflowIntegration_Skeleton/…` | — | (0,0,0)/(0,0,0)/(1,1,1) | 同左 | 与鸡汤视觉重叠 | Temp chicken / water | Stock mats | 2 | `ChickenStockPreparationControllerV2` | **LOCKED** |

完整数值以 JSON 快照为准（修改后 diff 对照）。

### 控制器归属（禁止改逻辑）

| 控制器 | 宿主 |
|--------|------|
| `NoodleBasketCookingController` | 煮台篮锚点子级 |
| `NoodleServingController` | `ServingBowl_Root` |
| `BrothPreparationController` | `BrothStation_Skeleton` |
| `BrothLadleController` | `BrothLadle_Station` |
| `ChickenStockPreparationControllerV2` | `ChickenStock_GateSkeleton` |
| `TrainingAppFlowController` / Order / Scoring | 非本表空间对象，逻辑同样禁改 |

---

## 2. 联合 Bounds（改房依据）

| 项 | 值（世界坐标，来自快照） |
|----|--------------------------|
| Union Min | **(-0.262, -0.117, -0.991)** |
| Union Max | **(3.278, 1.954, 0.454)** |
| Union Size | **(3.541, 2.071, 1.445)** |

**关键冲突（阶段 A 已证实）：** 现 `StoreShell_Unique_V02` 右墙约 **x=2.90**，而 `ChickenBrothMachine` Bounds 达 **x=3.278** → 设备在墙外/被墙切。此即「结构 PASS」被否决的根因之一。

---

## 3. 非锁定但需注意

| 对象 | 说明 | 处置 |
|------|------|------|
| `KitchenEnvironment` | 旧教学盒 ≈7.44×4.84；渲染已关，Collider 仍在 | 阶段 B：唯一外壳就绪后关闭其 Collider，禁止双壳 |
| `StoreShell_Unique_V02` | 现窄长壳但右墙不够 | 阶段 B：重建/扩展外壳（可新建 `Unique_V03`） |
| `BOH_S2_InductionCabinet` @ (-2.15,0,0.85) | 未进培训状态机锁定表 | 可随建筑调整；勿影响锁定设备 |
| `StoreServiceCounter` / 灯箱 / 门 | 建筑与陈设 | 可改 |

---

## 4. 验收对照要求

改场景后必须对 JSON 中每条 `locked:true` 条目核对：

- localPosition / localEuler / localScale
- worldPosition / worldEuler / lossyScale
- boundsMin / boundsMax（容差 ≤ 1e-3）
- Collider 数量与 enabled/isTrigger
- 父级路径未变

任一不符 → Spatial 验证 **FAIL**，不得写结构 PASS。
