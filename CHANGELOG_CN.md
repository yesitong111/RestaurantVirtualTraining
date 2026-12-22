# 更新日志（中文）

## 2026-12-22 — V0.4.2 原始设备恢复与后厨操作方向校准

- 汤底制作恢复为原始 AI 工作站 `RiceNoodle_Workstation`，停用电磁炉柜替代模型，没有用方块重做设备
- 员工主走廊改到后厨中线并面向设备操作面。煮面、放碗、汤底、鸡汤按真实操作顺序沿柜台内侧排列
- 切配、案板和炸炉放在员工身后；冰箱、双槽和货架放在员工左侧。热水器和独立洗手池因无合格模型只登记缺口
- 停用当前场景中的周边商铺、邻楼和多余街景，只保留本店、入口过渡和天空背景
- 吊灯收回室内，最高点低于天花。Scene View 近裁剪和导航叠加已复查，Main Camera 未改成观察机位
- 四项 FlowAutoTest 通过。UI V0.4.1 保持不动
- 报告：`ProjectManagement/Reports/Visual_Remediation_V042_Report.md`、`SceneView_Camera_and_Geometry_Audit.md`、`Original_Equipment_Asset_Recovery.md`、`Employee_Workstation_Layout_Report.md`

## 2026-12-22 — V0.4.1 米线大王餐饮培训系统 UI 产品化

- 主菜单改为实时三维门店背景加左侧品牌轨，使用专用菜单摄像机，菜单态不显示训练 HUD
- 主菜单增加食材设备认知、米线制作实训、岗位考核三张模块卡；开始培训后的工位选择改为带场景图的三张工位卡
- 训练 HUD 改为顶栏、左侧目标卡、底部操作提示和右侧工位进度，米线模块不再叠显示汤底工位步骤
- 暂停页和成绩报告按同一套纸面、强调色、圆角和按钮状态重做。报告读取现有结算摘要，不另算分数
- 训练 HUD 的工位文字改为分行排版，状态枚举在界面上显示为中文；成绩报告拆成完成情况、正确步骤、错误步骤和扣分原因
- 按钮补齐悬停、按下、焦点和禁用反馈。1920×1080、1280×720 和 16:10 主菜单已截图检查
- 四项 FlowAutoTest 通过。空间比例和设备布局未改，空间视觉验收仍为 FAIL
- 报告：`ProjectManagement/Reports/UI_Product_Quality_Acceptance_v2.md`、`ProjectManagement/UI_Design/UI_Design_System_v2.md`、`ProjectManagement/UI_Design/UI_Reference_Study_v2.md`

## 2026-12-21 — V0.4.0 米线餐饮空间比例与设备布局校准

- 整合场景按实拍估算把后厨放到左侧柜台玻璃后，室内净宽约 6.68 m、进深约 11.60 m。这是估算，不是尺量 1:1
- 员工主站位改到 (-0.88, 0.05, -7.05) 并面向玻璃。煮面移到 (0.18, 0.05, -7.05)，放碗到 (0.14, 0.84, -6.05)，汤底锅到 (0.20, 0.97, -5.05)，鸡汤机到 (0.18, 0.05, -4.00)
- 切配台、炸制外观和原培训工作台放到员工身后左墙；冰柜、双槽和货架放到员工左侧。洗手池、热水器和柜台下冷柜因无合格模型只登记缺口
- 前厅改为左服务柜台、上玻下柜、顾客过道、右侧 12 段模块卡座，以及 5 张一线方桌、1 张窗边桌和 2 张后场桌
- 汤底锅抬到电磁炉柜后，料包、汤勺、配菜和肉片按原相对位置重新落位，避免掉到地面下
- 可见品牌改为「米线大王」。后厨一侧横幅可读，前厅斜看横幅仍是镜像
- 主菜单改为左侧品牌卡片并露出当前三维前厅；训练 HUD 仍保留原培训信息条
- 设备 Mesh、脚本、Collider 数量与改前一致；四项 FlowAutoTest 通过
- 空间视觉验收 **FAIL**：卡座、地砖、炸炉外形、缺失设备和培训设备仍明显不像实拍。报告见 `ProjectManagement/Reports/Store_Spatial_1to1_Acceptance_v4.md`

