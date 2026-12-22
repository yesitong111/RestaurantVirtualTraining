# 门店空间重建 Phase C

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-21 |
| 场景 | `Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity` |
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 开工 HEAD | `9f4a70a4af8d42101739071bc08be1e41bb63be2` |
| 方案 | `Plans/Store_Spatial_Construction_v3.md` 方案 C |
| QA | 流程到 **E**（四项 AutoTest）。空间视觉 **FAIL** |
| 1:1 | **否**。开间、桌数、门宽均为估算 |

## 1. 结论

前厅已经从“右侧三桌、左侧空地、隔断封门”改成可走的左柜台、中过道、右卡座，后厨包住锁定工位，员工能从绿帘门洞进出。

第一人称画面仍不像实拍米线店。柜台是盒体，卡座从入口右侧偏暗，桌面沿用现有棕色 Prefab。按本阶段门槛，**空间视觉 FAIL**，不把 AutoTest 通过写成视觉通过。

## 2. 真实参考

本轮对照 `D:\ZHUOMIANdesktop\米线店` 与已建编号：

- 入口：`STORE-IMG-051` `052`，`STORE-VID-001-F001`，`STORE-VID-20261221` t00/t04
- 卡座桌列：`STORE-IMG-001`–`009`，t12/t16。木卡座、木墙裙、方桌、方凳。一线可见多张桌
- 左柜台：`STORE-IMG-010`–`013`，t20/t24。木柜、白台、灯箱
- 玻璃与下柜：`STORE-IMG-011` `026`–`028`
- 员工口：`STORE-IMG-010` `012`，t20/t32。绿帘，净宽估算 0.90 m
- 后厨：`STORE-IMG-014` `041` `045` `046` `049` `050`

无法尺量的尺寸标估算。未把布艺沙发换上去。未新增无卡座对应的单人桌。t28 转角桌因与隔断冲突未保留。

## 3. 空间冲突怎么处理

锁定设备沿 X 轴停在后厨，真店是左纵柜台。设备不移动。建筑向进深扩大，前厅按左柜、中道、右卡座重建，后厨留在隔断之后。真店后厨主要在左柜台后方，本场景后厨为容纳横向工位带而更横。

室内由约 `7.10 × 8.15 m` 扩到地板 `7.10 × 11.70 m`，前墙到 z=-8.40，后墙到 z=3.40，层高仍 3.05 m。

## 4. 实际改动

### 建筑

| 对象 | 改前 | 改后 |
|------|------|------|
| Floor_Indoor | 约 7.10 × 8.15 | pos (1.40, -0.05, -2.45)，scale (7.10, 0.10, 11.70) |
| 左右后墙、天花 | 旧进深 | 随新进深拉长 |
| 前墙 | z=-6.80 | 新 `Wall_Front_*_V3` 在 z=-8.40，旧前墙停用 |
| 门框 / Ye3 / Ye5 | 原入口 | 南移 1.60 m，门槛回到 z=-8.15 |
| 玩家 | 旧出生点 | (1.15, 0.02, -7.45) |

### 新增 `StoreSpatial_V3`

- `FOH_LeftCounter`：木纹柜身、白台面、踢脚、布幔、四联灯箱。尽端 z=-3.70
- `FOH_Dining_V3`：8 个 `StoreBanquette_WoodModule`，背板与靠垫，5 张 `StoreTable_SquarePedestal`，5 张 `StoreStool_WoodCushion`
- `OpenKitchen_V3`：下柜、白台、玻璃、铝框、员工门洞、绿帘
- `BOH_Support_V3`：`StoreSink_Double`、直立双门冰柜、切配台、钢架、烟罩

旧 `OpenKitchen_GlassPartition`、`FOH_Dining_YeVeto` 停用，没有删除。没有 Apply 回源 Prefab。

### 通道

| 通道 | 实测 |
|------|------|
| 中央顾客过道 | 凳外缘到柜台约 4.3 m。训练开间宽于真店 |
| 员工门洞 | 门框内约 0.89 m，高 2.10 m |
| 卡座到隔断 | 0.306 m |
| 桌到卡座 | 0.315 m |

