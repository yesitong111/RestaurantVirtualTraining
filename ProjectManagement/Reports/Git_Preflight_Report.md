# Git 阶段 0 安全审计报告（只读 Preflight）

- **审计时间**：2026-12-09（本机 Windows Worker）
- **工作目录**：`G:\unity_project\RestaurantVirtualTraining`
- **worker_id**：`5c208b28-4a22-4eaa-85fd-dd00e1e66402`
- **审计性质**：只读；未执行 `reset` / `clean` / 强制切分支 / `add` / 推送 / 改文件内容
- **结论摘要**：可安全创建功能分支（不覆盖、不丢弃既有改动）；但存在 **2 个未推送提交**、**2 个已跟踪字体资源工作区修改**、**80 个未跟踪 BrothPrep 相关文件（含未验收场景/脚本/Prefab/模型）**，需用户一次性确认处置策略后再纳入提交或清理。

---

## 1. `git status --short --branch`

```
## master...origin/master [ahead 2]
 M Assets/Fonts/TMP_MSYH_Dynamic.asset
 M "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset"
?? Assets/Art/Materials/Kitchen/BrothPrep.meta
?? Assets/Art/Materials/Kitchen/BrothPrep/
?? Assets/Art/Models/Kitchen/BrothPot.meta
?? Assets/Art/Models/Kitchen/BrothPot/
?? Assets/Art/Models/Kitchen/BrothPrep.meta
?? Assets/Art/Models/Kitchen/BrothPrep/
?? Assets/Art/_Captures/BrothPrep_Audit_FPS.png
?? Assets/Art/_Captures/BrothPrep_Audit_FPS.png.meta
?? Assets/Art/_Captures/BrothPrep_V1_FPS.png
?? Assets/Art/_Captures/BrothPrep_V1_FPS.png.meta
?? Assets/Art/_Captures/BrothPrep_V1_Overview.png
?? Assets/Art/_Captures/BrothPrep_V1_Overview.png.meta
?? Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity
?? Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity.meta
?? Assets/ScriptableObjects.meta
?? Assets/ScriptableObjects/
?? Assets/Scripts/Training/BrothPreparation.meta
?? Assets/Scripts/Training/BrothPreparation/
```

---

## 2. 领先提交：`git log --oneline origin/master..master`

```
3af645c 厨房灰盒搭建
9025331 Update TMP_MSYH_Dynamic.asset
```

`git rev-list --left-right --count origin/master...master` → **behind 0 / ahead 2**。

### 2.1 `git show --stat` — `9025331`（较早）

- **完整 SHA**：`9025331474c1229b1c9a67ccb47979afd2108afb`
- **作者 / 时间**：yesitong111 \<1040654069@qq.com\>，2026-12-05 00:11:13 +0800
- **说明**：Update TMP_MSYH_Dynamic.asset
- **变更**：1 文件，`Assets/Fonts/TMP_MSYH_Dynamic.asset`（+9 / −2571）

### 2.2 `git show --stat` — `3af645c`（较新）

- **完整 SHA**：`3af645c7c21948e5e1bdb596985b8fb967baaf8d`
- **作者 / 时间**：yesitong111 \<1040654069@qq.com\>，2026-12-08 19:58:04 +0800
- **说明**：厨房灰盒搭建
- **规模**：50 files changed, 74193 insertions(+), 1019 deletions(-)
- **关键内容摘要**：
  - **场景（新增）**
    - `Assets/Scenes/Prototype/ChickenStockTraining_OpenTopPrototype.unity`（约 +42223 行）
    - `Assets/Scenes/Prototype/KitchenEnvironment_BlockoutPrototype.unity`（约 +24265 行）
  - **脚本（新增，ChickenStock OpenTop）**
    - `ChickenStockControlPanelInteractableOpenTop.cs`
    - `ChickenStockFlowAutoTestOpenTop.cs`
    - `ChickenStockOpenTopBootstrap.cs`
    - `ChickenStockPreparationControllerOpenTop.cs`
  - **材质 / 截图**：`Assets/Art/Materials/Kitchen/Blockout/*`、`Assets/Art/_Captures/KitchenEnv_*` 等
  - **字体资产再次修改**：`TMP_MSYH_Dynamic.asset`、`LiberationSans SDF - Fallback.asset`

相对 `origin/master` 的合计：`50 files changed, 73050 insertions(+), 2438 deletions(-)`。

---

## 3. 工作区差异：`git diff --stat` 与重要摘要

### 3.1 已跟踪文件工作区 diff

```
 Assets/Fonts/TMP_MSYH_Dynamic.asset                | 7753 +++++++++++++-------
 .../LiberationSans SDF - Fallback.asset            |   72 +-
 2 files changed, 4964 insertions(+), 2861 deletions(-)
```

`git diff --numstat`：

| 文件 | + | − |
|------|---|---|
| `Assets/Fonts/TMP_MSYH_Dynamic.asset` | 4955 | 2798 |
| `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` | 9 | 63 |

说明：工作区还有 **未提交的字体/Fallback 再改动**（相对当前 `master` HEAD）。Git 提示下次触碰时会做 LF→CRLF 规范化。

