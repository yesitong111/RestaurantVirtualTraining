# 2027-01-02　门店培训系统 Windows 验收记录

本次基于 7d40e9d 的本地工作树，使用 Unity 6000.4.9f1、Windows x64 Mono 独立客户端、i9-13900HX 和 RTX 4060 Laptop GPU。使用本地已有场景与材质，未把用户已有改动纳入本次提交。装配程序集 Assembly-CSharp.dll 的 SHA-256 为 7B982E7048E7249E1D5963F908B9F76D28B7A477C8A74F28335FC18CA40BACC7。

## 功能测试

[逐项结果](Functional.csv)中 F001–F060 为核心用例，X001–X025 为扩展用例。每行包含场景、操作、预期、实际与判定。按检查点计数，同一流程内包含多个检查点。

|核心编号|模块|实际执行范围|通过|
|---|---|---|---|
|F001–025|理论教学|沙盒 API 创建员工，5 门课程逐步学习并按题库正确答案交卷|25/25|
|F026–036|实操演示|Unity 播放模式下 9 课点击器具暂停，含 Place 两处跳转|11/11|
|F037–051|虚拟实操|3 组清洁各验证选区、重启、错拿工具、暂停和结算|15/15|
|F052–060|考核评估|沙盒模拟送餐过程，核查非法关联、错误分值、重试、权限、过程回读及超时提交|9/9|
|X001–025|实操演示|其余章节定位与语音同步|25/25|

[清洁逐步记录](Cleaning.txt)包含 22、29、65 步的完整结算。三次均主动错拿一次工具，分别得 95 分。脚本以 7 倍游戏时间执行，使用预设站位射线检查目标后触发交互。不能据此推断真人耗时、行走无穿模或易用性。第一次清洁联训提前停止，未计入结果。

演示脚本另查 9 个 18 秒、30 fps 的动画资源，45 条语音的解码、三段非静音与时长，27 次章节定位，9 次器具点击，以及暂停、恢复、回放、静音和退出。最大解码时长差为 0 秒。服务端另跑 TrainingPlatform/Smoke.ps1，285 次 HTTP 状态检查通过，未重复计入功能表。理论与考核通过接口检查，未将接口请求当作真人浏览器操作。

## 回归及异常

