# Blender MCP 连通修复报告

- **Worker 显示名**: yesitong
- **worker_id**: `26c95ce4-72c5-54cb-96a0-b7965bf1d8bf`
- **执行机器**: hostname=`yesitong`，账户本地 Windows Worker
- **约束遵守**: 禁止 Cloud；未改 Unity 工程业务文件；未覆盖已有 `.blend` 工作文件；未改 `mcp.json` 结构（确认配置正确）
- **目标 Blender**: `G:\Blender\blender5.2\blender.exe`（5.2.5 LTS）
- **禁止路径**: `G:\Blender\blender.exe`（5.0.0，已确认存在但未使用）
- **MCP 项目**: `C:\blender_mcp\mcp`
- **MCP 配置**: `C:\Users\10406\.cursor\mcp.json`
- **报告时间**: 2026-12-09（UTC+8）

---

## PASS/FAIL 分项

| 检查项 | 结果 | 说明 |
|---|---|---|
| 1. 用户级 `BLENDER_PATH` | **PASS** | 原先不存在；已设为 `G:\Blender\blender5.2\blender.exe` |
| 2. 查阅文档/源码得到正确启动法 | **PASS** | 见下文「正确启动方法」 |
| 3. Blender 5.2.5 + MCP addon/server + 9876 监听 | **PASS** | `127.0.0.1:9876 LISTENING`，PID=Blender 进程 |
| 4a. MCP 配置发现 | **PASS** | `GetDynamicTools(namespace=blender)` → `namespaceStatus=ready` |
| 4b. MCP 实际只读调用 | **PASS** | 版本 / 场景概览 / 对象列表 / 无修改 Python 查询均成功 |
| 5. CLI 过渡路径（只读） | **PASS** | `-b --python` 只读查询成功（**补充验证**；本次 MCP 已通过，非替代） |
| `mcp.json` 是否需修改 | **PASS（无需改）** | blender stdio 配置正确 |

**总评：PASS（MCP 实际连通成功）**

---

## 1) `BLENDER_PATH` 环境变量

| 作用域 | 修复前 | 修复后 |
|---|---|---|
| User | 不存在（空） | `G:\Blender\blender5.2\blender.exe` |
| Process（本 shell 初始） | 空 | 需手动刷新后才可见 |
| Machine | 空 | 未改 |

执行命令：

```powershell
[Environment]::SetEnvironmentVariable('BLENDER_PATH','G:\Blender\blender5.2\blender.exe','User')
```

### 当前进程是否立即可见？

**否。** `SetEnvironmentVariable(..., 'User')` 写入注册表/用户环境；**已在运行的进程不会自动继承新值**。本会话需显式赋值：

```powershell
$env:BLENDER_PATH = [Environment]::GetEnvironmentVariable('BLENDER_PATH','User')
```

### Worker 是否需重启？

**是（建议重启 Cursor Agent Worker / 相关父进程）。** 新启动的进程才能从用户环境块读到 `BLENDER_PATH`。当前已连接的 Worker 进程在重启前看不到该用户级变量（除非进程内手动注入）。

版本核对：

- `G:\Blender\blender5.2\blender.exe` → **Blender 5.2.5 LTS**（正确）
- `G:\Blender\blender.exe` → Blender 5.0.0（存在但禁止误用）

---

## 2) 正确启动 localhost:9876 的方法（文档/源码依据，非猜测）

依据：

- `C:\blender_mcp\readme.md`：架构为 `MCP Client ⇐ stdio ⇒ blender-mcp ⇐ TCP ⇒ Blender Add-on`
- `C:\blender_mcp\addon\blender_mcp_addon\mcp_to_blender_server.py`：`DEFAULT_HOST="localhost"`，`DEFAULT_PORT=9876`
- `C:\blender_mcp\addon\blender_mcp_addon\cli.py` / `__init__.py`：后台模式用 `--command blender_mcp`；需 online access
- `C:\blender_mcp\mcp\blmcp\tools_helpers\connection.py`：MCP 工具经 TCP 连 `BLENDER_MCP_HOST`/`BLENDER_MCP_PORT`（默认 localhost:9876）
- `C:\blender_mcp\mcp\blmcp\tools_helpers\blender_cli.py`：CLI 回退读取 `BLENDER_PATH`

