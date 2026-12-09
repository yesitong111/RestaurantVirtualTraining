# VISUAL-002 真实食材替换报告（T-25）

- **时间**：2026-12-09
- **Worker**：yesitong Windows
- **分支**：`feature/full-workflow-development`
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **Blender**：`G:\Blender\blender5.2\blender.exe` 5.2.5
- **前置**：VISUAL-001 Done（`68bfe99`）

---

## 1. 结论

已完成 **Grab3D Tomato** 与 **Mint Bok Choy** 的真实下载→许可核验→Blender 处理→Unity Prefab+贴图→整合场景替换→Play Mode 截图。
Poly Haven 不锈钢/地砖/HDRI 已下载并 MD5 核验，**留 Art 仓外**，供 VISUAL-004 使用（本任务未改墙地材质）。

---

## 2. 许可与下载核验

详见 Art：`Source_Downloads/VisualRemaster_2026-12-09/SOURCE_MANIFEST.md`

| 资产 | URL | 许可 | 本地核验 | GitHub 源文件 |
|------|-----|------|----------|---------------|
| Grab3D Tomato | https://grab3d.com/models/food/tomato/ | CC0 | `tomato.glb` 486716 B，magic=glTF | **否**（Art 仓外） |
| Mint Bok Choy | https://mint.gg/free-3d-models/bok-choy | CC0 | `bok-choy.glb` **1257372** B | **否** |
| Poly Haven metal_plate / floor_tiles_06/08 / kiara_interior | polyhaven.com/a/… | CC0 | API MD5 全通过 | **否** |

**跳过**：Asset Store 付费蔬菜包；不明许可 Sketchfab 木耳。

仓内 Notices：`ThirdPartyNotices/Grab3D_Tomato_CC0.txt`、`Mint_BokChoy_CC0.txt`、`PolyHaven_VisualRemaster_CC0.txt`。

---

## 3. 流水线

1. 真实下载至 Art `Source_Downloads/VisualRemaster_2026-12-09/`
2. Blender 5.2.5：GLB→归一化→解包 PNG→FBX
3. Unity：Prefab+Collider；URP Lit 材质
4. 替换 `Visual_TomatoWhole`×1、`Visual_Greens`×2；补偿父节点缩放
5. Play Mode 截图（相对基线 hash 不同）

### Unity 路径

- FBX/Prefab：`Assets/Art/Models/Food/Ingredients/TomatoWhole_Grab3D.*`、`Greens_BokChoy_Mint.*`
- 贴图：`Assets/Art/Textures/Food/Ingredients_Remaster/`
- 材质：`Assets/Art/Materials/Food/Ingredients_Remaster/`

---

## 4. 截图

| 文件 | 说明 |
|------|------|
| `screenshots/visual-baseline/04_ingredients_toppings.png` | 替换前 |
| `screenshots/visual-002/01_ingredients_after_swap.png` | 替换后工位 |
| `screenshots/visual-002/04_tomato_bokchoy_closeup.png` | 番茄锚点特写 |
| `screenshots/visual-002/02_pot_area_after.png` | 锅区 |

Store：`media/visual-002/`

---

## 5. 残留

| 项 | 去向 |
|----|------|
| 切块番茄/木耳/肉片/料包观感 | VISUAL-003 |
| 砧板 Cube、勺液 Sphere | VISUAL-003 |
| 墙地/HDRI（素材已在 Art） | VISUAL-004 |
| 锅把手朝向 | VISUAL-005 |
| 英文 HUD | UI-* |

业务脚本未改。

**T-25 / VISUAL-002：Done（番茄+小白菜闭环）。**
