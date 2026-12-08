using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 敞口场景运行时保险：保留盖子网格外观，仅禁用盖子移动交互与碰撞。
    /// </summary>
    public class ChickenStockOpenTopBootstrap : MonoBehaviour
    {
        [Tooltip("保留盖子视觉，只去掉碰撞与交互（不要隐藏网格）")]
        [SerializeField] private bool keepLidVisualsStationary = true;
        [SerializeField] private bool disableLidTrigger = true;
        [SerializeField] private bool disableLidAnchor = true;

        private void Awake()
        {
            Apply();
        }

        private void Start()
        {
            Apply();
        }

        public void Apply()
        {
            if (keepLidVisualsStationary)
                MakeLidVisualsStationary("LidAssembly");

            if (disableLidTrigger) DisableNamed("StockLid_InteractionTrigger");
            if (disableLidAnchor) DisableNamed("LidPivot_Anchor");

            var lids = FindObjectsByType<ChickenStockLidInteractableV2>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < lids.Length; i++)
            {
                var lid = lids[i];
                if (lid == null) continue;
                lid.enabled = false;
                var col = lid.GetComponent<Collider>();
                if (col != null) col.enabled = false;
                // 不要关掉盖子网格所在物体；仅关掉独立交互触发器上的组件
                if (lid.gameObject.name.Contains("InteractionTrigger") && lid.gameObject.activeSelf)
                    lid.gameObject.SetActive(false);
            }
        }

        private static void MakeLidVisualsStationary(string name)
        {
            var all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name != name) continue;
                var go = all[i].gameObject;
                go.SetActive(true);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.enabled = true;
                foreach (var col in go.GetComponentsInChildren<Collider>(true))
                    col.enabled = false;
                foreach (var lid in go.GetComponentsInChildren<ChickenStockLidInteractableV2>(true))
                    lid.enabled = false;
            }
        }

        private static void DisableNamed(string name)
        {
            var all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name != name) continue;
                var go = all[i].gameObject;
                foreach (var col in go.GetComponentsInChildren<Collider>(true))
                    col.enabled = false;
                foreach (var lid in go.GetComponentsInChildren<ChickenStockLidInteractableV2>(true))
                    lid.enabled = false;
                go.SetActive(false);
            }
        }
    }
}
