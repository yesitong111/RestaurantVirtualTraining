# 整合场景培训考核主界面 UGUI 报告（T-14 / PM-006 B4）

- **时间**：2026-12-09
- **Worker**：本机（禁止 Cloud）
- **工作分支**：`cursor/integration-station-wiring-4f39`（叠在 B1–B3 接线 PR）
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **约束遵守**：未推 master；未 `git add .`；未暂存字体；未改已验收原型场景

---

## 1. 结论

| 项 | 结果 |
|----|------|
| 主界面（项目名/简介/六按钮） | **完成**，按钮均有真实跳转 |
| 模块选择 / 订单选择（三订单） | **完成** |
| 训练 HUD（模块/订单/任务/步骤/E 提示/进度/时间/错误） | **完成** |
| 暂停 / 结果面板 | **完成** |
| UGUI + TMP（中文 MSYH） | **完成**；参考分辨率 1920×1080（16:9） |
| 接入整合场景进出流 | **完成**（菜单关闭玩法输入，训练锁定鼠标） |
| AutoTest 不破坏 | **PASS**：Noodle 18/18、Broth、StockV2 仍绿 |
| recompile | **0 error** |

---

## 2. 界面与功能映射

| 入口 | 行为 |
|------|------|
| 开始培训 | → 模块选择（培训模式） |
| 食材设备认知 | → 认知说明面板（可关闭回主界面） |
| 米线实训 | → 订单选择 → 进入米线模块 HUD |
| 岗位考核 | → 模块选择（考核模式，结算更严） |
| 操作说明 | → 操作说明面板 |
| 退出 | Editor 停 Play / 运行时 `Application.Quit` |
| 模块：鸡汤/汤底/米线/全流程 | 鸡汤直接开训；其余进订单选择 |
| 三订单 | 绑定 BrothOrder SO（原味牛肉/番茄猪肉/香辣鸡肉） |
| Esc | 训练中暂停；暂停中继续；菜单层回主界面 |
| 结束并结算 | 结果面板（通过判定 + 用时/错误/进度摘要） |

---

## 3. 代码与场景资产

| 路径 | 说明 |
|------|------|
| `Assets/Scripts/UI/TrainingApp/TrainingAppFlowController.cs` | 流程总控 |
| `Assets/Scripts/UI/TrainingApp/TrainingHudController.cs` | HUD 刷新 |
| `Assets/Scripts/UI/TrainingApp/TrainingMenuButtonBinder.cs` | 按钮绑定 |
| `Assets/Scripts/UI/TrainingApp/TrainingModuleId.cs` | 模块/模式/屏枚举 |
| `Assets/Scripts/Player/FirstPersonController.cs` | 新增 `SetGameplayEnabled`（菜单不锁时标、不冻 `timeScale`） |
| 场景对象 `TrainingUI_Canvas` | Overlay，sortOrder=50，Scaler 1920×1080 |

**AutoTest 友好**：不使用 `Time.timeScale=0`；菜单仅关闭玩法输入。

---

## 4. 测试

| 项 | 结果 |
|----|------|
| recompile | 0 error |
| UGUI 烟测（主界面→模块→订单→HUD→暂停→结果→认知/说明） | PASS |
| `NoodleFlowAutoTest` | **PASSED 18/18** |
| `BrothFlowAutoTest` | **PASSED** |
| `ChickenStockFlowAutoTestV2` | **PASSED** |
| 截图 | `Reports/screenshots/TrainingUI_MainMenu_16x9.png`；`TrainingUI_HUD_16x9.png`（示意，非视觉验收唯一依据） |

---

## 5. 残留

| 项 | 说明 |
|----|------|
| 考核评分细则 | 当前为关键节点 + 错误上限启发式；可后续接独立 Score SO |
| 主菜单与旧 HUD | 菜单态隐藏旧 StepGuide/Controls，避免叠字 |
| 人工点触 | 建议答辩前手点一轮全按钮 |

---

## 6. Git

| 项 | 值 |
|----|-----|
| Commit | `cc00289` |
| 分支 | `cursor/integration-station-wiring-4f39` |
| PR | https://github.com/yesitong111/RestaurantVirtualTraining/pull/1 |
| 排除 | 两字体；`Automation/` 临时脚本 |