### 后台启动（本次采用）

```text
G:\Blender\blender5.2\blender.exe --background --online-mode --command blender_mcp
```

前提：

1. 扩展已安装：`%APPDATA%\Blender Foundation\Blender\5.2\extensions\lab_blender_org\mcp`
2. 扩展已启用：`bl_ext.lab_blender_org.mcp`（default=true, loaded=true）
3. Online access 开启（CLI 用 `--online-mode`；用户偏好中亦已为 true）

### GUI / 交互模式

- Preferences 中 Auto Start（默认 true）延迟启动；或手动 `bpy.ops.blmcp.server_start()`
- background 下禁止用该 operator，必须用 `--command blender_mcp`

---

## 3) 启动与监听确认

| 项 | 值 |
|---|---|
| 启动命令 | `G:\Blender\blender5.2\blender.exe --background --online-mode --command blender_mcp` |
| Blender PID | 48904 |
| 监听 | `TCP 127.0.0.1:9876 LISTENING`（属该 PID） |
| 直接 socket 只读 | `status=ok`，`version=5.2.5 LTS`，objects=`Camera/Cube/Light` |

未打开/未覆盖任何工程工作 `.blend`；使用默认空场景后台实例。

---

## 4) MCP：配置发现 vs 实际调用

### 配置发现（≠连通成功）

`C:\Users\10406\.cursor\mcp.json` 中：

```json
"blender": {
  "type": "stdio",
  "command": "C:\\Users\\10406\\.local\\bin\\uv.exe",
  "args": ["--directory", "C:\\blender_mcp\\mcp", "run", "blender-mcp"]
}
```

`GetDynamicTools(namespace=blender)`：

- `namespaceStatus`: **ready**
- 工具目录可列出（含 `execute_blender_code`、`get_objects_summary`、`get_blendfile_summary_datablocks` 等）

→ **仅证明 MCP server 进程/工具 schema 可发现。**

### 实际调用（真实只读）

| 调用 | 结果 |
|---|---|
| `execute_blender_code`（版本+对象列表，无修改） | **PASS** → 5.2.5 LTS；Camera/Cube/Light |
| `get_blendfile_summary_datablocks` | **PASS** → scene=`Scene`，objects=3，engine=`BLENDER_EEVEE` |
| `get_objects_summary` | **PASS** → Collection 下 Camera/Cube/Light |

→ **MCP 实际调用 PASS（不是仅配置发现）。**

---

## 5) CLI 过渡路径（补充）

因 MCP 已通过，CLI 仅作旁路确认，**不把 CLI 成功写成 MCP 成功的替代表述**。

```text
G:\Blender\blender5.2\blender.exe --background <temp.blend> --python <readonly.py>
```

结果：`__BLMCP_RESULT__{"version":"5.2.5 LTS","objects":["Camera","Cube","Light"],"via":"cli"}` → **CLI PASS**

临时文件位于 `%TEMP%`，未触碰工程/美术工作 `.blend`。

---

## 未改动项

- Unity 工程业务文件：未改
- 已有工作 `.blend`：未覆盖
- `mcp.json`：结构正确，未改
- Cloud：未使用

---

## 结论与运维建议

1. **Blender MCP 本机连通：PASS**
2. 保持后台 bridge：`blender5.2 --background --online-mode --command blender_mcp`（或 GUI + Auto Start）
3. **重启 Worker** 后新会话即可读到用户级 `BLENDER_PATH`（对 CLI 回退工具有用；当前 MCP TCP 路径不依赖该变量）
4. 切勿默认调用 `G:\Blender\blender.exe`（5.0）
