# P1 可读性报告

| 字段 | 值 |
|------|-----|
| 日期 | 2026-12-14 |
| 分支 | `cursor/store-p0-shell-remaster-f844`（续推 PR #16） |
| 场景 | `KitchenFullWorkflow_IntegrationPrototype` |
| 工具 | `Assets/Editor/StoreP1ReadabilityApplier.cs` |
| 测试等级 | **B**（Game View 截图） |
| **产品视觉总判** | **FAIL / 未 PASS**（诚实） |
| P1 可读性分项 | 见下表（改善 ≠ 产品过门） |

## 分项

| 项 | 动作 | Game View 判定 |
|----|------|----------------|
| 玻璃柜台 | 沿用 P0 上玻下柜；加 `StoreServiceCounter` 可视并抬到地面 | **改善 PASS**（结构可读） |
| 天花灯具 | `CeilingLamps_V02` 贴顶 y=2.98；暖光带降强 | **部分**（贴顶改善；Bloom/波纹天花仍抢戏） |
| 门口外景 | `ArcadeGeometry_P1` 柱+雨棚+门斗；Backdrop 后推 | **部分**（有几何；侧/背仍偏照片广告牌） |
| 灯箱/TMP | 标题字号/Scale 复位；PanelLight 降强；口号去 Emission 拖影 | **部分**（标题可读；菜品仍为裁切衍生物） |
| 烟罩层架 | Hood/WallShelf 重定位 | **部分**（落位有；机位上仍易被白柜挡住） |
| 桌椅 | 沿用 P0 右墙卡座+桌凳 | **改善 PASS**（一线可见） |

## 截图

`ProjectManagement/Reports/P1_Readability_20261214/Screenshots/`

| 文件 | 用途 |
|------|------|
| `01_entrance_aisle.png` | 进门过道总览 |
| `03_outdoor_arcade_geometry.png` | 门斗外看入 |
| `04_arcade_columns.png` | 外廊柱几何 |
| `05_glass_counter_lightbox.png` | 玻璃柜台+灯箱标题 |
| `06_foh_tables.png` | 前厅桌椅 |
| `07_hood_shelf.png` | 后厨烟罩侧 |

媒体库：`…/media/p1-readability/`

## 未关闭（移交 P2/P3）

- 灯箱精修产品摄影（VD-06）
- 室外几何骑楼代替照片墙（VD-05）
- 天花材质/Bloom（VD-10/材质）
- 不锈钢 BaseMap（VD-11）/ FX NULL（VD-12）
- UI 产品态（VD-04，需 PlayCraft 重载）

## 保护

未改汤底/煮面/鸡汤/订单状态机；未提交字体/STORE008/skills/mcp。
