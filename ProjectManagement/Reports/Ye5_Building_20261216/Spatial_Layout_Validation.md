# 空间布局验证（见青 ye5 上层建筑+厚街 · 2026-12-16）

| 字段 | 值 |
|------|-----|
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 参考 | Store_Reference_Bible；STORE-IMG-051/052；Blender **5.2.5** |
| 工具 | `StoreYe5BuildingStreetApplier` + `Ye5_Building_Street.fbx` |
| 指纹 | `ProtectedEquipment_PostYe5_Verify.txt` → **ALL_UNCHANGED_OK** |
| 设备 | Transform / Collider / 父子 / FSM **未改** |
| AutoTest | NoodleFlow **PASSED**；BrothFlow **PASSED**；Console Error **0** |
| 店内 | **未重铺** |

## 本轮

1. 招牌上方：骑楼 soffit + 上层墙/窗框/窗台/檐口/女儿墙（有厚度），不再是浮空招牌板。
2. 门外街：厚人行道 + 加高路牙 + 车行道中线；对面三家不同门面（咖啡双门+雨棚圆标 / 书店凹门网格窗+盒招牌 / 诊所单门条招牌）。
3. Blender 5.2.5 建 FBX 入库；场景轴对齐用 Unity 厚街铺装。

## Game View

| 文件 | 内容 |
|------|------|
| `01`–`05` `*_ye5.png` | 店内抽查（未重铺） |
| `06_door_outdoor_ye5.png` | 门外望出（路牙/马路/对面门面） |
| `07_storefront_exterior_ye5.png` | 门外店面特写（上层建筑） |

路径：本报告 `Screenshots/`；Agent Store `media/spatial-remaster/`。

## 总判

**FAIL（画面仍未达产品级真实街边店）。不得把 AutoTest 绿写成画面 PASS。**

进步：07 上层不再纯白浮空；06 有路牙/车行道区分与三家不同几何门面。  
仍 FAIL：门面与街景仍偏低模色块，材质/细节不足，未达真实商业街。

指纹 **ALL_UNCHANGED_OK**；流程 AutoTest **绿**。
