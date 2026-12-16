# 空间布局验证（见青 ye4 门外 · 2026-12-16）

| 字段 | 值 |
|------|-----|
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 参考 | Store_Reference_Bible；STORE-IMG-051/052；STORE-VID；Blender **5.2.5** |
| 工具 | `StoreYe4OutdoorApplier` + `Ye4_Outdoor_Street.fbx` + 招牌贴图「蒙自源」 |
| 指纹 | `ProtectedEquipment_PostYe4_Verify.txt` → **ALL_UNCHANGED_OK** |
| 设备 | Transform / Collider / 父子 / FSM **未改** |
| AutoTest | NoodleFlow **PASSED**；BrothFlow **PASSED**；Console Error **0** |
| 店内 | 本轮未重铺（保持 ye2/ye3） |

## 本轮

1. 招牌汉字：去掉挤压乱字网格，改用清晰「蒙自源」贴图；绿圆标保留（实拍有）。
2. 门外：清除 ye3 复制灰模块；人行道砖+沥青大覆盖；对面 6 家不同门面；堵 HDRI 草地地平线。
3. Blender 5.2.5 建街景 FBX 入库；场景轴用 Unity 对齐铺装。

## Game View

| 文件 | 内容 |
|------|------|
| `01_entrance_inward_ye4.png` | 入口向内（店内未重铺） |
| `02_foh_banquette_ye4.png` | 前厅卡座 |
| `03_partition_glass_boh_ye4.png` | 玻璃隔断 |
| `04_boh_stations_ye4.png` | 工位 |
| `05_chicken_stainless_ye4.png` | 不锈钢特写 |
| `06_door_outdoor_ye4.png` | 门外望出 |
| `07_storefront_exterior_ye4.png` | **门外店面特写**（蒙自源可读） |

路径：本报告 `Screenshots/`；Agent Store `media/spatial-remaster/`。

## 总判

**FAIL（画面仍未达产品级真实店）。不得把 AutoTest 绿写成画面 PASS。**

进步：07 招牌「蒙自源」可读；06 已非同一灰盒复制、草地地平线已压。  
仍 FAIL：对面门面仍偏低模色块；街景材质/反射深度不足；未达商业街边店真实感。

指纹 **ALL_UNCHANGED_OK**；流程 AutoTest **绿**。
