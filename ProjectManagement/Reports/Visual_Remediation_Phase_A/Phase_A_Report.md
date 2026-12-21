# Visual Remediation v2 第一阶段验收

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-21 |
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 场景 | `Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity` |
| 结果 | **PASS** |
| QA | **E**（四项 FlowAutoTest 串行通过）+ **F** 抽测米线/汤底 HUD 切换 |

## 修复

1. 鸡汤道具按 V2 状态显隐：Empty 显示备料整鸡，隐藏成品碗/熟鸡块/未到步骤香料盒；入锅后隐藏备料整鸡并显示锅内熟鸡块；复位回到 Empty。
2. 主菜单不再残留训练 HUD。根因是 `UI_KitchenBackdrop.png` 烘焙了上一轮训练 HUD 截图；已替换为无 HUD 的厨房 Game View。
3. 主菜单标题/副标题分层，主按钮与次级按钮对比度、退出底板与间距已修正。

## 锁定设备

对照 `ProtectedEquipment_PreSpatialRemaster_20261214.json`：**ALL_UNCHANGED_OK**。

## 测试

- ChickenStockFlowAutoTestV2 PASSED
- BrothFlowAutoTest PASSED
- NoodleFlowAutoTest PASSED
- OrderCompletionAutoTest PASSED
- 复位后 Console 无新增 Error

## 截图

- `MainMenu_Only.png`
- `Module_Training_HUD.png`
- `ChickenStock_Empty.png`
- `ChickenStock_ChickenLoaded.png`
- `ChickenStock_Aromatics.png`
- `ChickenStock_Cooking.png`
- `ChickenStock_Reset.png`
