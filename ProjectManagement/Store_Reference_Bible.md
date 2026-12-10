# 门店视觉参考圣经（Store Reference Bible）

- **任务**：STORE-001 分析（2026-12-10）；**STORE-002 布局深化已完成**
- **品牌门店**：蒙自源（门头可见）
- **原片根目录（只读）**：`D:\ZHUOMIANdesktop\米线店`
- **衍生物根目录（仓外 Art）**：`G:\RestaurantVirtualTraining_Art\StoreReference\`
- **索引**：`StoreReference/Index/Reference_Index.json`、`Image_Index.csv`、`Video_Index.csv`
- **原则**：美术与布局决策必须以 Reference ID 为准，禁止用泛厨房素材包「猜」成这家店。

---

## 1. 资料边界

| 项 | 约定 |
|----|------|
| 原片 | **禁止**删除/改名/修改/上传第三方/提交 GitHub/整包复制进 Unity `Assets` |
| 可入库 Git 内容 | 仅本仓 `ProjectManagement/` 文档与报告中的**路径引用与文字分析**；不含原片二进制 |
| 衍生物 | 缩略图、联系表、视频关键帧、分析稿仅在 Art `StoreReference/` |
| 扫描范围 | 仅上述米线店目录；禁止全盘扫描 |

---

## 2. 盘点摘要

| 类型 | 数量 | 格式 | 可读 | 备注 |
|------|------|------|------|------|
| 图片 | 52 | JPG | 52/52 | 多为微信导出；EXIF 拍摄时间多为空 |
| 视频 | 1 | MP4 (H.265/HEVC) | 是 | 约 15.2 s，1280×720，≈29.95 fps |
| 疑似精确重复 | 0 | — | — | MD5/ahash≤8 未命中 |
| 同场景近帧 | 1 组 | — | — | STORE-IMG-051≈052 门面不同角度 |

分辨率：竖图 3024×4032 ×32；横图 4032×3024 ×20。清晰度（边缘方差）约 1060–3954，整体可用。

分类（A–N，联系表目视后）：A2 / B9 / C4 / D5 / E2 / F0 / G8 / H1 / I16 / J0 / K0 / L1 / M3 / N1。  
**F（汤底/吊汤专位）为 0**：当前资料无法确认独立吊汤设备工位。

---

## 3. 视觉气质（必须对齐）

1. **客区**：浅木桌凳 + 深棕木饰面卡座/墙裙；浅灰大方砖；暖白筒灯/灯带；食物摄影海报。
2. **服务台**：白台面 + 深木柜身；上方四联背光菜单灯箱；米黄布幔标语「现熬鸡汤是米线的灵魂」。
3. **后厨**：白方砖（深缝）+ 不锈钢台面/货架/烟罩；深灰防滑地砖与地沟；红/蓝塑料周转筐。
4. **品牌色**：门头绿圆标 + 深灰灯箱白字「蒙自源」；邻店 Luckin 仅作环境上下文，不必建模。

---

## 4. Reference ID 用法

- 图片：`STORE-IMG-001` … `STORE-IMG-052`
- 视频：`STORE-VID-001`；帧：`STORE-VID-001-F001` …
- 联系表：`StoreReference/ContactSheets/ContactSheet_Images_p01.jpg` … `p04.jpg`；视频 `ContactSheet_STORE-VID-001_p01.jpg`
- 详细外形/材质/尺寸估算：见 `G:\RestaurantVirtualTraining_Art\StoreReference\Analysis\Visual_Reference_Table.md`
- 布局：`ProjectManagement/Store_Layout_Analysis.md`（含区码 Z-*、S1–S4、不确定 U1–U7）
- 布局草图：`G:\RestaurantVirtualTraining_Art\StoreReference\Analysis\Layouts\`（FOH / BOH / FPS）
- 布局报告：`ProjectManagement/Reports/Store_Layout_Plan_Report.md`
- 资产匹配：`ProjectManagement/Store_Asset_Matching.md`
- 流程：`ProjectManagement/Workflow_Analysis.md`

---

## 5. 与培训系统的对齐提示（非强制改场景）

| 培训模块 | 门店可见线索 | 不确定项 |
|----------|--------------|----------|
| 鸡汤/Stock | 多处「现熬鸡汤」文案；台面汤锅槽 | **未见**可确认的独立鸡汤机整机特写 |
| 煮面 | 服务台嵌入方槽+长柄勺（IMG-031） | 是否多眼煮面炉/筛篮架：**无法确认** |
| 汤底调配/配菜 | 电磁炉+GN 酱料架+红筐青菜（IMG-025/016） | 三种口味料包陈列方式未完整记录 |
| 切配番茄等 | 砧板切辣椒/备料（IMG-048/041） | 番茄切配专台：**无法确认** |

STORE-002 布局草图已出；**仍不改整合场景**。下一 STORE-003 桌椅卡座匹配；与视觉 PR 错开场景写权限后再接线。

---

## 6. 衍生目录结构

```
G:\RestaurantVirtualTraining_Art\StoreReference\
  Index\          Image_Index.csv / Video_Index.csv / Reference_Index.json / Duplicate_Report.md
  Thumbnails\     STORE-IMG-###.jpg , STORE-VID-###-F###.jpg
  ContactSheets\  联系表 JPG
  VideoFrames\STORE-VID-001\  F001.jpg …
  Analysis\       Visual_Reference_Table.md 等
  Reports\        Inventory_Summary.json
```
