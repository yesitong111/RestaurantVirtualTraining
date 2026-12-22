# 既有脏文件保护清单（P0 开工前）

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-14 |
| 基线分支 | `cursor/store-visual-quality-24e6` @ `6c505b9` |
| 上游 | `origin/cursor/store-visual-quality-24e6` |
| 本机 | yesitong |
| 规则 | **视觉里程碑 Commit 禁止混入下列路径**；禁 `git add .` / `-A`；禁 force / reset / clean |

---

## 1. 保护清单（勿进视觉里程碑）

| 路径 | 状态 | 原因 |
|------|------|------|
| `Assets/Fonts/TMP_MSYH_Dynamic.asset` | MM（工作区+暂存均脏） | 字体/PM-008；需人工确认后再独立提交 |
| `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` | M / 已暂存 | 字体 Fallback；同上 |
| `Automation/Reports/STORE008_*.txt` | A / 已暂存 | STORE-008 旧诊断；非本轮视觉里程碑 |
| `ProjectManagement/TASK_BOARD.md` | M（未暂存） | 可增量更新，但勿与字体/审计一并乱塞 |
| `.agents/` | ?? | AI Skills 安装产物；独立提交 |
| `.cursor/mcp.json` | ?? | 仅含 PlayCraft；勿覆盖用户级 Unity/Blender |
| `ProjectManagement/AI_Tooling/` | ?? | 工具集成报告；独立文档提交 |
| `ProjectManagement/Reports/Full_Project_Delivery_Audit_20261214_114758/` | ?? | 全量审计；独立归档 |
| `skills-lock.json` | ?? | Skills 锁文件；随 `.agents/` |

## 2. 已暂存但本轮应排除的项

开工时 `git diff --cached` 含字体与 STORE008。视觉里程碑前执行：

```text
git restore --staged -- "Assets/Fonts/TMP_MSYH_Dynamic.asset"
git restore --staged -- "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset"
git restore --staged -- Automation/Reports/STORE008_clearance2.txt Automation/Reports/STORE008_clearance_raw.txt Automation/Reports/STORE008_colliders_raw.txt Automation/Reports/STORE008_place_raw.txt Automation/Reports/STORE008_survey_raw.txt
```

工作区字体改动**保留**，仅取消暂存，避免误提交。

## 3. 允许进入视觉里程碑的范围（示例）

- 整合场景：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`（及必要 `.meta`）
- 场景快照备份（新路径，非覆盖正式资产）
- 本轮新建 Editor Applier / 材质 / 衍生物（已登记 ASSET_REGISTRY）
- 增量文档：`CHANGELOG_CN.md`、`Visual_Defect_Register`、`Scene_Visual_Optimization_Report`、`Store_Layout_Analysis`、`Store_Asset_Matching`、`ASSET_REGISTRY`、相关 Reports

## 4. Git 操作禁令

- 不 `git add .` / `git add -A`
- 不 `git push --force` / `reset --hard` / `clean`
- 不随意切换会丢弃工作区改动的分支
- 不提交原片、密钥、许可证不清资产
- 推送失败：保留本地 commit，写中文推送错误报告

## 5. MCP 实测（开工）

| 工具 | 结果 |
|------|------|
| Unity Pipeline | **ready**；工程 `G:\unity_project\RestaurantVirtualTraining`；6000.4.9f1；端口约定 **7800** |
| Blender MCP | **连通**；Blender **5.2.5 LTS**；端口约定 **9876**；当前无已保存 .blend |
| PlayCraft | 项目 `.cursor/mcp.json` 已配置 `https://mcp.playcraft.space/mcp`；**本会话动态工具未加载 PlayCraft 命名空间** → 需 Cursor 重载 MCP 后实测 `get_taxonomy` / `search_screens`；**未改写**用户级 MCP 配置 |
