# 自动化与 Agent 规则（AUTOMATION_RULES）

适用于本机 yesitong Worker 上的 Cursor Agent / Unity CLI / Blender MCP。细则亦见 `.cursor/rules/`。

## 1. Agent 权限

| 允许 | 禁止（除非用户当轮明确授权） |
|------|------------------------------|
| 只读审计、写 `ProjectManagement/` / `Automation/` / `Reports` | 覆盖已验收 `.unity` / `.prefab` / 业务脚本「充当整合」 |
| 功能分支上的增量开发（确认后） | `git reset --hard`、`git clean`、强切导致丢改动 |
| 独立 Prototype 场景副本 | 无清单 `git add .` |
| Unity CLI / MCP 非破坏诊断 | 推未审 `master`、`--force` / `--force-with-lease` 强推 |
| Blender 5.2.5 只读或独立副本编辑 | 使用 Blender 5.0 或其他版本路径 |
| | Cloud 模拟本机 G: 盘 Unity/Blender 工作 |
| | 许可证不清的外部模型入库推送 |

**MCP 注意**：配置发现（`namespaceStatus: ready`）≠ 实际 Editor/Blender 进程已连接成功；连通失败须写明 CLI 过渡路径。

## 2. 备份

- 破坏性网格/场景操作前：另存独立副本（`.blend` / `.unity`），文件名含阶段与意图（如 `_INTEGRATION_TEST`、`_OpenTopPrototype`）。
- 不覆盖用户标明「已验收」的源文件。
- Art 目录 `G:\RestaurantVirtualTraining_Art` 与 Unity 仓分离；勿假设同仓备份。

## 3. 场景与 Prefab 保护

- 不覆盖已验收 Prototype 充当整合场景；整合用**独立副本**。
- 场景实例调整默认不 `Apply` 回源 Prefab，除非任务明确要求且已备份。
- 禁止批量替换/删除未跟踪验收资产。

## 4. 测试

- 按 `TEST_STRATEGY.md` 的 A–G 等级选择最低必要等级。
- 流程模块优先保留/扩展 `*FlowAutoTest`；结果写入 `ProjectManagement/Reports/` 或 `Automation/Reports/`。
- 未达约定测试等级不得将任务标为 Done。

## 5. Git

- **稳定分支名**：`master`。
- **不推未审 `master`**：用户已确认基线后仍 **禁止推送 / 合并 `origin/master`**，除非另批书面授权。
- **功能开发主分支（当前）**：`feature/full-workflow-development`（自本地 master HEAD 含 `9025331`、`3af645c`）；仅允许推送该功能分支。
- **不强推**：禁止 `--force` / `--force-with-lease`（除非用户书面授权且说明原因）。
- **禁止**：`git reset --hard`、`git clean`、无清单 `git add .`、改写已有提交历史、丢弃字体两文件或 BrothPrep 未跟踪资产。
- **字体**：`TMP_MSYH_Dynamic.asset` 与 LiberationSans Fallback 须独立提交；禁止与 BrothPrep/其他任务顺带暂存。
- **Art / `.blend`**：`G:\RestaurantVirtualTraining_Art` 仓外；Unity Git 推送不备份 `.blend`。
- 提交仅包含任务明确清单；字体自动再导入产物须人工确认后再提交。

## 6. 自动化目录约定

| 路径 | 用途 |
|------|------|
| `Automation/Scripts` | 可复用 Shell/Editor 脚本入口 |
| `Automation/AssetPipeline` | 导入/导出/校验管线说明与脚本 |
| `Automation/Blender` | Blender CLI/MCP 辅助 |
| `Automation/Unity` | Unity CLI/batch 辅助 |
| `Automation/QA` | 检查清单与自动化验收 |
| `Automation/Reports` | 管线运行原始输出 |
| `ProjectManagement/Reports` | 阶段结论性中文报告 |
