# 空间摆放质量检查 v3

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-21 |
| 场景 | `Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity` |
| 原始数据 | `Reports/Store_Spatial_Remaster_Phase_C/_validate_final.txt` |
| 结论 | 摆放间距与通行 **通过抽检**。视觉餐厅还原 **不作为本表 PASS** |

Bounds 相交与 Mesh 穿模分开记录。下表 `CLEAR` 表示世界 Bounds 不相交。gap 为 0 只表示投影重叠，不等于穿模。

## 1. 关键对象

| 对象 | 位置 | Bounds | 贴地 | Collider |
|------|------|--------|------|----------|
| Floor_Indoor | (1.40, -0.05, -2.45) | x -2.15…4.95, z -8.30…3.40 | 是 | 开 |
| CounterBody | (-1.77, 0.45, -5.60) | x -2.13…-1.41, z -7.50…-3.70 | 是 | 开 |
| BanquetteModule_0 | (4.73, 0, -7.42) | x 4.55…4.90, z -7.72…-7.13 | 是 | 开 |
| BanquetteModule_7 | (4.73, 0, -3.38) | x 4.55…4.90, z -3.67…-3.08 | 是 | 开 |
| Banquette_BackBoard | (4.88, 0.76, -5.40) | y 0.48…1.04 | 背板，底在座面上 | 开 |
| Table_1 / Table_5 | x=3.88 | 桌面 y=0.75 | 是 | 开 |
| Stool_1 / Stool_5 | x=3.16 | y 0…0.48 | 是 | 开 |
| CounterBase | (1.85, 0.45, -2.50) | x -1.15…4.85, z -2.78…-2.23 | 是 | 开 |
| GlassPane | (1.85, 1.70, -2.50) | y 1.04…2.36, 厚 0.04 | 架在柜台上 | 开 |
| 员工门洞 | x -2.10…-1.15 | 净宽约 0.89 m，净高 2.10 m | 绿帘无碰撞 | 门框开 |
| Sink_Double | (-1.55, 0, 1.85) | 贴地 | 是 | 开 |
| Fridge_Upright | (4.15, 0, 2.40) | y 0…2.20, z 1.88…2.81 | 是 | 开，已按可视 Bounds 重做 |
| PrepTable | (4.15, 0, 1.15) | 贴地 | 是 | 开 |
| Shelf_Steel | (4.35, 0, 0.20) | 贴地 | 是 | 开 |
| Hood | (1.60, 0.17, 1.35) | y 2.12…2.87, z 0.35…3.25 | 吊装，非落地 | 开 |
| Player | (1.15, 0.02, -7.45) | 胶囊 | 是 | 开 |

锁定设备未列入改动表。对照基线 `ALL_UNCHANGED_OK`。

## 2. 间距

| 对 | 结果 | 间距 |
|----|------|------|
| Table_1 vs BanquetteModule_0 | CLEAR | gapX 0.315 m |
| Table_5 vs CounterBase | CLEAR | gapZ 0.270 m |
| Stool_1 vs CounterBody | CLEAR | gapX 4.408 m |
| BanquetteModule_7 vs CounterBase | CLEAR | gapZ 0.306 m |
| Fridge vs PrepTable | CLEAR | gapZ 0.186 m |
| Fridge vs Wall_Back | CLEAR | gapZ 0.520 m |
| Fridge vs ChickenBrothMachine | CLEAR | gapX 0.167 m |
| Sink vs NoodleBoiler | CLEAR | gapX 1.039 m |
| PrepTable vs ChickenBrothMachine | CLEAR | gapZ 0.227 m |
| Shelf vs PrepTable | CLEAR | gapZ 0.026 m，偏紧，Bounds 未交 |
| Hood vs Wall_Back | CLEAR | gapZ 0.080 m |
| CounterBody vs BanquetteModule_0 | CLEAR | 分居左右 |

未发现桌面穿进卡座、凳子悬空、冰箱穿墙。货架与切配台间距 2.6 cm，Game View 近看仍需人工再确认，本轮 Bounds 检查未判穿模。

## 3. 通行

角色胶囊半径按 0.28 m 抽检，并在 Play Mode 用 CharacterController 实走：

- 中央过道：无阻挡
- 顾客正对隔断：`CounterBase` / `GlassPane` 挡住
- 左柜台：挡住穿柜
- 员工路线：过道 → 柜台尽端 → 门洞 → 后厨 → 原路返回，`WALK_OK`
- 绿帘无碰撞，学员可过；顾客从过道不能穿过隔断实体。员工门洞本身是开口，培训者需要从这里进后厨

## 4. 已处理的摆放问题

- 旧 `CounterBase` 曾封死员工通道。新隔断在 x -1.15 以东保持实体，西侧留门洞。
- 左柜台原尽端与门洞转身位冲突，柜身收到 z=-3.70。
- 第 6 张后桌与隔断相交，已撤。
- 冰柜初放碰撞盒仍按躺倒姿态，已改成与直立可视 Bounds 一致。
- 旧 `KitchenEnvironment` 踢脚和挡溅板停用，避免留在新前厅和后厨中间。
- 拉伸后的连续卡座网格发黑，已改回木质卡座模块，并加背板。

## 5. 未通过项

- 左柜台、隔断下柜仍是盒体加木纹，不是实拍分格柜门。
- 入口右侧卡座在 Game View 里仍偏暗，座面和靠背不够清楚。
- 现有桌面是棕色，不是实拍浅黄桌面。本阶段不做大规模材质重绘。
