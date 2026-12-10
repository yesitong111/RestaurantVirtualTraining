# STORE-004 墙地天花灯具报告

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development`
- **范围**：CC0 材质/灯具导入可验证；**未写入整合场景**

## 1. 资产对照

| 用途 | Unity 资产 | 来源 | 许可 | Ref 对齐 |
|------|------------|------|------|----------|
| 客区浅灰地砖 | `M_Store_Floor_LightTiles` | PH floor_tiles_08（既有） | CC0 | VID-F002/F005 |
| 后厨深灰地砖 | `M_Store_Floor_GreyTiles` | PH floor_tiles_06（既有） | CC0 | IMG-016/048 |
| 后厨白瓷砖墙 | `M_Store_Wall_WhiteTiles` | PH rounded_square_tiled_wall | CC0 | 后厨白砖深缝 |
| 备选白砖 | `M_Store_Wall_LongWhiteTiles` | PH long_white_tiles | CC0 | 备选 |
| 客区深木墙裙 | `M_Store_Wall_WoodPlank` | PH wood_plank_wall | CC0 | VID-F005 墙裙 |
| 天花 | `M_Store_Ceiling_Interior` | PH ceiling_interior | CC0 | 客区天花 |
| 不锈钢 | `M_Store_Metal_Plate` | PH metal_plate（既有） | CC0 | 后厨台面 |
| HDRI | `Textures/.../kiara_interior_2k.hdr` | PH kiara_interior（既有） | CC0 | 照明环境 |
| 天花灯 | `StoreCeilingLamp_Modern.prefab` | PH modern_ceiling_lamp_01 + PointLight | CC0 | 筒灯近似；真店亦有灯带（未单独建模） |

路径：材质 `Assets/Art/Materials/Store/Environment/`；贴图 `Assets/Art/Textures/Store/Environment/`；灯 `Assets/Art/Models/Store/Lighting/`。  
Art 源：`G:\RestaurantVirtualTraining_Art\Source_Downloads\StoreEnvironment_2026-12-10\`。

## 2. 不确定 / 未做

- 真店线性灯带未做独立 mesh（可用 Emission 条后续补）。
- 墙砖色相与缝宽需进场景后调 Tiling/色调。
- **未**赋材质到整合场景 MeshRenderer。

## 3. 验证

- `Automation/STORE004_ImportEnvMaterials.cs` → `STORE004_IMPORT_OK`（7 材质 + 1 灯 Prefab）。

## 4. 下一步

布局确认后在**独立场景副本**赋材质/摆灯；与视觉 PR 写权限错开。
