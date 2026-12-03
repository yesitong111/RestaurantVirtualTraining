using System.Collections;
using System.Text;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 临时诊断：Play Mode 自动推进到加水并采样液位/材质/粒子。用完可禁用。
    /// </summary>
    public class ChickenStockWaterDebugProbe : MonoBehaviour
    {
        [SerializeField] private ChickenStockPreparationControllerV2 controller;
        [SerializeField] private bool runOnStart;
        [SerializeField] private bool stopPlayModeWhenDone = true;

        private void Start()
        {
            if (runOnStart) StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            if (controller == null) controller = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            var sb = new StringBuilder();
            void Log(string s) { sb.AppendLine(s); Debug.Log("[WaterProbe] " + s); }

            controller.ResetTraining();
            yield return null;

            controller.TryLoadChicken();
            while (controller.IsBusy) yield return null;
            controller.TryPrepareAromatics();
            controller.TryPlaceBasket();
            while (controller.IsBusy) yield return null;

            Log($"before faucet state={controller.State}");
            bool opened = controller.TryToggleFaucet();
            Log($"opened={opened} faucetOpen={controller.IsFaucetOpen}");

            var vol = GameObject.Find("StockTankWaterVolume");
            if (vol == null) vol = GameObject.Find("ChickenBrothVolume_Blockout");
            var surf = GameObject.Find("StockTankWaterSurface");
            if (surf == null) surf = GameObject.Find("ChickenBrothSurface_Blockout");
            var stream = GameObject.Find("StockWaterStream");

            float tEnd = Time.time + 5f;
            while (Time.time < tEnd && controller.State < ChickenStockStateV2.WaterFilled)
            {
                if (vol != null)
                {
                    var r = vol.GetComponent<Renderer>();
                    Log($"t={Time.time:F2} progress={controller.WaterProgress:F2} volActive={vol.activeSelf} scale={vol.transform.localScale} pos={vol.transform.localPosition} bounds={r.bounds}");
                }
                yield return new WaitForSeconds(0.25f);
            }

            Log($"after fill state={controller.State} progress={controller.WaterProgress:F2}");
            if (vol != null)
            {
                var r = vol.GetComponent<Renderer>();
                Log($"FINAL volActive={vol.activeSelf} scale={vol.transform.localScale} lossy={vol.transform.lossyScale} bounds={r.bounds} mat={r.sharedMaterial?.name}");
                // MPB color
                var mpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(mpb);
                Log("MPB baseColor=" + mpb.GetColor("_BaseColor"));
            }
            if (surf != null) Log($"surfActive={surf.activeSelf} scale={surf.transform.localScale} pos={surf.transform.localPosition}");
            if (stream != null) Log($"streamActive={stream.activeSelf}");

            var visual = FindAnyObjectByType<ChickenBrothVisualController>();
            Log($"visualPhase={visual?.Phase}");

            Debug.Log("[WaterProbe] REPORT\n" + sb);
            Debug.Log("[WaterProbe] Holding WaterFilled for visual capture...");

            // 停留几秒方便截图，不立刻 Reset
            yield return new WaitForSeconds(3f);

            if (stopPlayModeWhenDone)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
            }
        }
    }
}
