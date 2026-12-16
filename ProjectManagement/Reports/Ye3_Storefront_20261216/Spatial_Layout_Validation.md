# 空间布局验证（见青 ye3 门头 · 2026-12-16）

| 字段 | 值 |
|------|-----|
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 参考 | Store_Reference_Bible；STORE-IMG-051/052；Blender **5.2.5** |
| 工具 | `StoreYe3StorefrontApplier` + `Ye3_Storefront_Facade.fbx` |
| 指纹 | `ProtectedEquipment_PostYe3_Verify.txt` → **ALL_UNCHANGED_OK** |
| 设备 | Transform / Collider / 父子 / FSM **未改** |
| AutoTest | NoodleFlow **PASSED**；BrothFlow **PASSED**；Console Error **0** |
| 穿模 | 门头 vs 锁定设备 **0**；FOH 家具保持 ye2 无穿插 |

## 本轮

按真实窄长店门头（蒙自源）在 Blender 建玻璃立面+灰 fascia+绿圆标+「蒙自源」字+骑楼 soffit+开敞玻璃门，导入 Unity；隐藏前木实墙；街面广场/对面玻璃铺面。禁止色块方盒门头充数。

## Game View

| 文件 | 内容 |
|------|------|
| `01_entrance_inward_ye3.png` | 入口向内 |
| `02_foh_banquette_ye3.png` | 前厅卡座 |
| `03_partition_glass_boh_ye3.png` | 玻璃隔断 |
| `04_boh_stations_ye3.png` | 工位 |
| `05_chicken_stainless_ye3.png` | 不锈钢特写 |
| `06_door_outdoor_ye3.png` | 门外望出 |
| `07_storefront_exterior_ye3.png` | **门外店面特写**（门头/招牌/玻璃门） |

路径：本报告 `Screenshots/`；Agent Store `media/spatial-remaster/`。

## 总判

**FAIL（画面仍未达产品级真实店）。不得把 AutoTest 绿写成画面 PASS。**

原因：门外街景对面铺面仍偏模块灰盒，HDRI 草地偶现；门头已是玻璃+招牌结构但仍缺真实材质/反射深度。

指纹 **ALL_UNCHANGED_OK**；流程 AutoTest **绿**。
