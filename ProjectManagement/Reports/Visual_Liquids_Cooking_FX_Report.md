# VISUAL-006 汤底液体与烹饪 FX 报告（T-29）

- **时间**：2026-12-10
- **场景**：`Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity`
- **RP**：URP `PC_RPAsset`（未切换）
- **方案**：Shader/Mesh/粒子（非实时流体）

## 结论

补齐清水/鸡汤/三口味液面（`HotWaterSurface`）、倒汤 Mesh 流柱、气泡/蒸汽粒子材质（修复原 NULL）；`BrothLadleController` 倒汤时显示 `FX_PourStream`。

## 关键路径

- `Assets/Art/Materials/Kitchen/Liquids/`
- `Assets/Art/Textures/Kitchen/Liquids/T_SoftParticle_Circle.png`
- 场景节点：`BrothLiquidSurface`、`FX_Bubbles`、`FX_Steam`、`FX_PourStream*`

## 截图

`ProjectManagement/Reports/visual-006/`（01～06）

**T-29 / VISUAL-006：Done。**
