# 资产登记表（ASSET_REGISTRY）

> 凡入库或拟入库的外部/自制 3D、贴图、音频、字体等，须先完成本表。  
> **许可证不清 → 不入库、不推送。**  
> 状态建议：`草案` / `待验收` / `已验收` / `暂不入库` / `废弃`。

## Art 仓外库与备份边界（用户确认 2026-12-09）

| 项 | 约定 |
|----|------|
| **Art 工作目录** | `G:\RestaurantVirtualTraining_Art` |
| **与 Unity 仓关系** | **刻意保持仓外**；不纳入本仓库 Git；**不另建第二 Git 仓**（本阶段） |
| **`.blend` 备份** | **Unity 工程的 Git 推送不备份 `.blend`**；源文件留在 Art 目录侧管理 |
| **LFS** | 暂不实施 |
| **入库原则** | 仅将导出的 FBX/贴图/Prefab 等按验收状态写入 Unity 仓；许可证不清不推送 |

## 表头字段说明

| 字段 | 含义 |
|------|------|
| 名称 | 资产显示名 |
| 作者 | 制作人或工作室 |
| 来源 | 自制 / 商店 / 开源站 / AI 生成等 |
| 日期 | 取得或导入日期 |
| 格式 | FBX / Prefab / PNG / WAV / … |
| 许可证 | 许可证名称或「待确认」 |
| 商用 | 是 / 否 / 不明 |
| 修改 | 是否允许修改 |
| 再分发 | 是否允许再分发 |
| 署名 | 是否需要署名及方式 |
| 路径 | 工程内或 Art 目录完整路径 |
| Prefab | 对应 Prefab 路径（无则 —） |
| Hash | 内容哈希或版本标签（可选） |
| 状态 | 见上 |

## 登记表

| 名称 | 作者 | 来源 | 日期 | 格式 | 许可证 | 商用 | 修改 | 再分发 | 署名 | 路径 | Prefab | Hash | 状态 |
|------|------|------|------|------|--------|------|------|--------|------|------|--------|------|------|
| BrothPot | 待填 | 项目自制/待核 | 2026-12 | FBX | 待确认 | 不明 | 是 | 不明 | 待定 | `Assets/Art/Models/Kitchen/BrothPot/BrothPot.fbx` | `Assets/Art/Models/Kitchen/BrothPrep/BrothPot_Station.prefab` | — | 待验收（功能分支入库中；源 `.blend` 仓外） |
| BrothPreparation 原型场景 | 项目 | 自制 | 2026-12 | unity | 项目自有 | 是 | 是 | 否（私有仓） | 否 | `Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity` | — | — | 待验收（自动测试后人工验收） |
| BrothPrep 材质包 | 项目 | 自制 | 2026-12 | mat | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Materials/Kitchen/BrothPrep/` | — | — | 待验收 |
| BrothOrder SO×3 | 项目 | 自制 | 2026-12 | asset | 项目自有 | 是 | 是 | 否 | 否 | `Assets/ScriptableObjects/BrothPreparation/` | — | — | 待验收 |
| NoodleBoiler（轴校正测试） | 项目 | 自制+Blender | 待核 | Prefab/FBX | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Kitchen/NoodleBoiler/` | `NoodleBoiler_AxisCorrected_TEST.prefab` | — | 草案 |
| NoodleBasket（轴校正测试） | 项目 | 自制+Blender | 待核 | Prefab/FBX | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Kitchen/NoodleBasket/` | `NoodleBasket_AxisCorrected_TEST.prefab` | — | 草案 |
| ChickenBrothMachine | 项目 | 自制+Blender | 待核 | Prefab | 项目自有 | 是 | 是 | 否 | 否 | `Assets/Art/Models/Kitchen/ChickenBrothMachine/` | `ChickenBrothMachine.prefab` | — | 草案 |
| TMP 微软雅黑动态字体 | 待核 | 系统/字体源待核 | 待核 | TMP asset | **待确认** | 不明 | 不明 | 不明 | 待定 | `Assets/Fonts/TMP_MSYH_Dynamic.asset` | — | — | 待确认（工作区有未提交改动） |

> 新资产追加行；验收通过后将「状态」改为「已验收」并补全许可证列。  
> 第三方许可证全文归档至 `ThirdPartyNotices/`。
