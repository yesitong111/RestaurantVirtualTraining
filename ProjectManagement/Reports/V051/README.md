# V0.5.1 后厨联训核验

场景为 `Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`。在 Unity 进入运行模式，选择「开始培训」→「全流程联训」。WASD 移动，鼠标瞄准，E 操作。

1. 对准鸡汤机水龙头加水。整鸡放在有盖备料盒中，注水后打开盒盖，再按 E 投鸡。打开香料盒，分别装入姜、蒜、大葱，合盖后浸入。面板开机，选择小火，启动熬制。完成后揭锅盖。
2. 扫桌码或从朝向顾客的收银屏点单。收银屏可点击订单菜单下方切换桌号或打包。试取后厨联，核对两联的订单号和餐别，挂在电磁炉上方的票夹。
3. 从托盘取勺，舀一勺现熬鸡汤，倒入电磁炉汤锅。对准中层对应料格按 E，观察撕包、倾倒。番茄放砧板切两片，放入配菜盘，再加公共配菜、指定肉类并加热。
4. 煮面机补水，装米线，降篮煮熟后升起，装碗。回前台核对小票，确认出餐。重开检查备料盒、勺子、出票与装碗状态。

| 菜品 | 料包 | 肉类 |
|---|---|---|
| 土鸡汤米线 | 土鸡汤 | 土鸡块 |
| 番茄肥牛米线 | 番茄 | 一份肥牛卷 |
| 麻辣火锅米线 | 麻辣火锅 | 午餐肉两片 |

## 测试范围

- [回归记录](Regression.txt) 由 Unity 运行模式中 `Tools/Store050/Check050.cs` 的 `Check050.PlayTests` 生成。四组测试包括三款汤底及错误顺序、错误配料等分支。
- [联训回放](walk051.txt) 由 `Tools/Kitchen051/Walk.cs` 的 `Walk.Run` 生成。脚本使用按钮回调、固定站位射线和控制器方法，三倍时间运行。第一单实际走备汤、桌码、出餐流程。第二单用调试接口置鸡汤就绪，单独核验收银屏打包出票。截图使用临时检查相机。
- [开局](start051.jpg) · [备料盒](prep051.jpg) · [取鸡](open051.jpg) · [舀汤](scoop051.jpg) · [倒汤](pour051.jpg) · [顾客屏](cashier051.jpg) · [后厨联](thermal051.jpg)
- 单次实训一单一碗。桌码、小票、送桌与打包确认均为本地模拟。切片由预制网格和动作表现。回放不覆盖自由移动时所有摄像机角度及碰撞情况。
- 静态扫描报告旧版 DefaultVolumeProfile 中四个未解析引用，涉及 OutlineVolumeComponent、TestAnimationCurveVolumeComponent、OasisFogVolumeComponent、TestVolume。此次保留原配置。
- 在 GitHub Desktop 的 History 中选择分支 `codex/v051-kitchen-interactions`，可查看各次中文提交说明及文件差异。
