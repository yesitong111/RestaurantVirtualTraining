# VISUAL-003 厨具与容器替换报告（T-26）

- **时间**：2026-12-10
- **Worker**：yesitong Windows
- **分支**：`feature/full-workflow-development`（自 `09c5e40` 继续）
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **Blender**：5.2.5 `G:\Blender\blender5.2\blender.exe`
- **Art 源**：`G:\RestaurantVirtualTraining_Art\Source_Downloads\VisualRemaster_Props_2026-12-10\`

---

## 1. 结论

已将整合场景中 **Cube 砧板**、**Cylinder 配菜盒**、**自制汤勺 Visual** 替换为真实 CC0 资产（Poly Haven / Grab3D），URP 贴图齐全，Play Mode 截图可见木质砧板。料包仍沿用既有自制袋；勺内液 Sphere 节点保留逻辑但已缩至不可见。

---

## 2. 许可与核验

| 资产 | URL | 许可 | 本地核验 | GitHub 源文件 |
|------|-----|------|----------|---------------|
| Wooden Cutting Board | https://polyhaven.com/a/wooden_cutting_board | CC0 | fbx+gltf+diff/nor/arm | **否**（Art） |
| plastic_container | https://polyhaven.com/a/plastic_container | CC0 | glTF 包完整 | **否** |
| Grab3D Ladle | https://grab3d.com/models/food/ladle/ | CC0 | glb magic=glTF，862796 B | **否** |

仓内 Notices：`ThirdPartyNotices/Grab3D_Ladle_CC0.txt`、`PolyHaven_CuttingBoard_CC0.txt`、`PolyHaven_PlasticContainer_CC0.txt`。

---

## 3. 替换映射

| 场景节点 | 原状 | 新资产 |
|----------|------|--------|
| `Tomato_WorkbenchBoard` | Cube | `CuttingBoard_PolyHaven` |
| `Tomato_GarnishContainer` | Cylinder | `GarnishContainer_Plastic` |
| `Visual_BrothLadle` | 自制 BrothLadle | `BrothLadle_Grab3D`（ladle_body） |
| `LadleLiquid` | Sphere | 保留节点，Renderer 关闭并缩小 |

Unity 路径：`Assets/Art/Models/Food/Props/`、`Textures/Food/Props_Remaster/`、`Materials/Food/Props_Remaster/`。

---

## 4. 截图

| 文件 | 说明 |
|------|------|
| `screenshots/visual-003/01_cutting_board_container.png` | 木质砧板特写 |
| `screenshots/visual-003/02_ladle_grab3d.png` | 汤勺工位视角 |
| `screenshots/visual-003/03_props_station_overview.png` | 工位总览 |

Store：`media/visual-003/`

---

## 5. 残留

| 项 | 去向 |
|----|------|
| 料包英文字标 / 自制袋观感 | 后续 UI 或 VISUAL 小迭代 |
| 墙地/HDRI（Art 已有） | VISUAL-004 |
| 锅把手朝向 | VISUAL-005 |
| 业务脚本 | **未改** |

**T-26 / VISUAL-003：Done。**
