using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 鸡汤步骤表现层显隐：只根据 V2 状态开关展示物，不推进业务状态机。
    /// 固定陈列（设备本体、料包）保持原样；成品碗默认隐藏。
    /// </summary>
    [DefaultExecutionOrder(80)]
    public class YeBrothStepVisibility : MonoBehaviour
    {
        [SerializeField] private ChickenStockPreparationControllerV2 controller;
        [SerializeField] private GameObject wholeChicken;
        [SerializeField] private GameObject cookedChickenChunks;
        [SerializeField] private GameObject bowlVariants;
        [SerializeField] private GameObject aromaticBox;
        [SerializeField] private Transform chickenStagingPoint;
        [SerializeField] private Transform chickenPrepAnchor;
        [SerializeField] private Transform chickenLoadTarget;

        private bool _bound;

        public void Configure(
            ChickenStockPreparationControllerV2 stock,
            GameObject chicken,
            GameObject chunks,
            GameObject bowls,
            GameObject aromatics,
            Transform staging,
            Transform loadTarget,
            Transform prepAnchor = null)
        {
            controller = stock;
            wholeChicken = chicken;
            cookedChickenChunks = chunks;
            bowlVariants = bowls;
            aromaticBox = aromatics;
            chickenStagingPoint = staging;
            chickenPrepAnchor = prepAnchor;
            chickenLoadTarget = loadTarget;
        }

        private void OnEnable()
        {
            Bind();
            Apply();
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void LateUpdate()
        {
            Apply();
        }

        private void Bind()
        {
            ResolveRefs();
            if (controller == null || _bound) return;
            controller.OnStateChanged -= HandleState;
            controller.OnTrainingReset -= HandleReset;
            controller.OnStateChanged += HandleState;
            controller.OnTrainingReset += HandleReset;
            _bound = true;
        }

        private void Unbind()
        {
            if (controller == null) return;
            controller.OnStateChanged -= HandleState;
            controller.OnTrainingReset -= HandleReset;
            _bound = false;
        }

        private void HandleState(ChickenStockStateV2 _) => Apply();

        private void HandleReset() => Apply();

        private void ResolveRefs()
        {
            if (controller == null)
                controller = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            if (wholeChicken == null)
                wholeChicken = FindNamed("WholeChicken_Blockout_01");
            if (cookedChickenChunks == null)
                cookedChickenChunks = FindNamed("Visual_CookedChickenChunks");
            if (bowlVariants == null)
                bowlVariants = FindNamed("Visual_BowlVariants");
            if (aromaticBox == null)
                aromaticBox = FindNamed("Visual_AromaticBox_Hinged");
            if (chickenStagingPoint == null)
            {
                var staging = FindNamed("ChickenStagingPoint");
                if (staging != null) chickenStagingPoint = staging.transform;
            }
            if (chickenPrepAnchor == null)
            {
                var prep = FindNamed("ChickenPrepVisualAnchor");
                if (prep != null) chickenPrepAnchor = prep.transform;
            }
            if (chickenLoadTarget == null)
            {
                var load = FindNamed("ChickenLoadTarget");
                if (load != null) chickenLoadTarget = load.transform;
            }
        }

        private void Apply()
        {
            if (!_bound) Bind();
            else ResolveRefs();

            var state = controller != null ? controller.State : ChickenStockStateV2.Empty;
            bool chickenMoving = controller != null && controller.IsBusy && state == ChickenStockStateV2.WaterFilled;

            bool empty = state <= ChickenStockStateV2.WaterFilled;
            
            bool aromaticsStep = state >= ChickenStockStateV2.AromaticsPrepared;

            EnableRenderers(wholeChicken);
            SetActive(bowlVariants, false);
            SetActive(cookedChickenChunks, state == ChickenStockStateV2.StockReady);
            SetActive(aromaticBox, aromaticsStep && controller && !controller.infuser);

            if (wholeChicken == null) return;

            if (empty)
            {
                // 入锅动画期间不抢位置；待机整鸡停在可见备料锚点。
                if (!chickenMoving)
                {
                    Transform pose = chickenPrepAnchor != null ? chickenPrepAnchor : chickenStagingPoint;
                    if (pose != null)
                        wholeChicken.transform.SetPositionAndRotation(pose.position, pose.rotation);
                }

                SetActive(wholeChicken, true);
            }
            else
            {
                // 保留整鸡至炖煮完成，之后显示熟鸡。
                SetActive(wholeChicken, state < ChickenStockStateV2.StockReady);
            }
        }

        private static void EnableRenderers(GameObject go)
        {
            if (go == null) return;
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].enabled = true;
            }
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
                go.SetActive(active);
        }

        private static GameObject FindNamed(string name)
        {
            var transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < transforms.Length; i++)
            {
                var t = transforms[i];
                if (t != null && t.name == name && t.gameObject.scene.IsValid())
                    return t.gameObject;
            }

            return null;
        }
    }
}
