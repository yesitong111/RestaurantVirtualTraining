# STORE-002 门店布局方案报告

- **日期**：2026-12-10
- **分支**：`feature/full-workflow-development`
- **依赖**：STORE-001（Reference ID / 联系表 / 初版布局文）
- **范围**：前厅·后厨·工位俯视 + 第一人称通行；**未改**整合场景
- **测试等级**：文档/示意草图（非 Play Mode）

## 1. 产出

### Art（仓外）

| 文件 | 说明 |
|------|------|
| `StoreReference/Analysis/Layouts/Layout_FOH_TopDown.png` | 前厅俯视 |
| `StoreReference/Analysis/Layouts/Layout_BOH_Stations_TopDown.png` | 后厨工位俯视 |
| `StoreReference/Analysis/Layouts/Layout_FPS_Circulation.png` | FPS 通行 |
| `StoreReference/Analysis/Layouts/README.md` | 草图说明 |

### 仓内

- 深化 `ProjectManagement/Store_Layout_Analysis.md`
- 本报告；TASK_BOARD：STORE-002 → Done，STORE-003 → Ready
- Store `docs/` 副本同步

## 2. 方案要点

1. **前厅三带**：左柜台 / 中过道(≈1.2–1.5 m) / 右客区卡座+约 5 桌一线。  
2. **员工入口**：绿帘通道（IMG-010）。  
3. **工位**：S1 煮槽出餐、S2 双炉岛、S3 配菜、S4 切配；储存靠后。  
4. **通行**：顾客蓝线走中央轴；员工橙线绿帘→S1→S2→S3→S4。  
5. **不确定**：吊汤机(F)、柜台-后厨衔接、煮槽是否与柜台共线、精确开间与后座桌数。

## 3. 明确未做

- 未 Apply Prefab、未改整合 `.unity`
- 未下载桌椅模型（留给 STORE-003，且布局确认前可不入库场景）

## 4. 下一步 STORE-003

桌椅/卡座（非布艺沙发）模型匹配搜索：CC0 优先；对照 IMG-001–009；**布局确认前可不写场景**。
