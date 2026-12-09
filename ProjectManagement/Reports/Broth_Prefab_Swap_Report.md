# 汤底食材 Prefab 替换占位报告

**日期**：2026-12-09  
**分支**：`cursor/broth-ingredient-assets-27a8`  
**Commit**：`c8f188d`  
**PR**：https://github.com/yesitong111/RestaurantVirtualTraining/pull/2  
**范围**：将正式 Ingredients Prefab 接入 BrothPrep / Integration 场景，保留交互与 Controller 引用。

## 1. 做法

| 场景 | 处理 |
|------|------|
| `BrothPreparation_TrainingPrototype` | 原地替换占位 Mesh：保留父物体上的 Interactable / Collider / 序列化引用，挂载正式 Prefab 子视觉 |
| `KitchenFullWorkflow_IntegrationPrototype` | 本基线（`feature/full-workflow-development`）**原本无**汤底占位根（接线在 PR #1 分支）。自已替换的 BrothPrep **克隆** `BrothPot_Station` / `BrothLadle_Station` / `MeatChoices` / `SeasoningPacks` / `SharedToppingsStation` 及锚点，并重绑到 Integration 的 `BrothPreparationController` |

### 视觉映射

| 占位 | 正式 Prefab |
|------|-------------|
| LadleHandle+LadleBowl | `BrothLadle`（保留 `LadleLiquid`） |
| Meat_Beef/Pork/Chicken（选肉台） | `MeatSlice_*` |
| SeasoningPack_* | 同名料包 Prefab（保留 TMP Label） |
| SharedToppings_Visual | Greens + TomatoWhole + TomatoDiced + WoodEar + QuailEgg |
| 锅内 Topping_* / Meat_* | Greens / TomatoDiced / QuailEgg / WoodEar / MeatSlice_* |

Controller 字段（`ladleVisualRoot`、锚点、`BrothPotVisualController` 食材引用等）经 `SerializedObject` 校验非空。

## 2. 自动化脚本（本地，未强制入库）

- `Automation/Broth_SwapIngredientPrefabs.cs`
- `Automation/Broth_CloneSwappedToIntegration.cs`
- 日志：`G:\RestaurantVirtualTraining_Art\Analysis\BrothIngredients_v01\prefab_swap_log.txt`、`integration_clone_log.txt`

## 3. BrothFlowAutoTest

| 场景 | 轮次 | 结果 |
|------|------|------|
| BrothPrep | 1 | **PASSED**（3 订单全流程 + 错误路径断言） |
| Integration | 1 | **PASSED**（同上） |

未进入第 2/3 修轮（首轮即绿）。

## 4. 入库文件

- `Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity`
- `Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- 本报告

未暂存字体；未推 `master`。

## 5. 备注

- Integration 克隆是为在本功能分支交付「两场景正式视觉」；与 PR #1 接线分支并行，合并时需注意场景冲突。
- 占位替换不改玩法逻辑，仅换视觉与补齐 Integration 侧缺失工位根。
