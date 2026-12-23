using UnityEngine;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 汤底锅视觉：液面、汤色、配菜/肉类显示、加热气泡与蒸汽。独立视觉根，便于替换模型。
    /// </summary>
    public class BrothPotVisualController : MonoBehaviour
    {
        [Header("Roots")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform liquidSurface;
        [SerializeField] private Renderer liquidRenderer;

        [Header("Ingredient Visuals")]
        [SerializeField] private GameObject greensVisual;
        [SerializeField] private GameObject tomatoVisual;
        [SerializeField] private GameObject quailEggVisual;
        [SerializeField] private GameObject woodEarVisual;
        [SerializeField] private GameObject beefVisual;
        [SerializeField] private GameObject porkVisual;
        [SerializeField] private GameObject chickenVisual;

        [Header("Effects")]
        [SerializeField] private ParticleSystem bubbleParticles;
        [SerializeField] private ParticleSystem steamParticles;

        [Header("Colors")]
        [SerializeField] private Color emptyColor = new Color(0.75f, 0.82f, 0.88f, 0.15f);
        [SerializeField] private Color baseStockColor = new Color(0.82f, 0.62f, 0.28f, 0.85f);
        [SerializeField] private Color originalFlavorColor = new Color(0.78f, 0.55f, 0.22f, 0.9f);
        [SerializeField] private Color tomatoFlavorColor = new Color(0.78f, 0.28f, 0.18f, 0.92f);
        [SerializeField] private Color spicyFlavorColor = new Color(0.55f, 0.14f, 0.08f, 0.94f);
        [SerializeField] private Color readyBoost = new Color(0.08f, 0.04f, 0f, 0.05f);

        [Header("Liquid Scale")]
        [SerializeField] private Vector3 emptySurfaceScale = new Vector3(0.01f, 0.01f, 0.01f);
        [SerializeField] private Vector3 filledSurfaceScale = new Vector3(0.22f, 0.01f, 0.22f);
        [SerializeField] private float emptyLocalY = 0.02f;
        [SerializeField] private float filledLocalY = 0.09f;

        public SoupTransfer transfer;
        public Color StockColor => baseStockColor;

        public void StopHeating()
        {
            StopFx(bubbleParticles);
            StopFx(steamParticles);
        }

        private MaterialPropertyBlock _mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private BrothFlavorType _flavor = BrothFlavorType.Original;

        public void Configure(
            Transform root,
            Transform surface,
            Renderer surfaceRenderer,
            GameObject greens,
            GameObject tomato,
            GameObject quailEgg,
            GameObject woodEar,
            GameObject beef,
            GameObject pork,
            GameObject chicken,
            ParticleSystem bubbles,
            ParticleSystem steam)
        {
            visualRoot = root;
            liquidSurface = surface;
            liquidRenderer = surfaceRenderer;
            greensVisual = greens;
            tomatoVisual = tomato;
            quailEggVisual = quailEgg;
            woodEarVisual = woodEar;
            beefVisual = beef;
            porkVisual = pork;
            chickenVisual = chicken;
            bubbleParticles = bubbles;
            steamParticles = steam;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            ResetVisuals();
        }

        public void ResetVisuals()
        {
            if (transfer) transfer.Clear();
            SetIngredientActive(greensVisual, false);
            SetIngredientActive(tomatoVisual, false);
            SetIngredientActive(quailEggVisual, false);
            SetIngredientActive(woodEarVisual, false);
            SetIngredientActive(beefVisual, false);
            SetIngredientActive(porkVisual, false);
            SetIngredientActive(chickenVisual, false);
            StopFx(bubbleParticles);
            StopFx(steamParticles);
            ApplyLiquid(emptyColor, 0f);
        }

        public void ShowBaseStock()
        {
            ApplyLiquid(baseStockColor, 1f);
        }

        public void ApplySeasoning(BrothFlavorType flavor)
        {
            _flavor = flavor;
            ApplyLiquid(ColorForFlavor(flavor), 1f);
        }

        public void ShowSharedToppings()
        {
            SetIngredientActive(greensVisual, true);
            SetIngredientActive(tomatoVisual, true);
            SetIngredientActive(quailEggVisual, true);
            SetIngredientActive(woodEarVisual, true);
        }

        public void ShowMeat(BrothMeatType meat)
        {
            SetIngredientActive(beefVisual, meat == BrothMeatType.Beef);
            SetIngredientActive(porkVisual, meat == BrothMeatType.Pork);
            SetIngredientActive(chickenVisual, meat == BrothMeatType.Chicken);
        }

        public void BeginHeating()
        {
            PlayFx(bubbleParticles);
            PlayFx(steamParticles);
        }

        public void SetHeatingProgress(float progress01)
        {
            var c = ColorForFlavor(_flavor);
            c = Color.Lerp(c, c + readyBoost, Mathf.Clamp01(progress01));
            ApplyLiquid(c, 1f, 1f);

            if (bubbleParticles != null)
            {
                var emission = bubbleParticles.emission;
                emission.rateOverTime = Mathf.Lerp(4f, 28f, progress01);
            }
        }

        public void CompleteHeating(BrothFlavorType flavor)
        {
            _flavor = flavor;
            var c = ColorForFlavor(flavor) + readyBoost;
            c.a = Mathf.Clamp01(ColorForFlavor(flavor).a + 0.03f);
            ApplyLiquid(c, 1f, .48f);
            if (bubbleParticles != null)
            {
                var emission = bubbleParticles.emission;
                emission.rateOverTime = 8f;
            }
        }

        private Color ColorForFlavor(BrothFlavorType flavor) => flavor switch
        {
            BrothFlavorType.Tomato => tomatoFlavorColor,
            BrothFlavorType.Spicy => spicyFlavorColor,
            _ => originalFlavorColor
        };

        private void ApplyLiquid(Color color, float fill01, float heat = .14f)
        {
            if (transfer)
            {
                transfer.Fill(color,fill01,heat);
                return;
            }
            fill01 = Mathf.Clamp01(fill01);
            if (liquidSurface != null)
            {
                liquidSurface.gameObject.SetActive(fill01 > 0.001f);
                liquidSurface.localScale = Vector3.Lerp(emptySurfaceScale, filledSurfaceScale, fill01);
                var lp = liquidSurface.localPosition;
                lp.y = Mathf.Lerp(emptyLocalY, filledLocalY, fill01);
                liquidSurface.localPosition = lp;
            }

            if (liquidRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            liquidRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetColor(ColorId, color);
            liquidRenderer.SetPropertyBlock(_mpb);
        }

        private static void SetIngredientActive(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }

        private static void PlayFx(ParticleSystem ps)
        {
            if (ps == null) return;
            if (!ps.gameObject.activeSelf) ps.gameObject.SetActive(true);
            ps.Play(true);
        }

        private static void StopFx(ParticleSystem ps)
        {
            if (ps == null) return;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.gameObject.SetActive(false);
        }
    }
}
