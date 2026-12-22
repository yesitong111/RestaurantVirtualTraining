# P2 材质与 FX 报告

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-14 |
| 分支 | `cursor/store-p0-shell-remaster-f844`（PR #16） |
| 工具 | `Assets/Editor/StoreP2MaterialsFxApplier.cs` |
| 测试等级 | **B**（Game View + 材质/粒子核验） |
| **VD-12 FX NULL** | **PASS**（已赋 `M_HotWater_Particle`） |
| **产品视觉总判** | **FAIL / 未 PASS**（诚实） |

## 动作

1. **FX_Bubbles / FX_Steam**：场景 + `BrothPot_Station.prefab` 补齐粒子材质 → `M_HotWater_Particle`（现成）
2. **不锈钢**：`M_Boiler_Stainless` / `M_BrothPot_Stainless` / `M_Workstation_Stainless` / 鸡汤外壳补 `metal_plate_Diffuse_2k`，下调 Metallic/Smoothness 与 tiling
3. **水面**：微调 `M_HotWater_Surface` / `Volume` 与汤液 Smoothness（状态机仍控制显隐）
4. **墙地天花**：Unique 地砖独立 mat（ denser tiling ）；右墙改长白砖 + 木踢脚；天花降光滑
5. **玻璃**：`Mat_DoorGlass` 略提清晰度；天花灯强度夹紧

## Game View

| 截图 | 观察 |
|------|------|
| `03_broth_fx_visible.png` | 强制播放后可见蒸汽/气泡软粒子（材质非 NULL） |
| `04_stainless_boiler.png` | 锅炉有金属贴图，仍偏灰、未达刷纹产品级 |
| `05_floor_wall_glass.png` | 地砖/右白砖/玻璃可读；天花波纹与过曝仍在 |

## 分项判定

| 项 | 判定 |
|----|------|
| FX NULL 修复 | **PASS** |
| 蒸汽/气泡可读（烹饪态） | **部分**（材质就绪；默认 inactive 由状态机控制） |
| 不锈钢 | **部分** |
| 墙地砖/玻璃 | **部分** |
| 食材 | 沿用 STORE-006，本轮未改逻辑 |
| 产品视觉 | **FAIL** |

## 保护

未改汤底/煮面/鸡汤/订单状态机；未提交字体/STORE008/skills/mcp。
