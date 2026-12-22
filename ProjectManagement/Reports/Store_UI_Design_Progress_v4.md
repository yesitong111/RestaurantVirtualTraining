# UI 设计进度 v4

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-21 |
| 框架 | 现有 UGUI + TMP |
| 参考 | PlayCraft 只作结构学习，未复制任何游戏截图或 UI 资源 |
| 结论 | 主菜单已有品牌卡片和主次按钮，并接到三维前厅背景。训练 HUD 和暂停页仍未达到成熟餐厅模拟游戏的完整视觉品质 |

## 做了什么

- 主菜单标题改为虚构品牌 **米线大王**，副标题为培训说明。不使用真店 Logo。
- 主菜单改为左侧卡片，后面露出当前整合场景入口视角。
- 主按钮「开始培训」「岗位考核」为暖色，其余为浅色次按钮，并带左侧色条。
- 按钮保留正常、悬停、按下状态，并挂 `UiButtonMotion`。
- 面板挂 `UiPanelFade`。
- 暂停页改为圆角浅色卡片，含继续培训、重新开始、返回主界面。

## Game View

- `ProjectManagement/Reports/Store_Spatial_V4/Screenshots/ui_main_menu_1280.png`
- `ProjectManagement/Reports/Store_Spatial_V4/Screenshots/ui_main_menu_1920.png`
- `ProjectManagement/Reports/Store_Spatial_V4/Screenshots/ui_training_hud_1280.png`
- `ProjectManagement/Reports/Store_Spatial_V4/Screenshots/ui_training_hud_1920.png`
- `ProjectManagement/Reports/Store_Spatial_V4/Screenshots/ui_pause_1280.png`

1280 和 1920 的主菜单卡片都能完整显示。训练 HUD 两张分辨率都能看到任务卡、订单、时间和暂停按钮。

## 仍不合格

- 主菜单说明文字偏挤，按钮没有独立图标体系。
- 训练 HUD 仍是原培训信息条：左上任务卡和底部步骤条同时出现，订单区几乎是空的。
- 暂停页只有 1280 实机图，没有单独补 1920。
- 主菜单背景能看到前厅，但场景本身仍未达到实拍还原，横幅在入口视角是镜像。
- 没有单独的考核结算页改版截图。

UI 有改版，但还不能写成商业游戏品质已经完成。
