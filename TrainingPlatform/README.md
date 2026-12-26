# 杭州平哥餐饮培训系统 · 员工管理、培训任务与学习档案

管理员用网页维护员工资料。员工在 Unity 主菜单登录，系统显示姓名和岗位。两个入口共用一套账号数据，权限由本机 ASP.NET Core 服务校验。无需租云服务器。

## 本机演示

1. 双击 [Start.cmd](Start.cmd)，保持窗口打开。首次启动会安装网页依赖、编译服务、初始化独立的 MySQL 数据目录并生成管理员凭据。等到窗口出现 `Now listening on`。
2. 双击 [Admin.cmd](Admin.cmd)，查看本机管理员 `admin` 的随机初始密码。复制后关闭密码窗口。展示屏幕时避免暴露密码。
3. 打开 [培训管理后台](http://127.0.0.1:5186/)，登录后点“新增员工”。填写工号、姓名、岗位、登录账号和密码，入职日期可选。演示请使用虚构资料。工号和登录账号各自唯一，登录时用登录账号。
4. 运行 Unity 集成场景 `KitchenFullWorkflow_IntegrationPrototype`，在主菜单右上角点“员工登录”。登录后可点姓名退出账号。未启动后台时仍可返回主菜单直接练习。
5. 在网页编辑员工资料、重置密码或停用账号。保存后服务端立即拒绝该员工的旧会话。Unity 返回主菜单时校验身份，停留在主菜单时每 60 秒复核一次，训练过程中不会强制中断。
6. 演示结束后退出两个账号，在启动窗口按 Ctrl+C 停止服务。如遇批处理终止提示，按 Y 回车。再次启动保留资料。

## 第二阶段演示流程

1. 在网页“培训任务”中点“下发任务”。选择现有模块，填写标题、要求、截止日期。可以勾选个人，也可以先按岗位筛选再全选。只列出已启用员工，切换岗位会清空勾选。每个接收人得到一份独立任务。
2. 在 Unity 登录员工账号，点击右上角“我的学习”，查看任务详情并开始。任务沿用原训练入口、订单选择及结算条件。完成后回主菜单，点“我的学习 → 学习档案”查看结果和明细。从普通入口开始的训练单独记为“自主学习”，不会抵扣指定任务。未登录可直接练习，不上传记录。
3. 在网页“学习档案”选员工，查看有效任务通过数、学习次数、累计用时和错误。可按模块、标题或进度筛选，点击“明细”查看原结算报告和模块提供的错误提示。网页点刷新获取最新结果。每次重试独立保留。任务有任意一次通过就保持通过。
4. 建议用“前厅打扫”演示复训。故意选错工具，完整做完后查看原模块判定，再点重试并正确完成，对照两轮错误和分数。按模块的实际规则计分，不给未提供总分的训练额外打分。食材与设备认知按单次访问中已展示的不同条目计数，切换两个分类浏览全部条目后返回主菜单记为通过，仅代表完成浏览。

**状态与异常处理**

- 任务按本机日期标记逾期，仍可补训。管理员可撤回未通过的任务，保留既有记录。已撤回的任务不能重新提交。下发时员工范围固定，调岗不会修改本人历史。
- 打开说明或取消选单不算开始。开始后中途返回或重开记为已中断。异常退出时若服务仅收到开始通知，会保留“已开始”，不会推断通过。用时沿用 Unity 训练时钟，含原流程未冻结的暂停时间。开始与结束日期按服务收到通知的本机时间记录，补交时可能与用时不同。
- 网络请求异步执行。同轮使用同一个标识，重复提交不重复计次。未同步的结算仅暂存在运行内存中，返回主菜单、打开“我的学习”或重新登录原账号时重试。退出程序或停止 Play 前确认档案已更新。服务不可用时原练习仍可使用。
- 本机毕业设计演示使用 Unity 自报的模块结果，服务校验员工、任务、模块和记录归属，不提供防作弊或逐帧录像。保留每轮状态、用时、错误次数、可用的错误提示和结算摘要，摘要与错误文本上限分别为 1600、1200 字符。

**运行范围**　网页是管理员端。员工入口已接入 Unity 编辑器和 Windows 桌面版的主菜单代码。当前未接入 WebGL。岗位用于展示与筛选，暂不限制原训练模块。

## 环境与数据

- Windows，已用 Node.js 24、npm、.NET 10 SDK、MySQL 5.7.44 和 Unity 6000.4.9f1 验证。首次还原 npm 与 NuGet 依赖需要网络。启动脚本在本次 PowerShell 进程使用 RemoteSigned，未修改系统策略。
- 默认查找 `C:\Program Files\MySQL\MySQL Server 5.7\bin`。如安装在其他目录，从本目录运行 `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Start.ps1 -MySqlBin "实际的 bin 目录"`。
- 同一台机器上运行浏览器、Unity 和后台。后台在 `127.0.0.1:5186` 提供网页和 API，独立 MySQL 在 `127.0.0.1:3357` 运行。不会改写现有 MySQL57 服务或使用其 3306 端口。若端口被占用，先检查是否已有启动窗口。不要把演示端口开放到公网。
- 正式数据保存在 `%LOCALAPPDATA%\PinggeTraining`。其中 `mysql` 为数据库文件，`credentials.xml` 由当前 Windows 用户加密保存。只有同机同一 Windows 用户可直接读取凭据。请勿删除或提交这两项。GitHub 同步源码和初始化结构，不同步本机账号。
- 只有管理员能维护员工、下发任务、查阅全员档案。员工只访问自己的任务和记录。后台采用停用方式保留员工记录。口令通过 ASP.NET Core Identity 散列，随机会话令牌只在客户端持有原值，数据库保存摘要。会话有效期 8 小时。本机登录接口每分钟最多接受 20 次尝试。

## 架构与数据关系

网页使用 Vue 3 和 Element Plus，打包到 Server/wwwroot。Unity 通过 HttpClient 调用同一服务。只有服务端用 Dapper 和 MySqlConnector 访问数据库。建表与字典数据见 [schema.sql](Server/schema.sql)。

```mermaid
erDiagram
    roles ||--o{ users : "决定管理权限"
    positions o|--o{ users : "标识岗位"
    users ||--o{ sessions : "登录"
    users ||--o{ assignments : "接收或下发"
    users ||--o{ attempts : "学习"
    assignments o|--o{ attempts : "任务训练或自主学习"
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

员工岗位为前厅、后厨或综合岗位。管理员不需要工号和岗位。员工资料变更后版本号递增，避免旧窗口覆盖新数据，同时使旧会话失效。任务和档案关联稳定的 users.id。启动时自动补建 assignments 和 attempts 表，不重建原用户表。

| 接口 | 功能 | 授权 |
|---|---|---|
| POST /api/login | 校验账号、密码、登录身份 | 管理员或员工 |
| GET /api/me | 查询本人的身份和岗位 | 有效会话 |
| POST /api/logout | 注销当前会话 | 有效会话 |
| GET /api/employees | 列出员工，不含密码或摘要 | 管理员 |
| POST /api/employees | 新建员工 | 管理员 |
| PUT /api/employees/{id} | 带版本号更新资料、重设密码、启用或停用 | 管理员 |
| GET / POST /api/training/assignments | 模块和任务列表、批量下发 | 管理员 |
| POST /api/training/assignments/{id}/withdraw | 撤回指定任务 | 管理员 |
| GET /api/training/employees/{id} | 查看员工的任务和训练档案 | 管理员 |
| GET /api/learning/assignments | 本人任务 | 员工 |
| GET /api/learning/records | 本人学习档案 | 员工 |
| POST /api/learning/attempts | 上报本轮开始、中断或结算 | 员工 |

## 复验

先停止正式服务。两个环境共用端口，数据库与凭据分开。以下命令均在本目录执行。

1. 在第一个窗口运行 `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Start.ps1 -Sandbox`。沙盒目录是 `%LOCALAPPDATA%\PinggeTraining-Sandbox`。
2. 在另一个 PowerShell 7 窗口运行 `pwsh -NoProfile -ExecutionPolicy RemoteSigned -File .\Smoke.ps1`。每次创建两名随机测试员工，最后停用。连续运行若遇 429，等一分钟重试。
3. 用 `-Sandbox -ShowAdmin` 参数运行 Start.ps1 可查看沙盒管理员初始密码。按上面的演示流程验证网页与 Unity。

### 2026-12-26 第二阶段验证记录

- 在隔离沙盒完成 47 项接口检查。覆盖第一阶段账号功能、按人批量下发、重复接收人去重、无效员工导致整批拒绝、跨员工访问、模块不匹配、撤回、重复提交、先收到结算再收到开始、复训与个人档案归属。
- Edge 中创建测试员工并下发任务，在 Unity 6000.4.9f1 集成场景 Play 模式使用该员工账号读取任务，回到网页查看学习档案和错误明细。下列分数只来自沙盒自动操作。
- 通过 Unity 按钮回调和模块交互接口验证全部 12 个任务入口。认知页面浏览 17/17 项后返回，后台记为通过且无分数。前厅打扫连续执行 22 步，首次故意选错工具 5 次得 75 分，再次训练无错误得 100 分。后续一次长错误列表测试得 40 分，用于核对分页和时间提示。历史记录分别保留。
- 其余 10 个模块验证了启动与中途返回。米线煮制和汤底调制先走选单，岗位考核保持考核模式。未逐一完成这 10 个模块的所有步骤。
- 验证了自主训练重开、退出账号后匿名练习、断开后台后进入原训练、恢复服务并在同次 Play 中以原账号重新登录补交记录。最终 Play 模式控制台无新增错误。未测试 Windows 独立打包程序。

### 2026-12-26 第一阶段验证记录

- Vite 构建和 .NET Release 编译通过。启动脚本成功初始化独立数据目录，正式管理员能登录且初始员工列表为空。退出后确认 5186 和 3357 已释放，原 MySQL57 服务仍运行。
- 沙盒接口 22 项检查通过，覆盖未登录访问、重复账号、无效岗位、越权读写、密码重置、版本冲突、会话失效、停用及注销。
- Edge 浏览器完成管理员登录、新增员工、刷新、编辑岗位和退出。重启沙盒服务后仍可读到测试员工。
- Unity 集成场景 Play 模式通过主菜单按钮和表单回调验证员工登录、身份展示、进入吧台点餐训练、返回主菜单复核身份及退出。关闭服务后再次登录显示断开提示，返回后可进入前厅打扫训练。退出 Play 模式时编辑器报告编译正常、控制台错误为零。
- 本次验证覆盖上述入口和状态切换，未逐项完成所有训练，也未测试独立 Windows 打包程序。
