# 项目路线图（阶段 1–9）

> 与用户总控对齐。阶段依赖自上而下；未满足交付条件不得宣称该阶段 Done。  
> 更新约定：阶段状态变更时同步 `TASK_BOARD.md`。

## 总览

| 阶段 | 名称 | 依赖 | 状态（2026-12-09） |
|------|------|------|-------------------|
| 1 | 项目管理框架 | 无 | **Done**（文档与目录骨架已落地，未入库） |
| 2 | Git 基线确认 | 阶段 1 文档可读 | **Blocked / 等待用户确认** |
| 3 | 工具链与 MCP 就绪 | 阶段 2 基线策略明确（至少允许功能分支） | **Blender MCP Done**（见 `Reports/Blender_MCP_Connectivity_Report.md`）；Git 基线仍 Blocked |
| 4 | 厨房环境与交互基线巩固 | 阶段 3 | 部分已完成，待登记验收 |
| 5 | 米线煮制与出餐模块 | 阶段 4 | 原型已存在，待验收闭环 |
| 6 | 鸡汤预制模块 | 阶段 4 | OpenTop 等未推送，待确认 |
| 7 | 汤底制作与食材模块 | 阶段 5–6 可并行开发约束 | BrothPrep 未跟踪，待验收 |
| 8 | 全流程整合与培训/考核 | 阶段 5–7 | Backlog |
| 9 | Windows 构建与答辩交付 | 阶段 8 | Backlog |

---

## 阶段 1 — 项目管理框架

**目标**：建立可恢复的项目文档与自动化目录、Cursor Rules、任务板。

**依赖**：无。

**交付条件**：

- `ProjectManagement/` 核心 MD 齐全且中文可读。
- `Automation/` 子目录（Scripts / AssetPipeline / Blender / Unity / QA / Reports）存在。
- `ThirdPartyNotices/`、`Builds/` 存在。
- `.cursor/rules` 含架构、场景 Prefab 保护、Blender、QA、Git、许可证规则（不覆盖已有有效规则）。
- Unity CLI `--help` 能力快照写入 `Reports/`。

---

## 阶段 2 — Git 基线确认

**目标**：用户确认未推送提交、工作区脏文件、未跟踪 BrothPrep、Art 目录策略；之后方可推送 / 入库。

**依赖**：阶段 1；`Reports/Git_Preflight_Report.md`。

**交付条件**：

- 用户对 Preflight §10 四项清单给出明确答复。
- 约定：不推未审 `master`、不强推、功能分支开发。
- 基线处理方案写入 TASK_BOARD（保留 / 提交 / 迁分支 / 暂不入库）。

---

## 阶段 3 — 工具链与 MCP 就绪

**目标**：Blender 5.2.5 + MCP、Unity Editor/CLI/MCP 在本机 Worker 可用；配置发现与真实连通区分清楚。

**依赖**：阶段 2 至少允许在安全前提下开功能分支继续开发。

**交付条件**：

- `BLENDER_PATH` 指向 `G:\Blender\blender5.2\blender.exe`；只读 MCP/CLI 能回报版本。
- Unity CLI / MCP `namespaceStatus` 记录在报告中；失败时标明 CLI 过渡路径。
- 不覆盖已有 `.blend`。

---

## 阶段 4 — 厨房环境与交互基线巩固

**目标**：第一人称、通用交互、厨房灰盒/环境可演示且有登记。

**依赖**：阶段 3。

**交付条件**：

- 关键场景/Prefab 在 `ASSET_REGISTRY` 登记。
- 不覆盖已验收 Prototype；新工作用独立场景副本。
- 交互射线 / 提示 UI 回归通过（测试等级 B/C）。

---

## 阶段 5 — 米线煮制与出餐模块

**目标**：网篮升降、煮制、倾倒装碗培训闭环可教可测。

**依赖**：阶段 4。

**交付条件**：

- 指定 Prototype 场景 Play Mode 走通主路径。
- AutoTest 或等价清单记录在 `Reports/`。
- Prefab 源资产未经授权不 Apply 覆盖。

---

## 阶段 6 — 鸡汤预制模块

**目标**：敞口熬煮鸡汤预制流程稳定（OpenTop 为当前方向）。

**依赖**：阶段 4；与阶段 5 可并行但共享场景时需副本隔离。

**交付条件**：

- OpenTop（或指定正式场景）流程闭环 + 自动化/人工验收。
- 未用户确认前，相关未推送提交不进 `origin/master`。

---

## 阶段 7 — 汤底制作与食材模块

**目标**：订单驱动的汤底调制、调料/肉菜/浇头交互。

**依赖**：阶段 5–6 的交互约定；资产入库需阶段 2 确认。

**交付条件**：

- 独立 BrothPreparation Prototype 验收。
- 资产许可证与登记表完整。
- 不覆盖米线/鸡汤已验收场景。

---

## 阶段 8 — 全流程整合与培训/考核

**目标**：整合场景串联岗位流程；培训模式与考核模式可切换；UGUI 完整。

**依赖**：阶段 5–7。

**交付条件**：

- **独立整合场景副本**（禁止覆盖已验收 Prototype）。
- 培训引导与考核评分可演示。
- 测试等级 D–F 通过记录。

---

## 阶段 9 — Windows 构建与答辩交付

**目标**：Windows 可执行程序、发布说明、第三方声明齐备。

**依赖**：阶段 8。

**交付条件**：

- `Builds/` 产出可运行 Demo（路径与版本写入 `RELEASE_HISTORY`）。
- `ThirdPartyNotices/` 与 `ASSET_REGISTRY` 一致。
- 答辩演示脚本 / 报告就绪。
