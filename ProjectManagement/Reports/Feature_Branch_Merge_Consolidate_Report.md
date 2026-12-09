# 功能分支合并巩固报告（T-20 / 阶段 A）

- **时间**：2026-12-09
- **Worker**：本机 Windows（`G:\unity_project\RestaurantVirtualTraining`）
- **目标分支**：`feature/full-workflow-development`
- **约束**：未推/合 `master`；未 force push；未 `reset --hard` / `clean`；未 `git add .`；未暂存两字体 asset
- **工具**：本机无 `gh`，改为本地 `git merge --no-ff` 按序合并对应分支

---

## 1. 合并结果

| 顺序 | 分支 / PR | 方式 | 结果 |
|------|-----------|------|------|
| PR1 | `cursor/integration-station-wiring-4f39`（#1） | 本地 merge | **干净合入** |
| PR2 | `cursor/broth-ingredient-assets-27a8`（#2） | 本地 merge | 冲突仅整合场景 → **保留 ours（PR1 接线+UGUI）**；Prefab/BrothPrep/登记合入 |
| PR3 | `cursor/tomato-dicing-db8b`（#3） | 本地 merge | 冲突仅整合场景 → **保留 ours**；番茄脚本/门控/BrothPrep 合入 |
| PR4 | `cursor/windows-smoke-build-3622`（#4） | 本地 merge | **干净合入**（冒烟构建报告） |

合并后补做：自 BrothPrep **克隆正式汤底工位根**到整合场景，并确认 `TomatoDicing_Station` / 认知面板控制器挂接。

---

## 2. 冲突策略

- 整合场景 YAML 冲突规模大（PR2≈284 markers；PR3≈23 markers）。
- 策略：**保留 PR1 整合接线与培训/考核 UGUI**，食材 Prefab 与番茄逻辑以脚本 + BrothPrep 为权威，再克隆进整合场景。
- 可玩子集保留：鸡汤 / 汤底（含番茄门控）/ 米线 / 主菜单 UGUI / 订单考核。

---

## 3. 编译与 AutoTest（整合场景）

| 项 | 结果 |
|----|------|
| `script recompile` | **0 error**（`compilationFailed=false`） |
| `BrothFlowAutoTest` | **PASSED**（含番茄门控与三订单） |
| `NoodleFlowAutoTest` | **PASSED 18/18** |
| `TomatoDicingFlowAutoTest` | **PASSED** |
| `OrderCompletionAutoTest` | **PASSED**（含 AssetsPresent） |
| `ChickenStockFlowAutoTestV2` | **PASSED** |

说明：PlayMode 需 `set_run_in_background` + `editor set_auto_tick`，否则无焦点时帧停滞导致假超时。

---

## 4. 残留 / 后续

| 项 | 说明 |
|----|------|
| GitHub PR #1–#4 | 远端仍 open；功能已本地并入 feature；可用 GitHub UI 关闭或标已合并 |
| 字体两 asset | 仍脏、未暂存（PM-008） |
| 人工细审 | 按用户要求不阻塞；答辩前建议手点主菜单全按钮 |

---

## 5. Git

| 项 | 值 |
|----|-----|
| 分支 | `feature/full-workflow-development` |
| 合并提交 | 见 `git log`：`合并：…（PR1–PR4）` |
| fetch | 过程中偶发 GitHub 连接重置；以本地已同步分支为准完成合并 |