### 3.2 脚本 / 场景 / Prefab 工作区差异

- **已跟踪的 `.cs` / `.unity` / `.prefab`：工作区无已修改 diff**（`git diff` 未列出此类路径）。
- **脚本 / 场景 / Prefab 变更主要体现在**：
  1. **未推送提交 `3af645c`** 内的 ChickenStock / 厨房灰盒场景与脚本（见 §2.2）。
  2. **未跟踪（untracked）** 的 BrothPreparation 场景、脚本、Prefab、模型（见 §4）——这些尚不在任何提交中。

---

## 4. 全部未跟踪文件（80）与验收判断

`git ls-files --others --exclude-standard` 完整列表：

### 4.1 材质（BrothPrep）

- `Assets/Art/Materials/Kitchen/BrothPrep.meta`
- `Assets/Art/Materials/Kitchen/BrothPrep/M_BrothPot_Stainless.mat` (+.meta)
- `Assets/Art/Materials/Kitchen/BrothPrep/M_BrothPrep_Ladle.mat` (+.meta)
- `Assets/Art/Materials/Kitchen/BrothPrep/M_BrothPrep_Liquid.mat` (+.meta)
- `Assets/Art/Materials/Kitchen/BrothPrep/M_Meat_Beef.mat` / `M_Meat_Chicken.mat` / `M_Meat_Pork.mat` (+.meta)
- `Assets/Art/Materials/Kitchen/BrothPrep/M_Seasoning_Original.mat` / `M_Seasoning_Spicy.mat` / `M_Seasoning_Tomato.mat` (+.meta)
- `Assets/Art/Materials/Kitchen/BrothPrep/M_Topping_Greens.mat` / `M_Topping_QuailEgg.mat` / `M_Topping_Tomato.mat` / `M_Topping_WoodEar.mat` (+.meta)

### 4.2 模型 / Prefab

- `Assets/Art/Models/Kitchen/BrothPot.meta`
- `Assets/Art/Models/Kitchen/BrothPot/BrothPot.fbx` (+.meta) — **约 172892 bytes**
- `Assets/Art/Models/Kitchen/BrothPrep.meta`
- `Assets/Art/Models/Kitchen/BrothPrep/BrothPot_Station.prefab` (+.meta) — **约 267136 bytes**

### 4.3 截图

- `Assets/Art/_Captures/BrothPrep_Audit_FPS.png` (+.meta)
- `Assets/Art/_Captures/BrothPrep_V1_FPS.png` (+.meta)
- `Assets/Art/_Captures/BrothPrep_V1_Overview.png` (+.meta)

### 4.4 场景（未验收嫌疑高）

- `Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity` (+.meta) — **约 1005315 bytes**

### 4.5 ScriptableObjects

- `Assets/ScriptableObjects.meta`
- `Assets/ScriptableObjects/BrothPreparation.meta`
- `Assets/ScriptableObjects/BrothPreparation/BrothOrder_OriginalBeef.asset` (+.meta)
- `Assets/ScriptableObjects/BrothPreparation/BrothOrder_SpicyChicken.asset` (+.meta)
- `Assets/ScriptableObjects/BrothPreparation/BrothOrder_TomatoPork.asset` (+.meta)

### 4.6 脚本（BrothPreparation，共 14 个 `.cs`）

- `Assets/Scripts/Training/BrothPreparation.meta`
- `BrothFlowAutoTest.cs`
- `BrothInductionInteractable.cs`
- `BrothLadleController.cs`
- `BrothMeatChoiceInteractable.cs`
- `BrothOrderDefinition.cs`
- `BrothOrderPanelUI.cs`
- `BrothPotPourInteractable.cs`
- `BrothPotVisualController.cs`
- `BrothPreparationController.cs`
- `BrothPreparationScore.cs`
- `BrothPreparationState.cs`
- `BrothSeasoningPackInteractable.cs`
- `BrothSharedToppingsInteractable.cs`
- `BrothStepHintAdapter.cs`
- `BrothStockScoopInteractable.cs`
- （以上均含对应 `.meta`）

### 4.7 判断：是否含未验收场景 / 脚本 / Prefab / 模型

| 类别 | 是否存在于未跟踪 | 路径要点 |
|------|------------------|----------|
| 场景 | **是** | `BrothPreparation_TrainingPrototype.unity` |
| 脚本 | **是** | `Assets/Scripts/Training/BrothPreparation/*.cs`（14） |
| Prefab | **是** | `BrothPot_Station.prefab` |
| 模型 | **是** | `BrothPot.fbx` |
| SO / 材质 / 截图 | **是** | BrothPrep 订单资产、材质包、V1/Audit 截图 |

**结论**：工作区含一整套 **BrothPreparation 原型** 未跟踪资产，从命名与规模看属 **尚未纳入 Git、需用户验收后再决定是否入库** 的内容。审计方 **未擅自 add/删除**。

另：未推送提交中还有已提交但未推送的 ChickenStock / 厨房灰盒场景与脚本，是否视为「已验收」亦需用户确认。

---

