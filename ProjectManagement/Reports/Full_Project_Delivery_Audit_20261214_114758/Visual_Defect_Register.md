# 视觉缺陷登记表（可核实）

| ID | 严重度 | 现象 | 根因类型 | 关键对象 / 证据 | 建议优先级 |
|----|--------|------|----------|----------------|------------|
| VD-01 | P0 | ~~教学矩形空盒子~~ → **P0 结构已消**：`StoreShell_Unique_V02` ≈5.6×9.0 m（D>W）；产品气质仍待 P1 | 几何壳 / 布局 | `P0_Shell_Remaster_20261214/Screenshots/03_entrance_overview.png` | P0→跟进 P1 |
| VD-02 | P0 | ~~双壳同屏~~ → **KE MeshRenderer 已关**（Collider 保留）；视觉唯一外壳 Unique_V02 | 穿插 / 布局叠加 | `P0_Shell_Remaster_Report.md` | P0 结构关闭 |
| VD-03 | P0 | 产品视觉未 PASS（T-51 诚实 FAIL） | 综合 | `Scene_Visual_Optimization_Report.md` | P0 |
| VD-04 | P0 | UI 与场景一体感不足；半工具面板感 | UI | `04`/`05` 截图；UI-001 Backlog | P0 |
| VD-05 | P1 | 室外为平面 Quad 街景，非几何骑楼 | 几何 / 衍生物 | `OutdoorShell_T51`；`10_play_door_outdoor.png` | P1 |
| VD-06 | P1 | 灯箱菜品为照片裁切，畸变/邻格泄漏 | 贴图质量 | `MenuLightboxes`；Unlock 报告；`12_play_lightbox.png` | P1 |
| VD-07 | P1 | 口号/标语类 TMP 在墙面出现拉伸拖影 | 文本网格 / 缩放 | `12_play_lightbox.png` 墙面白色拖影 | P1 |
| VD-08 | P1 | ServingCounter 等仍为缩放 Cube | Blockout 残留 | `ServingCounter` scale (0.55,0.84,0.65) | P1 |
| VD-09 | P1 | 功能锅炉与外观煮槽双轨，视觉密度乱 | 双轨资产 | NoodleBoiler + StoreBoilVat | P1 |
| VD-10 | P1 | 天花灯具相对屋顶浮空观感（俯视） | 层级/壳外置灯 | `01_edit_scene_overview.png` | P1 |
| VD-11 | P1 | 不锈钢厨具无 BaseMap，塑料金属感 | 材质链路 | `M_Boiler_Stainless` 等 | P1 |
| VD-12 | P2 | ~~FX_Bubbles/FX_Steam NULL~~ → **已赋 `M_HotWater_Particle`（场景+Prefab）** | Missing→已修 | `P2_Materials_FX_Report.md` | **P2 PASS** |
| VD-13 | P2 | TEMP 芳香料/整鸡 Blockout 色块（部分 inactive） | 占位资产 | ChickenBrothMachine / GateSkeleton | P2 |
| VD-14 | P2 | `_TempStationLabels` 仍在层级（当前 inactive） | 调试残留 | 根 GO active=False | P2 |
| VD-15 | P2 | 玩家眼高 ≈1.54 m（CC height 1.8）；缺显式 1.70 人体尺 | 比例 | PlayerCamera worldY=1.540 | P2 |
| VD-16 | P2 | NB_Box* 等 worldScale≈1.81 拼装盒 | 缩放拼装 | `BOH_S2_RamenEquip` | P2 |
| VD-17 | P2 | 墙砖 UV 重复感强 | UV/贴图尺度 | `09_play_spawn_stations.png` | P2 |
| VD-18 | P3 | ReflectionProbe 实时刷新品质有限 | 光照 | 既有 Unlock 报告 | P3 |

## Bounds 穿模 vs Mesh 穿模（区分）

| 类型 | 本轮结论 |
|------|----------|
| **Bounds 相交** | `KitchenEnvironment` 与 `StoreRestore_Root` 包围盒相交（确证）。属「壳重叠」级问题，不等于每个三角面互插。 |
| **Mesh 穿模** | 未做全量三角相交；目视/既有 STORE-008 clearance 文本存在，但视觉上仍见双壳、柜台与灰盒并存。功能碰撞以 BoxCollider 为主，可能「逻辑不穿、视觉穿」或反之。 |
| **玩家对照** | CharacterController height=1.8 m；相机 ≈1.54 m；门高约 2.39 m（EntranceDoors bounds）——门洞尺度大致可过，但开间形态仍假。 |

## 根因归纳

1. **比例/开间**：先有培训工位矩形壳，后叠加 Store 还原，未按真店轴线重建。  
2. **穿插**：StoreRestore 向门外扩展（bounds Z 偏负），与旧壳共用原点导致重叠。  
3. **材质错误**：早期金属砖已缓解；现主因是无贴图不锈钢 + 平面灯箱/室外 + TMP 拖影。  
4. **业务保护**：刻意不拆 NoodleBoiler/Broth 状态机，造成功能模型与门店外观双轨。
