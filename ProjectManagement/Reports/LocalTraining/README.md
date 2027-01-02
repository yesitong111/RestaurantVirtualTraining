# 本机培训系统回归记录

2027 年 1 月 2 日，Windows 本机沙盒，Unity 6000.4.9f1 集成场景。使用测试员工和模拟订单，成绩仅反映本次测试操作。按项目测试策略，核单送餐主流程达到 E 级。性能采样供后续实机验收对照。

## 复测操作和结果

- 启动 TrainingPlatform/Start.ps1 -Sandbox，检查 /api/health。前端生产构建、.NET 10 Release 编译及 node --test TrainingPlatform/Admin/test/*.test.js 的 6 项测试通过。浏览器验证管理员编辑题库、发布、刷新读取和恢复通过线。
- 在沙盒运行 TrainingPlatform/Smoke.ps1，285 次预期 HTTP 状态检查通过。覆盖五门课的教学、作答、判分、续答、复训与权限，以及题库发布时的版本冲突、非法通过线、员工越权、新旧试卷隔离。测试中新增的任务曾影响空范围统计，调整测试顺序后重跑通过。另用 VideoSmoke.ps1 验证视频管理和分段读取。
- 管理员下发核单送餐，员工在网页确认发送。Unity 登录同一员工，选择网页实训并启动任务。待出餐后运行 [六步交互](../../Defense/Blender/20270101_Studio/Delivery.cs)，结算通过。网页档案核对 100 分和操作过程，导出两种 CSV 并核对员工与分数，打印 PDF 后核对任务及成绩。
- 使用 [演示回归](../../Defense/Blender/20270101_Studio/Verify.cs) 验证 9 节演示、45 条讲解音轨、27 次章节跳转、器具说明和播放控制。首次进入播放模式时出现 ClosingShift.LateUpdate 空引用，退出并重新进入后本轮操作未复现，最终控制台错误数为 0。仍需观察编辑器重载时的初始化顺序。

## 性能采样

在主菜单运行 `unity command script eval --file ProjectManagement/Reports/LocalTraining/Performance.cs`。完成后读取 Temp/TrainingPerformance.csv。每个界面切换后等待 0.5 秒，以至少 2 秒的帧数除以实测时长。open_ms 为触发按钮到当前帧末的耗时，主菜单为基准。使用编辑器游戏视图 1854 × 958，i9-13900HX、RTX 4060 Laptop GPU。

[12 组实测数据](Performance.csv) 的平均帧率范围为 57.03 至 60.01 FPS。此次覆盖主菜单、设置、选课和九节演示。任务书中的普通 PC、独立客户端、场景冷启动和完整功能用例表仍需另行验收。接口状态检查次数与人工功能用例数量分别统计。
