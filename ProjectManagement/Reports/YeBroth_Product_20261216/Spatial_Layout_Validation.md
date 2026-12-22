# 空间布局验证（见青 YeBroth 第二轮 broth2 · 2026-12-16）

| 字段 | 值 |
|------|-----|
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 保留提交 | `8e16c20`（第一轮）未回退 |
| 工具 | `StoreYeBrothProductApplier` + Blender **5.2.5** `build_ye_broth_props_v3.py` |
| 指纹 | `ProtectedEquipment_PostYeBroth_Verify.txt` → **ALL_UNCHANGED_OK** |
| 设备 | Transform / Collider / 父子 / FSM **未改**（表现层挂 `YeBroth_Presentation`） |
| UI | `BrothStock_ProductPanel` 挂在既有 `TrainingUI_Canvas` / `Panel_TrainingHud`，**UGUI+TMP**，未另开界面体系 |
| AutoTest | NoodleFlow **PASSED 18/18**；BrothFlow **PASSED**；ChickenStock V2 **PASSED**；Console Error **0** |
| timeScale | **1** |

## 针对第一轮 FAIL 的重拍

| 文件 | 入镜核对 |
|------|----------|
| `01_chicken_chunks_broth2.png` | 鸡块在汤槽内，未穿侧板，无旁边浮空椭圆；可见切块与骨端，但仍是低模米色块 |
| `02_aromatic_box_open_broth2.png` | 开盖香料盒入镜，铰链掀盖，盒内可见葱、姜、蒜 |
| `03_seasoning_tear_broth2.png` | 番茄汤 / 土鸡汤两包，颜色与字不同，上口撕开露出内容；体量约方便面酱包，外形仍偏硬盒 |
| `04_pot_toppings_broth2.png` | 青菜叶、木耳丝、鹌鹑蛋、两片番茄可分辨，不再是一团黑块 |
| `05_bowl_variants_broth2.png` | 两碗入镜：番茄汤+肥牛、鸡汤+土鸡块；两碗都有青菜、木耳丝、鹌鹑蛋、两片番茄 |
| `07_product_panel_broth2.png` | 岗位「鸡汤熬制 · 装鸡」、步骤「2/9：装入香料」、进度 12%，中文可读 |

路径：本报告 `Screenshots/`；Agent Store `media/spatial-remaster/`。

## 总判

**视觉 FAIL。** 主体已入镜，第一轮漏拍/穿模/空面板问题已改，但鸡块、配菜、料包、碗内食物仍是低模几何，未达产品级半写实。AutoTest 绿 ≠ 画面 PASS。

## QA 等级

达到 **E**（整合场景 Flow AutoTest 闭环 + Console 无新增 Error）；视觉产品验收 **未过**。
