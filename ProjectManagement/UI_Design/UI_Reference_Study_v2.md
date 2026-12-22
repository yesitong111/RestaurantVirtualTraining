# UI 参考研究 v2

日期：2026-12-22  
项目：米线大王餐饮岗位虚拟仿真培训系统  
范围：只研究布局、信息层级和交互状态。不把图库截图或第三方游戏画面拷进产品。

本轮实际调用了 PlayCraft Gallery：

- `get_taxonomy`：目录 4481 屏、695 款游戏。用到的类型包括 `main-menu`、`faction-select`、`hud-gameplay`、`settings-system`、`victory-end`。
- `search_screens`：模拟经营主菜单、驾驶学院课程卡、第一人称目标追踪、第一人称交互提示、居中暂停、模拟经营结算、任务进度条。
- `get_screen`：下列页面的完整研究记录。

图库画面只用于设计学习。署名保留在各条记录中。产品界面使用本项目三维门店、原创碗形标志和程序生成图标。

## 1. Main Menu

**Grounded — Main menu: GROUNDED title, menu list and update news card**  
https://playcraft.space/gallery/grounded/main-menu-grounded-title/  
© Obsidian Entertainment / Xbox Game Studios, Grounded screenshot: GROUNDED Make It and Break It Game Update 1.3 video (Steam), shown for design study and commentary. PlayCraft is an unofficial fan project, not affiliated with or endorsed by Xbox Game Studios.

可借鉴：

- 主菜单不离开游戏世界。后院本身就是海报，菜单是左侧短列表。
- 标题、短菜单、版本戳分层。菜单首先展示幻想，其次才是入口。
- 次要信息（无障碍、登出、版本）贴边，不和主按钮抢层级。

对本项目：主菜单背景必须是当前三维门店，由专用菜单摄像机取景。禁止把带旧 HUD 的截图或倾斜实拍图拉成全屏背景。

## 2. Mode Selection

**Rise of Industry — New game menu: mode cards over a blurred diorama**  
https://playcraft.space/gallery/rise-of-industry/new-game-menu-mode/  
© Dapper Penguin Studios / Kasedo Games, Rise of Industry screenshot: 1.2 Dev Update (Steam), shown for design study and commentary. PlayCraft is an unofficial fan project, not affiliated with or endorsed by Kasedo Games.

**Iron Harvest — Main menu: four illustrated mode cards and profile**  
https://playcraft.space/gallery/iron-harvest/main-menu-four-illustrated/  
© KING Art / Prime Matter / Deep Silver, Iron Harvest screenshot: Beginner guide ESRB video (Steam, app 826630), shown for design study and commentary. PlayCraft is an unofficial fan project, not affiliated with or endorsed by Prime Matter / Deep Silver.

**American Truck Simulator — Driving Academy: course menu**  
https://playcraft.space/gallery/american-truck-simulator/driving-academy-course-menu/  
© SCS Software, American Truck Simulator screenshot: American Truck Simulator - 2025 Video Trailer and American Truck Simulator - 1.53 Update (Steam), shown for design study and commentary. PlayCraft is an unofficial fan project, not affiliated with or endorsed by SCS Software.

可借鉴：

- 模式用卡片卖，不用三块换色矩形。每张卡有图、短承诺、一致的表面和强调色。
- 进度徽章只在真有进度时出现。锁定态和“即将开放”不能伪装成已完成。
- 世界留在卡片后面，但被压暗或虚化，避免和卡片争抢。

对本项目：

- 主菜单三张产品卡：食材设备认知、米线制作实训、岗位考核。
- 「开始培训」仍进入现有工位选择页。工位卡同样要有场景图、标题、一句说明和进入按钮。
- 系统没有模块完成存档，卡片不编造完成百分比。

## 3. Training HUD

**Deep Rock Galactic — Mission HUD: objective tracker and sentry deployable panels**  
https://playcraft.space/gallery/deep-rock-galactic/mission-hud-objective-tracker/  
© Ghost Ship Games / Coffee Stain Publishing, Deep Rock Galactic screenshot: Launch Day Narrated Gameplay Trailer (Steam), shown for design study and commentary. PlayCraft is an unofficial fan project, not affiliated with or endorsed by Coffee Stain Publishing.

