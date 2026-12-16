# 空间布局验证（见青 Ye 否决重做 · 2026-12-16）

| 字段 | 值 |
|------|-----|
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 工具 | `StoreYeVetoRemasterApplier` |
| 指纹 | `ProtectedEquipment_PostYeVeto_Verify.txt` → **ALL_UNCHANGED_OK** |
| 设备 | Transform / Collider / 父子 / FSM **未改**；未跑 `StoreP4AcceptanceApplier`；未改 `Time.timeScale` |
| 尺寸（估算） | 壳层约 **7.2 m（宽）× 9.6 m（深）× 3.1 m（高）**，窄长 |

## 本轮对照真实店（照片+视频）做了什么

1. **不锈钢**：提升 ChickenBroth / Workstation / ServingCounter / BrothPot / Metal_Plate 等材质亮度与金属度；去掉易发黑的 `metal_plate` Diffuse 乘暗；加补光与反射探针。
2. **扩壳 V04**：一地/一墙（下木裙+上浅砖）/一天花；门口镂空+门槛；室内瓷砖止于门槛。
3. **厚玻璃隔断**：实心贴砖/木柜基座 + 厚玻璃片 + 框/中档；双向透视（低 alpha）。
4. **家具**：Poly Haven CC0 `wooden_table_02` / `wooden_stool_02` + Blender 自建卡座模块（参考店内深棕皮垫+深木底座）；**不再**只用先前已 FAIL 的低模 StoreTable 充数。
5. **天空**：Poly Haven CC0 `kloppenheim_06` HDRI（非店内照片裁切）。
6. **FP 手**：`FirstPersonHandsPresenter` 表现层（读 `IsLadleHeld` / 篮父子启发式）。
7. **UI**：UGUI+TMP Formal Skin + 底部步骤/计时/评分条；未用 Toolkit。

## Game View（至少 6 张）

| 文件 | 内容 |
|------|------|
| `01_entrance_inward_ye.png` | 入口向内 |
| `02_foh_banquette_ye.png` | 前厅卡座 |
| `03_partition_glass_boh_ye.png` | 玻璃隔断看后厨 |
| `04_boh_stations_ye.png` | 工位 |
| `05_chicken_stainless_ye.png` | 电磁炉/鸡汤机不锈钢特写 |
| `06_door_outdoor_ye.png` | 门外 |

路径：本报告 `Screenshots/`；Agent Store `media/spatial-remaster/`。

## 总判

**FAIL（画面仍未达产品级）。不得把 AutoTest 绿写成画面 PASS。**

原因（一句）：壳层与家具材质仍偏灰盒/贴图重复，门外简几何，玻璃与灯光未到真实店读感。

指纹 **ALL_UNCHANGED_OK**。
