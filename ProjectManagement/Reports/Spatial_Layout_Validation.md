# 空间布局验证（外壳 shell2 · 针对 01/02/03/06）

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-14 |
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 工具 | `StoreShellYeRemasterShell2Applier` |
| 范围 | 仅外壳；锁定设备禁止挪/缩/改 Mesh/Collider/父级世界坐标 |
| 快照 | `ProtectedEquipment_PostShell2_Verify.txt` → **ALL_UNCHANGED_OK** |
| UI / 状态机 / P4 | **未做** |

> **不写结构 PASS。** 完整正文与截图：Agent Store `docs/Spatial_Layout_Validation.md` + `media/spatial-remaster/*_shell2.png`。

---

## 本轮相对 `*_shell.png` 的修补

| 目标 | 处理 |
|------|------|
| `02` | 座垫 cream、靠背深色皮革感；桌面实色暖木（去掉墙用 plank） |
| `06` | 沥青地面 + 人行 + 对面白砖墙/门窗；不用钢板当街景 |
| `01` | 关裸 `Light_Ceiling_*`；灯罩网格 + 灯下弱 Point |
| `03` | 玻璃 alpha≈0.22 + 中横档；框加粗 |
| 右墙 | `M_Store_Wall_LongWhiteTiles`（非暗色瓦楞） |

---

## Game View 总判

**FAIL（仍像灰盒外壳；停止）。不得标结构 PASS。**  
指纹 **ALL_UNCHANGED_OK**。未进阶段 C。
