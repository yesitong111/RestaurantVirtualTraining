# STORE-003 桌椅卡座匹配报告

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development`
- **对照**：IMG-001–009、VID-F003/F005；布局 Z-FOH-B
- **范围**：搜索→许可核验→Art 下载→Blender 5.2.5 检查导出→Unity Prefab（**未放入整合场景**）

## 1. 选型结论

| Prefab | 来源 | 许可 | 与真店差异 | 匹配度 |
|--------|------|------|------------|--------|
| `StoreTable_SquarePedestal` | 3DAssets.dev square pedestal table | CC0 | 蜘蛛脚略繁于照片，整体单柱方桌正确 | **高** |
| `StoreStool_WoodCushion` | Poly Haven painted_wooden_stool + 自制深棕垫 | CC0+项目修改 | 原凳无厚垫，已加垫近 IMG-001–003 | **中高** |
| `StoreBanquette_WoodModule` | Poly Haven painted_wooden_bench + 深木/垫 | CC0+项目修改 | 模块长约 0.59 m，需拼接；非布艺沙发 | **中**（拓扑可接受） |

备选已下载未进主 Prefab：`WoodenStool01`、`PedestalTable_FastFood`。

## 2. 路径

- Art 源：`G:\RestaurantVirtualTraining_Art\Source_Downloads\StoreFurniture_2026-12-10\`（含 `SOURCE_MANIFEST.md`）
- 导出 FBX / `.blend`：`Export_FBX/Store/Furniture/`、`Blender_Project/StoreFurniture_STORE003/`
- 预览：`StoreReference/Analysis/FurniturePreviews/*.png`
- Unity：`Assets/Art/Models/Store/Furniture/*.{fbx,prefab}`（含 BoxCollider）
- 导入脚本：`Automation/STORE003_ImportFurniturePrefabs.cs`

## 3. 验证

- Blender 归一化：桌 ≈0.71×0.71×0.75 m；凳高 ≈0.48 m；卡座模块高 ≈0.48 m
- Unity 导入脚本返回 `STORE003_IMPORT_OK`（三 Prefab Renderer+Collider）
- **未**实例化进整合场景；后续布局确认后再摆放

## 4. 许可

全部主资产 **CC0**；Poly Haven 建议署名非强制。不明许可资产未采用（如部分 AI 家具站）。

## 5. 下一步

- STORE-004：墙/地/天花/灯具（复用已有 Poly Haven floor_tiles / metal_plate / HDRI，并补墙砖与灯）
- 布局确认后将三家具 Prefab 按 FOH 草图摆入**独立副本场景**（勿覆盖已验收 Prototype）
