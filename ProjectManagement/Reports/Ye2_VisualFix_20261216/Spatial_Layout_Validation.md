# 空间布局验证（见青 ye2 实锤修复 · 2026-12-16）

| 字段 | 值 |
|------|-----|
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 基线提交 | `72f3d47`（保留） |
| 工具 | `StoreYe2VisualFixApplier` + 门口外场补丁 |
| 指纹 | `ProtectedEquipment_PostYe2_Verify.txt` → **ALL_UNCHANGED_OK** |
| 设备 | Transform / Collider / 父子 / FSM **未改**；未跑 `StoreP4AcceptanceApplier` |
| 穿模（桌椅 AABB） | **0 hit**（table↔stool gapX≈0.19 m；banquette↔table gapX≈0.43 m） |

## 本轮对照 `media/spatial-remaster/*_ye` 实锤做了什么

1. **02 桌椅**：去掉开架木桌；改连续卡座 `YeBanquette_Continuous` + 黑色台柱桌 + 过道凳；落地；桌凳/卡座 AABB 无穿插。
2. **04 白碗**：不改 `ServingBowl_Root`；新建 `Ye2_BowlShelf` 承托台面。
3. **05 卡通手**：移除 `FirstPersonHandsPresenter` 与 `FP_Hands_*`；默认无绿白红道具手。
4. **06 门外**：删除门口挡视线的米色 Opp 方板/深色门洞板；本店门头加 fascia/招牌/雨棚/侧玻璃；外场改广场+车道+斑马线。仍偏灰盒。
5. **05 不锈钢**：只改材质——清菱形 `metal_plate` 法线/暗 Diffuse，提高金属度与平滑度，补光+探针。
6. **墙地**：上墙素色漆（非整墙壁纸）；地砖换 FloorTiles08 并提高 tiling，去掉大棋盘观感。

## Game View（`*_ye2.png`）

| 文件 | 内容 |
|------|------|
| `01_entrance_inward_ye2.png` | 入口向内 |
| `02_foh_banquette_ye2.png` | 前厅连续卡座 |
| `03_partition_glass_boh_ye2.png` | 玻璃隔断看后厨 |
| `04_boh_stations_ye2.png` | 工位（碗在台架上） |
| `05_chicken_stainless_ye2.png` | 电磁炉/鸡汤机特写 |
| `06_door_outdoor_ye2.png` | 门外 |

路径：本报告 `Screenshots/`；Agent Store `media/spatial-remaster/`。

## 总判

**FAIL（画面仍未达产品级）。不得把 AutoTest 绿写成画面 PASS。**

原因（一句）：门外街景与设备不锈钢仍偏灰盒/扁平，未到真实店门头与拉丝钢读感；卡座为连续坐席但家具仍偏简模。

指纹 **ALL_UNCHANGED_OK**；桌椅穿模 **已清**（故允许推送）。
