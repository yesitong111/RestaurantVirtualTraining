# STORE-006 食材去金属化报告

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development`
- **范围**：青菜 / 番茄 / 木耳 / 肉片材质去金属高光；**木耳≠蘑菇**；不改整合场景摆放

## 1. 问题与处理

| 资产 | 处理前 | 处理后 | 说明 |
|------|--------|--------|------|
| `M_Greens_BokChoy_Mint` | Metallic=1 Smoothness=1 + ORM 金属图 | Metallic=0 Smoothness=0.28，清除 MetallicGlossMap | Remaster 主青菜 |
| `M_TomatoWhole_Grab3D` | Metallic=1 Smoothness=1 + metal-rough 图 | Metallic=0 Smoothness=0.35，清除 MetallicGlossMap | Remaster 主番茄 |
| `Greens` / `LightGreen` | Metallic=0 Smoothness≈0.31 | Smoothness=0.28 | 旧 Prefab |
| `TomatoWhole` / `colormap` | Metallic=0 Smoothness=0.45 | Smoothness=0.35 | FBX 内嵌材质 |
| `TomatoDiced` 皮肉 | Metallic=0 Smoothness 0.60/0.65 | Smoothness=0.38 | 略降湿亮 |
| `WoodEar` / `Mat_WoodEar` | Metallic=0 Smoothness=0.30 | Smoothness=0.22 | 薄片哑光 |
| `MeatSlice_*` | Metallic=0 Smoothness=0.50 | Smoothness=0.28 | 肉片有机光泽 |
| BrothPrep `M_Topping_*` / `M_Meat_*` | 已为 Metallic=0 | 保持 | 无需改 |

脚本：
- `Automation/STORE006_DemetalizeIngredients.cs` → `STORE006_DEMETAL_OK`
- `Automation/STORE006_ExtractDemetalMats.cs` → `STORE006_EXTRACT_OK`（将 FBX 内嵌材质抽出为可入库 `.mat`，并回绑 Prefab，避免 Library 内改写丢失）

抽出材质目录：`Assets/Art/Materials/Food/Ingredients_Organic/M_Organic_*.mat`。

## 2. 木耳 ≠ 蘑菇

| 检查 | 结果 |
|------|------|
| Mesh 名 | `WoodEar`（无 mushroom/shiitake） |
| 顶点数 | 1824 |
| Bounds | ≈0.13×**0.03**×0.12 m；flatnessY≈0.25（薄片） |
| 结论 | **WOODEAR_PASS** 薄片卷曲，非伞菌帽形 |

## 3. 场景策略

仅改材质/Prefab 资产参数；**未**改整合场景 Hierarchy。视觉 PR 仍持有场景写权限。

## 4. 测试等级

- **A–B**：材质参数核验 + Prefab 加载 PASS；Console 无新增 Error。
- 进场景对比截图留待场景写权限开放后补（C 级观感）。
