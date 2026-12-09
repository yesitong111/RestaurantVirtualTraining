# 任务板（TASK_BOARD）

- **更新时间**：2026-12-09（订单完成 OrderCompleted + 考核评分规则落地；PM-006 待人工验收）
- **约定**：每任务含编号、目标、依赖、验收、测试状态；状态栏：Backlog / Ready / In Progress / Testing / Blocked / Done。
- **关联**：`PROJECT_ROADMAP.md`、`Reports/Git_Preflight_Report.md`、`docs/git-baseline-decisions.md`（用户已确认）
- **当前分支**：`feature/full-workflow-development`（禁止推/合 `origin/master`，未经另批）；工位接线 PR 分支 `cursor/integration-station-wiring-4f39`

---

## 摘要

| 状态 | 数量 | 任务编号 |
|------|------|----------|
| Blocked | 0 | — |
| In Progress | 0 | — |
| Ready | 1 | PM-008 |
| Backlog | 1 | PM-007 |
| Testing | 2 | PM-004、PM-006（B1–B4 + OrderCompleted/考核评分，待人工验收） |
| Done | 7 | PM-000、PM-001、PM-002、PM-003、PM-005、PM-009、PM-010 |

---

## 待独立字体提交（门禁备忘）

| 项 | 内容 |
|----|------|
| **文件** | `Assets/Fonts/TMP_MSYH_Dynamic.asset`；`Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` |
| **策略** | **保留、不丢弃**；可查 diff，**不立即提交**；后续任务**不得顺带暂存**；用户确认后再**独立提交** |
| **工作区 diff 摘要（未暂存）** | 合计约 +4964 / −2861；`TMP_MSYH_Dynamic` 主要为 `m_CharacterTable` / glyph 动态填充与 atlas 相关字段变更（+4955/−2798）；Fallback 主要为 `m_GlyphTable` 清空及少量 Texture2D 元数据（+9/−63） |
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
| **依赖** | 用户审阅工作区字体 diff；PM-004 入库完成后仍保留脏状态亦可 |
| **验收** | 单独 Commit；`git show --stat` 仅两文件；任务板备忘关闭 |
| **测试状态** | 未开始（先 diff 摘要已记入上方） |
| **状态** | **Ready** |

---

## Testing

### PM-006 — 全流程整合场景（阶段 8）— B1–B4 + 订单考核，待人工验收

| 字段 | 内容 |
|------|------|
| **目标** | 独立整合场景串联米线 / 鸡汤 / 汤底；培训+考核 UGUI |
| **依赖** | PM-004、PM-005、米线模块验收（T-11 审计已完成） |
| **已完成** | 骨架；鸡汤/汤底接线；`requireBrothReady`；培训 UGUI；`OrderCompleted`（汤底+米线+装碗）；可配置考核评分 SO |
| **仍待** | 人工整链点触与答辩演示润色 |
| **验收** | recompile 0；StockV2 / Broth / Noodle 18/18 / OrderCompletion AutoTest PASS |
| **测试状态** | **PASS（自动项）**（2026-12-09） |
| **状态** | **Testing / 待人工验收** |
| **报告** | `Reports/Integration_Scene_Bootstrap_Report.md`；`Reports/Integration_Station_Wiring_Report.md`；`Reports/Integration_Training_UGUI_Report.md`；`Reports/OrderCompleted_Assessment_Report.md` |

### PM-004 — 汤底制作模块验收与入库策略（阶段 7）

| 字段 | 内容 |
|------|------|
| **目标** | BrothPreparation Prototype 依赖/meta/编译/`BrothFlowAutoTest`；通过后精准入库（禁止 `git add .`）；待人工验收 |
| **依赖** | PM-001 Done；功能分支已建立 |
| **验收** | 自动测试已通过并已入库功能分支；**待人工验收**闭环演示 |
| **测试状态** | **PASS**（2026-12-09）：`unity recompile` 0 errors；PlayMode `BrothFlowAutoTest.RunAll` 全部 [PASS] |
| **状态** | **Testing / 待人工验收** |
| **入库范围** | 80 个 BrothPrep 相关文件 + ProjectManagement 文档更新；**排除**字体两 asset |

---

## Backlog

### PM-007 — Windows 可执行与答辩交付（阶段 9）

| 字段 | 内容 |
|------|------|
| **目标** | 构建 Windows 程序，完善 `RELEASE_HISTORY` 与 `ThirdPartyNotices` |
| **依赖** | PM-006 |
| **验收** | `Builds/` 可运行；发布记录与资产登记一致 |
| **测试状态** | 未开始 |
| **状态** | Backlog |

