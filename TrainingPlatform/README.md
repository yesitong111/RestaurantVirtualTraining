# 杭州平哥餐饮培训系统 · 第一阶段

管理员用网页维护员工资料。员工在 Unity 主菜单登录，系统显示姓名和岗位。两个入口共用一套账号数据，权限由本机 ASP.NET Core 服务校验。无需租云服务器。

## 本机演示

1. 双击 [Start.cmd](Start.cmd)，保持窗口打开。首次启动会安装网页依赖、编译服务、初始化独立的 MySQL 数据目录并生成管理员凭据。等到窗口出现 `Now listening on`。
2. 双击 [Admin.cmd](Admin.cmd)，查看本机管理员 `admin` 的随机初始密码。复制后关闭密码窗口。展示屏幕时避免暴露密码。
3. 打开 [培训管理后台](http://127.0.0.1:5186/)，登录后点“新增员工”。填写工号、姓名、岗位、登录账号和密码，入职日期可选。演示请使用虚构资料。工号和登录账号各自唯一，登录时用登录账号。
4. 运行 Unity 集成场景 `KitchenFullWorkflow_IntegrationPrototype`，在主菜单右上角点“员工登录”。登录后可点姓名退出账号。未启动后台时仍可返回主菜单直接练习。
5. 在网页编辑员工资料、重置密码或停用账号。保存后服务端立即拒绝该员工的旧会话。Unity 返回主菜单时校验身份，停留在主菜单时每 60 秒复核一次，训练过程中不会强制中断。
6. 演示结束后退出两个账号，在启动窗口按 Ctrl+C 停止服务。如遇批处理终止提示，按 Y 回车。再次启动保留资料。

**运行范围**　网页是管理员端。员工入口已接入 Unity 编辑器和 Windows 桌面版的主菜单代码。当前未接入 WebGL、任务下发、学习记录上传或成绩统计。岗位用于展示与筛选，暂不限制原训练模块。匿名练习不产生员工档案。

## 环境与数据

- Windows，已用 Node.js 24、npm、.NET 10 SDK、MySQL 5.7.44 和 Unity 6000.4.9f1 验证。首次还原 npm 与 NuGet 依赖需要网络。启动脚本在本次 PowerShell 进程使用 RemoteSigned，未修改系统策略。
- 默认查找 `C:\Program Files\MySQL\MySQL Server 5.7\bin`。如安装在其他目录，从本目录运行 `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Start.ps1 -MySqlBin "实际的 bin 目录"`。
- 同一台机器上运行浏览器、Unity 和后台。后台在 `127.0.0.1:5186` 提供网页和 API，独立 MySQL 在 `127.0.0.1:3357` 运行。不会改写现有 MySQL57 服务或使用其 3306 端口。若端口被占用，先检查是否已有启动窗口。不要把演示端口开放到公网。
- 正式数据保存在 `%LOCALAPPDATA%\PinggeTraining`。其中 `mysql` 为数据库文件，`credentials.xml` 由当前 Windows 用户加密保存。只有同机同一 Windows 用户可直接读取凭据。请勿删除或提交这两项。GitHub 同步源码和初始化结构，不同步本机账号。
- 只有管理员能维护员工。员工账号只能查询自己的身份和退出。后台采用停用方式保留员工记录。口令通过 ASP.NET Core Identity 散列，随机会话令牌只在客户端持有原值，数据库保存摘要。会话有效期 8 小时。本机登录接口每分钟最多接受 20 次尝试。

## 架构与数据关系

网页使用 Vue 3 和 Element Plus，打包到 Server/wwwroot。Unity 通过 HttpClient 调用同一服务。只有服务端用 Dapper 和 MySqlConnector 访问数据库。建表与字典数据见 [schema.sql](Server/schema.sql)。

```mermaid
erDiagram
    roles ||--o{ users : "决定管理权限"
    positions o|--o{ users : "标识岗位"
    users ||--o{ sessions : "登录"
    roles {
        varchar code PK
        varchar label
    }
    positions {
        varchar code PK
        varchar label
    }
    users {
        int id PK
        varchar username UK
        varchar number UK
        varchar name
        varchar password_hash
        varchar role FK
        varchar position_code FK
        date hired
        boolean enabled
        int revision
        timestamp created
    }
    sessions {
        binary token_hash PK
        int user_id FK
        int revision
        datetime expires_at
    }
```

员工岗位为前厅、后厨或综合岗位。管理员不需要工号和岗位。员工资料变更后版本号递增，避免旧窗口覆盖新数据，同时使旧会话失效。后续培训记录应关联稳定的 users.id，避免改名或更换工号后记录错位。

| 接口 | 功能 | 授权 |
|---|---|---|
| POST /api/login | 校验账号、密码、登录身份 | 管理员或员工 |
| GET /api/me | 查询本人的身份和岗位 | 有效会话 |
| POST /api/logout | 注销当前会话 | 有效会话 |
| GET /api/employees | 列出员工，不含密码或摘要 | 管理员 |
| POST /api/employees | 新建员工 | 管理员 |
| PUT /api/employees/{id} | 带版本号更新资料、重设密码、启用或停用 | 管理员 |

## 复验

先停止正式服务。两个环境共用端口，数据库与凭据分开。以下命令均在本目录执行。

1. 在第一个窗口运行 `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Start.ps1 -Sandbox`。沙盒目录是 `%LOCALAPPDATA%\PinggeTraining-Sandbox`。
2. 在另一个 PowerShell 7 窗口运行 `pwsh -NoProfile -ExecutionPolicy RemoteSigned -File .\Smoke.ps1`。每次创建一名随机测试员工，最后停用。连续运行若遇 429，等一分钟重试。
3. 用 `-Sandbox -ShowAdmin` 参数运行 Start.ps1 可查看沙盒管理员初始密码。按上面的演示流程验证网页与 Unity。

### 2026-12-26 本机验证记录

- Vite 构建和 .NET Release 编译通过。启动脚本成功初始化独立数据目录，正式管理员能登录且初始员工列表为空。退出后确认 5186 和 3357 已释放，原 MySQL57 服务仍运行。
- 沙盒接口 22 项检查通过，覆盖未登录访问、重复账号、无效岗位、越权读写、密码重置、版本冲突、会话失效、停用及注销。
- Edge 浏览器完成管理员登录、新增员工、刷新、编辑岗位和退出。重启沙盒服务后仍可读到测试员工。
- Unity 集成场景 Play 模式通过主菜单按钮和表单回调验证员工登录、身份展示、进入吧台点餐训练、返回主菜单复核身份及退出。关闭服务后再次登录显示断开提示，返回后可进入前厅打扫训练。退出 Play 模式时编辑器报告编译正常、控制台错误为零。
- 本次验证覆盖上述入口和状态切换，未逐项完成所有训练，也未测试独立 Windows 打包程序。
