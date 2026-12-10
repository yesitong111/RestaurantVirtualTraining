# 场景视觉优化进度报告（T-45～T-51）

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development`（PR 禁止以 master 为 base）
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **视觉总判定**：**未 PASS**（硬标准：空盒壳/灰盒设备/产品级门店感；须看运行画面）

---

## 阶段状态

| 任务 | 状态 | 测试等级 | 说明 |
|------|------|----------|------|
| T-46 差距审计 | **Done** | B · FAIL（有意） | `Store_Visual_Gap_Audit_Report.md` + `T46_Baseline_Screenshots/` |
| T-47 模型筛选 | **Done（筛选/入库）** | B | `Store_Model_Screening_Report.md`；Adopt FBX→`KitchenEquip_T47` |
| T-48 空间比例 | **进行中** | B 抽测 | 入口玻璃门框/双扇门已落位；四联菜单灯箱+标语条；开间仍偏教学矩形盒 |
| T-49 材质灯光 | **进行中** | B 抽测 | 墙 Metallic=0 保持；暖色灯带/柜台点光；灯箱 Unlit 纸面+Emission；玻璃透明仍偏灰盒 |
| T-50 正式 UI | **实装一轮（未产品 PASS）** | B | `TrainingUiFormalSkinApplier`：纸色卡、赤陶主按钮、三模块卡、HUD 左下坞；运行截图见 `T50_T48_Screenshots/` |
| T-51 验收 | **进行中（诚实 FAIL）** | A–B 清单 | 见下方验收表；**不得写视觉 PASS** |

---

## 运行画面对照

| 基线 | 路径 |
|------|------|
| Before | `Reports/T46_Baseline_Screenshots/` |
| T47 After | `Reports/T47_After_Screenshots/` |
| T50/T48 本轮 | `Reports/T50_T48_Screenshots/` |

**本轮诚实结论**：

- **UI**：主菜单/模块选择已从半透明深色栈改为不透明纸色+赤陶主 CTA；HUD TopBar α≈0.94、BottomBar 收为左下坞。仍可见厨房灰盒背景与白块设备 → **未达产品级 UI+场景一体感**。
- **门/灯箱**：入口双扇玻璃门+门框+品牌条已入景；左墙四联灯箱+「现熬鸡汤…」标语+暖色条光已入景。玻璃透射与灯箱图形仍粗糙，对真店照片差距大 → **未 PASS**。
- **壳层**：教学矩形开间、白块工位/柜台外观未清完。

---

## 保护核对

- 未改汤底/米线状态机脚本逻辑  
- 未换 URP / 输入 / UI Toolkit  
- 未删既有场景/脚本/功能 Prefab  
- `_TempStationLabels` 保持关闭  
- 字体脏文件**未暂存**（PM-008）  
- PR #14 已关闭（曾误以 master 为 base）；后续 PR base 必须为 `feature/full-workflow-development`

---

## T-51 验收清单（诚实）

| 项 | 结果 |
|----|------|
| 主菜单不再半透明深色大栈 | **部分通过**（纸色卡+主 CTA；背景仍灰盒） |
| 模块三卡可读、绑定仍在 | **通过**（按钮路径未断） |
| HUD 不挡中央交互 | **部分通过**（底栏左坞；顶栏仍全宽） |
| 入口可见门而非空洞 | **部分通过**（有门框/玻璃叶；观感灰盒） |
| 柜台菜单灯箱可读 | **部分通过**（四联几何+标题；非真店灯箱品质） |
| 相对真店照片产品级 | **FAIL** |
| Console 无新增 Error（相对本轮） | **抽测**：历史 CC.Move 噪音仍在；本轮未引入编译错误 |

**总判：视觉未 PASS。**

---

## 编辑器工具（本轮）

- `Assets/Editor/TrainingUiFormalSkinApplier.cs` — 菜单：`RestaurantVirtualTraining/UI/Apply Formal Skin (T-50)`
- `Assets/Editor/StoreShellDoorLightboxApplier.cs` — 菜单：`RestaurantVirtualTraining/Store/Apply Door + Lightbox (T-48/49)`
- UI 皮肤资源：`Assets/Art/UI/Skin/`、`Assets/Art/UI/Backgrounds/`
- 壳层材质/贴图：`Assets/Art/Materials/StoreShell_T48/`、`Assets/Art/Textures/StoreShell_T48/`

---

## 下一步（不宣称 PASS）

1. 灯箱换成可读菜单图（真店衍生物模糊底，非原片入库）  
2. 玻璃门 URP Transparent + 反射探针  
3. 白块工位用 T47 外观进一步遮罩  
4. HUD 运行态与主菜单叠层自检  
5. 再跑 Play 截图对照后才可讨论 T-51 PASS  