Play Mode 实走：顾客过道尽头被隔断挡住；员工从过道绕到门洞进入后厨，再走回前厅。

## 5. 核心设备

对照 `ProtectedEquipment_PreSpatialRemaster_20261214.json`：

**ALL_UNCHANGED_OK**

施工后快照：`Git/SceneSnapshots/ProtectedEquipment_PostSpatialV3_20261221.json`

联合 Bounds 仍为 `(-0.262, -0.117, -0.991) → (3.278, 1.954, 0.454)`。

施工中曾误跑基线导出，只改了 `capturedUtc`。已把该基线文件恢复到提交前内容，没有把误写结果留在基线里。

## 6. Game View

截图目录：`Reports/Store_Spatial_Remaster_Phase_C/Screenshots/`

| 文件 | 内容 | 判断 |
|------|------|------|
| `01_entrance_whole_store.png` | 入口正视 | 正视主要看到隔断和后厨。FOV 36，左柜和右座要转头 |
| `02_entrance_left_counter.png` | 左柜台 | 灯箱、白台、木纹柜身、尽端绿帘可见。柜身仍是盒体 |
| `03_entrance_center_aisle.png` | 中央过道 | 过道通向隔断，地面可走 |
| `04_entrance_right_banquette.png` | 右卡座桌列 | 桌凳成列，卡座贴右墙。座面偏暗 |
| `05_banquette_look_front.png` | 从就餐区看入口 | 木墙、入口门、右侧柜端可见 |
| `06_foh_open_kitchen.png` | 前厅看开放厨房 | 玻璃可看穿，工位、冰柜、货架在后厨 |
| `07_kitchen_to_foh.png` | 后厨看前厅 | 左座、中门、右柜关系清楚 |
| `08_staff_door.png` | 员工门洞 | 绿帘和门框可见，帘后能看到后厨 |
| `09_near_core_equipment.png` | 靠近核心工位 | 能站到调料架前，设备在房屋内 |
| `10_store_topdown.png` | 俯视 | 左柜、中道、右桌列、隔断、后厨同时可见。此张临时把 FOV 调到 72 并隐藏天花，拍完已恢复 |

截图时训练 HUD 暂时关闭，避免挡住空间。没有改 HUD 控制器。

## 7. 测试

| 项 | 结果 |
|----|------|
| Console groundTruth errors | 0 |
| ChickenStockFlowAutoTestV2 | PASSED |
| BrothFlowAutoTest | PASSED |
| NoodleFlowAutoTest | PASSED |
| OrderCompletionAutoTest | PASSED |
| 指纹 | ALL_UNCHANGED_OK |

## 8. 视觉门槛

| 门槛 | 结果 |
|------|------|
| 房屋包住锁定设备 | PASS |
| 核心设备 Transform 未变 | PASS |
| 前厅后厨关系 | PASS |
| 左柜、中道、右卡座可辨 | 有条件 PASS。入口正视要转头才看全 |
| 卡座长度和桌列有参考 | 布局 PASS，外观未达实拍 |
| 中央通道可走 | PASS |
| 员工能进后厨 | PASS |
| 顾客不能从过道穿进后厨 | PASS。门洞留给员工 |
| 家具贴地 | PASS |
| 无明显穿模 | Bounds 抽检 PASS。货架与切配台仅隔 2.6 cm |
| 房屋不再过小、设备不在屋外 | PASS |
| 主要第一人称像布局合理的米线店 | **FAIL** |

总评：**FAIL**。本阶段停在空间重建，不进入材质、UI、特效。

## 9. Git

- Commit：`54a4fb5cd31fb60409ce43053a824bf86463c14a`
- 说明：`feat(scene): 重建真实门店前厅后厨与员工通道布局`
- 只暂存本阶段场景、方案、报告、截图、指纹和中文日志。开工前已脏的 YeBroth 材质、Ye5 材质和 TMP 字体不纳入本次提交。
- Push：成功，`9f4a70a..54a4fb5` 到 `origin/cursor/store-p0-shell-remaster-f844`。