- 播放中请求重新加载脚本，原打烊组件在 LateUpdate 访问已丢失的鸡汤工位，出现空引用。增加空值保护，编辑器检测到装配对象丢失时延迟重载已加入构建的场景。复测工位恢复、仅一个打烊组件、主菜单和账号入口存在，清洁回归后当前控制台错误数为 0。该恢复会重置编辑器会话，普通客户端不执行编辑器重载逻辑。
- 首次打包的 Environment 同名冲突已修正。早期客户端采样有失焦停顿，见 [第一次](Interrupted1.csv) 和 [第二次](Interrupted2.csv)。仅验收参数开启后台运行。
- 当前交互桌面出现退出异常。[D3D12](DX12Timeout.csv) 与 [无边框](PopupTimeout.csv) 等待超时，[D3D11](DX11Unconfirmed.csv) 未通过退出验收，无边框日志另有 Curl 证书错误。[普通窗口](Windowed.csv) 完成采样后，Windows 系统事件 26 报错，现场 UnityPlayer.dll 相对偏移 0x107BA1，通过随引擎提供的 PDB 定位到 PlatformAccessibilityManager 的 StaticDestroy。该现象与 [Unity 6000.6 发布说明](https://unity.com/releases/editor/whats-new/6000.6.0f1) 中 UI Automation 客户端与播放器交互后退出崩溃的描述相符，具体触发程序未确认。没有修改系统辅助功能或升级引擎。交互桌面退出问题仍待单独回归，不能将隔离环境通过等同于普通桌面已修复。
- 无窗口批处理退出码为 0，但渲染行为不同，未采用其帧率。下列正式测试用 Windows 独立桌面隔离其他应用的窗口交互，保留图形窗口及 Direct3D 12 渲染。

## Windows 性能测试

2027-01-02 本机时间 14:40:35 和 14:41:32 两次启动。1280×720 窗口，非批处理。进程启动前至主菜单首帧文件可见分别为 **5.1282、5.3406 秒**，包含每 25 毫秒轮询的开销。Unity 内部首帧时钟为 3.5644、3.7184 秒。同一门店场景异步重新加载到帧末为 **0.0874、0.0875 秒**。两轮均低于 12 秒，均有主菜单校验，错误计数及退出码为 0。[第一轮启动记录](Run1.txt) · [第二轮启动记录](Run2.txt)

每个位置等待约 0.5 秒再累计约 3 秒的渲染帧数，帧数除以真实秒数得到平均 FPS。判定标准为各段均值至少 30 FPS。响应为调用按钮或模块入口至首个帧末的耗时，不包含物理输入延迟，任务书未指定毫秒阈值，仅记录。主菜单单独测启动。[第一轮原始值](Performance1.csv) · [第二轮原始值](Performance2.csv)

|编号|采样位置|第一轮 FPS|第二轮 FPS|第一轮响应 ms|第二轮响应 ms|帧率|
|---|---|---:|---:|---:|---:|---|
|P01|MainMenu|206.59|204.05|—|—|通过|
|P02|Place|163.22|162.73|147.91|161.59|通过|
|P03|Order|157.71|163.87|38.25|42.11|通过|
|P04|Serve|154.89|163.44|35.52|52.95|通过|
|P05|Clear|160.01|159.62|34.17|35.44|通过|
|P06|Wipe|160.37|164.83|35.63|34.43|通过|
|P07|Stock|155.89|163.17|40.14|50.01|通过|
|P08|Basket|148.12|164.19|43.76|44.31|通过|
|P09|Wash|164.45|151.63|30.82|36.05|通过|
|P10|Sort|153.19|143.53|35.88|35.37|通过|
|P11|CleanHall|183.14|182.66|123.31|130.04|通过|
|P12|CloseStore|180.75|180.73|12.55|12.62|通过|

P02–P10 是 9 种演示开头的采样，P11、P12 是进入前厅打扫和打烊联训后的采样。上述为同一门店中的 12 个状态，未加载 12 张地图。短时间平均帧率不能证明全程最低帧率，也未覆盖低配硬件或长时间运行。任务书指定的 i5-12400、RTX 3050 仍需同机型复测。

## 复测顺序

从项目根目录运行 PowerShell 7，先在一个终端运行 TrainingPlatform/Start.ps1 -Sandbox，另一终端执行下列命令。脚本使用本机沙盒凭据，创建测试员工并在结束后停用。保持 Unity 编辑器打开，关闭其他独立测试实例。临时文件位于 Temp，重启编辑器前完成汇总。

~~~powershell
$d='ProjectManagement/Reports/WindowsAcceptance'
& "./$d/Theory.ps1"
& "./$d/Assessment.ps1"
unity command editor.playmode start
# 等待门店主菜单出现
unity command script eval --file "$d/Demo.cs"
# 确认演示返回 PASS 后再运行清洁
unity command script eval --file "$d/Cleaning.cs"
# 等待 Temp/AcceptanceCleaning.txt 最后一行出现 END
& "./$d/Collect.ps1"
unity command console status
unity command editor.playmode stop
$exe="$pwd/Builds/WindowsAcceptance03/RestaurantVirtualTraining.exe"
unity build --target StandaloneWindows64 -o $exe --no-banner
# Python 需安装 pywin32。运行两次，每次检查 PASS 和输出目录
python -X utf8 "$d/RunIsolated.py" $exe
~~~

普通启动直接双击 exe，保留同目录下的数据和运行库。RunWindows.ps1 -Executable $exe 用于交互桌面复现，在此设备上有上述退出风险。验收开关为 -trainingAcceptance。正式数据保留两轮，复测输出按时间写入 Temp，归档前须检查 Player.log 和退出码。
