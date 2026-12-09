# 米线装碗状态审计报告（T-11）

- **时间**：2026-12-09
- **Worker**：yesitong（本机，禁止 Cloud）
- **分支**：`feature/full-workflow-development`

---

## 1. 目标与结论

| 项 | 结果 |
|----|------|
| 审计 `NoodleCookingPrototype` / `NoodleServingPrototype` 完成状态名 | **完成** |
| 核查 Controller 是否能接收 `BrothReady` / `NoodleReady` | **完成**（缺口明确） |
| 缺口列表 | **见 §4** |
| 小修 | 见同提交：显式 `IsNoodleReady`/`OnNoodleReady`、可选 BrothReady 门控、`NoodleFlowAutoTest` |
| 测试 | 以本报告后续「测试结果」为准 |

**一句话结论**：煮制闭环状态齐全且装碗可消费「煮熟+升起」条件；但工程内**没有名为 `NoodleReady` 的正式状态**，装碗侧**完全不读 `BrothReady`**，跨岗位串联尚未接线。

---

## 2. 场景职责对照

| 场景 | 路径 | Player/HUD/EventSystem | 煮制 | 装碗 | 汤底/鸡汤 |
|------|------|------------------------|------|------|-----------|
| NoodleCookingPrototype | `Assets/Scenes/Prototype/NoodleCookingPrototype.unity` | 有（单 Player + Camera + HUD + EventSystem） | 有 `NoodleBasketCookingController` | **无** `NoodleServing*` | 无 |
| NoodleServingPrototype | `Assets/Scenes/Prototype/NoodleServingPrototype.unity` | 有 | 有（已序列化引用） | 有 `NoodleServingController` + `NoodleServingStationInteractable` | 无 |
| KitchenEnvironment_BlockoutPrototype | `Assets/Scenes/Prototype/KitchenEnvironment_BlockoutPrototype.unity` | 有（含 CharacterController） | 有 | 有 | **无** Broth/ChickenStock Controller |

Cooking 原型止于煮熟；Serving / Blockout 在同一场景内完成煮→倒；均不包含汤底/鸡汤岗位。

---

## 3. 完成状态名与事件

### 3.1 煮制 `NoodleBasketCookingController.NoodleCookState`

| 状态 | 含义 | 出口条件（摘要） |
|------|------|------------------|
| `Empty` | 空篮 | Raised 时装入浸泡米线 → `Soaked` |
| `Soaked` | 已装生/泡米线 | 热水 `WaterState.Ready` 且降下 → 开始 `Cooking` |
| `Cooking` | 计时中 | 满时长 → `Cooked`（触发 `OnCookingCompleted`） |
| `Cooked` | 煮熟（篮内熟米线可见） | 升起后可供装碗；装碗复位后回 `Empty` |

**出餐就绪谓词（既有）**：`IsReadyToServe`  
= 未装碗锁定 **且** `CookState == Cooked` **且** 网篮 `BasketState.Raised`。

> 审计命名：工程文档/联调口语中的 **`NoodleReady` ≠ 现成枚举项**；语义上应对齐 `IsReadyToServe`（煮熟 + 升起 + 未锁定），而非单纯 `Cooked`（可能仍在水中）。

### 3.2 装碗 `NoodleServingController`（布尔机，无独立枚举）

| 标志 / 谓词 | 含义 |
|-------------|------|
| `IsServing` | 倾倒协程进行中 |
| `HasServedInBowl` | 本局至少完成过一次装碗 |
| `CanStartServing` | 可启动倾倒（原依赖 `cookingController.IsReadyToServe`） |
| `OnServingStarted` / `OnServingCompleted` | 装碗起止事件 |

交互入口：`NoodleServingStationInteractable` 在 `CanStartServing` 时按 E 调用 `StartServing()`。

### 3.3 汤底侧（对照，非本场景组件）

`BrothPreparationState.BrothReady` + `BrothPreparationController.OnBrothReady` / `onBrothReadyUnity` 已在汤底模块存在；米线场景**未引用**该 Controller。

---

## 4. 能否接收 BrothReady / NoodleReady（缺口列表）

| # | 缺口 | 严重度 | 说明 |
|---|------|--------|------|
| G1 | **无正式 `NoodleReady` 状态名** | 中 | 仅有 `Cooked` + `IsReadyToServe`；跨模块联调/报告易歧义 |
| G2 | **装碗不接收 `BrothReady`** | 高 | `NoodleServingController` 无汤底引用；`CanStartServing` 不检查 `BrothPreparationState.BrothReady` |
| G3 | **煮制不订阅汤底事件** | 中 | 煮面与汤底并行无门控；整合场景需明确先后/并行策略 |
| G4 | **Cooking 原型无装碗出口** | 低 | 设计如此；闭环验收应以 Serving / 整合场景为准 |
| G5 | **无米线专用 AutoTest** | 中 | 仅有 Broth/ChickenStock AutoTest；煮→装碗缺回归护栏 |
| G6 | **Blockout 无鸡汤/汤底骨架** | 高（整合） | 灰盒已有米线+水系统，但缺 Broth/Stock Controller 与订单 SO 接入点 |
| G7 | **`OnCookingCompleted` ≠ 可装碗** | 低 | 事件在仍 `Lowered` 时触发；真正可倒需再升起；勿把该事件当 `NoodleReady` |

---

## 5. 建议接线（本任务已做的小而安全部分）

| 变更 | 目的 | 兼容性 |
|------|------|--------|
| `IsNoodleReady` 别名 + `OnNoodleReady`（升起且 Cooked 时） | 统一联调命名 | 不改既有状态机 |
| 装碗可选 `requireBrothReady` + `brothController` | 可接收 BrothReady；默认关闭 | Serving/Cooking 原型行为不变 |
| `NoodleFlowAutoTest` | 煮→升起→装碗回归 | 挂在 Serving 原型或整合场景，`runOnStart=false` |

**未做（留给整合/后续）**：把汤底交互物与锅具几何并入同一场景、强制装碗前必须 BrothReady、培训/考核 UGUI 全流程。

---

## 6. 测试结果

| 步骤 | 结果 |
|------|------|
| `unity recompile` | **errors=0**（既有 CS0618 warnings，与本改动无关） |
| PlayMode `NoodleFlowAutoTest.RunAll`（`NoodleServingPrototype`） | **PASSED**（2026-12-09）：18/18 `[PASS]` |
| 断言覆盖 | 控制器在场、Broth 门控开关、WaterReady、Soaked→Cooked、Lowered 非 NoodleReady、`IsNoodleReady`/`OnNoodleReady`、装碗完成、复位 Empty |
| 修复轮次 | **0**（首轮通过） |

---

## 7. Git

| 项 | 值 |
|----|-----|
| 分支 | `feature/full-workflow-development` |
| Commit | `5bb442a`（审计 + NoodleReady 接线 + AutoTest） |
| 推送 | `origin/feature/full-workflow-development`（`c842428..5761aa8`，含后续整合提交） |
| 排除 | 两字体 asset；禁止 `git add .` / force / reset / clean / 推 master |
