# Unity CLI 能力快照与 MCP 命名空间状态

- **采集时间**：2026-12-09
- **Worker**：yesitong（本机，禁止 Cloud）
- **CLI 路径**：`C:\Users\10406\AppData\Local\Unity\bin\unity.exe`
- **CLI 版本**：`1.1.0`（stable，commit `ab294dd6…`，buildDate `2026-11-25`）
- **命令来源**：`unity --help`、`unity version --json`、`unity mcp --help`

> 说明：**MCP 配置发现 ≠ 实际连接成功**。下表 `ready` 表示本会话工具描述符可用；Unity Editor / Blender 进程未运行时调用仍可能失败，需走 CLI 过渡路径。

---

## 1. `unity --help` 摘要

Automate Unity from the command line：安装 Editor、创建工程、驱动运行中的 Editor、Play/截图、构建。

### 全局选项（节选）

| 选项 | 作用 |
|------|------|
| `-V, --version` | 版本号 |
| `--format` / `--json` | 输出格式 |
| `--non-interactive` | CI 禁用交互提示 |
| `--quiet` / `--verbose` | 日志详细度 |
| `--proxy` / `--proxy-disable` | 代理 |
| `-h, --help` | 帮助 |

### 命令组（按帮助分类）

| 分类 | 命令 |
|------|------|
| Editor | `editor`, `editors`, `install`, `install-modules`, `install-path`, `license`, `modules`, `terms`, `releases`, `uninstall` |
| Project | `assets`, `collaboration`, `projects`, `templates`, `open`, `close`, `vcs` |
| Editor Automation | `job`, `mcp`, `pipeline`, `command`, `recompile`, `status` |
| Build and Test | `build`, `ci`, `test`, `run`, `watch` |
| Cloud and Account | `auth`, `cloud`, `context` |
| Setup | `analytics`, `cache`, `completion`, `config`, `hub`, `language`, `plugin`, `self-uninstall`, `setup`, `shell`, `skill`, `self-update` |
| Help / Diagnostic | `bug`, `changelog`, `diagnose`, `docs`, `doctor`, `env`, `logs`, `commands`, `version`, `help` |

### 对本项目最有用的入口

- **连通性**：`unity status`、`unity doctor`、`unity recompile`
- **MCP**：`unity mcp`（配置 / 暴露 Editor 命令为 MCP 工具）
- **测试构建**：`unity test`、`unity build`
- **批处理**：`unity run`、`unity job`
- **技能**：`unity skill show` / `unity skill sync cursor`（当前有 AGENT_SKILLS_OUTDATED 提示）

### 退出码（节选）

`0` 成功；`2` 参数错误；`3` 认证；`8` 测试失败；`12` Editor 不可达；`18` 等待人工输入；等（详见 `--help`）。

### `unity mcp` 要点

用于 MCP server 与客户端配置；可按 `--project-path` / `--port` / `--pid` 定位 Editor；`--cli-tools` 可在无 Editor 时暴露只读 CLI 工具。完整选项见 `unity mcp --help`。

---

## 2. 本会话可用 MCP 命名空间（配置 vs ready）

采集方式：Cursor 动态工具目录 `GetDynamicTools`（pattern `.`）。

| 命名空间 | namespaceStatus | 对本项目含义 |
|----------|----------------|--------------|
| `unity` | **ready** | Unity Editor MCP；需本机 Editor/Pipeline 实际连通才可操作场景 |
| `blender` | **ready** | Blender MCP；需 Blender 5.2.5 + 插件/端口实际连通（见 TASK PM-003） |
| `cursor-github` | **ready** | GitHub 只读/查询（推送仍受 Git 规则约束） |
| `cursor-origin` | **ready** | Origin 代码只读搜索 |
| `cursor-cloud` | **ready** | Cloud Agent 诊断；**本任务禁止用 Cloud 做本机 G: 盘作业** |
| `cursor-subscriptions` | **ready** | 事件订阅 |
| `cursor-agent-sdk` | **ready** | Agent SDK 部署类 |
| `cursor` | （原生工具，无 MCP status 字段） | AwaitShell、Task、WebSearch 等 |
| `Cloudflare` | **needsAuth** | 需 `mcp_auth`；本毕业设计主路径不依赖 |

### 配置 vs 就绪对照

| 概念 | 含义 |
|------|------|
| 已配置 / 出现在目录 | 客户端已声明该 MCP/原生命名空间 |
| `ready` | 工具 schema 可调用（仍可能因进程未开而失败） |
| `needsAuth` | 必须先认证 |
| 实际连通 | 需对 `unity status` / Blender 只读工具做探针；失败则 CLI：`G:\Blender\blender5.2\blender.exe`、`unity.exe` |

---

## 3. 相关本地路径

| 项 | 路径 |
|----|------|
| Unity CLI | `C:\Users\10406\AppData\Local\Unity\bin\unity.exe` |
| Unity Editor | `D:\Unity\Unity_gebanbeng\6000.4.9f1\Editor\Unity.exe` |
| 工程 | `G:\unity_project\RestaurantVirtualTraining` |
| Blender 5.2.5 | `G:\Blender\blender5.2\blender.exe` |
