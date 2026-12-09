# 番茄切配状态切换交互报告

**日期**：2026-12-09  
**分支**：`cursor/tomato-dicing-db8b`（自 `cursor/broth-ingredient-assets-27a8` / PR #2 食材 Prefab 线）  
**Commit**：`d02620b`（报告回填 `d40f3cf`）  
**PR**：https://github.com/yesitong111/RestaurantVirtualTraining/pull/3 → `feature/full-workflow-development`  
**基线选择**：PR #2 分支可用，未回退到 `feature/full-workflow-development`  
**Worker**：本机 yesitong；Unity `G:\unity_project\RestaurantVirtualTraining`（6000.4.9f1）

## 1. 实现摘要

非实时网格切割；使用已有 `TomatoWhole` / `TomatoDiced` Prefab 做显隐与锚点位移：

| 步骤 | 状态 | 行为 |
|------|------|------|
| 拿起完整番茄 | `WholeAvailable` → `Held` | 完整视觉移到 Hold 锚点 |
| 放操作台 | `Held` → `OnWorkbench` | 放到 `Tomato_WorkbenchAnchor` |
| 切配反馈 | `OnWorkbench` → `Dicing` → `DicedReady` | 抖动反馈后隐藏 Whole、显示 Diced |
| 进配菜容器 | `DicedReady` → `InGarnishContainer` | 切块移到配菜容器锚点 |

## 2. 接入 BrothPreparation

- `BrothPreparationController` 新增 `tomatoDicing` / `requireTomatoDicedForToppings`
- `TryAddSharedToppings`：未完成切配并入容器时拒绝，并写错误日志
- `BrothPreparationScore.dicedTomatoReady` 记录切配就绪
- `BrothSharedToppingsInteractable`：未就绪时不可点，提示先切配
- 步骤提示在 `AwaitSharedToppings` 时引导番茄切配子流程

## 3. 新增脚本

| 文件 | 作用 |
|------|------|
| `TomatoDicingState.cs` | 状态枚举 |
| `TomatoDicingController.cs` | 状态机 / 视觉切换 / DebugForceReady |
| `TomatoDicingInteractable.cs` | Whole / Workbench / Garnish 三角色 IInteractable |
| `TomatoDicingFlowAutoTest.cs` | 切配专用 AutoTest |

场景接线（`SharedToppingsStation/TomatoDicing_Station`）已写入：

- `BrothPreparation_TrainingPrototype`
- `KitchenFullWorkflow_IntegrationPrototype`

本地辅助：`Automation/Tomato_WireDicingStation.cs`、`Tomato_StartAutoTest.cs`、`Tomato_PollAutoTest.cs`（未强制入库）。

## 4. AutoTest（最多 3 轮）

| 场景 | 测试 | 轮次 | 结果 |
|------|------|------|------|
| BrothPrep | `TomatoDicingFlowAutoTest` | 1 | **PASSED**（拿起→放台→切配→入容器 + 门控 + 错误路径） |
| BrothPrep | `BrothFlowAutoTest`（含番茄门控） | 1 | **PASSED** |
| Integration | `TomatoDicingFlowAutoTest` | 1 | **PASSED** |

未进入第 2/3 修轮（首轮即绿）。

## 5. Git 范围与禁令

- **入库**：切配脚本 + `.meta`、两场景、BrothPreparation 相关改动、本报告  
- **未暂存**：字体资源；未 `git add ./`；未推 `master`；无 force/reset/clean  

## 6. 验收建议

- [ ] Play Mode：配菜步骤按提示完成番茄切配后再加入公共配菜  
- [ ] 目视：切配瞬间 Whole 隐藏、Diced 出现，随后进配菜容器  
- [ ] 锅内配菜视觉仍由 `BrothPotVisualController.ShowSharedToppings` 控制（切块进容器后加入配菜）
