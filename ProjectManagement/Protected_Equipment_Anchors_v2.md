# 核心设备保护清单 V2

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-21 |
| 场景 | `Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity` |
| 旧表 | `Protected_Equipment_Anchors.md`。根对象 Transform 完全锁定的规则本轮废止 |
| 改前快照 | `ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PreSpatialV4d_20261221.json` |
| 改后对照 | `ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostSpatialV4d_20261221.json` |

旧规则把教学坐标当成不可移动，导致建筑只能迁就设备。V2 保护的是设备本身和业务，不是旧世界坐标。

---

## A. 模型几何和内部结构保护

禁止修改：

- 核心 Mesh 几何与拓扑
- 设备零部件之间的相对结构
- 已制作的模型细节
- 无测量依据的非均匀拉伸
- 不必要的子物体局部 Transform

本轮对照结果：16 个保护对象的 Prefab、子节点数、Collider 数、Mesh 名单、脚本名单和 `localScale` 与改前一致。

核心培训设备保持原有均匀缩放：煮面 `1.15`，鸡汤机 `1.30`。`ServingCounter` 原有非均匀缩放 `0.550 / 0.840 / 0.650` 未再加大。

---

## B. 允许调整的世界位置、朝向和有依据的整体尺度

允许按实拍与员工动线调整：

- 根对象 World Position / World Rotation
- 有测量依据的根对象 Uniform Scale
- 设备与工作台相对位置
- 非核心辅助设备摆放
- 操作锚点随整机一起移动

V4d 改后世界位置：

| 对象 | World Position | Rotation | Scale |
|------|----------------|----------|-------|
| 煮米线 | (0.180, 0.050, -7.050) | Y 90 | 1.15 均匀 |
| 放碗 | (0.140, 0.840, -6.050) | Y 90 | 1 |
| 汤底锅 | (0.200, 0.970, -5.050) | Y 90 | 1 |
| 鸡汤机 | (0.180, 0.050, -4.000) | Y 90 | 1.30 均匀 |
| 料包 | (-0.135, 0.060, -5.335) | Y 90 | 1 |
| 舀汤位 | (0.360, 0.800, -4.000) | Y 270 | 1 |
| 投鸡点 | (0.322, 0.399, -4.061) | Y 270 | 1 |
| 备鸡点 | (-0.028, 0.479, -4.611) | Y 270 | 1 |

鸡汤门控子节点和香料篮跟随鸡汤机移动。汤底锅抬到电磁炉柜顶面后，料包、汤勺、配菜和肉片按改前相对锅体的偏移重新落位，避免掉到地面以下。

---

## C. 必须保持的业务逻辑与交互关系

禁止修改：

- 原有业务脚本与状态机
- 交互接口与培训流程
- 已验证设备行为
- Prefab 源资产与合法引用
- AutoTest 判定逻辑

射线交互不得因移位失效。Collider 必须继续包住对应 Mesh。

| 控制器 | 宿主 |
|--------|------|
| `NoodleBasketCookingController` | 煮台篮子级 |
| `NoodleServingController` | `ServingBowl_Root` |
| `BrothPreparationController` | `WorkflowIntegration_Skeleton` |
| `BrothLadleController` | `BrothLadle_Station` |
| `ChickenStockPreparationControllerV2` | `ChickenStock_GateSkeleton` |

改位并重新落位料包后，四项 FlowAutoTest 串行通过：`ChickenStockFlowAutoTestV2`、`BrothFlowAutoTest`、`NoodleFlowAutoTest`、`OrderCompletionAutoTest`。
