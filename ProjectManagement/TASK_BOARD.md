# 任务板（TASK_BOARD）

- **更新时间**：2026-12-10（QA-001 综合验收 PASS → 建议合并 PR 栈 #5→#12）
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
| Done | 20 | PM-000～003、PM-005～006、PM-009～012、VISUAL-001～006、UI-001～004、**QA-001** |

---

## 待独立字体提交（门禁备忘）

| 项 | 内容 |
|----|------|
| **文件** | `Assets/Fonts/TMP_MSYH_Dynamic.asset`；`Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` |
| **策略** | **保留、不丢弃**；可查 diff，**不立即提交**；后续任务**不得顺带暂存**；用户确认后再**独立提交** |
| **关联任务** | **PM-008**（Ready） |

---

## In Progress

（当前无；视觉/UI 栈已验收，建议合并 PR 栈后进入 PM-007 或答辩准备）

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

### QA-001 — 视觉与流程总验收（T-34）

| 字段 | 内容 |
|------|------|
| **目标** | 完整 Play Mode + 关键截图；AutoTest 不破坏 |
| **依赖** | VISUAL-002～006、UI-001～004 |
| **状态** | Done |
| **测试状态** | **PASS**（Order/Stock/Broth/Tomato/Noodle AutoTest 全绿） |
| **报告** | `Reports/QA_Visual_Flow_Acceptance_Report.md` |
| **截图** | `Reports/qa-001/` |
| **合并建议** | 建议合并 PR 栈 #5→#12 到 `feature/full-workflow-development`（勿合 master） |

### UI-004 — 暂停与考核成绩卡（T-33）

| 字段 | 内容 |
|------|------|
| **目标** | 暂停菜单与成绩卡动效适度、全中文；数据来自真实训练记录 |
| **依赖** | UI-001 |
| **状态** | Done |
| **报告** | `Reports/UI_Pause_Result_Card_Report.md` |
| **截图** | `Reports/ui-004/` |

### UI-003 — FPS HUD + 任务面板（T-32）

| 字段 | 内容 |
|------|------|
| **目标** | 中文化 HUD；替换英文 WASD/Guide/交互提示 |
| **依赖** | UI-001 |
| **验收** | 训练中 HUD 中文可读；任务/步骤中文 |
| **测试状态** | Play 截图 |
| **状态** | **Done** |
| **报告** | `Reports/UI_HUD_Task_Panel_Report.md` |
| **截图** | `Reports/ui-003/` |

### UI-002 — 模块/订单卡片（T-31）

| 字段 | 内容 |
|------|------|
| **目标** | 模块与订单卡数据来自 SO；中文布局随字长 |
| **依赖** | UI-001 |
| **验收** | 三大模块 + 三订单卡片；Play 截图 |
| **测试状态** | Play 截图 |
| **状态** | **Done** |
| **报告** | `Reports/UI_Module_Order_Cards_Report.md` |
| **截图** | `Reports/ui-002/` |

### UI-001 — 游戏化主菜单（T-30）

| 字段 | 内容 |
|------|------|
| **目标** | UGUI+TMP 游戏化中文主菜单；复用现有导航逻辑 |
| **依赖** | VISUAL-001 |
| **验收** | 首屏中文游戏化；导航仍走 TrainingAppFlowController |
| **测试状态** | Play 截图 |
| **状态** | **Done** |
| **报告** | `Reports/UI_MainMenu_Remaster_Report.md` |
| **截图** | `Reports/ui-001/` |

### VISUAL-006 — 汤底液体与蒸汽 FX（T-29）

| 字段 | 内容 |
|------|------|
| **目标** | 清水/鸡汤/三口味；倒汤水流；气泡蒸汽（Shader/Mesh/粒子） |
| **依赖** | VISUAL-005 |
| **验收** | 非实时流体；URP 保持；Play 截图对比 |
| **测试状态** | 视觉 FX + Play 截图 |
| **状态** | **Done** |
| **报告** | `Reports/Visual_Liquids_Cooking_FX_Report.md` |
| **截图** | `Reports/visual-006/` |

### VISUAL-005 — 汤底锅摆放与把手朝向（T-28）

| 字段 | 内容 |
|------|------|
| **目标** | 锅居中贴合炉面；把手朝操作者；第一人称截图验证 |
| **依赖** | VISUAL-001 度量基线；VISUAL-004 |
| **验收** | 把手中心朝操作者（deltaZ 由 +0.236 → -0.236）；Play 截图 |
| **测试状态** | 视觉校正 + Play 截图 |
| **状态** | **Done** |
| **报告** | `Reports/Visual_Pot_Orientation_Report.md` |
| **截图** | `Reports/visual-005/` |

### VISUAL-004 — 后厨半写实材质灯光（T-27）

| 字段 | 内容 |
|------|------|
| **目标** | Poly Haven 不锈钢/地砖/墙砖/HDRI；改进室内光与反射；不切换 RP |
| **依赖** | VISUAL-002；Art 预下 metal_plate / floor_tiles / kiara_interior |
| **验收** | 半写实墙地背板；Play 对比基线；URP 保持 |
| **测试状态** | 视觉替换 + Play 截图 |
| **状态** | **Done** |
| **报告** | `Reports/Visual_Environment_Materials_Report.md` |
| **截图** | `Reports/visual-004/` |

### VISUAL-003 — 厨具与容器（T-26）

| 字段 | 内容 |
|------|------|
| **目标** | Poly Haven 砧板/塑料盒 + Grab3D 汤勺替换 Cube/Cylinder/自制勺 |
| **依赖** | VISUAL-002 |
| **验收** | 非图元；许可清单；Play 截图；脚本未改 |
| **测试状态** | 视觉替换 |
| **状态** | **Done** |
| **报告** | `Reports/Visual_Props_Utensils_Report.md` |
| **截图** | `Reports/screenshots/visual-003/` |

### VISUAL-002 — 真实食材替换（T-25）

| 字段 | 内容 |
|------|------|
| **目标** | Grab3D 番茄 + Mint 小白菜下载核验、Blender/Unity 替换；Poly Haven 材质预下载 |
| **依赖** | VISUAL-001 |
| **验收** | 许可清单；场景 Visual 节点已换；前后截图；脚本未改 |
| **测试状态** | 视觉替换（AutoTest 待 QA） |
| **状态** | **Done** |
| **报告** | `Reports/Visual_Real_Ingredients_Report.md` |
| **截图** | `Reports/screenshots/visual-002/` |

### VISUAL-001 — 视觉现状审计（T-24）

| 字段 | 内容 |
|------|------|
| **目标** | 只读基线：灰盒/占位食材/材质灯光/液体/UI/英文/锅把手；截图+报告 |
| **依赖** | 整合场景可进入 |
| **验收** | 报告与 7 张基线截图；单写者确认；未改场景 |
| **测试状态** | N/A（只读） |
| **状态** | **Done** |
| **报告** | `Reports/Visual_Baseline_Audit_Report.md` |
| **截图** | `Reports/screenshots/visual-baseline/` |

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
