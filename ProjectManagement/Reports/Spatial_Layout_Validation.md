# 空间布局验证（阶段 B · 第 1 轮）

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-14 |
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 工具 | `StoreSpatialRemasterV03Applier`（**未**跑 `StoreP4AcceptanceApplier`） |
| 外壳 | `StoreShell_Unique_V03`；`Unique_V02` 已隐藏；`KitchenEnvironment` Collider 全关 |
| 室内范围 EST | X **-1.8..4.2**（宽 6.0），Z **-5.2..2.0**（深 7.2），深>宽 |
| 快照对照 | `ProtectedEquipment_PostV03_Verify.txt` → **ALL_UNCHANGED_OK** |

> **本报告不写产品视觉 PASS。** 不拿 AutoTest / 碰撞数字掩盖画面问题。

---

## 硬门槛对照

| # | 门槛 | 结果 | 证据 / 说明 |
|---|------|------|-------------|
| 1 | 锁定设备 Transform/尺寸 = 快照 | **PASS** | Apply 前后 fingerprint 全等 |
| 2 | 全在室内 | **PASS** | 8 台设备 Bounds 均在 envelope 内（鸡汤 maxX 3.28 < 4.2） |
| 3 | 不被墙切开、不在室外 | **PASS** | 相对 V02 右墙 x=2.90 切鸡汤 → V03 已消除 |
| 4 | 前后厅关系符合实拍 | **部分** | 有门→过道→隔断→后厨；比例/陈设仍偏教学，非实拍还原 |
| 5 | 玻璃上下结构 | **PASS** | 左实体柜台+台面；右上玻璃厚度+框；禁蓝 Cube/照片墙 |
| 6 | 靠墙卡座+桌 | **PASS** | 右墙连续卡座 + 4 桌一线（非居中堆） |
| 7 | 后厨操作空位 | **PASS** | 隔断 z=-1.70 → 设备前 z≈-0.99，净距 **≈0.71 m** |
| 8 | FP 动线可走通 | **部分** | Editor 多点位 Pose 可到入口/前厅/隔断/工位；未做完整 CharacterController 录制 |
| 9 | 无明显 Mesh 穿模 | **FAIL** | BOH 视角仍见 FX 条带伪影；桌/柱贴边风险；设备彼此 Bounds 重叠仍在（**未挪设备**，按规则保留） |
| 10 | ≥6 Game View | **PASS** | `media/spatial-remaster/` 01–07 |

### 阶段 B 总判（第 1 轮）

**未全过 → 不得写结构 PASS；停在修空间（第 1/3 轮）。**
不得进入阶段 C 材质/UI/特效终态包装。

---

## 相对「假 PASS」的修正点

| 问题 | 旧状态 | 本轮 |
|------|--------|------|
| 鸡汤在墙外 | Unique_V02 xMax=2.90 < 设备 3.28 | V03 xMax=4.20，设备在室内 |
| 双壳碰撞 | KE Collider 仍开 | KE Collider **0** enabled |
| 隔断穿设备 | 初版右柜 z=-1 穿 BOH | 改为 z=-1.7；右侧仅玻璃+踢脚，实体柜停在 stub |

---

## 截图（Game View）

1. `01_entrance_inward.png`
2. `02_foh_banquette.png`
3. `03_partition_glass_boh.png`
4. `04_boh_stations.png`
5. `05_chicken_machine.png`
6. `06_door_outdoor.png`
7. `07_ops_aisle.png`

路径：Agent Store `media/spatial-remaster/`；仓库不入库原始实拍。

---

## 第 2 轮建议（仍属阶段 B）

1. 清理/关闭错误 FX 条带（空材质粒子）——属视觉噪声，影响门槛 9
2. 检查右墙卡座/桌与 Wall_Right 的 Mesh 间隙
3. 室外门斗/骑楼几何（现门外仍空）
4. 可选：CharacterController 录制入口→工位路径无卡死
5. **仍禁止**移动锁定设备；设备互撞仅能改建筑

---

## 阶段 C 状态

**未开始**（阶段 B 硬门槛未全过）。
