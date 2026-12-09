# 首批汤底食材资产流水线报告

**日期**：2026-12-09  
**分支**：`cursor/broth-ingredient-assets-27a8`（自 `feature/full-workflow-development`）  
**Commit**：`3495588`  
**PR**：https://github.com/yesitong111/RestaurantVirtualTraining/pull/2 → `feature/full-workflow-development`  
**Worker**：本机 yesitong；Unity `G:\unity_project\RestaurantVirtualTraining`；Art `G:\RestaurantVirtualTraining_Art`  
**Blender**：`G:\Blender\blender5.2\blender.exe`（5.2.5 LTS）

## 1. 盘点结论

| 位置 | 食材相关已有 | 缺失（本批目标） |
|------|--------------|------------------|
| Unity `Assets/Art/Models/Food/` | 仅米线/碗具 | 汤勺、番茄、青菜、木耳、鹌鹑蛋、肉片、料包 |
| Art `Export_FBX/Food/` | Noodles / Serving | 同上 Ingredients |
| 场景占位 | BrothPrep / Integration 有 Ladle/Topping/Meat/Seasoning **占位体** | 无正式 FBX Prefab |

**策略**：只补缺失；不覆盖 Art 已有导出；蘑菇类资源明确排除（禁止冒充木耳）。

## 2. 外部源与许可

| 来源 | 获取方式 | 许可证 | 归档（Art，仓外） | Unity 再分发 |
|------|----------|--------|-------------------|--------------|
| Kenney Food Kit 2.0 | OGA 镜像 ZIP（官方页为 CC0；kenney.nl 下载需前端签名链） | CC0 | `Source_Downloads/BrothIngredients_2026-12-09/Kenney_FoodKit/` | 是（衍生 FBX） |
| Quaternius Ultimate Food Pack | OGA ZIP | CC0 | `.../Quaternius_UltimateFood/` | 是（Greens） |
| Poly Haven Wooden Spoon 1k | API/CDN glTF | CC0 | `.../PolyHaven_WoodenSpoon/` | **否**（仅参考，不作长柄汤勺） |
| Sketchfab / 不明许可木耳 | — | — | — | **跳过**；改自制 |

署名正文：`ThirdPartyNotices/Kenney_FoodKit_CC0.txt`、`Quaternius_UltimateFoodPack_CC0.txt`、`PolyHaven_WoodenSpoon_CC0.txt`。

## 3. 资产映射

| 目标 | 最终方案 | Unity Prefab |
|------|----------|--------------|
| 长柄汤勺 | **自制** BrothLadle（金属勺碗+长柄+挂钩；未用木勺冒充） | `BrothLadle.prefab` |
| 番茄完整 | Kenney `tomato` 清理归一化 | `TomatoWhole.prefab` |
| 番茄切块 | **自制** 切块簇 TomatoDiced | `TomatoDiced.prefab` |
| 青菜 | Quaternius `Lettuce` → Greens | `Greens.prefab` |
| 木耳 | **自制** 薄片卷曲 WoodEar（**非** mushroom） | `WoodEar.prefab` |
| 鹌鹑蛋 | Kenney `egg` 缩至约 0.35 + 壳色覆写 | `QuailEgg.prefab` |
| 牛/猪/鸡肉片 | **自制** 薄片三色 | `MeatSlice_*.prefab` |
| 料包 | **自制** 简化袋 ×3（原味/番茄/香辣） | `SeasoningPack_*.prefab` |

工程路径根：`Assets/Art/Models/Food/Ingredients/`  
Art 导出镜像：`G:\RestaurantVirtualTraining_Art\Export_FBX\Food\Ingredients\`  
工作 `.blend`：`Blender_Project\Ingredients\BrothIngredients_Working_v01.blend`（仓外）  
构建脚本：`Analysis\BrothIngredients_v01\_build_broth_ingredients_v01.py`

## 4. 流水线步骤

1. Fetch 后自 `feature/full-workflow-development` 建分支（未改 PR #1 接线分支）。  
2. 下载并解压 CC0 包到 Art `Source_Downloads`（不覆盖旧目录）。  
3. Blender 5.2.5 background：导入清理 → 自制补缺 → FBX（Art + Unity）。  
4. Unity Editor：Refresh + 包装 Prefab（模型子物体 + X90 轴约定，对齐米线 Prefab 习惯）。  
5. 更新 `ASSET_REGISTRY.md` 与 `ThirdPartyNotices/`。  

## 5. BLOCKED / 限制

| 项 | 状态 |
|----|------|
| kenney.nl 官方「签名直链」下载 | **部分 BLOCKED**（页面需 `fetch('/download-link/...')`）；改用 **OpenGameArt 官方镜像** 同包 CC0 ZIP，已校验体积约 4.5MB |
| Sketchfab 登录/不明许可木耳 | **跳过**；自制 WoodEar |
| 场景内占位体替换接线 | **未做**（本任务范围是资产入库；接线属既有 Integration 任务） |
| 字体资源 | **未暂存**（遵守禁止字体暂存） |

## 6. Git 入库范围

**可进 Unity 仓**：Ingredients 下 12×FBX + 12×Prefab（及 `.meta`）、`ASSET_REGISTRY`、报告、`ThirdPartyNotices` 许可文本。  

**留 Art 本地**：原始 ZIP、解压包、Poly Haven glTF、`.blend`、分析脚本/日志、`_archive/Cabbage_Kenney.fbx`。

## 7. 验收建议

- [ ] Hierarchy 拖入各 Prefab，目视：汤勺长柄、木耳非蘑菇、三色肉片可辨  
- [ ] 后续任务：替换 BrothPrep / Integration 中占位 Mesh  
- [ ] 美术迭代：木耳褶皱、切块番茄 UV、料包贴图标签  

## 8. 登记表交叉引用

详见 `ProjectManagement/ASSET_REGISTRY.md` 2026-12-09 新增行。
