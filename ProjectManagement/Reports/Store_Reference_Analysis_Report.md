# STORE-001 门店照片/视频分析报告

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development`
- **测试等级**：文档/索引盘点（A 级资料完备）；未改 Unity 场景；不涉及 Play Mode
- **原片**：`D:\ZHUOMIANdesktop\米线店`（只读，未修改）
- **衍生物**：`G:\RestaurantVirtualTraining_Art\StoreReference\`

## 1. 源目录检查

| 项 | 结果 |
|----|------|
| 存在 | 是 |
| 权限 | Authenticated Users 可修改级 ACL；本任务只读访问成功 |
| 结构 | 单层目录，无子文件夹 |
| 失败项 | 无 |

## 2. 数量统计

| 类型 | 数量 | 格式 |
|------|------|------|
| 图片 | 52 | `.jpg`（全部可读） |
| 视频 | 1 | `.mp4` HEVC，15.21 s，1280×720，≈29.95 fps |
| 其他 | 0 | — |
| 精确重复 | 0 | MD5 / ahash≤8 |
| 近景同门面 | IMG-051 / 052 | 不同角度，非精确重复 |
| 视频关键帧 | 5 | `STORE-VID-001-F001`…`F005` |
| 图片联系表 | 4 页 | 每页最多 16 张 |
| EXIF 时间 | 多数为空 | 微信导出常见剥离 |

分类计数：A2 B9 C4 D5 E2 **F0** G8 H1 I16 L1 M3 N1（F=汤底专位：资料不足）。

## 3. 关键发现

1. 门店品牌为**蒙自源**；客区浅木家具+深木墙裙，服务台白台面深木柜+四联菜单灯箱。
2. 后厨高密度不锈钢与白瓷砖；双头电磁炉+层架酱料是核心烹饪岛。
3. 对客柜台可见**嵌入式汤锅/煮槽**（IMG-031），与培训煮面/舀汤相关。
4. 「现熬鸡汤」文案反复出现，但**独立吊汤设备未能从本批资料确认**。
5. 视频仅为短巡览，**不能支撑完整操作 SOP**。

## 4. 不确定项

- 开间精确尺寸与后厨是否另有库房。
- 鸡汤机/吊汤锅与工程 `ChickenBrothMachine` 是否同构。
- 点单收银完整流程、煮粉标准步骤。
- 菜品灯箱摄影用于游戏内的授权（建议重绘）。

## 5. 产出路径

### Art（仓外）

- `StoreReference/Index/*`
- `StoreReference/Thumbnails/*`
- `StoreReference/ContactSheets/*`
- `StoreReference/VideoFrames/STORE-VID-001/*`
- `StoreReference/Analysis/Visual_Reference_Table.md`
- `StoreReference/Reports/Inventory_Summary.json`

### Unity 仓内文档

- `ProjectManagement/Store_Reference_Bible.md`
- `ProjectManagement/Store_Layout_Analysis.md`
- `ProjectManagement/Store_Asset_Matching.md`
- `ProjectManagement/Workflow_Analysis.md`
- `ProjectManagement/Reports/Store_Reference_Analysis_Report.md`
- 更新 `ASSET_REGISTRY.md`、`TASK_BOARD.md`

### Store 副本

- Agent Store `docs/Store_Reference_*` 等（与上列同步）

## 6. 工具说明

- 图片：Pillow 索引/缩略图/联系表/ahash。
- 视频：`imageio-ffmpeg` 自带 `ffmpeg-win-x86_64-v9.0.2.exe`（系统 PATH 无 ffmpeg）。
- **未**将原片复制进 Unity Assets；**未**上传第三方。

## 7. 下一步 STORE-002

在许可清楚且不与视觉 PR 抢同一整合场景写权限的前提下：

1. 客区+柜台正交布局草图（标注 Reference ID）。
2. 后厨设备岛相对关系草图。
3. 资产缺口下载清单（CC0 优先）——仍可不写场景。

## 8. 验收对照

| 要求 | 状态 |
|------|------|
| 源目录检查 | Done |
| 图片索引+缩略图+联系表 | Done |
| 视频盘点+关键帧+联系表 | Done |
| 目视分类 A–N + 视觉参考表 | Done |
| 长期文档四件套+登记/任务板+报告 | Done |
| 中文 commit（无原片）+ push 功能分支 | 本报告提交时执行 |
