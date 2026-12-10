# 门店模型筛选报告（T-47 / P2）

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development`
- **原则**：逐件挑选，**不**导入整包 Starter Scene；许可不清不入库；木耳≠蘑菇（食材仍用既有 WoodEar）
- **Art 落点**：`G:\RestaurantVirtualTraining_Art\Source_Downloads\StoreQuality_2026-12-10\`
- **导出**：`G:\RestaurantVirtualTraining_Art\Export_FBX\Store\KitchenEquip_T47\`（Blender 5.2.5）

---

## 1. 来源与许可核验

| 来源 | 包/站 | 许可 | 核验 |
|------|-------|------|------|
| 3DAssets.dev | restaurant-kitchen-and-dining（API Manifest 143 件） | **CC0 1.0** | Manifest `licenseLabel=CC0 1.0 Universal`；**未下** starter scene |
| 3d.freegameui.net | 煮面/拉面厨具/冰柜/烟罩/工作台/肉套件等 | **CC0 1.0** | 页面 License + JSON-LD |
| Mint.gg | Range Hood / Double Door Fridge | **CC0 1.0** | 页面声明；artifact CDN |
| Poly Haven / ambientCG | 既有墙地材质/HDRI（T-46 前已下） | **CC0** | 复用 `StoreEnvironment_*` / `VisualRemaster_*` |

---

## 2. 评分表（门店匹配 > 写实 > 尺寸 > 部件 > 材质 > 性能）

评分 1–5；**Adopt**=本阶段入库候选；**Defer**=暂缓；**Reject**=不符。

| 资产 | 来源 | 匹配 | 写实 | 尺寸 | 部件 | 材质 | 性能 | 总分 | 决策 | 备注 |
|------|------|------|------|------|------|------|------|------|------|------|
| Exhaust Hood（商用壁挂） | FreeGameUI | 5 | 5 | 5 | 4 | 5 | 5 | **29** | **Adopt** | 对标 IMG-027/028；优先于 Mint 家用烟机 |
| Fryer + Noodle Boiler Kit | FreeGameUI | 5 | 5 | 5 | 5 | 5 | 4 | **29** | **Adopt（仅外观）** | **不替换**功能 `NoodleBoiler` |
| Ramen Shop Equipment | FreeGameUI | 5 | 4 | 4 | 4 | 4 | 4 | **25** | **Adopt** | 汤档/面箱，靠前厅感 |
| Reach-in Fridge Cooler | FreeGameUI | 4 | 5 | 4 | 4 | 5 | 4 | **26** | **Adopt** | 真店四门；此为双门+玻璃柜，折中 |
| Stainless Worktable Kit | FreeGameUI | 5 | 5 | 5 | 5 | 5 | 4 | **29** | **Adopt** | 对标 IMG-015/048 |
| Refrigerated Prep Counter | FreeGameUI | 4 | 5 | 4 | 4 | 5 | 3 | **25** | **Adopt** | 配菜冷台；体量大需裁切摆放 |
| Cookware Kit | FreeGameUI | 4 | 4 | 4 | 5 | 4 | 4 | **25** | **Adopt** | 台面陈列；不改 BrothPot 功能 |
| Food Meat Kit | FreeGameUI | 3 | 4 | 3 | 4 | 4 | 3 | **21** | **Defer 切片** | 牛排/整块为主；培训薄肉片仍用既有 `MeatSlice_*`；可作装饰 |
| Wall Extraction Canopy | 3DAssets | 4 | 4 | 4 | 3 | 3 | 5 | **23** | **Adopt 备选** | 与 FreeGameUI 烟罩二选一落位 |
| Upright Fridge Double | 3DAssets | 4 | 4 | 4 | 3 | 3 | 5 | **23** | **Adopt 备选** | 轻量双门立柜 |
| Service / Bar Counter | 3DAssets | 4 | 4 | 4 | 3 | 3 | 5 | **23** | **Adopt** | 服务柜台骨架；灯箱仍需自制 |
| Soup Well | 3DAssets | 4 | 4 | 4 | 3 | 3 | 5 | **23** | **Adopt** | 对标嵌入槽外观备件 |
| Wall Shelf Double | 3DAssets | 5 | 4 | 4 | 3 | 3 | 5 | **24** | **Adopt** | 酱料架层 |
| Prep Table Undershelf | 3DAssets | 4 | 4 | 4 | 3 | 3 | 5 | **23** | **Adopt** | 加密工作台 |
| Saladette / Bain / Gantry | 3DAssets | 3 | 4 | 3 | 3 | 3 | 5 | **21** | **Defer/选放** | 西餐感偏强；按需点缀 |
| Mint Range Hood | Mint | 2 | 4 | 3 | 2 | 4 | 3 | **18** | **Defer** | 家用烟机外形，次于 FreeGameUI |
| Mint Double Door Fridge | Mint | 2 | 4 | 3 | 2 | 4 | 3 | **18** | **Defer** | 家用法式门，非商用四门 |
| Pack Starter Scene | 3DAssets | — | — | — | — | — | — | — | **Reject** | 任务明确禁止整包场景 |

---

## 3. 明确复用（不重下）

见既有 `StoreKitchenEquip_2026-12-10` / `StoreFurniture_*` / Ingredients：NoodleBoiler、BrothPot、桌椅卡座、红蓝筐、钢架、WoodEar（≠蘑菇）等。

---

## 4. Unity 目录计划

- `Assets/Art/Models/Store/KitchenEquip_T47/` ← FBX + Prefab  
- 材质继续 `Assets/Art/Materials/Store/`  
- **不**把 Art `Source_Downloads` 整包拷进 Assets

---

## 5. 风险 / BLOCKED

| 项 | 说明 |
|----|------|
| 四门冰柜 | 无完美 CC0 四门；用 Reach-in / 双门立柜折中，验收时标注 |
| 菜单灯箱 | 无现成「蒙自源」灯箱；T-48/50 自制 Emission 面板 |
| Meat Kit | 不替代培训肉片交互 |
| Mint | 已下备选，默认不进整合主视觉 |

---

## 6. 测试等级

**A–B（筛选+许可+本地下载校验）**；场景落位属 T-48，本报告不写视觉 PASS。
