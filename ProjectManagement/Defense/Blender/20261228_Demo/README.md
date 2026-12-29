# 第八阶段 · 标准操作演示

目标是让学员先看动作、定位易错步骤，再进入原有训练。每组 18 秒，三段各 6 秒。用 30 帧/秒制作，帧 1 到 541 包含首尾两个位置。前厅六组、后厨四组，使用独立的教学近景。重点是看清取放、朝向、先后和避让。手部为简化造型，后厨主要展示器具运动。没有动作捕捉、实拍视频或真人录音。桌码仅作示意，付款场景沿用模拟订单。演示里的等待时间经过压缩。

[菜单](Menu.png) · [点餐](Order.png) · [上餐](Serve.png) · [器具说明](Inspect.png) · [擦桌](Wipe.png) · [开盖加水](Stock.png) · [提篮](Basket.png)

## 制作记录

时间采用本机时间 UTC+8。跨日工作沿用首日批次名。

| 日期与时间 | 实际操作与结果 |
| --- | --- |
| 2026-12-28 22:42 前后 | 整理任务书与工位步骤，编写语音生成脚本。Blender MCP 查询 get_blendfile_summary_datablocks_for_cli 报 Blender executable not found at 'blender'，没有改动场景。MCP 的精确调用时间未保留。后续使用本机 Blender CLI。 |
| 2026-12-29 13:12:42 至 13:12:49 | 首次完成两份可编辑工程和十组动画的批量导出。Unity 导入后在播放模式检查十组构图。 |
| 13:19:39 至 13:20:57 | 检查前臂、桌牌、碗沿和龙头，调整手腕、碗的移槽高度、两组夹取动作和汤槽盖板落点，补充出单动作。逐步将网格相交检查从每三帧一次扩展到每帧。 |
| 13:23:32 至 13:23:39 | 延长袖管，补充后挡板、锅中气泡和沥水细节。Unity 复查发现前臂穿出袖管，进一步缩短袖内的前臂段。 |
| 13:24:44 至 13:25:25 | 语音测试发现 Welcome50 长 34.95875 秒。改用重采样后的实际字节数补齐每段，重新生成全部音轨。 |
| 13:26:41 至 13:26:49 | 最终导出。保留 [构建摘录](Build.txt)、[网格检查结果](MeshCheck.txt) 和两份源工程。 |
| 13:27:28 至 13:29:10 | Unity 播放模式复测、入口回归与截图，最后退出播放模式。 |

## 可编辑文件与复现

- [Front.blend](Front.blend) 为前厅建模和动作阶段，打开可见迎宾。[Lessons.blend](Lessons.blend) 包含前厅及后厨，默认显示核单上餐。用大纲视图的视图层复选框关闭当前集合、打开目标集合，选中该集合内的根对象查看关键帧。各组共用原点，单独查看。Unity 相机根据导出文件中的构图参数创建。
- 以 [项目空场景](../20261224_Wash/00_Empty.blend) 为起点，复用 [基础几何函数](../20261224_Wash/common.py) 和 [鸡汤机源工程](../20261225_Close/01_Kettle.blend)。沿用门店实拍和用户口述的结构与流程。新增道具、手部和关键帧由 AI 辅助编写的 [build.py](build.py) 创建。模型比例按演示需要估计，未对实物测绘。门店照片、个人信息和手工记录的原始文件未另行上传。
- 编辑工程的文字使用 Windows 本机微软雅黑，导出为网格，未打包字体文件。讲解由项目中文脚本通过 Microsoft Huihui Desktop 合成，经 FFmpeg 变速后固化为五套单声道 Ogg。没有背景音乐。脚本和验证代码均有 AI 辅助。对外发布前应按目标用途核对字体与合成语音授权。
- 从仓库根目录运行以下 PowerShell 命令。使用 Blender 5.2.5 LTS、Windows PowerShell、Python 3 及 imageio-ffmpeg。重建会覆盖本批次源工程与资源，若在 Blender 内单独改过动作，先另存副本。

~~~powershell
$d = 'ProjectManagement/Defense/Blender/20261228_Demo'
blender -b "$d/../20261224_Wash/00_Empty.blend" -t 6 --python-exit-code 1 --python "$d/build.py"
blender -b --factory-startup -t 4 --python-exit-code 1 --python "$d/check.py"
python "$d/speech.py"
~~~

[网格检查](check.py) 使用实际导出包还原变换，检查每组至少一方有运动轨道的独立网格对，在 5,410 个采样帧未报告三角面相交。忽略液体、泡沫、污点、界面高亮等表现层。此法不检查同一组件内部、两个静态组件、完全包裹或帧间位置，因此同时检查了 Unity 画面。早期试制包和全部中间截图没有逐版保留。

## Unity 验证方法

[导入器](../../../../Assets/Editor/ProcedureImporter.cs) 将 pgdemo 包转换为模型与原生 AnimationClip。播放器在独立相机中采样，使用音频播放位置作为时间基准，关闭时清理相机和渲染目标。课程表见 [Lessons.json](../../../../Assets/Resources/Procedure/Lessons.json)。没有改变原始场景、服务器接口或评分规则。

在 Unity 6000.4.9f1 打开 KitchenFullWorkflow_IntegrationPrototype，进入播放模式，保持在主菜单，测试账号不用登录。以下两个脚本供 Unity CLI 的 script eval 执行，第二个脚本仅在内存中模拟多页任务。验证后退出播放模式。

~~~powershell
unity command script eval (Get-Content "$d/Verify.cs" -Raw -Encoding UTF8)
unity command script eval (Get-Content "$d/TaskCheck.cs" -Raw -Encoding UTF8)
unity command console status
~~~

[播放器检查](Verify.cs) 验证动画时长、50 条音轨的解码时长及分段信号、章节跳转、暂停、续播、回放、静音、点选和关闭。[任务入口检查](TaskCheck.cs) 验证从任务详情打开对应课程、返回和未产生训练尝试。详情见 [验证摘录](UnityCheck.txt)。
