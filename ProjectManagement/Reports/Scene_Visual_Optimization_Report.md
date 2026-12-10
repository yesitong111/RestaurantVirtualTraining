# 场景视觉优化进度报告（T-45～T-51）

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development`
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **视觉总判定**：**未 PASS**（硬标准：空盒壳/半透明 UI/须看运行画面）

---

## 阶段状态

| 任务 | 状态 | 测试等级 | 说明 |
|------|------|----------|------|
| T-46 差距审计 | **Done** | B · FAIL（有意） | `Store_Visual_Gap_Audit_Report.md` + `T46_Baseline_Screenshots/` |
| T-47 模型筛选 | **Done（筛选/入库）** | B | `Store_Model_Screening_Report.md`；Adopt FBX→`KitchenEquip_T47`；未整包 Starter |
| T-48 空间比例 | **进行中** | — | 已加 `ScaleReference_Human`≈1.70；T47 设备已落位并做高度校准；开间仍为教学矩形盒 |
| T-49 材质灯光 | **进行中** | — | 墙/木/天花/长砖 **Metallic 标量已改 0**；点光提亮；ARM 贴图仍可能偏亮，需继续 |
| T-50 正式 UI | **文档 Done / 实装未达标** | — | `UI_Design_System.md`；运行 UI 仍半透明栈 |
| T-51 验收 | **未开始** | — | 不得写视觉 PASS |

---

## 运行画面对照

| 基线 | 路径 |
|------|------|
| Before | `Reports/T46_Baseline_Screenshots/` |
| After（本轮） | `Reports/T47_After_Screenshots/` |

**After 诚实结论**：烟罩/煮面外观套件/冰柜等已入景，墙面高光略降；但灰盒壳、白块工位、半透明 HUD/菜单仍在，**未达产品级**。

---

## 保护核对

- 未改汤底/米线状态机脚本逻辑  
- 未换 URP / 输入 / UI Toolkit  
- 未删既有场景/脚本/功能 Prefab  
- `_TempStationLabels` 已关闭  
- 功能 `NoodleBoiler` / `BrothPot` 未替换（仅加外观套件）

---

## 自检轮次

| 轮 | 内容 | 结果 |
|----|------|------|
| 1 | 材质 Metallic 标量 | 已改 |
| 2 | T47 落位轴/高度 | 已校准一轮（冰柜等） |
| 3 | 运行截图复查 | 仍 FAIL → 继续 T-48～50 |

---

## BLOCKED / 开放项

- 四门商用冰柜无完美 CC0 → 双门/Reach-in 折中  
- 菜单灯箱/门玻璃/灯带未做  
- UI 皮肤实装未完成  
- 开间窄长化 vs 培训灰盒：需在不毁接线前提下渐进
