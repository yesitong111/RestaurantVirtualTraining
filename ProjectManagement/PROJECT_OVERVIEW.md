# 项目总览 — 米线餐饮岗位虚拟仿真培训系统

## 毕业设计定位

本项目为本科毕业设计：**《米线餐饮岗位虚拟仿真培训系统》**。  
目标交付：第一人称、半写实厨房、UGUI、完整业务流程 / 培训 / 考核、模型资产，以及可在 Windows 上运行的可执行程序，满足答辩演示与说明需要。

核心原则：

- 岗位培训优先于游戏化；操作稳定、流程可教、可考核。
- 已验收原型场景不得被覆盖充当整合场景；整合使用独立副本。
- 许可证不清的外部模型不入库、不推送。
- 本机 yesitong Worker 执行 Unity / Blender / Git；禁止用 Cloud 模拟本机 G: 盘工作。

## 环境路径

| 用途 | 路径 |
|------|------|
| Unity 工程根 | `G:\unity_project\RestaurantVirtualTraining` |
| 外部美术目录（独立，非本仓 Git） | `G:\RestaurantVirtualTraining_Art` |
| Blender 5.2.5（唯一允许版本） | `G:\Blender\blender5.2\blender.exe` |
| Unity Editor 6000.4.9f1 | `D:\Unity\Unity_gebanbeng\6000.4.9f1\Editor\Unity.exe` |
| Unity CLI | `C:\Users\10406\AppData\Local\Unity\bin\unity.exe` |
| Remote | `https://github.com/yesitong111/RestaurantVirtualTraining.git` |
| 稳定分支名 | `master` |

## 工程模块说明

| 模块 | 说明 | 主要路径 |
|------|------|----------|
| 第一人称与输入 | 行走、视角、Input System | `Assets/Scripts/`（Player / Input） |
| 通用交互 | `IInteractable`、射线交互、提示 UI | `Assets/Scripts/Interaction/` |
| 米线煮制 / 出餐 | 网篮升降、煮制计时、倾倒装碗 | `Assets/Scripts/Training/Noodles/`、相关 Prototype 场景 |
| 鸡汤预制 | 敞口熬煮流程（OpenTop 等） | `Assets/Scripts/Training/ChickenStock/` |
| 汤底制作 | BrothPreparation（含未验收入库资产） | `Assets/Scripts/Training/BrothPreparation/` |
| 美术资产 | FBX / Prefab / 材质 / 截图 | `Assets/Art/` |
| 原型场景 | 独立 Prototype，禁止互相覆盖 | `Assets/Scenes/Prototype/` |
| 项目管理 | 路线图、任务板、资产登记、自动化约定 | `ProjectManagement/` |
| 自动化脚手架 | 脚本、管线、QA、报告落点 | `Automation/` |
| 第三方声明 | 许可证与署名归档 | `ThirdPartyNotices/` |
| 构建产物 | Windows 可执行等（勿提交大包除非约定） | `Builds/` |

## 文档入口

- 路线图：`PROJECT_ROADMAP.md`
- 任务板：`TASK_BOARD.md`
- 资产登记：`ASSET_REGISTRY.md`
- Agent / 自动化规则：`AUTOMATION_RULES.md`
- 测试策略：`TEST_STRATEGY.md`
- 发布记录：`RELEASE_HISTORY.md`
- 阶段报告：`Reports/`
