# Scene View 摄像机与建筑几何审计

日期：2026-12-22  
版本：V0.4.2  
场景：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`  
Unity：6000.4.9f1

## 结论

整改前的 Scene View 重叠，是观察条件和真实模型问题叠在一起，不是只改 Main Camera 能解决的。

- 单纯 Scene View 摄像机问题：存在。整改前近裁剪面约 0.0115，远裁剪面约 2300，观察中心落在店面局部，Scene Gizmo 与 AI Navigation 面板同时打开。
- 实际 Mesh 穿插：整改前存在。屋顶、斜向门头、吊灯和上层体块互相切入，见 `Visual_Remediation_V042/00_sceneview_before_screen.png`。
- 仅 Bounds 相交：上层檐口、雨棚和天花在包围盒上相邻，整改后吊灯最高点 2.89 m，天花底面 2.99 m，不再切入。
- 模型层级或缩放问题：周边街景、对面商铺和侧翼体块仍留在场景文件中，但当前整合场景已停用，不再参与显示。

本轮没有把 Scene View 摄像机写进 Main Camera。

## 整改前 Scene View 状态

来源：`00_sceneview_before_screen.png`、`_edit_scene_audit.txt`。

| 项 | 整改前观察 |
|----|------------|
| Pivot | 约 `(0.35, 1.20, -4.40)` |
| Rotation | 约 `(12, 32, 0)` |
| Size | 约 1.15 |
| Near / Far | 约 0.0115 / 2300 |
| Perspective | Perspective |
| Center / Local | 工具栏为 Center、Local |
| Isolation | 未处于 Isolation |
| AI Navigation | 面板打开；Show NavMesh、Show Path Polygons 曾为勾选 |
| 画面 | 屋顶、灯具、斜梁和门头叠在一起，招牌文字镜像 |

对完整店面根对象执行 Frame Selected 后，观察中心回到店面，但近裁剪过小、导航叠加和真实穿模仍在，所以只框选不能单独修好画面。

## 当前 Scene View 检查角度

当前正式截图使用 Scene 窗口实际画面，路径在 `ProjectManagement/Reports/Visual_Remediation_V042/`。

| 角度 | 文件 | Pivot | Rotation | Size | 投影 |
|------|------|-------|----------|------|------|
| 正面 | `sv_front.png` | `(1.20, 2.10, -8.40)` | `(4, 0, 0)` | 6.40 | Perspective |
| 左侧 | `sv_left.png` | `(0.40, 1.50, -2.60)` | `(8, 90, 0)` | 8.20 | Perspective |
| 右侧 | `sv_right.png` | `(1.40, 1.50, -2.60)` | `(8, 270, 0)` | 8.20 | Perspective |
| 入口斜视 | `sv_entrance.png` | `(1.20, 1.80, -8.20)` | `(10, 322, 0)` | 7.20 | Perspective |
| 后厨斜视 | `sv_kitchen.png` | `(-0.55, 1.30, -5.20)` | `(10, 90, 0)` | 0.55 | Perspective |
| 屋顶 | `sv_roof.png` | `(1.10, 3.40, -7.60)` | `(24, 327, 0)` | 7.60 | Perspective |
| 整店俯视 | `sv_top.png` | `(0.90, 0.60, -2.60)` | `(90, 0, 0)` | 10.50 | Orthographic |
| 室内俯视 | `sv_top_interior.png` | `(0.40, 0.80, -3.20)` | `(90, 0, 0)` | 6.40 | Orthographic |

室内俯视拍摄时临时关闭天花和上层屋顶 Renderer，拍完立即恢复。当前近裁剪 0.05，远裁剪 250，动态裁剪关闭。Show NavMesh 与 Show Path Polygons 已关闭。AI Navigation 面板仍停在窗口右侧，属于编辑器叠层，不改变场景几何。

`source=camera` 的 Scene View 离屏渲染会把天空画成灰底，并留下一条竖直亮缝。同一机位的 Scene 窗口截图显示正常天空。这条亮缝没有对应碰撞体，`SkyWall`、`SkyPlane` 均为停用。它记为截图路径差异，不是建筑穿模。

## 建筑结构复查

| 对象 | 判定 |
|------|------|
| 门头与屋顶 | 整改后正面和屋顶斜视中，门头位于上层体块下方，未见切入屋顶 |
| 斜向屋檐 / 雨棚 | 当前店面保留入口雨棚；周边斜梁和邻铺屋顶已停用 |
| 天花板 | `Ceiling` 范围 y=2.99..3.11，保持室内顶面 |
| 梁 | 旧 `CeilingBeams_Shell` 随旧外壳停用 |
| 吊灯 | 六盏灯最高点 2.89 m，低于天花底面，未穿顶 |
| 墙体、玻璃、门窗 | 正面可见完整门窗和玻璃，未见整面墙体重叠 |

上层体块 `Own_UpperRoof` 仍是本店屋顶，范围约 y=6.47..6.63。侧视仍能看到上层盒子与底层墙之间的分层，这是店面外壳造型，不是邻铺穿插。

## 周边建筑处理

当前只保留米线大王门店、入口必要结构、近处人行道 `Sidewalk_Near` 和路缘 `Curb_Near`。外部背景改由天空盒提供。

已停用、未从项目删除的对象包括：

- `Ye5_Building` 整组街景
- 对面咖啡、书店、诊所立面
- 左右邻铺体块 `Near_Neighbor_*`、`Near_L_Mass`、`Near_R_Mass`
- 远景楼 `Far_Tower_*`、`Far_Block_C`、`SideBlock_L/R`
- 道路、远侧人行道、`GroundFill`、`SkyWall`
- 旧外壳 `StoreRestore_Root` 中的室外店铺和 `SkyPlane`
- 本店侧翼 `Own_Wing_L`、`Own_Wing_R`

共享 Prefab 和美术源文件没有删除。
