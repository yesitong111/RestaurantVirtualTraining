# 场景视觉优化进度报告（T-45～T-51）

- **日期**：2026-12-10
- **分支**：`cursor/store-visual-quality-24e6` → PR #15 base=`feature/full-workflow-development`
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **视觉总判定**：**未 PASS（保持 BLOCKED）**
- **本轮**：解锁尝试（≥1k 灯箱衍生物 / 室外景+反射 / 白块遮罩）+ Play 截图 `T50_T48_Screenshots/Unlock/`

---

## 阶段状态

| 任务 | 状态 | 测试等级 | 说明 |
|------|------|----------|------|
| T-46/T-47 | **Done** | B | 既有 |
| T-48 壳层 | **BLOCKED** | B | 有室外景四边形+门洞；教学开间/白块未清完 |
| T-49 材质灯 | **BLOCKED** | B | 玻璃可透+可见室外贴图/反射高光；未达产品级 |
| T-50 UI | **部分** | B | 对比度已抬；与场景一体感仍弱 |
| T-51 | **诚实 FAIL** | A–B | **不得写 PASS** |

---

## 本轮解锁动作（未进原片）

1. **≥1k 灯箱菜品衍生物**  
   - 脚本：`G:\RestaurantVirtualTraining_Art\StoreReference\_scripts\gen_lightbox_1k_derivatives.py`  
   - **仅本地**读取原片裁切 → 输出到 Art `Derivatives_Lightbox_1k/`（1024×1280 PNG×4）  
   - Unity 只入库衍生物：`Assets/Art/Textures/StoreShell_T48/Lightbox1k/`  
   - **原片未进 Assets / 未进 Git**

2. **简易室外景 + 玻璃反射**  
   - 视频关键帧衍生物 1280+ → `Outdoor1k/`  
   - 场景 `OutdoorShell_T51`：Backdrop/Side 贴图四边形 + 地面 + FillLight + `ReflectionProbe_Entrance`  
   - 玻璃保持透明 Lit，高 Smoothness

3. **白块遮罩**  
   - 继续关闭错轴立柜 / ScaleReference；对 StoreRestore 高亮无贴图大块重着色  
   - 右侧过曝结构仍有残留

4. **字体**  
   - 仍不暂存

---

## Play 自检（Unlock）

| 截图 | 观察 |
|------|------|
| `Unlock/01_main_menu.png` | UI 纸色卡仍在 |
| `Unlock/02_module_select.png` | 三卡对比度可读 |
| `Unlock/03c_outdoor_fixed.png` | 门外可见街景衍生物贴图 |
| `Unlock/05_door_to_outdoor.png` | 透过玻璃见室外/反射光斑 |
| `Unlock/04b_lightbox_retuned.png` | 四联灯箱为 ≥1k 菜品衍生物+中文标题 |

---

## 剩余差距（仍 BLOCKED）

1. 灯箱裁切仍带源照片畸变/邻格泄漏，非精修产品摄影  
2. 玻璃偏雾、室外为平面广告牌而非几何街景  
3. 教学矩形开间 + 右侧白/过曝结构未完全消失  
4. UI 与半灰盒场景同屏，整体仍非产品级一体感  
5. ReflectionProbe 为 realtime 脚本刷新，品质有限  

**解锁下一跳**：精修四联裁切或人工重制菜单图；加简易骑楼几何；继续遮罩右侧白块。

---

## 保护核对

- 未改汤底/米线状态机；未换 URP/输入/UI Toolkit  
- 未向 master 开 PR；#15 base=feature  
- 字体脏文件未暂存  

**测试**：B 级 Play 截图一轮；视觉 **FAIL / BLOCKED**。