可借鉴：

- 目标追踪贴左上，罗盘和资源贴边。画面中心留给操作。
- 状态用短词和进度，不把整段说明书铺在屏幕中央。

对本项目：顶栏只放模块、订单、时间、错误和暂停。任务与步骤收进左侧目标卡。中心操作区保持开阔。

## 4. Task Progress

**The Long Dark — Harvesting salt: toast, progress bar, and prompt**  
https://playcraft.space/gallery/the-long-dark/harvesting-salt-toast-progress/  
© Hinterland Studio Inc., The Long Dark screenshot: TALES FROM THE FAR TERRITORY -- Parts One to Six Recap video (Steam) — Hinterland Studio Inc., shown for design study and commentary. PlayCraft is an unofficial fan project, not affiliated with or endorsed by Hinterland Studio Inc..

可借鉴：

- 进行中的动作只用一条细进度和一句短标签。
- 完成反馈以短暂提示出现，不新开一整页。

对本项目：鸡汤/汤底工位保留步骤点和百分比。同一条“当前步骤”只显示一次。检索 `House Flipper` 任务链时本目录没有返回记录，因此任务进度以第一人称的边缘进度为准。

## 5. Interaction Prompt

**Firewatch — Hands full: radio, trowel, and the TOILET PAPER prompt**  
https://playcraft.space/gallery/firewatch/hands-full-radio-trowel/  
© Campo Santo / Panic, Firewatch screenshot: Steam trailers, shown for design study and commentary. PlayCraft is an unofficial fan project, not affiliated with or endorsed by Panic.

可借鉴：

- 看向物体时只出现名称和动词。
- 提示安静、字少、只用一种强调色。
- 不打开额外面板，也不挡住正在看的物件。

对本项目：沿用现有 `InteractionPrompt` 的目标名和动作文案，只改它的底板、字号和位置，让提示靠近准星下方，不盖住设备主体。

## 6. Pause Menu

**Company of Heroes 3 — Pause menu: Resume, Surrender vote and Quit over the battle**  
https://playcraft.space/gallery/company-of-heroes-3/pause-menu-resume-surrender/  
© Relic Entertainment, Company of Heroes 3 screenshot: Sizzle 1.6 update Unrated trailer (Steam), shown for design study and commentary. PlayCraft is an unofficial fan project, not affiliated with or endorsed by Relic Entertainment.

可借鉴：

- 暂停是压在现场上的居中模态。现场仍在，但被压暗。
- Resume 是主按钮。退出类操作和继续操作分开。
- 暂停页独占决策，训练 HUD 可以留在后面作上下文，但不能继续操作。

对本项目：保留现有继续、重新开始、返回主界面。主按钮是继续培训。

## 7. Assessment Result

**Planet Coaster — Scenario complete: Pirate Battle results**  
https://playcraft.space/gallery/planet-coaster/scenario-complete-pirate-battle/  
© Frontier Developments, Planet Coaster screenshot: Planet coaster GamePlay Trailer 2 and Planet Coaster Launch Trailer videos (Steam), shown for design study and commentary. PlayCraft is an unofficial fan project, not affiliated with or endorsed by Frontier Developments.

**Dungeon Inn — Monthly Settlements: S rank, +2860 revenue, goals 12/12 and 4/4**  
https://playcraft.space/gallery/dungeon-inn/monthly-settlements-rank-2860/  
© Cat Society / Spiral Up Games, Dungeon Inn screenshot: DI_1.0Release_ENGLISH and TGS trailers (Steam), shown for design study and commentary. PlayCraft is an unofficial fan project, not affiliated with or endorsed by Spiral Up Games.

可借鉴：

- 成绩页是一张报告，不是一个孤立大数字。
- 等级或通过状态在前，证据（完成项、用时、错误）在后。
- 背景仍是刚才工作的场所，报告卡压在上面。

对本项目：报告读取现有 `LastResultSummary`。有“总分”时显示考核总分；培训结算没有总分时显示完成度和通过结果，不另算一套分数。提供重新训练和返回模块选择。

## 不采用的做法

- 不复制上述游戏的图标、字体、截图或版式像素。
- 不用真实门店招牌或真实品牌 Logo。
- 不把图库图片放进 `Assets/`。
