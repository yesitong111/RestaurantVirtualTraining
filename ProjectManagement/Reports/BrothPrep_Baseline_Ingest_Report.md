# 汤底模块基线入库报告（T-7 / PM-004）

- **时间**：2026-12-09
- **Worker**：yesitong（本机，禁止 Cloud）
- **分支**：`feature/full-workflow-development`
- **基线**：用户确认 `docs/git-baseline-decisions.md`

---

## 1. 未跟踪 BrothPrep 清单（80）

| 类别 | 数量 | 路径 |
|------|------|------|
| 材质 + meta | 27 | `Assets/Art/Materials/Kitchen/BrothPrep*` |
| BrothPot 模型 | 3 | `Assets/Art/Models/Kitchen/BrothPot*` |
| BrothPrep Prefab | 3 | `Assets/Art/Models/Kitchen/BrothPrep*` |
| 截图 | 6 | `Assets/Art/_Captures/BrothPrep_*` |
| 场景 | 2 | `Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity(.meta)` |
| ScriptableObjects | 8 | `Assets/ScriptableObjects(.meta)` + `BrothPreparation/*` |
| 脚本（14 cs + meta）+ 目录 meta | 31 | `Assets/Scripts/Training/BrothPreparation*` |
| **合计** | **80** | |

完整路径见入库前 `git ls-files --others --exclude-standard`（BrothPrep/BrothPot/BrothPreparation/ScriptableObjects 过滤）。

---

## 2. 完整性 / 依赖 / ignore 检查

| 检查 | 结果 |
|------|------|
| 资产旁 `.meta` | **全部存在**（抽样根目录 33 资产 + 场景/截图） |
| Prefab GUID | 13 唯一 GUID；仅 `0000000000000000e000000000000000`（Unity 内置默认材质）无本地 meta — **可接受** |
| `git check-ignore` | **0**（未被误忽略） |
| `BrothPot.fbx` 大小 | 172892 bytes |
| 场景组件 | `BrothPreparationTraining` 挂载 `BrothFlowAutoTest`；controller/ladle 已序列化引用 |

---

## 3. 字体两文件 diff 摘要（**未提交**）

| 文件 | numstat | 摘要 |
|------|---------|------|
| `Assets/Fonts/TMP_MSYH_Dynamic.asset` | +4955 / −2798 | 动态字体 `m_CharacterTable` / glyph / atlas 相关填充变更 |
| `LiberationSans SDF - Fallback.asset` | +9 / −63 | `m_GlyphTable` 清空为 `[]`，少量 Texture2D 元数据 |
| **合计** | +4964 / −2861 | 记入 TASK_BOARD「待独立字体提交」→ **PM-008** |

**禁止**与本 BrothPrep 提交顺带暂存。

---

## 4. Unity 编译与 BrothFlowAutoTest

| 步骤 | 结果 |
|------|------|
| Editor | 已连接 `6000.4.9f1`，工程路径正确 |
| `unity recompile` | **success**；errors=0，warnings=0 |
| 测试路径 | 场景 PlayMode + `BrothFlowAutoTest.RunAll()`（非 UTF 过滤测试；`runOnStart=false`，由 script_eval 启动协程） |
| 本轮结果 | **PASSED**（2026-12-09T10:52:00Z） |
| 修复轮次 | **0**（首轮通过） |

全部断言均为 `[PASS]`：三订单快乐路径 + RejectWrongSeasoning / ErrorLoggedSeasoning / RejectWrongMeat / RejectEarlyHeat / RejectScoopWithoutStock / RejectMeatBeforeToppings。

---

## 5. Git 入库

| 项 | 值 |
|----|-----|
| 暂存方式 | **精准路径 add**（禁止 `git add .`） |
| 包含 | 80 BrothPrep 相关 + `ProjectManagement/` 文档与本报告 |
| 排除 | 两字体 asset；`.cursor/rules/`；`Automation/`；`ThirdPartyNotices/`（非本任务清单） |
| Commit Summary | 纳入汤底调制模块原型，自动测试通过，待人工验收 |
| Description 要点 | 必须句 + 文件范围 + 测试结果 + 遗留（字体未提交、待人工验收、Art 仓外） |
| Commit SHA | `5852bed0046c8629b6dff9b68f555180eb42faf4` |
| `git push origin feature/full-workflow-development` | **成功**（`3af645c..5852bed`）；**未推 master** |

---

## 6. 遗留 / 下一 Ready

- 字体仍脏 → **PM-008**（待用户确认后独立提交）
- 人工验收 BrothPrep → 关闭 PM-004 Testing
- Art `G:\RestaurantVirtualTraining_Art` 仓外；Unity 推送不备份 `.blend`
- 建议下一 Ready：**PM-008**（若用户已确认字体）或 **PM-005**（OpenTop/灰盒 AutoTest 在功能分支重跑）
