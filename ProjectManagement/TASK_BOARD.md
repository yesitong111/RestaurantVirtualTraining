# 任务板（TASK_BOARD）

- **更新时间**：2026-12-10（Unlock 尝试：≥1k 灯箱衍生物+室外景；**仍 BLOCKED**；T-51 FAIL；PR #15 base=feature）
- **约定**：每任务含编号、目标、依赖、验收、测试状态；状态栏：Backlog / Ready / In Progress / Testing / Blocked / Done。
- **关联**：`PROJECT_ROADMAP.md`、`Reports/Git_Preflight_Report.md`、`docs/git-baseline-decisions.md`（用户已确认）
- **当前分支**：`feature/full-workflow-development`（禁止推/合 `origin/master`，未经另批）

---

## 摘要

| 状态 | 数量 | 任务编号 |
|------|------|----------|
| Blocked | 0 | — |
| In Progress | 2 | **STORE-QUAL（T-45）**、VISUAL-004 |
| Ready | 1 | PM-008 |
| Backlog | 7 | PM-007、VISUAL-005～006、UI-001～004、QA-001 |
| Testing | 1 | PM-004 |
| Done | 22 | …、STORE-001～**006**、**008**、**010**、**T-46** |

---

## 待独立字体提交（门禁备忘）

| 项 | 内容 |
|----|------|
| **文件** | `Assets/Fonts/TMP_MSYH_Dynamic.asset`；`Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` |
| **策略** | **保留、不丢弃**；可查 diff，**不立即提交**；后续任务**不得顺带暂存**；用户确认后再**独立提交** |
| **关联任务** | **PM-008**（Ready） |

---

## In Progress

### STORE-QUAL — 门店质量全面优化（T-45）

| 字段 | 内容 |
|------|------|
| **目标** | 以真店影像为准，将空盒+乱摆+半透明 UI 提升为产品级视觉；以 Unity 运行画面验收 |
| **子任务** | T-46 审计 → T-47 模型 → T-48 空间 → T-49 材质灯 → T-50 UI → T-51 验收 |
| **依赖** | StoreReference / Bible / 布局分析；单一场景写入者 |
| **验收** | 空盒/0.2 倍缩小/半透明方框 UI 均不算过；须看运行画面 |
| **测试状态** | P0 结构 **B PASS**；**P1 可读性改善、产品视觉诚实 FAIL**；T-49/50→P2/P3；T-51 **未 PASS** |
| **状态** | **In Progress**（P1 过可读性改善门 → 进入 P2 材质） |
| **报告** | `Reports/P0_Shell_Remaster_20261214/`；`Reports/P1_Readability_20261214/`；`Reports/Scene_Visual_Optimization_Report.md` |

### VISUAL-004 — 后厨半写实材质灯光（T-27）

| 字段 | 内容 |
|------|------|
| **目标** | 不锈钢/瓷砖/地面/HDRI；合理厨房细节；非卡通堆砌 |
| **依赖** | VISUAL-002；Art 已预下 Poly Haven metal_plate / floor_tiles / kiara_interior |
| **验收** | 半写实观感；非卡通堆砌；对比截图 |
| **测试状态** | 未开始 |
| **状态** | **In Progress**（与 T-45/T-49 对齐；场景写权限以 STORE-QUAL 单一写入者为准） |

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

### VISUAL-005 — 汤底锅摆放与把手朝向（T-28）

| 字段 | 内容 |
|------|------|
| **目标** | 锅居中贴合炉面；把手朝操作者；第一人称截图验证 |
| **依赖** | VISUAL-001 度量基线 |
| **状态** | Backlog |

### VISUAL-006 — 汤底液体与蒸汽 FX（T-29）

| 字段 | 内容 |
|------|------|
| **目标** | 清水/鸡汤/三口味；倒汤水流；气泡蒸汽（Shader/Mesh/粒子） |
| **依赖** | VISUAL-005 |
| **状态** | Backlog |

### UI-001 — 游戏化主菜单（T-30）

| 字段 | 内容 |
|------|------|
| **目标** | UGUI+TMP 游戏化中文主菜单；复用现有导航逻辑 |
| **依赖** | VISUAL-001 |
| **状态** | Backlog |

### UI-002 — 模块/订单卡片（T-31）

| 字段 | 内容 |
|------|------|
| **目标** | 模块与订单卡数据来自 SO；中文布局随字长 |
| **依赖** | UI-001 |
| **状态** | Backlog |

### UI-003 — FPS HUD + 任务面板（T-32）

| 字段 | 内容 |
|------|------|
| **目标** | 中文化 HUD；替换英文 WASD/Guide/交互提示 |
| **依赖** | UI-001 |
| **状态** | Backlog |

### UI-004 — 暂停与考核成绩卡（T-33）

| 字段 | 内容 |
|------|------|
| **目标** | 暂停菜单与成绩卡动效适度、全中文 |
| **依赖** | UI-001 |
| **状态** | Backlog |

### QA-001 — 视觉与流程总验收（T-34）

| 字段 | 内容 |
|------|------|
| **目标** | 完整 Play Mode + 全套对比截图；AutoTest 不破坏 |
| **依赖** | VISUAL-002～006、UI-001～004 |
| **状态** | Backlog |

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

### STORE-010 — 门店还原对照验收（T-44）

| 字段 | 内容 |
|------|------|
| **目标** | 按 Reference/布局对照验收家具·材质·设备落位；标明通过/部分/豁免 |
| **依赖** | STORE-008 |
| **验收** | 对照表 + Play 截图抽检；不声称 1:1 开间 |
| **测试状态** | 等级 B；清单完成 |
| **状态** | **Done**（2026-12-10） |
| **报告** | `Reports/Store_Acceptance_Checklist_Report.md` |

