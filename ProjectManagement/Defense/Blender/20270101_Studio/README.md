# 第 10.2 阶段 · 实操示范、就餐顾客与培训界面

2027 年 1 月 1 日，北京时间。目标是让学员在网页认识工位、预习示范，进入 Unity 训练后能辨认同样的操作、人员与实物。顾客自行选座，以扫码为主，少量吧台代点。员工课程移除迎宾，原动画和音频资源保留在项目中供回溯，运行目录不再引用。实拍只安排[三条关键操作](../../StoreVideo/Filming.pdf)，没有把测试片当成实际教学视频。

## 制作和来源

- 这次用 Blender 5.2.5 LTS 后台方式执行脚本。依据项目作者提供的门店情境和设计稿，参数化造型、骨架、动作适配、界面插图与测试由 Codex 辅助完成。顾客从空场景重新制作，未缩放或改造旧角色。旧版本、旧角色及其授权资料仍保留在项目历史中。没有引入新外部人物素材。
- [上版动画工程](../20261228_Demo/Lessons.blend)与[原截图](../20261228_Demo/README.md)供对照。沿用其中的场景、关键帧、合成讲解与字体处理。详见该批次对 Microsoft Huihui、微软雅黑和外部资源的说明。网页视频由 Unity 实际演示镜头配对应原讲解导出。预览使用本项目场景和既有门店图，测试账号及考核行为均为沙盒样例。
- [Studio.blend](Studio.blend) 保留各课程集合、道具和连续手部网格。根据手腕、掌弓、拇指根部、指节、指腹插值，用体素重网格合并，平滑后减面，另建指甲与袖口。托碗、点按、平擦和捏取按用途塑形。每种握姿随关键帧运动，未对每个指关节单独做动作捕捉。更新肥牛卷、番茄和菜叶造型，实训沿用原食材交互点与尺寸边界。
- [Visitor.blend](Visitor.blend) 保留骨架、网格、材质与蒙皮。按约 1.71 米设计成年人，25 根骨骼、10,080 顶点、19,908 三角形。骨骼位置与蒙皮由 guest.py 同步写入 Visitor.pgactor，Unity 由 VisitorImporter 导入，动作由 DiningGuest 在运行时驱动。三名顾客共用角色，按订单槽位区分上衣颜色。仍为风格化模型。

## 操作摘录

| 时间 | 执行与观察 |
| --- | --- |
| 16:10 至 16:30 | 第一轮手部、食材和原顾客测试。旧顾客在 4、9 桌扫码的网格读数见 [GuestBefore](GuestBefore.txt)。早期中间工程、首次导出和原顾客画面未全部逐版保存，修改前版本以 Git 的 249a4ed 为准。 |
| 22:02:57 至 22:03:06 | 再次执行 model.py，改造掌弓、指节和袖口。随后从教学目录移除迎宾，检查网页与 Unity 映射。 |
| 22:08:43、22:12:19 | 在空工程执行 guest.py。首次检查发现袖子截面参数错序，修正后输出 25 bones、10080 vertices、19908 triangles，保存 Visitor.blend。 |
| 22:15:56 至 22:16:05 | 从 Unity 画面发现腕部露出袖口，收拢衣袖内的腕部截面，重新执行 model.py。[导出摘要](Build.txt)记录 6 个含手势的演示和食材包，另三课沿用器具动作。 |
| 22:16 至 22:18 | 执行 check.py，用实际动画包对每节的 541 个时间点作网格相交检查。[结果](meshcheck.txt)为 9 组通过。Unity Capture.cs 逐帧取得 9 组各 540 张画面，Encode.ps1 输出网页视频。 |
| 22:18 至 22:26 | 以室内地面高度 0.05 米修正脚掌、调节手臂起落与扫码支撑，旋转左手并使右指绕筷收拢。反复检查 9 号桌起身时拇指与桌边。混合点单和纯扫码完整运行后，使用 DiningStill.cs 取景，前厅预览选用 2 桌画面。 |

## 复现与验证

在仓库根目录运行下列 PowerShell。需本机已有 Blender、Unity CLI、微软雅黑、Python 和 imageio_ffmpeg。本批次与 20261224_Wash、20261228_Demo 共享基础生成脚本。重新执行会覆盖同名导出物，建议在单独工作副本进行。采集脚本示例目录为 G:/pg102，换盘时同步替换。

```powershell
$d='ProjectManagement/Defense/Blender/20270101_Studio'
foreach($script in 'guest','model','check'){
    blender -b "$d/../20261224_Wash/00_Empty.blend" --python-exit-code 1 -t 6 -P "$d/$script.py"
    if($LASTEXITCODE){throw $script}
}
unity command script eval 'UnityEditor.AssetDatabase.Refresh();'
# 打开 KitchenFullWorkflow_IntegrationPrototype，进入播放模式，等主菜单就绪
unity command script eval --file "$d/SeatCheck.cs"
unity command script eval --file "$d/Verify.cs"
unity command script eval --timeout 900 --file "$d/Capture.cs"
& "$d/Encode.ps1"
```

- [九桌采样](GuestAfter.txt)在每桌抽取入座 41 帧、起身 41 帧、扫码 21 帧、进餐 41 帧。使用蒙皮网格顶点与对应桌板、凳垫包围盒检测，扫码另测手机。未命中，脚底最低高度为 0.0500。检查画面见[扫码](Guest.png)和[进餐](Dining.jpg)。这不涵盖所有帧之间的位置、所有人群路径、筷子与食指接触面或全部自碰撞。
- 动画网格检查跳过液体等表现层、同组内部及纯静态对，无法证明完全包裹或任意帧间都没有交叠。Unity 编辑器 6000.4.9f1 验证[播放、语音与任务返回](UnityCheck.txt)。[Unity 演示](UnityDemo.png)和[网页演示](WebDemo.png)使用同一版手部。
- 在选择前厅服务之前把 TicketDesk.counterRate 分别设为 1f/3 和 0，开始模块再运行 [PlayTest.cs](../20261224_POS/PlayTest.cs)。[混合点单](Mixed.txt)有意选错桌号及菜品各一次，两次被拦截。[纯扫码](QR.txt)为零失误。两轮均完成 3 套小票、送餐、收台、洗漂、消毒和归位。DiningStill.cs 可在前厅服务开始后、PlayTest 前启动。Pass.cs 用于出餐台待取时的预览，Delivery.cs 用于核单送餐工位测试。
- 在 TrainingPlatform 沙盒执行 Start.ps1 -Sandbox、Smoke.ps1、VideoSmoke.ps1。视频仅使用临时样片验证版本与权限。另用 Chrome 检查九段播放、章节跳转、员工登录、重点实拍入口、下发至客户端、档案错项过滤、复习跳转与窄屏首页。测试未覆盖所有设备、正式账号、门店实拍原片或独立安装包。
