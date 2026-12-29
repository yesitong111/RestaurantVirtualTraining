# 米线店虚拟仿真培训系统答辩演示索引

本次补档依据 2026 年 12 月 23 日项目会话中保存的 Blender MCP 工具调用、Git 历史和工程文件。归档日期以本次 Git 提交为准。建模过程包含 AI 辅助编写脚本及调用 Blender，答辩时可结合实际分工说明门店调研、流程确认和修改决策。

## 第八阶段实操演示

[查看十组动作的可编辑工程、过程记录与 Unity 验证](Blender/20261228_Demo/README.md)。现场可从主菜单打开「标准操作演示」，选「核单上餐」，在端碗时点米线碗查看要点，再切到「煮制与提篮」演示慢放和进入练习。

## 展示建模与修改

1. 打开 [MCP 调用摘录](Blender/MCP.json)。7 条记录按 UTC 排序，包含工具名称、时间、返回值和脚本引用或代码片段。北京时间为 UTC 加 8 小时。片段包含历史场景清理指令，供查阅。此前另有 [连接调试报告](../Reports/Blender_MCP_Connectivity_Report.md)。
2. 在 Blender 打开 [设备工程](../../Tools/Store050/Fixtures.blend)，选中 Till 或 ReceiptPrinter，切换线框模式查看网格。对照 [初版脚本](Blender/equipment.py.initial.txt)、[脚本改动](Blender/equipment.py.diff.txt) 和 [后续脚本](../../Tools/Store050/equipment.py)。圆柱分段从 28 调到 22，调整倒角和边筛选。两次脚本返回的导出数据大小分别为 3,069,096 和 746,028 字节。可打开 [收银台效果](../Reports/V050/pos.jpg) 查看应用位置。
3. 打开 [食材工程](../../Tools/Kitchen051/Food.blend)，检查 VineTomato、RoundSlice、SpiceTin 和 TinLid。对照 [初版脚本](Blender/Food.py.initial.txt)、[新增葱和午餐肉的修改](Blender/Food.py.diff.txt) 和 [后续脚本](../../Tools/Kitchen051/Food.py)。MCP 返回对象从 12 个增至 14 个。初版 Food_initial051.blend 仅有移动记录，临时目录未找到该文件。
4. 查看 [Unity 食材工位脚本](../../Tools/Kitchen051/Station.cs)、[番茄实训截图](../Reports/V054/Near.jpg) 和 [小票核对截图](../Reports/V057/compare.png)。前厅筷勺架和回收水池的后续细节由 [Unity 脚本](../../Assets/Scripts/UI/TrainingApp/DiningService.cs) 生成。顾客使用 [Kenney 授权素材](../../Assets/Resources/Guest/License.txt)。

## GitHub Desktop 现场核验

在 History 中依次选择以下提交，展开文件列表查看实际差异。两个初版脚本从历史工具输入提取，差异文件由本次归档生成。原始录屏和每次操作的中间工程未完整留存。

| 提交 | 可展示的内容 |
| --- | --- |
| c9a82fc → b7afe64 → b18c680 | 设备建模、网格优化和九组设备归档 |
| 85a8a66 → de03731 → 59df705 | 食材制作、道具摆放修复、调汤与浇汤 |
| aa7e9b3 → 763b9f1 | 轮廓引导和前厅送餐收台 |
| 59d5e5f → 05bf71a | 顾客动画、三桌并行及双联小票匹配 |

[前厅联测记录](../Reports/V057/front.txt)和[全流程记录](../Reports/V057/walk051.txt)可与现场演示对照。
