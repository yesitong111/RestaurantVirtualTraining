# 任务板（TASK_BOARD）

- **更新时间**：2026-12-09（T-20 合并巩固 + 认知模块 + 演示打磨）
- **约定**：每任务含编号、目标、依赖、验收、测试状态；状态栏：Backlog / Ready / In Progress / Testing / Blocked / Done。
- **关联**：`PROJECT_ROADMAP.md`、`Reports/Git_Preflight_Report.md`、`docs/git-baseline-decisions.md`（用户已确认）
- **当前分支**：`feature/full-workflow-development`（禁止推/合 `origin/master`，未经另批）

---

## 摘要

| 状态 | 数量 | 任务编号 |
|------|------|----------|
| Blocked | 0 | — |
| In Progress | 0 | — |
| Ready | 1 | PM-008 |
| Backlog | 1 | PM-007 |
| Testing | 1 | PM-004 |
| Done | 10 | PM-000、PM-001、PM-002、PM-003、PM-005、PM-006、PM-009、PM-010、PM-011、PM-012 |

---

## 待独立字体提交（门禁备忘）

| 项 | 内容 |
|----|------|
| **文件** | `Assets/Fonts/TMP_MSYH_Dynamic.asset`；`Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` |
| **策略** | **保留、不丢弃**；可查 diff，**不立即提交**；后续任务**不得顺带暂存**；用户确认后再**独立提交** |
| **关联任务** | **PM-008**（Ready） |

---

## In Progress

（当前无）

---

## Blocked

（当前无）

---

## Ready

### PM-008 — 字体两文件独立提交（待用户确认）

| 字段 | 内容 |
|------|------|
| **目标** | 在用户确认 diff 后，仅提交上述两字体 asset，不夹带其他改动 |
| **依赖** | 用户审阅工作区字体 diff |
| **验收** | 单独 Commit；`git show --stat` 仅两文件；任务板备忘关闭 |
| **测试状态** | 未开始 |
| **状态** | **Ready** |

---

## Testing

### PM-004 — 汤底制作模块验收与入库策略（阶段 7）

| 字段 | 内容 |
|------|------|
| **目标** | BrothPreparation Prototype 依赖/meta/编译/`BrothFlowAutoTest`；通过后精准入库；待人工验收 |
| **依赖** | PM-001 Done；功能分支已建立 |
| **验收** | 自动测试已通过并已入库；**待人工验收**闭环演示（用户要求不因人工细审停顿） |
| **测试状态** | **PASS**（合并后整合场景 BrothFlowAutoTest 仍 PASS） |
| **状态** | **Testing / 待人工验收** |

---

## Backlog

### PM-007 — Windows 可执行与答辩交付（阶段 9）

| 字段 | 内容 |
|------|------|
| **目标** | 构建 Windows 程序，完善 `RELEASE_HISTORY` 与 `ThirdPartyNotices` |
| **依赖** | PM-006 |
| **验收** | `Builds/` 可运行；发布记录与资产登记一致 |
| **测试状态** | 冒烟构建报告已有（PR4）；正式交付构建未做 |
| **状态** | Backlog |

---

## Done

### PM-012 — 认知模块与操作说明 + 演示打磨（T-20 B/C）

| 字段 | 内容 |
|------|------|
| **目标** | 充实食材/设备认知与操作说明；默认主菜单；修 CS1061/OrderCompletion；最小反馈 |
| **验收** | 报告齐；主菜单可进认知/说明；AutoTest 全绿 |
| **测试状态** | **PASS**（Broth/Noodle/Tomato/Order/Stock） |
| **状态** | **Done** |
| **报告** | `Reports/Cognition_Module_Report.md`；`Reports/Demo_Prototype_Polish_Report.md` |

### PM-011 — 功能分支合并巩固（T-20 A）

| 字段 | 内容 |
|------|------|
| **目标** | 按序合并 PR1–PR4 入 `feature/full-workflow-development`；冲突保留整合接线；recompile + AutoTest |
| **验收** | 四分支合入；测试可跑项 PASS；报告归档 |
| **测试状态** | **PASS** |
| **状态** | **Done** |
| **报告** | `Reports/Feature_Branch_Merge_Consolidate_Report.md` |

### PM-006 — 全流程整合场景（阶段 8）

| 字段 | 内容 |
|------|------|
| **目标** | 独立整合场景串联米线 / 鸡汤 / 汤底；培训+考核 UGUI |
| **已完成** | 工位接线、正式食材 Prefab、番茄切配、主菜单/HUD/订单考核、认知与操作说明 |
| **验收** | 整合场景可演示闭环；AutoTest 套件 PASS |
| **测试状态** | **PASS**（2026-12-09 合并后复测） |
| **状态** | **Done**（雏形可演示；细审与正式打包见 PM-004/PM-007） |
| **报告** | `Reports/Integration_Station_Wiring_Report.md` 等 |

### PM-010 — 米线装碗状态审计与 NoodleReady 接线（T-11）

| 字段 | 内容 |
|------|------|
| **状态** | **Done** |
| **报告** | `Reports/Noodle_Serving_State_Audit_Report.md` |

### PM-009 — 鸡汤汤底真实联动（StockReady）

| 字段 | 内容 |
|------|------|
| **状态** | **Done** |
| **报告** | `Reports/StockReady_Broth_Link_Report.md` |

### PM-005 — 鸡汤 OpenTop / 厨房灰盒基线处置（阶段 6）

| 字段 | 内容 |
|------|------|
| **状态** | **Done** |
| **报告** | `Reports/OpenTop_ChickenStock_Regression_Report.md` |

### PM-001 — Git 审计确认（阶段 2）

| 字段 | 内容 |
|------|------|
| **状态** | **Done**（2026-12-09 用户确认） |

### PM-000 — Git 阶段 0 只读 Preflight

| 字段 | 内容 |
|------|------|
| **状态** | **Done** |

### PM-002 — 项目管理框架落地（阶段 1）

| 字段 | 内容 |
|------|------|
| **状态** | **Done** |

### PM-003 — Blender MCP 连通（阶段 3）

| 字段 | 内容 |
|------|------|
| **状态** | **Done** |
