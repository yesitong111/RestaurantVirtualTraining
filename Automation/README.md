# Automation 脚手架

本目录存放可重复的自动化脚本、管线说明与原始运行输出。结论性中文报告请写到 `ProjectManagement/Reports/`。

## 子目录

| 目录 | 用途 |
|------|------|
| `Scripts/` | 通用脚本入口 |
| `AssetPipeline/` | 资产导入导出与校验 |
| `Blender/` | Blender 5.2.5 CLI / MCP 辅助 |
| `Unity/` | Unity CLI / batch 辅助 |
| `QA/` | 检查清单与验收脚本 |
| `Reports/` | 管线原始日志 |

## MCP 状态（摘要）

详见 `ProjectManagement/Reports/Unity_CLI_Capability_Snapshot.md`。

- `unity` / `blender`：会话内 `ready`，仍须本机进程连通。
- `Cloudflare`：`needsAuth`（主路径不依赖）。
- 本项目作业必须在 yesitong Worker 本机执行，禁止 Cloud 模拟 G: 盘。

## 规则

见 `ProjectManagement/AUTOMATION_RULES.md` 与 `.cursor/rules/`。
