# VISUAL-004 后厨环境材质与灯光报告（T-27）

- **时间**：2026-12-10
- **Worker**：yesitong Windows
- **分支**：`feature/full-workflow-development`
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **Render Pipeline**：**未切换**，仍为 URP `PC_RPAsset`
- **Art 源**：`G:\RestaurantVirtualTraining_Art\Source_Downloads\VisualRemaster_2026-12-09\PolyHaven\`

---

## 1. 结论

已用 Art 预备的 Poly Haven **不锈钢 / 地砖 / 墙砖 / HDRI** 替换 KitchenEnvironment 灰盒墙地、踢脚、背板与装碗台面；天花板点光加强并接入 `kiara_interior` 天空盒环境光与反射。Play Mode 截图相对视觉基线可见棋盘地砖、墙砖、花纹钢板背板，不再是纯色 Blockout。

---

## 2. 许可与资产

| 资产 | URL | 许可 | Unity 路径 |
|------|-----|------|------------|
| floor_tiles_06 | https://polyhaven.com/a/floor_tiles_06 | CC0 | `Assets/Art/Textures/Kitchen/Environment/floor_tiles_06/` |
| floor_tiles_08 | https://polyhaven.com/a/floor_tiles_08 | CC0 | `.../floor_tiles_08/` |
| metal_plate | https://polyhaven.com/a/metal_plate | CC0 | `.../metal_plate/` |
| kiara_interior HDRI | https://polyhaven.com/a/kiara_interior | CC0 | `.../kiara_interior/kiara_interior_2k.hdr` |

仓内 Notices：`ThirdPartyNotices/PolyHaven_KitchenEnvironment_CC0.txt`、`ThirdPartyNotices/PolyHaven_VisualRemaster_CC0.txt`。

---

## 3. 材质映射

| 场景节点 | 原材质 | 新材质 |
|----------|--------|--------|
| `KitchenFloor` | M_Blockout_FloorTile | `M_Env_FloorTiles_06` |
| `Wall_*` | M_Blockout_WallTile | `M_Env_WallTiles_08` |
| `Splashback_WorkZone` | M_Blockout_SplashStainless | `M_Env_MetalPlate` |
| `Baseboard_*` | M_Blockout_Baseboard | `M_Env_BaseboardMetal` |
| `KitchenCeiling` | M_Blockout_Ceiling | `M_Env_Ceiling` |
| `Fixture_Ceiling_*` | M_Blockout_LightFixture | `M_Env_LightFixture` |
| `ServingCounter` | 灰盒 | `M_Env_CounterMetal` |

材质目录：`Assets/Art/Materials/Kitchen/Environment/`。

---

## 4. 灯光与反射

| 项 | 处理 |
|----|------|
| Directional Light | 强度 0.45，暖白，软阴影 |
| `Light_Ceiling_0..4` | 强度 2.4，范围 7.5，暖白，软阴影 |
| Skybox | `M_Env_Skybox_Kiara`（HDRI），Exposure 0.75 |
| Ambient / Reflection | Skybox；ambient 0.9；reflection 0.95 |
| `ReflectionProbe_Kitchen` | 扩大盒；Realtime（环境反射主靠 Skybox） |

审计：Play Mode `RP=PC_RPAsset`，`sky=M_Env_Skybox_Kiara`。

---

## 5. 截图

| 文件 | 说明 |
|------|------|
| `Reports/visual-004/05_final_overview.png` | 总览 |
| `Reports/visual-004/06_final_floor_wall.png` | 地砖/墙砖 |
| `Reports/visual-004/03_splashback_metal.png` | 背板金属 |
| `Reports/visual-004/07_scene_view.png` | Scene View |

---

## 6. 残留

| 项 | 去向 |
|----|------|
| 设备机模不锈钢 | 后续专项 |
| 锅把手朝向 | VISUAL-005 |
| 液体/蒸汽 | VISUAL-006 |

**T-27 / VISUAL-004：Done。**