## 2026-12-21 — V0.3.0 米线门店前厅与后厨空间重建

- 整合场景扩大室内进深，前厅改为左服务柜台、中央顾客过道、右侧长卡座与 5 桌 5 凳
- 后场改为上玻下柜，左端留员工门洞与绿帘；旧横贯隔断和旧 3 桌卡座停用未删
- 后厨补双槽、直立冰柜、切配台、货架、烟罩；锁定设备 Transform 未改
- 四项 FlowAutoTest 串行 PASSED；指纹 `ALL_UNCHANGED_OK`
- 空间视觉验收 **FAIL**：柜台仍是盒体，卡座从入口右侧辨识偏弱，桌面不是实拍浅黄色。不宣称 1:1
- 报告：`Reports/Store_Spatial_Remaster_Phase_C.md`、`Reports/Spatial_Layout_Validation_v3.md`

## 2026-12-21 — Visual Remediation v2 第一阶段

- 鸡汤步骤道具显隐：Empty 显示备料整鸡，隐藏双成品碗与锅内熟鸡块；入锅后不再重复显示整鸡；复位回到初始显示
- 主菜单与训练 HUD 分离：替换烘焙了训练 HUD 的厨房背景图；菜单态关闭训练 HUD 绘制
- 主菜单标题/副标题分层，主次按钮对比度与间距修正
- 锁定设备指纹 `ALL_UNCHANGED_OK`；ChickenStock / Broth / Noodle / Order AutoTest 串行 PASSED
- 截图与报告：`Reports/Visual_Remediation_Phase_A/`

## 2026-12-16 — 见青 ye5 上层建筑+厚街（画面仍 FAIL）


- Blender 5.2.5：骑楼/上层墙窗檐口有厚度；厚人行道+路牙+车行道；对面三家不同门面几何
- 指纹 `ALL_UNCHANGED_OK`；煮面/高汤 AutoTest PASSED；店内未重铺
- 截图 `*_ye5.png`；验证 **FAIL**；报告 `Reports/Ye5_Building_20261216/`

## 2026-12-16 — 见青 ye4 门外招牌/街景（画面仍 FAIL）

- 招牌贴图纠正为清晰「蒙自源」（去乱字网格）；绿圆标保留（实拍有）；Blender 5.2.5 街景 FBX 入库
- 清除 ye3 复制灰模块；人行道+沥青覆盖；对面不同门面；堵草地地平线；指纹 `ALL_UNCHANGED_OK`；煮面/高汤 AutoTest PASSED
- 截图 `*_ye4.png`；验证 **FAIL**；报告 `Reports/Ye4_Outdoor_20261216/`；店内未重铺

## 2026-12-16 — 见青 ye3 玻璃门头（画面仍 FAIL）

- Blender 5.2.5 建 `Ye3_Storefront_Facade`（STORE-IMG-051/052：玻璃立面+fascia+蒙自源字+骑楼）；指纹 `ALL_UNCHANGED_OK`；煮面/高汤 AutoTest PASSED
- 截图 `*_ye3.png`（含门外店面特写）；验证 **FAIL**；报告 `Reports/Ye3_Storefront_20261216/`

## 2026-12-16 — 见青 ye2 实锤修复（画面仍 FAIL）

- 相对 `72f3d47`：连续卡座+台柱桌、碗架承托、移除 FP 卡通手、门头 fascia、不锈钢去菱纹提亮、墙漆+细砖；指纹 `ALL_UNCHANGED_OK`；桌椅穿模 0
- 截图 `*_ye2.png`；验证 **FAIL**；报告 `Reports/Ye2_VisualFix_20261216/`

## 2026-12-16 — 见青否决重做（画面仍 FAIL）

