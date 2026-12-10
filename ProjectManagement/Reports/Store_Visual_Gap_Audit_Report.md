# 门店视觉差距审计报告（T-46 / P0–P1）

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development` @ `a00ee17`（工作区另有字体脏文件未暂存）
- **Unity**：6000.4.9f1；管线 **URP** `Assets/Settings/PC_RPAsset.asset`（不更换）
- **UI 系统**：UGUI + TMP（`com.unity.ugui` 2.0.0）；整合场景内嵌 `TrainingUI_Canvas` / `HUD_Canvas`（不迁 UI Toolkit）
- **Build Settings 唯一启用场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **当前打开场景**：同上（审计时 `isDirty=True`，本阶段未强制 Save）
- **测试等级**：**B**（工程/影像对照 + Play 运行截图；非真人走动 C）
- **视觉 PASS 判定**：**不通过**（未达产品级；见硬标准）

---

## 1. 结论（先看这个）

上一轮 STORE-008/010「语义通过」**不能**当作产品视觉通过。对照真店联系表与 **Play 运行画面**，现状仍是：

1. **空盒子壳**：墙/地/天花仍是 `Cube` 灰盒壳 + 贴图；门洞无门/玻璃，外景为空天空盒。
2. **材质错误金属化**：白砖墙 / 木墙裙 / 天花 `_Metallic=1` 且 `_Smoothness=1`，运行画面呈「油亮塑料/金属砖」。
3. **设备未成店**：有部分 Store Prefab，但与培训功能灰盒/白块并存；比例与工作流密度远低于真店；缺烟罩、灯箱、四门冰柜、绿帘等。
4. **UI 仍是半透明方框栈**：主菜单/模块/订单为居中半透明面板 + 黑底青边按钮；HUD 顶底半透明条；sprite 多为 `null`。
5. **缺人体比例尺**：场景无 `ScaleReference_Human`（目标 ≈1.70 m）。
6. **开间形态不符**：教学矩形盒 ≈7.44×4.84 m，真店为窄长铺（进深>面宽）。

**硬标准对照**：空盒子 → 未过；半透明方框 UI → 未过；未看运行画面不得写视觉 PASS → 本报告基于运行截图写明 **FAIL**。

---

## 2. 工程基线

| 项 | 现状 |
|----|------|
| Git 分支 | `feature/full-workflow-development` 跟踪 origin；未碰 master |
| 脏文件 | 字体 2 个 Modified（**不暂存**）；若干 `Automation/Reports/STORE008_*.txt` 未跟踪 |
| 渲染 | URP Lit；有 `ReflectionProbe_Kitchen` + 多盏天花灯；整体仍偏暗/斑驳 |
| 输入 | 既有 FPS + Input System（本任务不换） |
| 培训逻辑 | `TomatoDicingFlowAutoTest` 等根对象仍在；**禁止破坏汤底/米线状态机** |
| 临时标签 | `_TempStationLabels` **仍激活**（「煮制」「装碗」等大字挡视野） |

---

## 3. 运行基线截图（必须依据）

目录：`ProjectManagement/Reports/T46_Baseline_Screenshots/`  
Store 副本：`…/AgentStores/…/files/media/T46_Baseline/`

| 文件 | 内容 | 差距要点 |
|------|------|----------|
| `01_play_main_menu.png` | 主菜单 | 半透明居中栈；背景灰暗空盒+白块 |
| `02_play_module_select.png` | 模块选择 | 同构半透明 UI；无卡片化 |
| `03_play_spawn.png` | 出生点 FPS | 中央白墙块；大字「米线煮制」；HUD 半透明条 |
| `04/05_play_dining*.png` | 门洞向街 | 无门扇；外景天空盒；木墙过度高光 |
| `06_play_stations.png` | 工位角 | 锅具简陋；白块并置；墙面金属高光 |
| `07_play_boh.png` | 后侧 | 白盒/细架；浮空大字剪影 |
| `08_scene_overview.png` | Scene 俯视 | 孤立矩形空盒漂在灰 void |

对照真店：`G:\RestaurantVirtualTraining_Art\StoreReference\ContactSheets\ContactSheet_Images_p01–p04.jpg`（只读原片根：`D:\ZHUOMIANdesktop\米线店`）。

---

## 4. 现状 vs 真店差距表

| 维度 | 真店（Ref） | 现状 | 差距级 | 置信 |
|------|-------------|------|--------|------|
| 开间形态 | 窄长；入口→过道→左柜右座（VID-F002/F005） | 宽矩形教学盒 | **P0** | 高 |
| 墙体 | 后厨白方砖深缝；客区深木墙裙（IMG/VID） | Cube + 贴图；**Metallic=1** | **P0** | 高 |
| 地面 | 客区浅砖 / 后厨深防滑砖 | 整板灰砖；未分区 | P1 | 高 |
| 天花/灯 | 暖白筒灯+灯带 | 5 块灯具 Cube + 部分筒灯 Prefab；天花 Metallic=1 | P1 | 高 |
| 门面 | 玻璃门「蒙自源」 | 门洞镂空无门 | **P0** | 高 |
| 服务柜台/灯箱 | 白台+深木+四联灯箱（IMG-010） | **缺失** | **P0** | 高 |
| 客区桌椅卡座 | 木桌单柱+软垫凳+木卡座 | Prefab 已入景，但运行中易被暗墙/门洞淹没；尺度待校准 | P1 | 中高 |
| 电磁炉岛/酱料架 | 双头炉+多层架+烟罩（IMG-025/027） | 有柜+双头 hob；**无烟罩/层架密度不足** | P1 | 高 |
| 煮槽 | 嵌入方槽（IMG-031） | 功能锅炉 + 外观 boil vat 双轨；周边仍灰盒 | P1 | 中 |
| 配菜台/红蓝筐 | IMG-016 | Prep+筐已放；周边空旷 | P2 | 中 |
| 水池切配 | IMG-041/048 | 双槽已放 | P2 | 中 |
| 四门冰柜 | IMG-014 | **缺失** | P2 | 高 |
| 排风烟罩 | IMG-027/028 | **缺失** | P1 | 高 |
| 食材 | 青菜/番茄/木耳≠蘑菇等 | 已有去金属化资产；陈列密度不足 | P2 | 中 |
| UI 首页 | 正式产品感 | 半透明面板+黑按钮栈 | **P0** | 高 |
| 模块三卡片 | 清晰模块卡 | 同构按钮列表 | **P0** | 高 |
| 训练 HUD | 不挡操作 | 顶底宽半透明条 + 中心大世界字 | **P0** | 高 |
| 人体比例 | 1.70 m 参照 | **无 ScaleReference_Human** | P1 | 高 |

---

## 5. 材质抽样（脚本实测）

| 对象 | 材质 | Metallic | Smoothness | 判定 |
|------|------|----------|------------|------|
| KitchenFloor | M_Store_Floor_GreyTiles | 0.05 | 0.45 | 可接受起点 |
| KitchenCeiling | M_Store_Ceiling_Interior | **1.0** | **1.0** | **错误（应非金属）** |
| Wall_Back/Left | M_Store_Wall_WhiteTiles | **1.0** | **1.0** | **错误** |
| Wall_Right/Front | M_Store_Wall_WoodPlank | **1.0** | **1.0** | **错误** |
| Splashback_WorkZone | M_Blockout_SplashStainless | 0.72 | 0.62 | 灰盒不锈钢 |
| Store 桌椅等 | 各 Store 材质 | ≈0 | ≈0.5 | 相对正常 |

环境壳仍统计到大量 `mesh=Cube`（墙地天花踢脚灯具）。

---

## 6. UI 抽样

- `Image` 总数 72；半透明（a&lt;0.95）15 个。
- 主菜单/模块/订单/结果/认知/说明面板 a≈0.94，**sprite=null**。
- HUD TopBar a=0.82、BottomBar a=0.85、Pause a=0.72。
- 符合「简陋半透明玻璃堆叠」否定项。

---

## 7. 与 STORE-010 验收的关系

STORE-010 写的是「语义通过 / 不声称 1:1」。用户反馈后本审计**上调否决**：语义落位 ≠ 产品视觉。后续 T-47～T-51 必须以运行画面达标为准；不得仅凭 Prefab 名称勾选 PASS。

---

## 8. 后续阶段入口（本审计输出）

| 阶段 | 任务 | 优先动作 |
|------|------|----------|
| T-47 | 模型筛选 | 烟罩、四门冰柜、菜单灯箱、服务柜台、更高密度不锈钢台架；补材质/HDRI |
| T-48 | 空间比例 | 在**不毁培训接线**前提下加密布局；加入 `ScaleReference_Human`；校准桌椅锅台 |
| T-49 | 材质灯光 | **立即修正**墙/木/天花 Metallic；分区地板；明亮厨房照明 |
| T-50 | 正式 UI | `UI_Design_System.md` + 实装首页/三卡片/HUD/成绩卡 |
| T-51 | 验收 | 前后对比截图 + AutoTest 回归 + `Scene_Visual_Optimization_Report.md` |

不确定项 U1–U7（开间精确尺寸、柜台贯通、吊汤等）仍开放；**无影像依据不加造设备**。

---

## 9. 自检

- [x] 对照联系表与 Bible  
- [x] Build Settings / 管线 / UI 系统确认  
- [x] Play 运行截图（非仅 Scene）  
- [x] 明确视觉 **FAIL**（非 PASS）  
- [ ] 本阶段不改场景写入（审计只读；场景脏状态为既有）
