# 空间布局验证（见青 YeBroth 鸡汤/料包/操作面板 · 2026-12-16）

| 字段 | 值 |
|------|-----|
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 工具 | `StoreYeBrothProductApplier` + Blender **5.2.5** `YeBroth_Props` |
| 指纹 | `ProtectedEquipment_PostYeBroth_Verify.txt` → **ALL_UNCHANGED_OK** |
| 设备 | Transform / Collider / 父子 / FSM **未改**（表现层挂 `YeBroth_Presentation`） |
| UI | `BrothStock_ProductPanel` 挂在既有 `TrainingUI_Canvas` / `Panel_TrainingHud`，**UGUI+TMP**，未另开界面体系 |
| AutoTest | NoodleFlow **PASSED**；BrothFlow **PASSED**；Console Error **0** |
| timeScale | **1** |

## 本轮交付

1. **熟鸡块**：`CookedChickenChunks.fbx`（项目自有）跟随 `WholeChicken_Blockout_01`，旧 blockout 仅关 MeshRenderer。
2. **香料盒**：`AromaticBox_Hinged.fbx` + `AromaticBoxHingePresenter`（盖子 Slerp，非瞬切）。
3. **料包撕口**：三色 `SeasoningSachet_*.fbx` + `SeasoningPackTearPresenter`；交互仍走 `BrothSeasoningPackInteractable`（先撕后 `TrySelectSeasoning`）。
4. **锅内配菜 / 双碗变体**：公共配菜接已登记 Greens/WoodEar/QuailEgg/Tomato + MeatSlice；展示碗番茄肥牛 vs 土鸡（同配菜、不同主料/汤色）。
5. **操作面板**：`BrothStockProductPanelUI` 与鸡汤/汤底步骤同屏，不另开 Canvas。

## Game View

| 文件 | 内容 |
|------|------|
| `01_chicken_chunks_broth.png` | 熟鸡块表现 |
| `02_aromatic_box_open_broth.png` | 香料盒开盖 |
| `03_seasoning_tear_broth.png` | 料包撕口 |
| `04_pot_toppings_broth.png` | 锅内配菜 |
| `05_bowl_variants_broth.png` | 双碗变体 |
| `06_station_overview_broth.png` | 工位总览 |
| `07_product_panel_broth.png` | UGUI+TMP 操作面板 |

路径：本报告 `Screenshots/`；Agent Store `media/spatial-remaster/`。

## 总判

**视觉 FAIL（产品级可读性未达标）。不得把 AutoTest 绿写成画面 PASS。**

- 鸡块/香料盒/料包已接线且非纯立方体弹缩放，但仍偏低模、机位/遮挡下可读性不足，未达商业餐饮陈列质感。
- 操作面板已并入既有 Training HUD（UGUI+TMP），功能可用。
- 指纹 **ALL_UNCHANGED_OK**；Noodle/Broth AutoTest **绿**；Console Error **0**。

## QA 等级

达到 **B**（Console 无新增 Error + 相关 Flow AutoTest 绿）；视觉产品验收 **未过**。