## 5. Unity 工程目录 vs Art 目录是否同一 Git 仓库

| 路径 | `git rev-parse` 结果 |
|------|----------------------|
| `G:\unity_project\RestaurantVirtualTraining` | 仓库根：`G:/unity_project/RestaurantVirtualTraining` |
| `G:\RestaurantVirtualTraining_Art` | 目录存在；**不是 Git 仓库**（`fatal: not a git repository`）；无 `.git` |

Art 侧可见顶层目录示例：`Analysis`、`Blender_Project`、`Export_FBX`、`Textures_Source`。

**结论**：**不是同一 Git 仓库**。Unity 工程仓与 `G:\RestaurantVirtualTraining_Art` 相互独立；Art 目录当前无 Git 版本控制。

---

## 6. Remote 与认证状态（只读）

### 6.1 `git remote -v`

```
origin  https://github.com/yesitong111/RestaurantVirtualTraining.git (fetch)
origin  https://github.com/yesitong111/RestaurantVirtualTraining.git (push)
```

### 6.2 认证

- PATH 中无 `gh`，但本机存在：`C:\Users\10406\AppData\Local\gh-cli\bin\gh.exe`
- `gh auth status`（完整路径调用）：
  - 已登录 **github.com / yesitong111**（keyring）
  - 协议：https
  - Token scopes：`gist`, `read:org`, `repo`
- `credential.helper`：`manager`；GitHub 凭证挂钩上述 `gh.exe auth git-credential`
- `git ls-remote --heads origin master` **成功**（可读远程 `master` tip：`c94d6239...`）

**结论**：远程可读、GitHub 认证可用；本次审计 **未推送**。

---

## 7. 当前分支与 ahead/behind

| 项 | 值 |
|----|----|
| 当前分支 | `master` |
| 相对 `origin/master` | **ahead 2**，**behind 0** |
| 未推送提交 | `9025331`、`3af645c` |
| 工作区已修改（已跟踪） | 2 个字体相关 asset |
| 未跟踪文件 | 80 |

---

## 8. 无法擅自处理的既有修改（请人工确认）

| 路径 | 状态 | 差异摘要 |
|------|------|----------|
| `Assets/Fonts/TMP_MSYH_Dynamic.asset` | 已修改（M） | 工作区相对 HEAD 约 +4955/−2798；且在领先提交中已多次变更 |
| `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` | 已修改（M） | 工作区相对 HEAD 约 +9/−63；领先提交中亦有修改 |
| `Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity` 及全部 BrothPrep 未跟踪树 | 未跟踪（??） | 场景≈1.0MB + 14 脚本 + Prefab + FBX + SO + 材质 + 截图；**未验收入库** |
| `3af645c` / `9025331` | 本地领先、未推送 | 厨房灰盒 + OpenTop 场景/脚本 + 字体更新；是否推送 / 是否保留在 `master` 需确认 |

---

## 9. 是否可以安全建功能分支

**可以安全创建功能分支**，前提是：

1. 使用 **不丢弃工作区** 的方式（例如 `git switch -c cursor/<name>-94ad` 或 `git checkout -b ...`），**不要** `reset --hard` / `clean` / 强制覆盖。
2. 新建分支会带上当前的：**2 个领先提交 + 工作区字体修改 + 全部未跟踪 BrothPrep 文件**（未跟踪文件会随工作树一起出现在新分支检出上，但仍是 untracked）。
3. **推送、强推、把未验收 BrothPrep 直接打进 master、清理未跟踪文件** —— 均需用户明确授权后另开步骤执行。

---

## 10. 需要用户一次性确认的清单

1. **未推送的 2 个提交**（`9025331` 字体更新、`3af645c` 厨房灰盒/OpenTop）是否保留在后续开发基线？是否允许稍后推送到 `origin`？是否应留在 `master` 还是迁到功能分支？
2. **工作区字体两文件**（`TMP_MSYH_Dynamic.asset`、`LiberationSans SDF - Fallback.asset`）是保留 / 提交 / 丢弃？审计无法判断是否为 Unity 自动再导入产物。
3. **整包未跟踪 BrothPreparation**（场景、14 脚本、Prefab、FBX、SO、材质、截图）是否视为「未验收、暂不入库」？后续功能分支是否允许继续在其上开发？
4. **Art 目录** `G:\RestaurantVirtualTraining_Art` 是否刻意保持非 Git？是否需要单独建仓（本次不做）？

---

## 11. 禁止事项复述（本阶段与后续安全约定）

本阶段及未经用户明确授权时，**禁止**：

- `git reset --hard`
- `git clean`（含 `-fd` / `-fdx`）
- 强制切换/覆盖分支导致丢失未提交改动
- 覆盖或删除未跟踪文件
- `git add .`（无明确文件清单的批量暂存）
- `git push` / `--force` / `--force-with-lease` 强推
- 擅自修改工程文件内容以“收拾工作区”

---

## 12. 审计执行声明

- 仅创建了报告所需目录：`ProjectManagement\Reports`（及 Agent Store `docs` 副本目录）。
- **未**修改仓库内其他工程文件，**未**暂存、**未**提交、**未**推送。
