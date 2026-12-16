# 场景视觉优化进度报告（T-45～T-51）

- **日期**：2026-12-14（增量）
- **分支**：`cursor/store-p0-shell-remaster-f844`（base `cursor/store-visual-quality-24e6`）
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **视觉总判定**：**产品级仍未 PASS**；**P0 结构门禁 PASS**
- **本轮**：P0 `StoreShell_Unique_V02` 唯一外壳 + 窄长开间 + 开放厨房玻璃柜；截图 `Reports/P0_Shell_Remaster_20261214/Screenshots/`

---

## 阶段状态

| 任务 | 状态 | 测试等级 | 说明 |
|------|------|----------|------|
| T-46/T-47 | **Done** | B | 既有 |
| T-48 / P0 壳层 | **结构 PASS** | B | Unique_V02；KE 渲染关闭；D>W；玻璃隔断；详见 P0 报告 |
| P1 可读性 | **改善 / 产品未 PASS** | B | 灯贴顶、外廊几何、TMP 去拖影、柜台 Prefab；详见 P1 报告 |
| P2 材质 FX | **VD-12 PASS / 产品未 PASS** | B | FX NULL 已修；不锈钢/墙地部分；详见 P2 报告 |
| T-49 材质灯 | **部分并入 P2** | B | 余量转抛光 |
| T-50 UI | **部分** | B | 转 P3（PlayCraft 需重载） |
| T-51 | **诚实 FAIL** | A–B | **不得写产品 PASS** |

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
