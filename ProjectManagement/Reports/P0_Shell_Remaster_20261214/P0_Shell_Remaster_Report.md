# P0 / V0.2.0 唯一外壳重制报告

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-14 |
| 分支 | `cursor/store-p0-shell-remaster-f844` |
| 场景 | `Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity` |
| 基线 | `cursor/store-visual-quality-24e6` @ `6c505b9` |
| 快照 | `ProjectManagement/Git/SceneSnapshots/KitchenFullWorkflow_IntegrationPrototype_P0pre_20261214_124843.unity` |
| 测试等级 | **B**（Play Game View 截图 + Console + FlowAutoTest） |
| 结构门禁 | **PASS** |
| 产品视觉 | **未 PASS**（诚实；转 P1） |
| AutoTest | Noodle **PASS**；Broth **PASS**；OrderCompletion **PASS**；ChickenStockV2 **PASS**（须串行；并行会互相污染） |

## 动作摘要

1. Git 保护清单：`ProjectManagement/Git/Preexisting_Changes_Protection.md`（字体/STORE008/审计/skills/mcp 已排除出本里程碑）
2. MCP：Unity ready 6000.4.9f1 / Blender 5.2.5@9876；PlayCraft 已配置但本会话未加载（需重载 MCP）
3. Applier：`StoreP0ShellRemasterApplier` → `StoreShell_Unique_V02`
4. KE 19 个 MeshRenderer 关闭，Collider 保留
5. 开放厨房 5 格玻璃框 + 柜台木立面/钢台面
6. FOH：4 卡座 + 3 桌 + 凳，贴右墙、仅前厅湾（避 ChickenBroth）
7. ServingCounter 渲染关闭

## Game View 证据

| 截图 | 观察 |
|------|------|
| `03_entrance_overview.png` | 窄长过道；左玻璃柜台+灯箱；中煮面机 |
| `06_foh_dining_capturecam.png` | 右墙桌凳一线可见 |
| `07_open_kitchen_glass.png` | 上玻下柜真几何框，非蓝块照片墙 |
| `08_aisle_to_boh.png` | 进深方向可读 |

媒体库副本：`…/media/p0-shell/`

## 度量

| 项 | 结果 |
|----|------|
| Unique 外壳 | ≈5.72 × 9.12 m，**D>W** |
| KE 渲染 | on=0 |
| 开放厨房隔断 | panes=5，长≈4.3 m |
| Console Error（本轮截图会话缓冲） | 无新增业务 Error（有阴影图集 Warn / 过时 API Warn） |

## 未关闭（移交 P1+）

- VD-05 室外 Quad、VD-06 灯箱精修、VD-07 TMP 拖影、VD-08 柜台 Prefab、VD-10 灯具贴顶、右墙原木贴图气质偏「木屋」
- 产品级 T-51 仍不得写 PASS

## 保护核对

未改：`BrothPreparationController` / `NoodleBasketCookingController` / `ChickenStockPreparationControllerV2` / `TrainingAppFlowController` / `SharedOrderSessionData` / `OrderCompletionTracker` / `AssessmentScoringRules`
