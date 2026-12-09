# Windows Standalone x86_64 冒烟构建报告（T-19）

- **结果**：**PASS**
- **时间**：2026-12-09（构建完成约 20:02–20:05 CST）
- **Worker**：本机 Worker（`bc-6bf43909-bc4c-5fb0-9018-61f45f963622`）
- **工程**：`G:\unity_project\RestaurantVirtualTraining`
- **检出分支**：`cursor/tomato-dicing-db8b`（优先；已 `fetch` + `pull`，up to date）
- **构建 HEAD**：`48c16af662167377f054f91f6292f17b369f3725`（`48c16af` 文档：回填番茄切配报告的 PR 链接）
- **Unity**：`6000.4.9f1`（`D:\Unity\Unity_gebanbeng\6000.4.9f1\Editor\Unity.exe`，PID 30644 已打开 Editor）

---

## 1. 结论

| 项 | 值 |
|----|-----|
| 判定 | **PASS** |
| 目标 | `StandaloneWindows64`（Windows x86_64） |
| 输出目录 | `Builds/Windows_x86_64_Smoke_20261209/` |
| 可执行文件 | `G:\unity_project\RestaurantVirtualTraining\Builds\Windows_x86_64_Smoke_20261209\RestaurantVirtualTraining.exe` |
| exe 大小 | 667 648 bytes（≈0.64 MB） |
| PE Machine | `0x8664`（AMD64） |
| 产物总大小 | ≈122.63 MB |
| Editor.log | `Build Finished, Result: Success.` / `DisplayProgressNotification: Build Successful` |
| 构建耗时（UTP） | ≈457 107 ms（≈7.6 min；含脚本程序集与后处理） |

---

## 2. 命令与方式

Editor 已打开同一工程时，`unity build` 仅接受 `--target` 与 `-o`（不可带 `--editor-path` / `--log-file`）。

```text
unity build --target StandaloneWindows64 -o "G:\unity_project\RestaurantVirtualTraining\Builds\Windows_x86_64_Smoke_20261209\RestaurantVirtualTraining.exe" --no-banner
```

- CLI：`unity` 1.1.0（`C:\Users\10406\AppData\Local\Unity\bin\unity.exe`）
- 日志：`%LOCALAPPDATA%\Unity\Editor\Editor.log`（打开 Editor 路径下无独立 `--log-file`）

---

## 3. 产物核对

存在且完整：

- `RestaurantVirtualTraining.exe`
- `UnityPlayer.dll`、`UnityCrashHandler64.exe`
- `RestaurantVirtualTraining_Data/`（含 `Managed/`、`level0`、`app.info`）
- `MonoBleedingEdge/`、`D3D12/`

`app.info`：

```text
DefaultCompany
RestaurantVirtualTraining
```

---

## 4. `.gitignore` / 不提交 Builds

| 检查 | 结果 |
|------|------|
| `.gitignore` 规则 | 第 13 行：`/[Bb]uilds/` |
| `git check-ignore -v Builds/` | 命中上述规则 |
| `git check-ignore -v …/RestaurantVirtualTraining.exe` | 命中上述规则 |
| 本次提交 | **未** `git add` Builds；**未**推送产物 |

---

## 5. 日志与控制台（非阻断）

构建成功时 `groundTruth.compilationFailed=false`，当前 `consoleErrors=0`。会话历史中仍有 2 条 **error**（与本次 Player 构建成功无直接冲突，记为背景）：

1. **历史编译**（约 11:30 UTC）：`TrainingHudController.cs(130)` — `OrderStage` 无 `ToChineseFlags`（CS1061）。后续构建已成功，属早期会话残留。
2. **PlayMode/脚本评测**：`OrderCompletionAutoTest FAILED` — `[FAIL] AssetsPresent | session/rules missing`（非 BuildPlayer 失败）。

Editor.log 关键成功标记：

```text
DisplayProgressNotification: Build Successful
Build Finished, Result: Success.
```

---

## 6. 分支与文档落地

| 项 | 值 |
|----|-----|
| 冒烟源分支 | `cursor/tomato-dicing-db8b` |
| 文档分支（仅报告） | `cursor/windows-smoke-build-3622` → `feature/full-workflow-development` |
| PR | https://github.com/yesitong111/RestaurantVirtualTraining/pull/4 |
| 工程报告 | `ProjectManagement/Reports/Windows_Standalone_Smoke_Build_Report.md` |
| Project Store 副本 | `docs/Windows_Standalone_Smoke_Build_Report.md` |

**禁止项遵守**：未推 `master`；未提交 Builds；未使用 `git add .`；未动字体；未 `force`/`reset`/`clean`。