### STORE-008 — 整合场景门店还原（单一场景写入）

| 字段 | 内容 |
|------|------|
| **目标** | 家具/环境材质/厨房设备按布局放入整合场景；通行·不穿模·工位可达；Play 截图 |
| **依赖** | STORE-003～006；视觉 Agent idle |
| **验收** | `StoreRestore_Root` 落位；CLEARANCE_OK；截图；中文报告 |
| **测试状态** | 等级 B；Console Error=0 |
| **状态** | **Done**（2026-12-10） |
| **场景** | `Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`（未建副本） |
| **报告** | `Reports/Store_Scene_Restore_Report.md` |

### STORE-006 — 食材去金属化（青菜/番茄/木耳/肉）

| 字段 | 内容 |
|------|------|
| **目标** | 调低青菜/番茄/木耳/肉材质金属度；木耳保持薄片卷曲（≠蘑菇）；不抢写整合场景 |
| **依赖** | STORE-005；既有 Ingredients Prefab |
| **验收** | `_Metallic≈0`、有机粗糙度；木耳拓扑非蘑菇；登记/报告 |
| **测试状态** | `STORE006_DEMETAL_OK`；WOODEAR_PASS；等级 A–B |
| **状态** | **Done**（2026-12-10） |
| **报告** | `Reports/Store_Ingredient_Demetal_Report.md` |

### STORE-005 — 后厨主设备匹配（不写整合场景）

| 字段 | 内容 |
|------|------|
| **目标** | 按 Reference 匹配双头电磁炉/煮槽/工作台/汤锅等；许可→Art→Blender→Unity Prefab；复用已合格模型 |
| **依赖** | STORE-004 |
| **验收** | 10 Prefab+Collider；复用表；登记/匹配表/报告；未进整合场景 |
| **测试状态** | `STORE005_IMPORT_OK` |
| **状态** | **Done**（2026-12-10） |
| **报告** | `Reports/Store_KitchenEquip_Match_Report.md` |
| **Prefab** | `Assets/Art/Models/Store/KitchenEquip/` |

### STORE-004 — 墙地天花灯具材质/模型（不写整合场景）

| 字段 | 内容 |
|------|------|
| **目标** | 客区/后厨墙地、天花、灯具 CC0；导入可验证；不改整合场景 |
| **依赖** | STORE-003 |
| **验收** | 7 材质 + 天花灯 Prefab；登记/报告 |
| **测试状态** | 导入脚本 PASS |
| **状态** | **Done**（2026-12-10） |
| **报告** | `Reports/Store_Environment_Materials_Report.md` |

### STORE-003 — 桌椅卡座模型匹配（可导入验证）

| 字段 | 内容 |
|------|------|
| **目标** | 方桌/方凳/靠墙卡座 CC0 匹配；Art→Blender→Unity Prefab；可不进整合场景 |
| **依赖** | STORE-002 |
| **验收** | 三 Prefab+Collider；许可登记；报告 |
| **测试状态** | 导入脚本 PASS；未进整合场景 |
| **状态** | **Done**（2026-12-10） |
| **报告** | `Reports/Store_Furniture_Match_Report.md` |
| **Prefab** | `Assets/Art/Models/Store/Furniture/` |

### STORE-002 — 前厅/后厨俯视布局与第一人称通行方案

| 字段 | 内容 |
|------|------|
| **目标** | 深化前厅·后厨·工位俯视与 FPS 通行；标注不确定区；不写整合场景 |
| **依赖** | STORE-001 |
| **验收** | 布局文深化；Art 三张俯视/通行草图；不确定清单；报告 |
| **测试状态** | 文档示意完成（未改场景） |
| **状态** | **Done**（2026-12-10） |
| **报告** | `Reports/Store_Layout_Plan_Report.md` |
| **草图** | Art `StoreReference/Analysis/Layouts/*.png` |

### STORE-001 — 本地真实门店照片/视频分析

| 字段 | 内容 |
|------|------|
| **目标** | 只读盘点 `D:\ZHUOMIANdesktop\米线店`；Art `StoreReference` 衍生物；仓内圣经/布局/匹配/流程文档 |
| **依赖** | 原片本地可读；Worker 本机 |
| **验收** | 索引+联系表+分类 A–N+视觉参考表+四件套文档+登记/任务板+报告；无原片进 Git |
| **测试状态** | 资料盘点完成（未改场景） |
| **状态** | **Done**（2026-12-10） |
| **报告** | `Reports/Store_Reference_Analysis_Report.md` |
| **圣经** | `Store_Reference_Bible.md` |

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

### AUDIT-FULL — 全项目交付只读审计（T-52）

| 字段 | 内容 |
|------|------|
| **目标** | READ-ONLY 全量交付审计：环境/Git/场景 Hierarchy/Transform/外壳穿模/材质/门店对照/三模块逻辑/UI/截图/路线图 |
| **依赖** | 既有 StoreReference、Reports、整合场景 |
| **验收** | 报告目录齐套；未改正式场景/脚本/Prefab/模型/材质/原片；未 commit/push |
| **测试状态** | 等级 **B**（度量+Play 截图）；Console Error=0 |
| **状态** | **Done**（2026-12-14，只读） |
| **报告** | `Reports/Full_Project_Delivery_Audit_20261214_114758/FULL_PROJECT_DELIVERY_AUDIT.md` |
