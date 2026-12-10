# 场景视觉优化进度报告（T-45～T-51）

- **日期**：2026-12-10
- **分支**：`cursor/store-visual-quality-24e6`（ahead of `feature/full-workflow-development`；PR base 必须为 feature）
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **视觉总判定**：**未 PASS**
- **本轮状态**：**BLOCKED（3 轮加压后仍未产品级）**

---

## 阶段状态

| 任务 | 状态 | 测试等级 | 说明 |
|------|------|----------|------|
| T-46 差距审计 | **Done** | B · FAIL（有意） | 基线报告/截图保留 |
| T-47 模型筛选 | **Done** | B | KitchenEquip_T47 入库 |
| T-48 空间/壳层 | **BLOCKED** | B×3 轮 | 门洞有框有玻璃叶；开间仍教学盒；白块未清完 |
| T-49 材质灯光 | **BLOCKED** | B×3 轮 | Metallic=0 保持；玻璃可透见室外；灯箱有图但非真店级 |
| T-50 正式 UI | **部分** | B×3 轮 | 纸色/赤陶/模块卡对比度抬高；仍非产品级一体感 |
| T-51 验收 | **诚实 FAIL** | A–B 清单 | **不得写视觉 PASS** |

---

## 三轮 Play 自检

| 轮 | 截图目录 | 结论 |
|----|----------|------|
| 1 | `Reports/T50_T48_Screenshots/Round1/` | UI 纸色可读；玻璃偏灰不透；灯箱被 Frame 挡住/朝向错 → 黑块 |
| 2 | `Reports/T50_T48_Screenshots/Round2/` | 玻璃 Unlit 透明可透室外；灯箱 Quad 背面剔除 → 仍黑；UI 描边加强 |
| 3 | `Reports/T50_T48_Screenshots/Round3/` | 深度修正后 **Cube 面板可见菜单参考图**；仍为整墙缩略重复图；右侧重曝白块/壳层灰盒仍在 |

**工具**：`Assets/Editor/StoreVisualPolishRoundApplier.cs`（Round 1–3）

---

## BLOCKED 细节（为何 3 轮后仍不过）

1. **灯箱真图不足**  
   - 仅有 StoreReference **320×240** 缩略衍生物（IMG-010），无法裁出清晰四联菜品图。  
   - 当前面板贴的是整墙缩略重复图 + 色条，**不是**真店灯箱产品照。  
   - **解锁条件**：仓外提供 ≥1k 裁切衍生物（非原片入库）或人工设计四联菜单图。

2. **玻璃透射未达产品级**  
   - Round2/3 已可透过门扇看到室外天空/地面，但无反射探针联动、无门楣品牌精致感，室外仍空。  
   - **解锁条件**：室外骑楼/人行道简易景 + ReflectionProbe 烘焙/实时。

3. **白块/灰盒壳层**  
   - 已隐藏错轴双门立柜 `BOH_I_FridgeDouble`、关闭 `ScaleReference_Human` 渲染；柜台 carcass 重着色。  
   - 仍可见：右侧过曝白结构、部分不锈钢无贴图平面、教学矩形开间。  
   - **解锁条件**：继续 T47 外观遮罩/替换；禁止再放大错轴 FBX。

4. **UI 产品感**  
   - 模块卡/订单卡对比度已抬；考核入口为主 CTA。  
   - 与灰盒场景同屏时整体仍像原型。  
   - **解锁条件**：场景先过线，或主菜单强制用高质量厨房背景图全屏底。

5. **字体**  
   - `TMP_MSYH_Dynamic` / LiberationSans Fallback **仍不暂存**（PM-008）。

---

## 保护核对

- 未改汤底/米线状态机  
- 未换 URP / 输入 / UI Toolkit  
- 未向 `master` 开 PR / 合并  
- PR #14 保持关闭  

---

## 测试等级

**B 级 ×3 轮 Play 截图自检**；Console 本轮无新增编译失败。视觉验收 **FAIL / BLOCKED**。
