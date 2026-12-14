# 更新日志（中文）

## 2026-12-14 — P0 / V0.2.0 唯一外壳与窄长开间

- **场景**：`KitchenFullWorkflow_IntegrationPrototype` 落地 `StoreShell_Unique_V02`
  - 消解双壳视觉：`KitchenEnvironment` MeshRenderer 关闭，**保留** BoxCollider
  - 窄长外壳约 **5.6×9.0 m**（进深 > 面宽）
  - 开放式厨房：下半实体柜台 + 上半真几何玻璃框（非照片墙）
  - 前厅靠右墙连续卡座 + 桌凳重排（避开鸡汤机）
  - `ServingCounter` 立方体仅关渲染，保留交互 Collider
- **工具**：`Assets/Editor/StoreP0ShellRemasterApplier.cs`
- **快照**：`ProjectManagement/Git/SceneSnapshots/…_P0pre_20261214_124843.unity`
- **截图**：`ProjectManagement/Reports/P0_Shell_Remaster_20261214/Screenshots/`
- **判定**：结构门禁 **PASS**；产品级视觉仍 **未 PASS**（灯箱/室外/材质/UI → P1+）
- **保护**：未改汤底/煮面/鸡汤/订单考核状态机；未提交字体 / STORE008 / 审计 / skills / mcp
