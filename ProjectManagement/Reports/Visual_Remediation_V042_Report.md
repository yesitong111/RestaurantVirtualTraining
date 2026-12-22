# V0.4.2 原始设备恢复与后厨操作方向校准

日期：2026-12-22  
分支：`feature/v042-equipment-orientation`  
起始 HEAD：`d9d522b416e177c7e4b3e9edae6394c8795ff474`  
场景：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`  
验收等级：E

## 总判定

原始汤底工作站已恢复，四台核心设备操作面朝向员工走廊，四项 FlowAutoTest 通过，吊灯没有穿过天花。

本轮不把空间做成实拍 1:1。热水器、独立洗手池仍缺合格模型。UI V0.4.1 保持不动。

## 十二项回报

1. **Scene View 异常是否由观察相机造成**  
   部分是。整改前近裁剪过小、观察中心偏、导航叠加打开。只改相机不够，因为当时还有真实穿模。Main Camera 没有被改成 Scene View 机位。

2. **建筑是否真的发生模型穿插**  
   整改前有。屋顶、斜向门头、吊灯和上层体块互相切入。整改后，当前 Scene 窗口截图中店面结构分开，吊灯最高点 2.89 m，天花底面 2.99 m。

3. **已停用的周边建筑**  
   对面商铺、左右邻铺、远景楼、道路、远侧人行道、侧翼和旧室外店铺已在当前场景停用。保留本店、入口、`Sidewalk_Near`、`Curb_Near` 和天空背景。

4. **原始 AI 设备路径和 GUID**  
   - 工作站 Prefab：`Assets/Art/Models/Kitchen/Workstation/RiceNoodle_Workstation.prefab`，GUID `9c28e7a8956ee9d48bad351bb79d1f5b`  
   - FBX GUID：`633cf54ccfdb8974abeece4f620273d1`  
   - SHA256：`755D6FBF37C2BDA1B956BC6E65C11E34D4040DC101C9150D1C20C4A49BE6F96D`  
   - Blender 源：`G:\RestaurantVirtualTraining_Art\Blender_Project\Workstation_AIOriginal_Source_v01.blend`

5. **错误替代模型**  
   `StoreSpatial_V4/BOH_V4/InductionCabinet_Visual`，Prefab GUID `9d2a921ee490fd84da30ec39d798f6a5`，当前停用。

6. **是否恢复原始模型**  
   是。场景中的 `RiceNoodle_Workstation` 使用 138,189 顶点的原 LOD10 网格，不是 Cube 拼装。

7. **操作面朝向**  
   四台核心设备的控制板、投料口和锅口朝向员工走廊。透过玻璃看到背面。

8. **员工站位和主走廊**  
   主参考 `(-0.55, 0.05, -5.40)`，面向 `+X`。走廊净宽约 1.61 m。

9. **后方辅助设备**  
   切配台、案板、炸炉在员工身后。热水器缺合格模型，未用方块代替。

10. **左侧水槽和冰箱**  
    冰箱、双槽、货架在员工左侧深处。独立洗手池缺合格模型，未用方块代替。

11. **实际运行截图**  
    目录：`ProjectManagement/Reports/Visual_Remediation_V042/`  
    Game View：`gv_01` 到 `gv_10`。  
    Scene View：`sv_front`、`sv_left`、`sv_right`、`sv_entrance`、`sv_kitchen`、`sv_roof`、`sv_top`、`sv_top_interior`。

12. **FlowAutoTest**  
    ChickenStockFlowAutoTestV2、BrothFlowAutoTest、NoodleFlowAutoTest、OrderCompletionAutoTest 均为 PASSED。详见 `Visual_Remediation_V042/FlowAutoTest_Results.md`。

13. **Git**  
    提交说明：`fix(scene): 恢复原始后厨设备并校准员工操作朝向`  
    推送结果写在本报告提交之后的最终回复中。

## 灯具

六盏 `CeilingLamp_0` 到 `CeilingLamp_5` 的灯罩和吊杆都在室内，最高点 2.89 m，低于天花。没有靠关闭 Renderer 或压低光强掩盖位置。

## UI 本轮只记录、不重做

V0.4.1 主菜单和模块选择保持原样。后续再处理：

- 模块卡图片裁切不足
- 图标缺乏辨识度
- 训练 HUD 信息重复
- 面板占用操作视野
- 部分任务内容重复展示
- 不同模块状态信息没有完全隔离

前厅斜看横幅仍有镜像，留到后续美术细节，不在本轮重做 UI。

## 相关报告

- `SceneView_Camera_and_Geometry_Audit.md`
- `Original_Equipment_Asset_Recovery.md`
- `Employee_Workstation_Layout_Report.md`
