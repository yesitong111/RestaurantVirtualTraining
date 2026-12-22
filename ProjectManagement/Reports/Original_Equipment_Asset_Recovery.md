# 原始设备资产恢复

日期：2026-12-22  
版本：V0.4.2  
场景：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`

## 结论

汤底制作设备已恢复为原来的 AI 建模工作站，没有用白色 Cube、独立电磁炉柜和锅具重新拼装。

当前场景中的替代模型是已停用的 `InductionCabinet_Visual`。它来自 `StoreInductionRange_Cabinet.prefab`，GUID `9d2a921ee490fd84da30ec39d798f6a5`。功能锅具仍挂在 `BrothPot_Station`，视觉主体改回 `RiceNoodle_Workstation`。

原始 AI 工作站已经找到，本项不是 BLOCKED。

## 搜索范围

已核对：

- Unity：`Assets/Art/Models/Kitchen/Workstation`、`Assets/Art/Models/Kitchen/NoodleBoiler`、`Assets/Art/Models/Kitchen/ChickenBrothMachine`、整合场景 Prefab 引用
- 美术：`G:\RestaurantVirtualTraining_Art\Blender_Project`、`Export_FBX`
- 场景内实例的 Mesh、材质、顶点数和 Prefab GUID

Blender MCP 当时已连接，但没有打开工作文件。工作站源文件改用后台文件核对和 FBX 哈希确认，没有改原始 `.blend`。

## 四台核心设备

### 1. 米线煮制设备

| 项 | 值 |
|----|----|
| 场景对象 | `NoodleBoiler_AxisCorrected_TEST` |
| Prefab | `Assets/Art/Models/Kitchen/NoodleBoiler/NoodleBoiler_AxisCorrected_TEST.prefab` |
| Prefab GUID | `e37cb6bca12bdcc48a06e79a79e3aba9` |
| 主体 FBX | `Assets/Art/Models/Kitchen/NoodleBoiler/NoodleBoiler.fbx` |
| FBX GUID | `81f71a66acdecda44b9036773a701b38` |
| SHA256 | `8DB2576E10558EA466D266C57C6B8804186AEC68EC74613C8AA89FC99CE150D0` |
| 美术导出 | `G:\RestaurantVirtualTraining_Art\Export_FBX\NoodleBoiler\NoodleBoiler.fbx`，哈希一致 |
| Blender 源 | `NoodleBoiler_Stage08_ExportPrep_v01.blend` 等阶段文件 |
| Mesh / 顶点 | 37 / 1,586,219 |
| 外观 | 六孔煮面机、面篮、水龙头、正面控制板 |

这是原煮面机，不是 `StoreNoodleBoiler_VisualKit`。后者现在只作为后方炸炉外观 `Fryer_VisualKit`。

### 2. 放碗及装碗设备

| 项 | 值 |
|----|----|
| 台面 | `BowlStation_PrepTable_V042` |
| Prefab | `Assets/Art/Models/Store/KitchenEquip/StorePrepTable_Stainless.prefab` |
| Prefab GUID | `264fbee50a792ed48845f43438e74ab1` |
| Mesh | `prep-table_0`，1584 顶点，材质 `metal` |
| 碗 | `ServingBowl_Root`、`BowlStack_V042`，网格来自 `RiceNoodle_Bowl.fbx`，GUID `83d973f8c5961d240b5a6cb47c83eb5d` |

旧 `ServingCounter` 和方块碗架 `Ye2_BowlShelf` 已停用。当前台面是已有不锈钢备餐台，不是新做的白色方块设备。

### 3. 带电磁炉的汤底制作设备

| 项 | 值 |
|----|----|
| 场景对象 | `RiceNoodle_Workstation` |
| Prefab | `Assets/Art/Models/Kitchen/Workstation/RiceNoodle_Workstation.prefab` |
| Prefab GUID | `9c28e7a8956ee9d48bad351bb79d1f5b` |
| FBX | `Assets/Art/Models/Kitchen/Workstation/RiceNoodle_Workstation_LOD10.fbx` |
| FBX GUID | `633cf54ccfdb8974abeece4f620273d1` |
| SHA256 | `755D6FBF37C2BDA1B956BC6E65C11E34D4040DC101C9150D1C20C4A49BE6F96D` |
| 美术导出 | `G:\RestaurantVirtualTraining_Art\Export_FBX\Kitchen\Workstation\RiceNoodle_Workstation_LOD10.fbx`，哈希一致 |
| Blender 源 | `G:\RestaurantVirtualTraining_Art\Blender_Project\Workstation_AIOriginal_Source_v01.blend` |
| Mesh / 顶点 | 1 / 138,189 |
| 材质 | `M_Workstation_Stainless`、`M_Workstation_ControlPanel`、`M_Workstation_CooktopGlass` |
| Bounds | `(0.06, 0.05, -5.07)` 到 `(0.81, 1.67, -3.63)` |

这就是最新截图里右侧那台大型 AI 设备：上层料盒、中层调料盒、下层电磁炉和正面旋钮。Game View `gv_03_broth_front.png` 与 Scene View `sv_kitchen.png` 都能看到这台原模型。

错误替代关系：

| 替代物 | 状态 | 说明 |
|--------|------|------|
| `InductionCabinet_Visual` | 停用 | 独立电磁炉柜，GUID `9d2a921ee490fd84da30ec39d798f6a5`，不能代表原工作站 |
| 白色 Cube 拼装 | 未使用 | 工作站网格不是 Cube |

`BrothPot_Station` 继续使用原汤底锅 `BrothPot.fbx`，GUID `4dfc3789abf3f77438908906c8f63e99`，放在原工作站灶面上。功能脚本没有绑在替代柜上。

### 4. 鸡汤熬制设备

| 项 | 值 |
|----|----|
| 场景对象 | `ChickenBrothMachine` |
| Prefab | `Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.prefab` |
| Prefab GUID | `aa4620c315d4fef4386951ec4d7521b8` |
| FBX | `Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.fbx` |
| FBX GUID | `edcc9f82a845edf4099114da6a469408` |
| Unity FBX SHA256 | `2DA529CEB859E398648959D32F9B9C805A02573E90F6663E1EFECFDA9E295386` |
| Unity FBX 大小 / 时间 | 56,095,292 字节，2026-12-03 13:28 |
| 美术导出 | `Export_FBX\Kitchen\ChickenBrothMachine\ChickenBrothMachine.fbx`，23,452,780 字节，哈希不同 |
| Blender 源 | `ChickenBrothMachine_ExportReady_v05.blend` 及后续修复工程 |
| Mesh / 顶点 | 37 / 554,126 |
| 外观 | 双槽、盖板、正面控制板、水龙头 |

场景使用的是项目内已验收的鸡汤机 Prefab，不是新拼装模型。Unity 内 FBX 与美术目录早期导出不是同一份文件，本轮没有重导覆盖。

## 候选对照

汤底设备只有一台与原始 AI 源文件、导出 FBX 和 Prefab GUID 同时对上的模型。电磁炉柜外观不同，顶点数也只有 2,888，不能当作原工作站。

## 替换原则执行情况

- 使用原始 Mesh、原始 Prefab 和原材质
- 保留工作站部件外观和锅具功能节点
- 替代柜停用，场景中没有两台同时可见的汤底设备
- 没有删除正在使用的功能组件
