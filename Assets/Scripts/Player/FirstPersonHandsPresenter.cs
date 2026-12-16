using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.Noodles;

namespace RestaurantVirtualTraining.Player
{
    /// <summary>
    /// 表现层：第一人称可见手部。只读汤勺/面篮持有状态，不改 FSM。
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
        }

        private void LateUpdate()
        {
            bool holdLadle = broth != null && broth.IsLadleHeld;
            bool holdBasket = noodleCooking != null && IsBasketLikelyHeld(noodleCooking);

            if (rightHand != null) rightHand.SetActive(holdLadle || holdBasket || true); // always slight presence
            if (leftHand != null) leftHand.SetActive(holdBasket || holdLadle);

            // Idle: faintly visible empty hands; emphasize props when holding
            if (ladleProp != null) ladleProp.SetActive(holdLadle);
            if (basketProp != null) basketProp.SetActive(holdBasket);

            // Soft idle opacity via scale when not holding tools
            if (rightHand != null && !holdLadle && !holdBasket)
                rightHand.transform.localScale = Vector3.one * 0.92f;
            else if (rightHand != null)
                rightHand.transform.localScale = Vector3.one;
        }

        private static bool IsBasketLikelyHeld(NoodleBasketCookingController cooking)
        {
            // Presentation-only heuristic: if basket interactable reports cooking/ready prompts
            // Prefer public state when available; otherwise watch child under camera.
            var t = cooking.transform;
            // Common pattern: basket follows player when held — detect parent under camera/player
            var basket = t.GetComponentInChildren<Transform>(true);
            // Fallback: look for NoodleBasketInteractable parenting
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

            if (rightHand == null)
                rightHand = BuildHand(root, "Hand_R", new Vector3(0.22f, -0.28f, 0.42f), new Vector3(8f, 12f, -8f));
            if (leftHand == null)
                leftHand = BuildHand(root, "Hand_L", new Vector3(-0.22f, -0.30f, 0.40f), new Vector3(8f, -12f, 8f));

            if (ladleProp == null)
            {
                var ladle = root.Find("Prop_Ladle");
                if (ladle == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "Prop_Ladle";
                    go.transform.SetParent(rightHand.transform, false);
                    go.transform.localPosition = new Vector3(0f, 0.02f, 0.12f);
                    go.transform.localRotation = Quaternion.Euler(70f, 0f, 20f);
                    go.transform.localScale = new Vector3(0.03f, 0.22f, 0.03f);
                    Object.Destroy(go.GetComponent<Collider>());
                    var bowl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bowl.name = "LadleBowl";
                    bowl.transform.SetParent(go.transform, false);
                    bowl.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                    bowl.transform.localScale = new Vector3(2.2f, 0.6f, 2.2f);
                    Object.Destroy(bowl.GetComponent<Collider>());
                    ladleProp = go;
                }
                else ladleProp = ladle.gameObject;
            }

            if (basketProp == null)
            {
                var basket = root.Find("Prop_Basket");
                if (basket == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "Prop_Basket";
                    go.transform.SetParent(leftHand.transform, false);
                    go.transform.localPosition = new Vector3(0f, 0.05f, 0.10f);
                    go.transform.localScale = new Vector3(0.18f, 0.08f, 0.18f);
                    Object.Destroy(go.GetComponent<Collider>());
                    basketProp = go;
                }
                else basketProp = basket.gameObject;
            }
        }

        private static GameObject BuildHand(Transform parent, string name, Vector3 localPos, Vector3 euler)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;

            var palm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            palm.name = name;
            palm.transform.SetParent(parent, false);
            palm.transform.localPosition = localPos;
            palm.transform.localRotation = Quaternion.Euler(euler);
            palm.transform.localScale = new Vector3(0.08f, 0.03f, 0.12f);
            Object.Destroy(palm.GetComponent<Collider>());

            // Simple finger stubs
            for (int i = 0; i < 4; i++)
            {
                var f = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                f.name = "Finger_" + i;
                f.transform.SetParent(palm.transform, false);
                f.transform.localPosition = new Vector3(-0.35f + i * 0.22f, 0.2f, 0.55f);
                f.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
                f.transform.localScale = new Vector3(0.18f, 0.35f, 0.18f);
                Object.Destroy(f.GetComponent<Collider>());
            }

            var skin = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            skin.SetColor("_BaseColor", new Color(0.86f, 0.70f, 0.58f, 1f));
            skin.SetFloat("_Smoothness", 0.35f);
            skin.SetFloat("_Metallic", 0f);
            foreach (var r in palm.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = skin;

            return palm;
        }
    }
}
