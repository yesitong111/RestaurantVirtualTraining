# 集中洗碗 · 导入与实测

2026-12-24，以下时间为北京时间。初稿见 [03_Counter](03_Counter.blend) 和 [双门预览](Counter.png)。经门店确认后改为 [04_Split](04_Split.blend) 和 [分柜预览](Split.png)。左侧单开门消毒柜和右侧饮料冰柜分别建模，独立面板、通风口和三排无品牌罐装饮料。只有左门参与消毒流程。新增几何和脚本由 Codex 辅助原创，无外部素材。

## Blender MCP 续录

沿用 [MCP.json](MCP.json) 中的 execute_blender_code 后台调用方式。以下保留结果摘录，未保存完整终端输出。

| 时间 | 输入和操作 | 结果 |
|---|---|---|
|11:12:46|读取 03_Counter 的场景结构|315 个对象|
|11:13:06|空工程执行 split.py，复用 front.py 的造型函数|04_Split 共 372 个对象|
|11:13:31|02_Wash 执行 export.py|Scullery.wash 共 8 组，1653786 字节|
|11:13:33|04_Split 执行 export.py|ServiceBar.wash 共 11 组，770722 字节|

在保留目录结构的项目副本中进入此目录执行，导出会覆盖副本的 Assets/Resources 下同名文件。

~~~powershell
blender -b --factory-startup 00_Empty.blend --python-exit-code 1 -P split.py
blender -b --factory-startup 02_Wash.blend --python-exit-code 1 -P export.py
blender -b --factory-startup 04_Split.blend --python-exit-code 1 -P export.py
~~~

export.py 按材质和活动部件分组，保留门轴、龙头和滤篮转轴，将坐标转为 Y 轴向上。Assets/Editor/WashImporter.cs 导入压缩的索引网格和材质。TicketDesk 在运行时创建洗碗区和吧台设备。Unity 脚本驱动滤篮、倒汤、残渣、水流、泡沫和沥水效果，使用简化的水流网格与粒子表现。消毒倒计时为训练演示的 6 秒。

## Unity 验证

在 KitchenFullWorkflow_IntegrationPrototype 进入播放，分别从菜单启动前厅服务和集中洗碗，进入每个模块后从仓库根目录运行下列命令并等到结算。结果写入 Temp/Wash-模块名.txt。

~~~powershell
unity command script eval -- --file ProjectManagement/Defense/Blender/20261224_Wash/PlayTest.cs
~~~

- 11:25:03 [前厅三桌](Wash-FrontService.txt) 分别核票、送餐、回收、倒残食、擦桌，集中右洗左漂，三只碗叠放，筷勺消毒后分类归位。进度 100%，操作错误 0。
- 11:25:44 [独立练习](Wash-Dishwashing.txt) 故意跳过倒渣和误点饮料冰柜，共收到两次纠正，继续正确操作后通过。两轮暂停检查均为 True，交互层射线未错选。11:27 查询播放控制台时当前错误及警告均为 0。
- [双槽和置物架](SculleryPlay.png) · [漂洗过程](Rinse.png)。这些是洗碗版本的 Unity 运行截图，吧台布局另行核查。
- 测试脚本按引导查找目标，调用交互接口并从模拟视点检查洗碗目标。未覆盖真人键鼠走位和从备汤开始的全流程。
