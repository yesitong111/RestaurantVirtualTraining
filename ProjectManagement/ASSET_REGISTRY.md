# 资产登记表（ASSET_REGISTRY）

> 凡入库或拟入库的外部/自制 3D、贴图、音频、字体等，须先完成本表。  
> **许可证不清 → 不入库、不推送。**  
> 状态建议：`草案` / `待验收` / `已验收` / `暂不入库` / `废弃`。

## Art 仓外库与备份边界（用户确认 2026-12-09）

| 项 | 约定 |
|----|------|
| **Art 工作目录** | `G:\RestaurantVirtualTraining_Art` |
| **与 Unity 仓关系** | **刻意保持仓外**；不纳入本仓库 Git；**不另建第二 Git 仓**（本阶段） |
| **`.blend` 备份** | **Unity 工程的 Git 推送不备份 `.blend`**；源文件留在 Art 目录侧管理 |
| **LFS** | 暂不实施 |
| **入库原则** | 仅将导出的 FBX/贴图/Prefab 等按验收状态写入 Unity 仓；许可证不清不推送 |

## 表头字段说明

| 字段 | 含义 |
|------|------|
| 名称 | 资产显示名 |
| 作者 | 制作人或工作室 |
| 来源 | 自制 / 商店 / 开源站 / AI 生成等 |
| 日期 | 取得或导入日期 |
| 格式 | FBX / Prefab / PNG / WAV / … |
| 许可证 | 许可证名称或「待确认」 |
| 商用 | 是 / 否 / 不明 |
| 修改 | 是否允许修改 |
| 再分发 | 是否允许再分发 |
| 署名 | 是否需要署名及方式 |
| 路径 | 工程内或 Art 目录完整路径 |
| Prefab | 对应 Prefab 路径（无则 —） |
| Hash | 内容哈希或版本标签（可选） |
| 状态 | 见上 |

## 登记表

