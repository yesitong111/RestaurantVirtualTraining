using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.Noodles;

namespace RestaurantVirtualTraining.Player
{
    /// <summary>
    /// 表现层：第一人称前臂。默认隐藏，仅持勺/篮时贴近镜头显示，避免穿进设备。
    /// 只读持有状态，不改 FSM。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FirstPersonHandsPresenter : MonoBehaviour
    {
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private BrothPreparationController broth;
        [SerializeField] private NoodleBasketCookingController noodleCooking;
        [SerializeField] private GameObject rightHand;
        [SerializeField] private GameObject leftHand;
        [SerializeField] private GameObject ladleProp;
        [SerializeField] private GameObject basketProp;
        [SerializeField] private bool showIdleHands;

        private void Awake()
        {
            if (cameraPivot == null)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraPivot = cam.transform;
            }
            if (broth == null) broth = FindAnyObjectByType<BrothPreparationController>();
            if (noodleCooking == null) noodleCooking = FindAnyObjectByType<NoodleBasketCookingController>();
            EnsureHands();
            // 默认藏起，杜绝卡通手插进电磁炉
            if (rightHand != null) rightHand.SetActive(false);
            if (leftHand != null) leftHand.SetActive(false);
            if (ladleProp != null) ladleProp.SetActive(false);
            if (basketProp != null) basketProp.SetActive(false);
        }

        private void LateUpdate()
        {
            bool holdLadle = broth != null && broth.IsLadleHeld;
            bool holdBasket = IsBasketLikelyHeld();
            bool show = holdLadle || holdBasket || showIdleHands;

            if (rightHand != null) rightHand.SetActive(show);
            if (leftHand != null) leftHand.SetActive(holdBasket || (showIdleHands && holdLadle));
            if (ladleProp != null) ladleProp.SetActive(holdLadle);
            if (basketProp != null) basketProp.SetActive(holdBasket);
        }

        private bool IsBasketLikelyHeld()
        {
            var interactable = FindAnyObjectByType<RestaurantVirtualTraining.Interaction.NoodleBasketInteractable>();
            if (interactable == null) return false;
            var p = interactable.transform;
            while (p != null)
            {
                if (p.GetComponent<Camera>() != null || p.GetComponent<FirstPersonController>() != null)
                    return true;
                p = p.parent;
            }
            return false;
        }

        private void EnsureHands()
        {
            if (cameraPivot == null) return;
            var root = cameraPivot.Find("FP_Hands_Presenter");
            if (root == null)
            {
                var go = new GameObject("FP_Hands_Presenter");
                go.transform.SetParent(cameraPivot, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                root = go.transform;
            }

            // 贴近镜头的前臂，避免伸进设备
            if (rightHand == null)
                rightHand = BuildForearm(root, "Hand_R", new Vector3(0.16f, -0.22f, 0.28f), new Vector3(12f, 18f, -6f));
            if (leftHand == null)
                leftHand = BuildForearm(root, "Hand_L", new Vector3(-0.16f, -0.24f, 0.26f), new Vector3(12f, -18f, 6f));

            if (ladleProp == null)
            {
                var ladle = root.Find("Prop_Ladle");
                if (ladle == null && rightHand != null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "Prop_Ladle";
                    go.transform.SetParent(rightHand.transform, false);
                    go.transform.localPosition = new Vector3(0f, 0.02f, 0.10f);
                    go.transform.localRotation = Quaternion.Euler(70f, 0f, 20f);
                    go.transform.localScale = new Vector3(0.025f, 0.16f, 0.025f);
                    Object.Destroy(go.GetComponent<Collider>());
                    ApplySteel(go);
                    var bowl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bowl.name = "LadleBowl";
                    bowl.transform.SetParent(go.transform, false);
                    bowl.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                    bowl.transform.localScale = new Vector3(2.0f, 0.55f, 2.0f);
                    Object.Destroy(bowl.GetComponent<Collider>());
                    ApplySteel(bowl);
                    ladleProp = go;
                }
                else if (ladle != null) ladleProp = ladle.gameObject;
            }

            if (basketProp == null)
            {
                var basket = root.Find("Prop_Basket");
                if (basket == null && leftHand != null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "Prop_Basket";
                    go.transform.SetParent(leftHand.transform, false);
                    go.transform.localPosition = new Vector3(0f, 0.04f, 0.08f);
                    go.transform.localScale = new Vector3(0.14f, 0.06f, 0.14f);
                    Object.Destroy(go.GetComponent<Collider>());
                    ApplySteel(go);
                    basketProp = go;
                }
                else if (basket != null) basketProp = basket.gameObject;
            }
        }

        private static GameObject BuildForearm(Transform parent, string name, Vector3 localPos, Vector3 euler)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                // 清掉旧卡通手套子物体，重建为前臂
                Object.Destroy(existing.gameObject);
            }

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(euler);

            // 前臂筒
            var arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            arm.name = "Forearm";
            arm.transform.SetParent(root.transform, false);
            arm.transform.localPosition = new Vector3(0f, 0f, -0.06f);
            arm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            arm.transform.localScale = new Vector3(0.055f, 0.09f, 0.055f);
            Object.Destroy(arm.GetComponent<Collider>());

            // 手掌（肤色扁盒，非绿白红手套）
            var palm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            palm.name = "Palm";
            palm.transform.SetParent(root.transform, false);
            palm.transform.localPosition = new Vector3(0f, 0.01f, 0.06f);
            palm.transform.localScale = new Vector3(0.07f, 0.025f, 0.09f);
            Object.Destroy(palm.GetComponent<Collider>());

            var skin = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            skin.name = "M_FP_SkinTone";
            skin.SetColor("_BaseColor", new Color(0.82f, 0.64f, 0.52f, 1f));
            skin.SetFloat("_Smoothness", 0.28f);
            skin.SetFloat("_Metallic", 0f);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = skin;

            return root;
        }

        private static void ApplySteel(GameObject go)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.name = "M_FP_PropSteel";
            mat.SetColor("_BaseColor", new Color(0.78f, 0.80f, 0.82f, 1f));
            mat.SetFloat("_Metallic", 0.85f);
            mat.SetFloat("_Smoothness", 0.55f);
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            foreach (var cr in go.GetComponentsInChildren<Renderer>())
                cr.sharedMaterial = mat;
        }
    }
}