- 锁定设备指纹 `ALL_UNCHANGED_OK`；仅恢复不锈钢材质观感（ChickenBroth/工位等）；未改 Transform/FSM；未跑 P4
- 扩壳 V04（估算 7.2×9.6×3.1 m）、厚玻璃隔断、Poly Haven CC0 桌凳 + Blender 卡座、kloppenheim_06 天空、FP 手表现层、UGUI 产品条
- 截图 `*_ye.png`；验证 **FAIL（仍偏灰盒）**；报告 `Reports/YeVeto_Remaster_20261216/`

## 2026-12-14 — 外壳 Prefab 家具替换（观感仍 FAIL）

- 见青 Ye：用已验收 `StoreTable` / `StoreBanquette` / `StoreStool` 替换方块桌凳卡座；沿右墙摆放；锁定设备指纹 `ALL_UNCHANGED_OK`
- 玻璃中性透明+框；门外简几何（街/人行/天空），非整面贴图墙板
- 工具：`StoreShellPrefabFurnitureApplier`；截图 `*_prefab.png`；**不得写结构 PASS**；未改 UI/状态机/P4

## 2026-12-14 — 外壳 shell2（针对 01/02/03/06 · 观感仍 FAIL 停止）

- 仅外壳：卡座布/皮革感与桌面暖木分离；门外沥青/人行/对面墙（禁钢板街景）；灯罩网格降天花爆斑；玻璃片 a≈0.22+中档；右墙白砖
- 工具：`StoreShellYeRemasterShell2Applier`；指纹 `ProtectedEquipment_PostShell2_Verify.txt` → **ALL_UNCHANGED_OK**
- 截图：store `media/spatial-remaster/*_shell2.png`；验证仍 **FAIL（灰盒）**；**不得写结构 PASS**；未进阶段 C / 未改 UI/状态机

## 2026-12-14 — 外壳网格/材质重做（Ye 批准 · 观感仍 FAIL）

- 仅外壳：分段木墙、柜体分格、启用透明玻璃、无实拍天花+梁、镂空门框与门外几何、卡座桌重网格
- 复用 `M_Store_*` / `M_Store_Metal_Plate` / `Mat_DoorGlass`；锁定设备指纹 `ALL_UNCHANGED_OK`
- 验证与截图：`*_shell.png`；**不写结构 PASS**；未进阶段 C

## 2026-12-14 — 空间重制阶段 B 第 2–3 轮（终局 FAIL）

- R2：隐藏冲突壳/拉伸标语/FX renderer；关 KE 实拍天花；玻璃 MR 关闭防雾；重建柜台；室外平色；指纹 `ALL_UNCHANGED_OK`
- R3：右墙板条、凹进柜门、加厚桌面、室外 Unlit 体量；指纹仍 `ALL_UNCHANGED_OK`
- 验证：`Reports/Spatial_Layout_Validation.md` + Agent Store `docs/` — 门槛 **5/6 Game View 仍 FAIL**；**阶段 B FAIL 停止**；**不得进阶段 C**；截图 `media/spatial-remaster/*_r2.png` / `*_r3.png`

## 2026-12-14 — 空间重制阶段 A+B 第 1 轮（结构未全 PASS）

- **阶段 A**：锁定培训设备；`Protected_Equipment_Anchors.md` + JSON 快照；`Store_Layout_Remaster_Plan.md`（室内 EST 6.0×7.2，深>宽）
- **阶段 B**：新建 `StoreShell_Unique_V03`（扩右墙包住鸡汤）；隐藏 V02；关闭 KE Collider（去双壳）；开放厨左实柜+右厚玻璃；右墙卡座+桌
- 锁定设备 fingerprint：**ALL_UNCHANGED_OK**；**未**跑 StoreP4AcceptanceApplier；**未**改状态机
- 验证：`Reports/Spatial_Layout_Validation.md` — 硬门槛 **未全过**（穿模/FX 伪影等）；**不得写结构 PASS**；停在修空间（1/3）
- store：`docs/` 锚点与方案；`media/spatial-remaster/` Game View ×7

## 2026-12-14 — P4 视觉验收（产品视觉诚实 FAIL）