| 名称 | 作者 | 来源 | 日期 | 格式 | 许可证 | 商用 | 修改 | 再分发 | 署名 | 路径 | Prefab | Hash | 状态 |
|------|------|------|------|------|--------|------|------|--------|------|------|--------|------|------|
| BrothPot | 待填 | 项目自制/待核 | 2026-12 | FBX | 待确认 | 不明 | 是 | 不明 | 待定 | `Assets/Art/Models/Kitchen/BrothPot/BrothPot.fbx` | `Assets/Art/Models/Kitchen/BrothPrep/BrothPot_Station.prefab` | — | 待验收（功能分支入库中；源 `.blend` 仓外） |
| BrothPreparation 原型场景 | 项目 | 自制 | 2026-12 | unity | 项目自有 | 是 | 是 | 否（私有仓） | 否 | `Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity` | — | — | 待验收（自动测试后人工验收） |
| BrothPrep 材质包 | 项目 | 自制 | 2026-12 | mat | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Materials/Kitchen/BrothPrep/` | — | — | 待验收 |
| BrothOrder SO×3 | 项目 | 自制 | 2026-12 | asset | 项目自有 | 是 | 是 | 否 | 否 | `Assets/ScriptableObjects/BrothPreparation/` | — | — | 待验收 |
| NoodleBoiler（轴校正测试） | 项目 | 自制+Blender | 待核 | Prefab/FBX | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Kitchen/NoodleBoiler/` | `NoodleBoiler_AxisCorrected_TEST.prefab` | — | 草案 |
| NoodleBasket（轴校正测试） | 项目 | 自制+Blender | 待核 | Prefab/FBX | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Kitchen/NoodleBasket/` | `NoodleBasket_AxisCorrected_TEST.prefab` | — | 草案 |
| ChickenBrothMachine | 项目 | 自制+Blender | 待核 | Prefab | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Kitchen/ChickenBrothMachine/` | `ChickenBrothMachine.prefab` | — | 草案 |
| TMP 微软雅黑动态字体 | 待核 | 系统/字体源待核 | 待核 | TMP asset | **待确认** | 不明 | 不明 | 不明 | 待定 | `Assets/Fonts/TMP_MSYH_Dynamic.asset` | — | — | 待确认（工作区有未提交改动） |
| BrothLadle 长柄汤勺 | 项目 | 自制 Blender 5.2.5 | 2026-12-09 | FBX/Prefab | 项目自有 | 是 | 是 | 否（私有仓） | 否 | `Assets/Art/Models/Food/Ingredients/BrothLadle.fbx` | `.../BrothLadle.prefab` | Art: `Export_FBX/Food/Ingredients/BrothLadle.fbx` | 待验收 |
| TomatoWhole 番茄完整 | Kenney | Kenney Food Kit 2.0（OGA 镜像） | 2026-12-09 | FBX/Prefab | CC0 | 是 | 是 | 是 | 非必须（建议 Kenney） | `Assets/Art/Models/Food/Ingredients/TomatoWhole.fbx` | `.../TomatoWhole.prefab` | Art ZIP: `Source_Downloads/BrothIngredients_2026-12-09/Kenney_FoodKit/` | 待验收 |
| TomatoDiced 番茄切块 | 项目 | 自制（切块簇） | 2026-12-09 | FBX/Prefab | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Food/Ingredients/TomatoDiced.fbx` | `.../TomatoDiced.prefab` | Art: `Export_FBX/Food/Ingredients/TomatoDiced.fbx` | 待验收 |
| Greens 青菜 | Quaternius | Ultimate Food Pack Lettuce | 2026-12-09 | FBX/Prefab | CC0 | 是 | 是 | 是 | 非必须（建议 Quaternius） | `Assets/Art/Models/Food/Ingredients/Greens.fbx` | `.../Greens.prefab` | Art ZIP: `.../Quaternius_UltimateFood/` | 待验收 |
| WoodEar 木耳 | 项目 | 自制（薄片卷曲，非蘑菇） | 2026-12-09 | FBX/Prefab | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Food/Ingredients/WoodEar.fbx` | `.../WoodEar.prefab` | Art: `Export_FBX/Food/Ingredients/WoodEar.fbx` | 待验收（**STORE-006** 确认≠蘑菇；Sm=0.22） |
| QuailEgg 鹌鹑蛋 | Kenney+项目 | Kenney egg 缩放+材质 | 2026-12-09 | FBX/Prefab | CC0（几何）/项目材质覆写 | 是 | 是 | 是 | 非必须（建议 Kenney） | `Assets/Art/Models/Food/Ingredients/QuailEgg.fbx` | `.../QuailEgg.prefab` | Art ZIP: Kenney_FoodKit | 待验收 |
| MeatSlice_Beef 牛肉片 | 项目 | 自制薄片 | 2026-12-09 | FBX/Prefab | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Food/Ingredients/MeatSlice_Beef.fbx` | `.../MeatSlice_Beef.prefab` | Art Export 同名 | 待验收（**STORE-006** Sm=0.28） |
| MeatSlice_Pork 猪肉片 | 项目 | 自制薄片 | 2026-12-09 | FBX/Prefab | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Food/Ingredients/MeatSlice_Pork.fbx` | `.../MeatSlice_Pork.prefab` | Art Export 同名 | 待验收（**STORE-006** Sm=0.28） |
| MeatSlice_Chicken 鸡肉片 | 项目 | 自制薄片 | 2026-12-09 | FBX/Prefab | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Food/Ingredients/MeatSlice_Chicken.fbx` | `.../MeatSlice_Chicken.prefab` | Art Export 同名 | 待验收（**STORE-006** Sm=0.28） |
| SeasoningPack×3 料包 | 项目 | 自制简化袋 | 2026-12-09 | FBX/Prefab | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Food/Ingredients/SeasoningPack_*.fbx` | `.../SeasoningPack_*.prefab` | Art Export 同名 | 待验收 |
| YeBroth CookedChickenChunks | 项目 | Blender 5.2.5 自制熟鸡块 | 2026-12-16 | FBX | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Food/YeBroth/CookedChickenChunks.fbx` | — | Art: `Export_FBX/Food/YeBroth/` | 草案（表现层） |
| YeBroth AromaticBox_Hinged | 项目 | Blender 5.2.5 香料盒+铰链盖 | 2026-12-16 | FBX | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Food/YeBroth/AromaticBox_Hinged.fbx` | — | Art: 同上 | 草案（表现层） |
| YeBroth SeasoningSachet×3 | 项目 | Blender 5.2.5 方便面式料包+撕口 | 2026-12-16 | FBX | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Food/YeBroth/SeasoningSachet_*.fbx` | — | Art: 同上 | 草案（表现层；旧 SeasoningPack_* 仍保留） |
| Poly Haven Wooden Spoon | Ronnie Barter / Poly Haven | polyhaven.com/a/wooden_spoon | 2026-12-09 | glTF 1k | CC0 | 是 | 是 | 是 | 非必须 | Art 仅本地：`Source_Downloads/.../PolyHaven_WoodenSpoon/` | — | 未作汤勺；不入库 Unity | 暂不入库 |
| Kenney cabbage 归档 | Kenney | Food Kit | 2026-12-09 | FBX | CC0 | 是 | 是 | 是 | 非必须 | Art：`Export_FBX/Food/Ingredients/_archive/Cabbage_Kenney.fbx` | — | Greens 主用 Lettuce | 暂不入库 |
| TomatoWhole_Grab3D | Grab3D | grab3d.com/models/food/tomato | 2026-12-09 | FBX/Prefab/PNG | CC0 | 是 | 是 | 是 | 非必须 | `Assets/Art/Models/Food/Ingredients/TomatoWhole_Grab3D.fbx` | `.../TomatoWhole_Grab3D.prefab` | Art：`Source_Downloads/VisualRemaster_2026-12-09/Grab3D_Tomato/` | 待验收（已接线；**STORE-006** 去金属化 Metallic=0/Sm=0.35） |
| Greens_BokChoy_Mint | Mint | mint.gg/free-3d-models/bok-choy | 2026-12-09 | FBX/Prefab/PNG | CC0 | 是 | 是 | 是 | 非必须 | `Assets/Art/Models/Food/Ingredients/Greens_BokChoy_Mint.fbx` | `.../Greens_BokChoy_Mint.prefab` | Art：`.../Mint_BokChoy/bok-choy.glb` | 待验收（已接线；**STORE-006** 去金属化 Metallic=0/Sm=0.28） |
| Poly Haven metal_plate / floor_tiles / kiara_interior | Poly Haven | API+CDN | 2026-12-09 | JPG/HDR | CC0 | 是 | 是 | 是 | 非必须 | Art 仅本地 `VisualRemaster_2026-12-09/PolyHaven/` | — | MD5 已核；待 VISUAL-004 | 暂不入库 Unity |
| CuttingBoard_PolyHaven | Poly Haven | wooden_cutting_board | 2026-12-10 | FBX/Prefab/JPG | CC0 | 是 | 是 | 是 | 非必须 | `Assets/Art/Models/Food/Props/CuttingBoard_PolyHaven.fbx` | `.../CuttingBoard_PolyHaven.prefab` | Art：`VisualRemaster_Props_2026-12-10/PolyHaven_CuttingBoard/` | 待验收（已接线） |
| GarnishContainer_Plastic | Poly Haven | plastic_container | 2026-12-10 | FBX/Prefab/JPG | CC0 | 是 | 是 | 是 | 非必须 | `Assets/Art/Models/Food/Props/GarnishContainer_Plastic.fbx` | `.../GarnishContainer_Plastic.prefab` | Art：`.../PolyHaven_PlasticContainer/` | 待验收（已接线） |
| BrothLadle_Grab3D | Grab3D | grab3d.com/models/food/ladle | 2026-12-10 | FBX/Prefab/PNG | CC0 | 是 | 是 | 是 | 非必须 | `Assets/Art/Models/Food/Props/BrothLadle_Grab3D.fbx` | `.../BrothLadle_Grab3D.prefab` | Art：`.../Grab3D_Ladle/` | 待验收（已接线） |
| 蒙自源门店实拍原片 | 门店实拍（经微信导出） | 本地 `D:\ZHUOMIANdesktop\米线店` | 2026-12-10 | JPG×52 + MP4×1 | **私有实拍；禁止入库 GitHub / 禁止进 Unity Assets** | 否（未授权分发） | — | **否** | — | 仅本地原片路径；衍生物见下行 | — | — | **暂不入库**（只读参考） |
| StoreReference 衍生物 | 项目整理 | STORE-001 本地生成 | 2026-12-10 | JPG 缩略图/联系表/关键帧 + CSV/JSON/MD | 项目自有（不含原片像素授权外传） | 是（文档与索引） | 是 | 否（私有工程） | 否 | `G:\RestaurantVirtualTraining_Art\StoreReference\` | — | 见 `Index/Reference_Index.json` | **仓外 Art**；仓内仅文档引用 |
| StoreTable_SquarePedestal | 3DAssets.dev | restaurant-kitchen-and-dining-table-square-2 | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `Assets/Art/Models/Store/Furniture/StoreTable_SquarePedestal.fbx` | 同目录 `.prefab` | Art：`Source_Downloads/StoreFurniture_2026-12-10/3DAssets_SquarePedestalTable/` | 待验收（未进整合场景） |
| StoreStool_WoodCushion | Poly Haven + 项目 | painted_wooden_stool + 自制坐垫 | 2026-12-10 | FBX/Prefab | **CC0**（几何贴图）/项目修改 | 是 | 是 | 是 | 非必须（建议 PH） | `Assets/Art/Models/Store/Furniture/StoreStool_WoodCushion.fbx` | 同目录 `.prefab` | Art：`…/PolyHaven_PaintedWoodenStool/` + Blender 垫 | 待验收（未进整合场景） |
| StoreBanquette_WoodModule | Poly Haven + 项目 | painted_wooden_bench 深木改色+垫 | 2026-12-10 | FBX/Prefab | **CC0** / 项目修改 | 是 | 是 | 是 | 非必须（建议 PH） | `Assets/Art/Models/Store/Furniture/StoreBanquette_WoodModule.fbx` | 同目录 `.prefab` | Art：`…/PolyHaven_PaintedWoodenBench/` | 待验收（模块拼接；非沙发） |
| YeTable_WoodenPedestal | Poly Haven | wooden_table_02 | 2026-12-16 | FBX/JPG | **CC0 1.0** | 是 | 是 | 是 | 非必须（建议 PH） | `Assets/Art/Models/Store/Furniture_YeVeto/YeTable_WoodenPedestal.fbx` | — | Art：`Source_Downloads/YeVeto_2026-12-16/PolyHaven/wooden_table_02/` | 已进整合（Ye 否决重做） |
| YeStool_WoodLeather | Poly Haven + 项目 | wooden_stool_02 + 自制皮垫 | 2026-12-16 | FBX/JPG | **CC0** / 项目修改 | 是 | 是 | 是 | 非必须（建议 PH） | `…/Furniture_YeVeto/YeStool_WoodLeather.fbx` | — | 同上 + Blender 垫 | 已进整合 |
| YeBanquette_LeatherModule | 项目自制 + PH 贴图 | Blender 卡座模块 + brown_leather / wood_table_001 | 2026-12-16 | FBX/JPG | 项目自有几何 + **CC0** 贴图 | 是 | 是 | 是 | 贴图建议 PH | `…/Furniture_YeVeto/YeBanquette_LeatherModule.fbx`；贴图 `Assets/Art/Textures/Store/YeVeto/` | — | Art：`YeVeto_2026-12-16` | 已进整合 |
| kloppenheim_06 天空 HDRI | Poly Haven | kloppenheim_06 | 2026-12-16 | HDR | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `Assets/Art/Textures/Store/YeVeto/HDRI/kloppenheim_06_2k.hdr` | — | Art：`…/PolyHaven_sky/` | 已接线天空盒 |
| Store 环境材质包（墙地天花金属） | Poly Haven | rounded_square_tiled_wall / long_white_tiles / wood_plank_wall / ceiling_interior / floor_tiles_06·08 / metal_plate / kiara_interior | 2026-12-10 | JPG/HDR/Mat | **CC0** | 是 | 是 | 是 | 非必须（建议 PH） | `Assets/Art/Materials/Store/Environment/M_Store_*.mat`；贴图 `Assets/Art/Textures/Store/Environment/` | — | Art：`Source_Downloads/StoreEnvironment_2026-12-10/` + 既有 VisualRemaster PolyHaven | 待验收（未赋整合场景） |
| StoreCeilingLamp_Modern | Poly Haven | modern_ceiling_lamp_01 | 2026-12-10 | FBX/Prefab | **CC0** | 是 | 是 | 是 | 非必须 | `Assets/Art/Models/Store/Lighting/StoreCeilingLamp_Modern.fbx` | 同目录 `.prefab`（含 PointLight） | Art：`…/PolyHaven_modern_ceiling_lamp_01/` | 待验收（未进整合场景） |
| StoreInduction_DualHob | 项目自制 | Blender DIY 双头电磁炉台面 | 2026-12-10 | FBX/Prefab | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Store/KitchenEquip/StoreInduction_DualHob.fbx` | 同目录 `.prefab` | Art：`Blender_Project/StoreKitchenEquip_STORE005/` | 待验收（未进整合场景；对标 IMG-025/016） |
| StoreInductionRange_Cabinet | 项目自制 | Blender DIY 电磁炉柜体 | 2026-12-10 | FBX/Prefab | 项目自有 | 是 | 是 | 否 | 否 | `…/StoreInductionRange_Cabinet.fbx` | 同目录 `.prefab` | 同上 | 待验收（未进整合场景） |
| StoreBoilVat_CounterInsert | 项目自制 | Blender DIY 嵌入煮槽外观 | 2026-12-10 | FBX/Prefab | 项目自有 | 是 | 是 | 否 | 否 | `…/StoreBoilVat_CounterInsert.fbx` | 同目录 `.prefab` | 同上 | 待验收（外观；功能仍用 NoodleBoiler） |
| StorePrepTable_Stainless | 项目自制 | Blender DIY 不锈钢工作台 | 2026-12-10 | FBX/Prefab | 项目自有 | 是 | 是 | 否 | 否 | `…/StorePrepTable_Stainless.fbx` | 同目录 `.prefab` | 同上 | 待验收（未进整合场景） |
| StoreSaucepan | 3DAssets.dev | restaurant-kitchen-and-dining-saucepan | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/StoreSaucepan.fbx` | 同目录 `.prefab` | Art：`Source_Downloads/StoreKitchenEquip_2026-12-10/3DAssets_Saucepan/` | 待验收 |
| StoreStockPot | 3DAssets.dev | restaurant-kitchen-and-dining-stock-pot | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/StoreStockPot.fbx` | 同目录 `.prefab` | `…/3DAssets_StockPot/` | 待验收（外观备选；功能 BrothPot） |
| StoreSink_Double | 3DAssets.dev | restaurant-kitchen-and-dining-pot-wash-sink | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/StoreSink_Double.fbx` | 同目录 `.prefab` | `…/3DAssets_DoubleSink/` | 待验收 |
| StoreCrate_Red / StoreCrate_Blue | Poly Haven | plastic_crate_01 / plastic_crate_02 | 2026-12-10 | FBX/Prefab | **CC0** | 是 | 是 | 是 | 非必须（建议 PH） | `…/StoreCrate_Red.fbx` 等 | 同目录 `.prefab` | `…/PolyHaven_plastic_crate_01|02/` | 待验收（IMG-016） |
| StoreShelf_Steel | Poly Haven | steel_frame_shelves_01 | 2026-12-10 | FBX/Prefab | **CC0** | 是 | 是 | 是 | 非必须（建议 PH） | `…/StoreShelf_Steel.fbx` | 同目录 `.prefab` | `…/PolyHaven_steel_frame_shelves_01/` | 待验收 |
| StoreExhaustHood_Commercial | FreeGameUI | restaurant-exhaust-hood | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `Assets/Art/Models/Store/KitchenEquip_T47/StoreExhaustHood_Commercial.fbx` | 同目录 `.prefab` | Art：`Source_Downloads/StoreQuality_2026-12-10/FreeGameUI_restaurant_exhaust_hood/` | 待验收（T-47 Adopt） |
| StoreNoodleBoiler_VisualKit | FreeGameUI | restaurant-fryer-noodle-boiler | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/KitchenEquip_T47/StoreNoodleBoiler_VisualKit.fbx` | 同目录 `.prefab` | `…/FreeGameUI_restaurant_fryer_noodle_boiler/` | 待验收（**仅外观**；功能 NoodleBoiler 保留） |
| StoreRamenEquip_Kit | FreeGameUI | restaurant-ramen-shop-equipment | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/StoreRamenEquip_Kit.fbx` | 同目录 `.prefab` | `…/FreeGameUI_restaurant_ramen_shop_equipment/` | 待验收 |
| StoreReachInFridge | FreeGameUI | restaurant-reach-in-refrigerator-cooler | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/StoreReachInFridge.fbx` | 同目录 `.prefab` | `…/FreeGameUI_restaurant_reach_in_refrigerator_cooler/` | 待验收（四门折中） |
| StoreWorktable_StainlessKit | FreeGameUI | restaurant-stainless-worktable | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/StoreWorktable_StainlessKit.fbx` | 同目录 `.prefab` | `…/FreeGameUI_restaurant_stainless_worktable/` | 待验收 |
| StoreRefrigeratedPrepCounter | FreeGameUI | restaurant-refrigerated-prep-counter | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/StoreRefrigeratedPrepCounter.fbx` | 同目录 `.prefab` | `…/FreeGameUI_restaurant_refrigerated_prep_counter/` | 待验收 |
| StoreCookware_Kit | FreeGameUI | restaurant-cookware | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/StoreCookware_Kit.fbx` | 同目录 `.prefab` | `…/FreeGameUI_restaurant_cookware/` | 待验收（陈列；不改 BrothPot） |
| StoreMeatKit_Dressing | FreeGameUI | food-meat-kit | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/StoreMeatKit_Dressing.fbx` | 同目录 `.prefab` | `…/FreeGameUI_food_meat_kit/` | 草案（装饰；培训肉片仍用 MeatSlice_*） |
| Store*_3DA（柜台/烟罩/冰柜/汤井/层架等） | 3DAssets.dev | restaurant-kitchen-and-dining 逐件 | 2026-12-10 | FBX/Prefab/GLB | **CC0 1.0** | 是 | 是 | 是 | 非必须 | `…/KitchenEquip_T47/Store*_*3DA.fbx` | 同目录 `.prefab` | Art：`…/StoreQuality_2026-12-10/3DAssets_*`；**未下** Starter Scene | 待验收 |
| UI Skin（White/Round8） | 项目程序生成 | T-50 FormalSkinApplier | 2026-12-10 | PNG Sprite | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/UI/Skin/` | — | — | 待验收（UGUI 切片） |
| UI ProductV2 圆角与图标 | 项目程序生成 | StoreUiProductPassV2Applier | 2026-12-22 | PNG Sprite | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/UI/ProductV2/` | — | — | 待验收（原创碗标与按钮图标） |
| UI 模块卡场景图 | 本项目 Play Mode 场景截图 | UI Product V2 | 2026-12-22 | PNG | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/UI/Cards/` | — | — | 待验收（无 HUD，非外部图库） |
| UI_KitchenBackdrop / UI_StoreDiningBackdrop | 项目运行截图 / StoreReference 缩略衍生物 | T-50 背景 | 2026-12-10 | PNG/JPG | 项目自有（**非**门店原片） | 是 | 是 | 否 | 否 | `Assets/Art/UI/Backgrounds/` | — | 缩略来自 Art `StoreReference/Thumbnails` | 待验收 |
| StoreShell_T48 门/灯箱材质与 MenuCard 贴图 | 项目程序生成 | T-48/49 Applier | 2026-12-10 | Mat/PNG | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Materials/StoreShell_T48/`；`Assets/Art/Textures/StoreShell_T48/` | 场景 `StoreShell_T48` | — | 待验收（视觉未 PASS） |
| LightboxDish_0..3（≥1k 衍生物） | 本地原片裁切放大 | Art 脚本 `gen_lightbox_1k_derivatives.py` | 2026-12-10 | PNG 1024×1280 | 项目衍生物（**非原片**） | 是 | 是 | 否 | 否 | `Assets/Art/Textures/StoreShell_T48/Lightbox1k/` | 灯箱 Panel | Art：`StoreReference/Derivatives_Lightbox_1k/` | 待验收；原片禁入库 |
| Outdoor_*_F00x（≥1k 衍生物） | StoreReference 视频关键帧 | 同上脚本 | 2026-12-10 | JPG ≥1280 | 项目衍生物 | 是 | 是 | 否 | 否 | `Assets/Art/Textures/StoreShell_T48/Outdoor1k/` | `OutdoorShell_T51` | Art：`Derivatives_Outdoor_1k/` | 待验收 |
| M_Store_Floor_GreyTiles_Unique_P2 / M_Store_Ceiling_Interior_P2 | 既有 Store 环境 mat 实例 | P2 Applier | 2026-12-14 | Mat | 项目自有（贴图仍 Poly Haven 来源，见原行） | 是 | 是 | 否 | 否 | `Assets/Art/Materials/Store/Environment/` | Unique 地/天花 | — | 待验收 |
| Broth FX 粒子材质指派 | 复用 `M_HotWater_Particle` | P2 Applier | 2026-12-14 | Mat 引用 | 项目既有 | 是 | 是 | 否 | 否 | `Assets/Art/Materials/M_HotWater_Particle.mat` | `FX_Bubbles`/`FX_Steam` | — | **VD-12 已修** |

> 新资产追加行；验收通过后将「状态」改为「已验收」并补全许可证列。  
> 第三方许可证全文归档至 `ThirdPartyNotices/`。  
> **Art 根目录**：`G:\RestaurantVirtualTraining_Art`（仓外；原始 ZIP 不进 Unity Git）。
