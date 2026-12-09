# VISUAL-005 汤底锅摆放与把手朝向报告（T-28）

- **时间**：2026-12-10
- **Worker**：yesitong Windows
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **节点**：`BrothPot_Station/BrothPot_Model`

---

## 1. 结论

把手中心原先相对锅体偏向世界 **+Z**（背向操作者，`deltaZ=+0.236`）。已对 `BrothPot_Model` 绕世界 Y 旋转 180°，锅位保持 `(1.265, 0.840, -0.115)`。修正后 `deltaZ=-0.236`，把手朝向操作者。Play Mode 俯视截图可见把手指向站位。

---

## 2. 度量

| 项 | 修正前 | 修正后 |
|----|--------|--------|
| pot euler | (270, 90, 0) | (270, 270, 0) |
| handleWorldCenter.z | +0.121 | -0.351 |
| deltaZ(handle−pot) | **+0.236** | **-0.236** |

---

## 3. 截图

`ProjectManagement/Reports/visual-005/01_pot_handle_toward_operator.png`  
`ProjectManagement/Reports/visual-005/02_pot_handle_close.png`

---

## 4. 残留

液体/蒸汽 → VISUAL-006；业务脚本未改。

**T-28 / VISUAL-005：Done。**