- Skybox 保留 Default；Ambient Trilight；ReflectionProbe Kitchen/Entrance/FOH + RenderProbe
- 交互距 2.8；面篮触发体放大；天花点光封顶；KE/ServingCounter collider 审计保留
- AutoTest 串行：Noodle/Broth/Order/ChickenStockV2 **全部 PASS**；Console 无新增 Error
- Windows64 构建 dry-run **valid**；Player 版本 0.2.0（未打正式包）
- 工具：`StoreP4AcceptanceApplier.cs`；报告：`ProjectManagement/Reports/P4_Visual_Acceptance_20261214/`；store `docs/P4_Visual_Acceptance_Report.md` + `media/p4-acceptance/`
- **产品视觉诚实判定：FAIL / 未 PASS**

## 2026-12-14 — P3 UI 手感（PlayCraft 未加载已记录）

- PlayCraft：本会话 MCP **未加载**；参考板 `ProjectManagement/UI_Design/PlayCraft_UI_Reference_Board.md`
- UGUI+TMP 产品化：主菜单/模块/HUD/暂停/成绩（`TrainingUiP3ProductPassApplier`）
- 修复 FormalSkin HUD `SetStretch` 锚点（避免 TMP 竖排）
- 汤勺/面篮反馈：`TrainingStationFeelFeedback` + 篮沿 `PlaySuccessPulse`；**不用** Toolkit / **不**改 timeScale
- 报告：`ProjectManagement/Reports/P3_UI_Feel_20261214/`；store `docs/P3_UI_Feel_Report.md` + `media/p3-ui/`
- **产品视觉诚实判定：FAIL / 未 PASS**（UI 可读性提升，非终态）

## 2026-12-14 — P2 材质与 FX（VD-12 PASS；产品视觉未 PASS）

- 修复 `FX_Bubbles`/`FX_Steam` NULL → `M_HotWater_Particle`（场景+Prefab）
- 不锈钢补 `metal_plate` BaseMap 并调 Metallic/Smoothness/tiling
- Unique 地砖/天花独立 mat；右墙长白砖；玻璃略清；水面色微调
- 工具：`StoreP2MaterialsFxApplier.cs`
- **产品视觉诚实判定：FAIL / 未 PASS**；VD-12 **PASS**

## 2026-12-14 — P1 可读性（产品视觉仍未 PASS）

- 口号 TMP：取消非均匀拉伸，去掉 Emission 拖影
- 天花灯贴顶（y≈2.98）；暖光带降强
- 门口 `ArcadeGeometry_P1` 柱+雨棚+门斗；室外 Backdrop 后推
- `StoreServiceCounter` 可视抬地；烟罩/层架重定位；灯箱标题复位
- 工具：`StoreP1ReadabilityApplier.cs`
- 截图：`ProjectManagement/Reports/P1_Readability_20261214/Screenshots/`
- **产品视觉诚实判定：FAIL / 未 PASS**（可读性改善，未达产品门禁）

## 2026-12-14 — P0 / V0.2.0 唯一外壳与窄长开间

- **场景**：`KitchenFullWorkflow_IntegrationPrototype` 落地 `StoreShell_Unique_V02`
  - 消解双壳视觉：`KitchenEnvironment` MeshRenderer 关闭，**保留** BoxCollider
  - 窄长外壳约 **5.6×9.0 m**（进深 > 面宽）
  - 开放式厨房：下半实体柜台 + 上半真几何玻璃框（非照片墙）
  - 前厅靠右墙连续卡座 + 桌凳重排（避开鸡汤机）
  - `ServingCounter` 立方体仅关渲染，保留交互 Collider
- **工具**：`Assets/Editor/StoreP0ShellRemasterApplier.cs`
- **快照**：`ProjectManagement/Git/SceneSnapshots/…_P0pre_20261214_124843.unity`
- **截图**：`ProjectManagement/Reports/P0_Shell_Remaster_20261214/Screenshots/`
- **判定**：结构门禁 **PASS**；产品级视觉仍 **未 PASS**（灯箱/室外/材质/UI → P1+）
- **保护**：未改汤底/煮面/鸡汤/订单考核状态机；未提交字体 / STORE008 / 审计 / skills / mcp
