# 整合场景工位接线报告（T-13 / PM-006 B1–B3）

- **时间**：2026-12-09
- **Worker**：本机（禁止 Cloud）
- **工作分支**：`cursor/integration-station-wiring-4f39`（base：`feature/full-workflow-development`）
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **约束遵守**：未改已验收原型场景；未暂存字体；未 `git add .` / force / reset / clean；未推 master

---

## 1. 结论

| 项 | 结果 |
|----|------|
| B1 鸡汤 V2 锚点/Trigger 绑定 | **完成**（Lid / Basket / Water / Chicken / Panel） |
| B2 汤底交互物补齐 | **完成**（Pot Prefab + Ladle / Seasoning / Meat / Toppings / Scoop / Induction） |
| B3 `requireBrothReady` | **默认启用**；`NoodleFlowAutoTest` 运行时覆盖门控断言，18/18 仍 PASS |
| B4 UGUI | **本任务不做**（仍属后续） |
| `unity recompile` | errors=0 |
| 原型场景 diff | **无**（RealProcess / BrothPrep / OpenTop / Blockout 仅 Additive 只读复制后关闭） |

**结论**：整合场景已可走真实 StockReady 路径与 BrothFlow 逻辑链路；米线装碗默认硬门控 BrothReady，AutoTest 仍绿。培训/考核 UGUI（B4）未做。

---

## 2. B1 — ChickenStockPreparationControllerV2

| 绑定 | 来源 |
|------|------|
| `aromaticsBasketRoot` / `basketRestAnchor` / `basketLiftTarget` / `waterSurfaceAnchor` / `waterFloorAnchor` / `lidPivot` | 灰盒 `ChickenBrothMachine` 既有锚点 |
| `wholeChicken` / Staging / Load / LidTrigger / WaterStream / Particles / Indicators / `StockTankWater` | 自 `ChickenStockTraining_RealProcessPrototype` **Instantiate 克隆**进 `ChickenStock_GateSkeleton`（源场景不保存） |
| `AromaticsIngredientSet_Blockout` | 克隆到机上 `AromaticsBasket_Root` 下 |
| Interactables | Basket→`ChickenStockBasketInteractableV2`；Faucet→Water；ControlPanel→Panel；LidTrigger→Lid；ChickenLoad→Chicken |
| `ChickenBrothVisualController` | 挂在 GateSkeleton，绑 Volume/Surface/Particles |
| 测试加速 | `cookDuration=1.2`，`waterFillDuration=0.6` 等（仅整合场景） |

`DebugForceStockReady` 仍可用（BrothFlowAutoTest 主路径旁路）；正式路径已在 `ChickenStockFlowAutoTestV2` 跑通至 StockReady。

---

## 3. B2 — BrothPreparation 交互物

| 对象 | 做法 |
|------|------|
| `BrothPot_Station` | 实例化 Prefab `Assets/Art/Models/Kitchen/BrothPrep/BrothPot_Station.prefab`，位姿对齐 BrothPrep |
| `BrothLadle_Station` / `MeatChoices` / `SeasoningPacks` / `SharedToppingsStation` | 自 BrothPrep 场景克隆（不保存源场景） |
| `StockScoop_InteractionTrigger` | 克隆到整合场景 `ChickenBrothMachine` 下 |
| Controller | `BrothStation_Skeleton` 上 `BrothPreparationController`：`debugStartWithStockReady=false`；订单 SO×3；`SetStockController`；`potVisual` 绑定；交互物 `Configure` 回绑整合 Controller |

---

## 4. B3 — NoodleServing `requireBrothReady`

| 项 | 值 |
|----|-----|
| 场景默认 | `requireBrothReady=true`，`brothController` 已指向 BrothStation |
| AutoTest | `NoodleFlowAutoTest` 内先断言门控开/关，正式装碗路径临时 `SetRequireBrothReady(false)`，**不破坏 18/18** |

---

## 5. 测试结果

| 步骤 | 结果 |
|------|------|
| recompile | **0 error** |
| `ChickenStockFlowAutoTestV2.RunFlow`（整合场景） | **PASSED**（含 LidClosed / StockReady / Reset） |
| `BrothFlowAutoTest.RunAll`（整合场景） | **PASSED**（真实 StockReady + Debug 旁路 + 错料拒绝） |
| `NoodleFlowAutoTest.RunAll`（整合场景） | **PASSED（18/18）** |
| `ChickenStockFlowAutoTestOpenTop` | **NO_TEST**（本场景走 V2 带盖路径，未挂 OpenTop Controller；不视为失败） |
| Console compile/runtime（本轮测试窗口） | 无新增编译错误 |

---

## 6. 残留 / 后续

| # | 项 | 说明 |
|---|----|------|
| B4 | 培训/考核 UGUI 切换 | 仍属 PM-006 |
| 人工 | 第一人称整链手操 | AutoTest 覆盖逻辑；建议人工点触一轮 Lid/Basket/Water/汤勺 |
| OpenTop | 若整合改敞口工艺 | 需换 OpenTop Controller + Bootstrap，另开任务 |

---

## 7. Git

| 项 | 值 |
|----|-----|
| 暂存范围 | 整合场景 + 本报告 + TASK_BOARD（精准路径） |
| 排除 | 两字体；`Automation/` 临时脚本；无关未跟踪 PM 脚手架 |
| Commit | `28317cd` |
| 推送 | `origin/cursor/integration-station-wiring-4f39`（PR → `feature/full-workflow-development`） |
| PR | https://github.com/yesitong111/RestaurantVirtualTraining/pull/1 |
