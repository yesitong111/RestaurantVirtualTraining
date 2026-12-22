# P4 Visual Acceptance Report

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-14 |
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 场景 | `KitchenFullWorkflow_IntegrationPrototype` |
| 工具 | `StoreP4AcceptanceApplier.cs` |
| QA | **B–C**（Game View 截图 + Console + 串行 FlowAutoTest + 构建 dry-run） |

---

## 总判定（诚实）

| 门禁 | 结果 | 说明 |
|------|------|------|
| P0 结构 | **PASS** | Unique 壳 + KE collider 保留 |
| P1 可读性 | 改善 | 仍非产品终态 |
| P2 材质/FX | VD-12 **PASS** | 产品材质仍糙 |
| P3 UI 手感 | 功能 **PASS** | 正式皮可读 |
| **产品视觉终态** | **FAIL / 未 PASS** | 天花高光/材质平铺/半写实氛围未达答辩级成品 |
| 模块 AutoTest（串行） | **PASS** | Noodle / Broth / Order / ChickenStockV2 |
| Windows 构建准备 | **PASS**（dry-run） | StandaloneWindows64 校验通过；未打正式包 |
| 性能粗检 | **PASS（粗）** | Editor Play ≈100 FPS 量级；非 Player profiler |

**不得宣称产品视觉 PASS。**

---

## P4 改动

### Skybox / 环境光 / Probe
- Skybox：保留 `Default-Skybox`（无新增第三方天空盒入库）
- Ambient：`Trilight`（sky/equator/ground 暖室内填充）
- ReflectionProbe：确保 Kitchen / Entrance / **新增 FOH**，Realtime + `RenderProbe`
- 天花 Point 灯：强度/范围封顶（缓解爆高光）

### 碰撞与操作范围
- `interactionDistance` 2.5 → **2.8**
- 6× 面篮 `BoxCollider` 触发体放大（≈0.14×0.22×0.14，仅触发体）
- 汤勺 grab box 下限放大
- 审计：KE colsEn=14；ServingCounter collider 留 / 渲染关；UniqueShell colsEn=10

### 未改
- 汤底 / 煮面 / 鸡汤 / 订单状态机逻辑
- UI Toolkit；`Time.timeScale` 冻结

---

## AutoTest（串行，Play Mode）

| 模块 | 结果 |
|------|------|
| NoodleFlowAutoTest | **PASSED** |
| BrothFlowAutoTest | **PASSED** |
| OrderCompletionAutoTest | **PASSED** |
| ChickenStockFlowAutoTestV2 | **PASSED** |

Console：**0 Error**（本轮 AutoTest 后采样）

---

## 性能粗检

| 项 | 值 |
|----|-----|
| 环境 | Editor Play Mode（非独立 Player） |
| 瞬时 FPS 抽样 | ≈97–105 |
| timeScale | 1 |
| 说明 | 仅粗检；正式性能需 Windows Player + Profiler |

---

## Windows 构建准备

| 项 | 值 |
|----|-----|
| Active target | `StandaloneWindows64` |
| Scenes in build | Integration 场景 ×1（enabled） |
| Player | company=`RestaurantVirtualTraining`；product=`米线餐饮岗位虚拟仿真培训`；version=`0.2.0` |
| Scripting | Mono2x / netstandard2.0 |
| Dry-run | **valid=true** |
| 正式 exe 包 | **未构建**（本轮仅准备） |

---

## 截图清单

`media/p4-acceptance/`：

1. `01_ui_main_menu.png`
2. `02_ui_module_select.png`
3. `03_ui_hud.png`
4. `04_ui_pause.png`
5. `05_ui_result.png`
6. `06_scene_spawn_stations.png`
7. `07_scene_foh_dining.png`
8. `08_scene_door_outdoor.png`
9. `09_scene_lightbox.png`

---

## 遗留（产品视觉 FAIL 根因）

- 天花波纹贴图 + 强点光仍易爆高光
- 地砖/墙砖平铺感、不锈钢半写实不足
- Default-Skybox 室外氛围弱
- 未烘焙 Lightmap / 无完整 Light Probe 组

建议后续：专用室内 HDRI（许可证清）、Lightmap bake、材质二次过门——**另开任务，不可在本报告写 PASS**。