---

## Done

### PM-010 — 米线装碗状态审计与 NoodleReady 接线（T-11）

| 字段 | 内容 |
|------|------|
| **目标** | 审计 Cooking/Serving 完成状态与 BrothReady/NoodleReady 缺口；小修+AutoTest |
| **依赖** | 功能分支；既有米线原型 |
| **验收** | 审计报告；`IsNoodleReady`/`OnNoodleReady`；可选 Broth 门控；`NoodleFlowAutoTest` PASS |
| **测试状态** | **PASS**（2026-12-09）：recompile 0 errors；Serving 原型 18/18 |
| **状态** | **Done** |
| **报告** | `Reports/Noodle_Serving_State_Audit_Report.md` |

### PM-009 — 鸡汤汤底真实联动（StockReady）

| 字段 | 内容 |
|------|------|
| **目标** | 取消生产对 `debugStartWithStockReady=true` 的依赖；接入真实 `IsStockReady`；保留 debug 开关 |
| **依赖** | PM-005 Done；PM-004 已入库 |
| **验收** | `BrothFlowAutoTest` + OpenTop 回归通过；报告已归档 |
| **测试状态** | **PASS**（2026-12-09）：recompile 0 errors；BrothFlowAutoTest 全 [PASS]（含 RealPath* / DebugBypass*）；OpenTop 回归 PASS |
| **状态** | **Done** |
| **报告** | `Reports/StockReady_Broth_Link_Report.md` |

### PM-005 — 鸡汤 OpenTop / 厨房灰盒基线处置（阶段 6）

| 字段 | 内容 |
|------|------|
| **目标** | 功能分支已含基线提交；OpenTop AutoTest 在功能分支可重跑 |
| **依赖** | PM-001 Done；`feature/full-workflow-development` |
| **验收** | `ChickenStockFlowAutoTestOpenTop` 全断言 PASS；报告已归档 |
| **测试状态** | **PASS**（2026-12-09）：`unity recompile` 0 errors；PlayMode OpenTop `RunFlow` 全部 [PASS]；Console error=0 |
| **状态** | **Done** |
| **报告** | `Reports/OpenTop_ChickenStock_Regression_Report.md` |

### PM-001 — Git 审计确认（阶段 2）— **已解除阻塞**

| 字段 | 内容 |
|------|------|
| **目标** | 用户确认 Git Preflight 基线后再允许推送 / 入库 / 清理策略 |
| **依赖** | `Reports/Git_Preflight_Report.md`；用户确认全文 `docs/git-baseline-decisions.md` |
| **验收** | 四项待确认均有明确答复（见下） |
| **测试状态** | N/A |
| **状态** | **Done**（2026-12-09 用户确认） |

**确认结论摘要：**

1. 保留未推送 `9025331`、`3af645c`；不删不重写；不推 `origin/master`；以本地 master HEAD 为基线建 `feature/full-workflow-development`。
2. 字体两文件保留、不丢弃；先查 diff 不立即提交；记入本板「待独立字体提交」。
3. BrothPrep 全部保留；功能分支上编译/AutoTest 通过后独立中文 Commit；失败最多修 3 轮。
4. Art 目录 `G:\RestaurantVirtualTraining_Art` 仓外刻意保持；不建第二仓；Unity Git 推送不备份 `.blend`；暂不 LFS。

### PM-000 — Git 阶段 0 只读 Preflight

| 字段 | 内容 |
|------|------|
| **目标** | 只读审计 status / ahead commits / diff / untracked / Unity vs Art 仓 / remote 认证 |
| **依赖** | 无 |
| **验收** | `ProjectManagement/Reports/Git_Preflight_Report.md` 已存在 |
| **测试状态** | 只读完成 |
| **状态** | **Done** |

### PM-002 — 项目管理框架落地（阶段 1）

| 字段 | 内容 |
|------|------|
| **目标** | 补全 `ProjectManagement/`、`Automation/`、`ThirdPartyNotices/`、`Builds/`、`.cursor/rules` |
| **依赖** | 无 |
| **验收** | 核心 MD 齐全；目录骨架存在 |
| **测试状态** | A 已通过 |
| **状态** | **Done**（2026-12-09） |

### PM-003 — Blender MCP 连通（阶段 3）

| 字段 | 内容 |
|------|------|
| **目标** | Blender 5.2.5 MCP/CLI 只读验收 |
| **依赖** | 无阻碍本机工具调试 |
| **验收** | `Reports/Blender_MCP_Connectivity_Report.md` PASS |
| **测试状态** | 只读 MCP PASS |
| **状态** | **Done** |
