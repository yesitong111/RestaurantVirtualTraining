# PlayCraft UI 参考板（P3）

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-14 |
| 工程 | `G:\unity_project\RestaurantVirtualTraining` |
| PlayCraft URL | `https://mcp.playcraft.space/mcp`（项目 `.cursor/mcp.json`） |
| **实测** | **本会话动态工具命名空间未加载 PlayCraft**（`get_taxonomy` / `search_screens` 不可用） |
| 处置 | **如实记录需 Cursor 重载 MCP**；未改写用户级/项目 MCP 配置；以下参考板基于既有 `UI_Design_System.md` + `game-ui-ux` 原则落地 UGUI |

---

## 1. PlayCraft 状态

| 步骤 | 结果 |
|------|------|
| 配置存在 | 是（仅 `playcraft` URL） |
| 会话工具发现 | **无** `playcraft` namespace |
| `get_taxonomy` | **未执行**（工具未加载） |
| `search_screens` | **未执行**（工具未加载） |
| 截图入库 | **禁止**把 PlayCraft 截图当产品贴图入库 |

重载 MCP 后应补跑：`get_taxonomy` → 按「餐饮培训 / 厨房模拟 / HUD」检索 → 将筛出的 screen id 记入本节附录。

---

## 2. 产品 UI 信息架构（UGUI 保持）

| 屏 | 一句话职责 | 主 CTA | 禁区 |
|----|------------|--------|------|
| 主菜单 | 品牌+开训 | 开始培训 / 岗位考核 | 六枚同构灰钮、工具面板感 |
| 模块选择 | 三岗分轨 | 进入模块 | 无说明的空卡 |
| 订单选择 | 选口味开汤底 | 确认订单 | 遮挡 3D |
| 训练 HUD | 模式/步骤/提示 | 暂停 | 中央交互区、`timeScale=0` |
| 暂停 | 恢复/重开/回菜单 | 继续 | 冻结 AutoTest |
| 成绩 | 报告感分数 | 再试 / 回菜单 | 半透明乱叠 |

技术约束：**UGUI + TMP**；**不**迁 UI Toolkit；菜单开关 **不**改 `Time.timeScale`（见 `TrainingAppFlowController` 注释）。

---

## 3. 视觉令牌（沿用设计系统，产品化加强）

| Token | Hex | P3 用法 |
|-------|-----|---------|
| ink | `#20282B` | HUD/顶栏底 ≥94% 不透明 |
| paper | `#F4F0E8` | 卡面 |
| accent | `#C75A3A` | 主 CTA |
| gold | `#D9A441` | 分数/进度 |
| danger | `#A63D2F` | 错误 |

P3 加强点：主菜单标题更接近 H1；模块卡顶条区分色；成绩卡分数区加大；HUD 底栏保持左下停靠。

---

## 4. 交互手感（汤勺 / 面篮）

| 事件 | 状态机来源 | 视觉层（不改逻辑） |
|------|------------|--------------------|
| 舀汤成功 | `BrothPreparationController` → `AwaitStockPour` | 短脉冲高光 + HUD 闪句 |
| 倒汤入锅 | → `AwaitSeasoning` | 同上 |
| 汤底完成 | `OnBrothReady` | 金色提示条 |
| 面煮好 | `NoodleBasketCookingController.OnNoodleReady` | 篮沿高光脉冲 |
| 装碗完成 | `NoodleServingController.OnServingCompleted` | HUD 提示 |

**禁止**：`timeScale=0` hit-stop；改写 Broth/Noodle 状态机。

---

## 5. 验收清单

- [ ] 主菜单/模块/HUD/暂停/成绩 Game View 截图
- [ ] Console 无新增业务 Error
- [ ] AutoTest 仍可跑（串行）
- [ ] PlayCraft 重载后回填 taxonomy 附录（可选后续）
