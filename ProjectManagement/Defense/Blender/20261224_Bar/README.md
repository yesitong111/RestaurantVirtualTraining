# 前厅吧台、出餐口与绿布帘

2026-12-24 北京时间。按门店提供的三张照片和口述确认布置。正对吧台，员工绕右端从右后方进厨房，门帘中分。大碗在出餐口内沿。柜体、水池沿用[上一批原创模型](../20261224_Wash/Unity.md)，门帘造型与脚本由 Codex 辅助原创。未引入外部素材，实拍原图未收录。尺寸根据现有场景通道和照片比例估算。

## 答辩演示

1. 对比 [改动前正面](BarBefore.png)、[旧门帘和设备交叠](BarSideBefore.png)、[改后正面](BarAfter.png) 与 [后厨视角](BackBar.png)。旧版台面深入煮米线机，点餐屏在玻璃后。现在只有一层石材台面，前厅侧放点餐电脑、小票机和筷勺架。后厨保留操作碗，备用碗和洗净回收碗共用内沿碗摞。
2. [MCP 记录](MCP.json) 保留两次调用的时间和返回摘录。17:11 查看交互工程，发现有未保存对象，使用其 Blender 5.2.5 可执行程序在独立后台建模。17:12 以[空场景](../20261224_Wash/00_Empty.blend)为起点，运行 [curtain.py](curtain.py)，输出 [Curtain.blend](Curtain.blend)，两幅布各有独立网格、褶皱、实体化修改器和 Part 形态键。打开源文件播放第 1 至 74 帧查看开合。
3. 复用上一批 export.py 的分组网格格式与 Unity WashImporter，导入 StaffCurtain.wash 的闭合形态。Unity 使用 StaffCurtain.cs 根据玩家距离和来向实时驱动，两幅布顶端固定，下部向两侧收拢并回落。[通行截图](Open.png) 展示了玩家通过时的状态。运行时采用程序变形，未使用布料物理求解。
4. [PlaceBar.cs](PlaceBar.cs) 汇总场景布置操作。最终场景已保存，日常使用无需重复执行。调整玻璃、灯箱、门洞、柜体和票据点，停用旧硬条和重复柜台，移动前厅通行路径与绕行提示。保留已有轮廓高亮和距离提示。

## 验证

- 17:17 [前厅三桌](Wash-FrontService.txt) 从入店到收台、洗碗和分类归位通过，无操作错误。检查六只备用碗和三只回收碗，叠放间距 42 毫米，已排除交互触发器对叠放高度的影响。
- 17:17 [双向通行](Walk.txt) 使用玩家 CharacterController 从吧台前经过右端门帘到达后厨碗摞附近，再原路返回。门框净宽约 88 厘米，玩家直径 60 厘米，穿帘时两幅布间距约 75 厘米。17:18 [独立练习](Wash-Dishwashing.txt) 通过，验证提前入槽和误点冰柜提示、暂停及恢复。
- 17:20 在排除原有未提交场景修改的临时副本中[复测前厅三桌](VerifyIndex.txt)通过。此时控制台另有旧版 Spatial Remaster V04c 菜单重名警告和一次查询命令拼写错误，已改为 console get 核对。未发现本次玩法引发的运行错误。已恢复编辑原场景。
- [实测数据](BarCheck.txt) 单位为米，台面约 81% 在玻璃前厅侧，与煮米线机之间约 3.36 厘米。电脑、小票机、筷勺架和碗摞各自接触台面，包围盒互不重叠。测试范围为指定设备、路线与交互，未覆盖所有角度或真人全程键鼠操作。

## 复现

在项目副本中进入本目录，执行下面命令会重新生成模型和导出文件。

~~~powershell
blender -b --factory-startup ../20261224_Wash/00_Empty.blend --python-exit-code 1 -P curtain.py
~~~

Unity 打开 KitchenFullWorkflow_IntegrationPrototype。从仓库根目录使用 Unity CLI。在编辑模式执行 Measure.cs。播放模式下从菜单分别启动前厅和洗碗练习，各运行一次 PlayTest.cs，等待结算。结算后单独运行 Walk.cs。日志输出到 Temp。

~~~powershell
$dir = 'ProjectManagement/Defense/Blender/20261224_Bar'
unity command script eval -- --file "$dir/Measure.cs"
unity command script eval -- --file "$dir/../20261224_Wash/PlayTest.cs"
unity command script eval -- --file "$dir/Walk.cs"
~~~
