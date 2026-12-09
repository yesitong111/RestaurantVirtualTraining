# 鸡汤汤底真实联动报告（T-10 / PM-009）

- **时间**：2026-12-09
- **Worker**：yesitong（本机，禁止 Cloud）
- **分支**：`feature/full-workflow-development`

---

## 1. 目标与结论

| 项 | 结果 |
|----|------|
| 取消生产对 `debugStartWithStockReady=true` 的依赖 | **完成**（代码默认 `false`；Broth 原型场景序列化为 `0`） |
| 接入真实 `stockController.IsStockReady` | **完成**（`IsStockReady` 主路径读 V2；AutoTest 绑定/强制就绪） |
| 保留 debug 开关 | **完成**（Inspector + `SetDebugStartWithStockReady`；AutoTest 断言旁路） |
| 测试 | **PASS**（BrothFlowAutoTest + OpenTop 回归） |

---

## 2. 代码 / 场景变更

| 文件 | 变更 |
|------|------|
| `BrothPreparationController.cs` | 默认 `debugStartWithStockReady=false`；新增 `SetDebugStartWithStockReady` / `SetStockController` / `StockController` |
| `ChickenStockPreparationControllerV2.cs` | 新增 `DebugForceStockReady()`（联调/自动化跳过熬煮，标记真实 StockReady） |
| `BrothFlowAutoTest.cs` | 主路径：debug 关 + 绑定 V2 + `DebugForceStockReady`；覆盖缺汤拒绝与 debug 旁路 |
| `BrothPreparation_TrainingPrototype.unity` | `debugStartWithStockReady: 0`；`stockController` 仍可为空（运行时 Find / AutoTest 注入） |

**未改**：OpenTop 正式熬煮语义；字体两 asset。

---

## 3. 测试结果

| 步骤 | 结果 |
|------|------|
| `unity recompile` | errors=0（既有 CS0618 warnings，与本改动无关） |
| PlayMode `BrothFlowAutoTest.RunAll` | **PASSED**（2026-12-09T11:00:20Z） |
| 新增断言 | RealPathNotReady / RealPathStockReady / StockClearedNotReady / DebugBypassReady / DebugBypassScoop 均 [PASS] |
| 原有断言 | 三订单快乐路径 + Reject* 全部 [PASS] |
| `ChickenStockFlowAutoTestOpenTop.RunFlow` | **PASSED**（联动后回归，2026-12-09T11:02:04Z） |
| Console error | **0** |
| 修复轮次 | **0** |

---

## 4. 使用说明

- **生产 / 联调**：关闭 debug；场景中放置或引用 `ChickenStockPreparationControllerV2`（或同场景 Find）；鸡汤达 StockReady 后方可舀汤。
- **单模块汤底演示**：Inspector 勾选 `debugStartWithStockReady` 即可跳过鸡汤工位。
- **全场景串联**（OpenTop + Broth 同场景）仍属 PM-006；本任务完成门控 API 与汤底侧真实读取。

---

## 5. Git

| 项 | 值 |
|----|-----|
| 暂存 | 精准路径（脚本 3 + Broth 场景 1 + 本报告 + TASK_BOARD） |
| 排除 | 两字体；`Automation/` 临时脚本；其他未跟踪文档 |
| 推送 | 仅 `origin/feature/full-workflow-development` |
