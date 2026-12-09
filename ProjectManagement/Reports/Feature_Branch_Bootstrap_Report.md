# 功能开发分支建立报告（T-6 / PM-001 解除阻塞）

- **时间**：2026-12-09
- **Worker**：yesitong（本机 `5c208b28-4a22-4eaa-85fd-dd00e1e66402`，禁止 Cloud）
- **工作目录**：`G:\unity_project\RestaurantVirtualTraining`
- **基线依据**：用户确认 `docs/git-baseline-decisions.md`

---

## 1. 建分支前快照

| 项 | 值 |
|----|-----|
| `git status --short --branch` | `## master...origin/master [ahead 2]`；字体 2 文件 `M`；BrothPrep 等 `??` |
| 未跟踪文件数（`git ls-files --others --exclude-standard`） | **105** |
| 本地 master HEAD SHA | `3af645c7c21948e5e1bdb596985b8fb967baaf8d` |
| ahead 提交 | `9025331` Update TMP_MSYH_Dynamic.asset；`3af645c` 厨房灰盒搭建 |

---

## 2. 分支存在性检查

| 范围 | `feature/full-workflow-development` |
|------|-------------------------------------|
| 本地 `git branch --list` | **不存在** |
| 远程 `git ls-remote --heads origin …` | **不存在** |

→ 允许新建，未覆盖。

---

## 3. 建分支与验证

```text
git checkout -b feature/full-workflow-development
```

| 检查项 | 结果 |
|--------|------|
| 当前分支 | `feature/full-workflow-development` |
| `9025331` 是否祖先 | **是**（`merge-base --is-ancestor` exit 0） |
| `3af645c` 是否祖先 | **是**（HEAD 即该提交） |
| 字体两文件仍为 `M` | **是** |
| BrothPrep 相关仍为 `??` | **是**（工作区未丢失） |

---

## 4. 敏感信息 / 大文件风险检查（对 `9025331`、`3af645c`）

| 检查 | 结果 |
|------|------|
| 密钥/凭据类文件名 | **未命中** |
| 内容模式（API key / private key / token 等） | **未命中** |
| `Library/`、`Temp/` 等入提交 | **无** |
| 相对 `origin/master` 新引入 >5MB blob | **无** |
| 树内既有大文件（历史已存在，非本两提交新增） | `ChickenBrothMachine.fbx`≈56MB、`msyh.ttc`≈19MB、Basket 贴图≈7MB 等 — 记风险备忘，不阻断功能分支推送 |

**结论**：**安全通过**，允许 `git push -u origin feature/full-workflow-development`（**仅该分支**；**不推 master**）。

---

## 5. ProjectManagement 更新

| 文件 | 变更要点 |
|------|----------|
| `TASK_BOARD.md` | PM-001 → Done；解除阻塞；记「待独立字体提交」；PM-004 In Progress；新增 PM-008 Ready；PM-005 → Ready |
| `ASSET_REGISTRY.md` | Art 仓外库说明；Unity Git 推送不备份 `.blend`；暂不 LFS；BrothPrep 行改为待验收 |
| `AUTOMATION_RULES.md` | 固化功能分支名、禁推 master、禁 `add .` / hard reset / 字体顺带提交 |

---

## 6. 推送结果

| 项 | 值 |
|----|-----|
| 远程 | `https://github.com/yesitong111/RestaurantVirtualTraining.git` |
| 命令 | `git push -u origin feature/full-workflow-development` |
| 结果 | **成功**（EXIT=0）；远程新建并跟踪 `origin/feature/full-workflow-development`；HEAD 仍为 `3af645c`；**未推 master** |

---

## 7. 遗留

- 字体两工作区改动**未提交**（PM-008）。
- BrothPrep 80 文件仍未跟踪，交 T-7 / PM-004 入库。
- **禁止**合并/推 `origin/master`（未经另批）。
