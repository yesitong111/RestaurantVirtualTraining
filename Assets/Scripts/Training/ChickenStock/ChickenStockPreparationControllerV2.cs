using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 真实门店鸡汤预制流程总控（V2）：
    /// Empty→WaterFilled→ChickenLoaded→AromaticsPrepared→AromaticsPlaced→PowerOn→SimmerModeSelected→Cooking→StockReady。
    /// 香料篮放入后全程浸泡；液位仅由本控制器驱动，颜色/油花由 ChickenBrothVisualController 驱动。
    /// </summary>
    public class ChickenStockPreparationControllerV2 : MonoBehaviour
    {
        [Header("Chicken")]
        [SerializeField] private Transform wholeChicken;
        [SerializeField] private Transform chickenStagingPoint;
        [SerializeField] private Transform chickenLoadTarget;
        [SerializeField] private float chickenMoveDuration = 0.7f;

        [Header("Aromatics Basket")]
        [SerializeField] private Transform aromaticsBasketRoot;
        [SerializeField] private Transform basketRestAnchor;
        [SerializeField] private Transform basketLiftTarget;
        [SerializeField] private GameObject aromaticsIngredientSet;
        [SerializeField] private float basketMoveDuration = 0.85f;

        [Header("Water Level")]
        [SerializeField] private Transform brothVolume;
        [SerializeField] private Transform brothSurface;
        [Tooltip("槽底参考（世界坐标）。优先 WaterFlowTarget / FloorHole")]
        [SerializeField] private Transform waterFloorAnchor;
        [Tooltip("满水位参考（世界坐标）。优先 WaterSurfaceAnchor")]
        [SerializeField] private Transform waterSurfaceAnchor;
        [SerializeField] private GameObject waterStreamVisual;
        [SerializeField] private ParticleSystem waterStreamParticles;
        [SerializeField] private Material clearWaterVolumeMaterial;
        [SerializeField] private Material clearWaterSurfaceMaterial;
        [SerializeField] private float waterFillDuration = 3.5f;
        [SerializeField] private float emptyVolumeScaleY = 0.008f;
        [SerializeField] private float filledVolumeScaleY = 0.08f;
        [Tooltip("满水位时水体 XZ 截面尺寸（本地/世界近似，米）")]
        [SerializeField] private Vector2 filledVolumeScaleXZ = new Vector2(0.40f, 0.30f);
        [SerializeField] private float emptySurfaceLocalY = 0.70f;
        [SerializeField] private float filledSurfaceLocalY = 0.76f;
        [SerializeField] private Vector2 filledSurfaceScaleXZ = new Vector2(0.40f, 0.30f);
        [SerializeField] private float surfaceThickness = 0.003f;
        [SerializeField] private Vector3 volumeFilledLocalPosition = new Vector3(2.89f, 0.73f, -0.12f);
        [SerializeField] private Vector3 surfaceFilledLocalPosition = new Vector3(2.89f, 0.76f, -0.12f);
        [SerializeField] private bool useWorldSpaceWaterAnchors = true;

        [Header("Lid (gate flag, not a workflow state)")]
        [SerializeField] private Transform lidPivot;
        [SerializeField] private Vector3 lidOpenLocalEuler = Vector3.zero;
        [SerializeField] private Vector3 lidClosedLocalEuler = new Vector3(70f, 0f, 0f);
        [SerializeField] private float lidMoveDuration = 0.8f;

        [Header("Cooking")]
        [SerializeField] private float cookDuration = 9f;
        [Tooltip("开发演示用炖煮目标温度（℃）。仅为 Inspector 可调演示参数，不是已确认的门店工艺标准。")]
        [SerializeField] private float targetTemperatureCelsius = 92f;
        [SerializeField] private ChickenBrothVisualController brothVisual;
        [SerializeField] private Renderer powerIndicatorRenderer;
        [SerializeField] private Renderer heatIndicatorRenderer;
        [SerializeField] private Color indicatorOffColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        [SerializeField] private Color powerOnColor = new Color(0.25f, 0.85f, 1f, 1f);
        [SerializeField] private Color heatOnColor = new Color(1f, 0.45f, 0.15f, 1f);
        [SerializeField] private TMPPanelDisplay panelDisplay;

        [Header("Feedback")]
        [SerializeField] private float errorMessageDuration = 2.2f;

        [Header("Events")]
        [SerializeField] private UnityEvent<ChickenStockStateV2> onStateChangedUnity;
        [SerializeField] private UnityEvent onStockReadyUnity;

        [Serializable]
        public class TMPPanelDisplay
        {
            public TMPro.TMP_Text statusText;
            public GameObject displayRoot;
        }

        private ChickenStockStateV2 _state = ChickenStockStateV2.Empty;
        private bool _isCooking;
        private bool _isStockReady;
        private bool _isBusy;
        private bool _faucetOpen;
        private bool _lidClosed;
        private bool _completionFired;
        private float _waterProgress;
        private float _cookElapsed;
        private float _cookingProgress;
        private string _lastErrorMessage = string.Empty;
        private float _errorMessageTimer;
        private Coroutine _activeRoutine;
        private Vector3 _chickenStagingWorldPos;
        private Quaternion _chickenStagingWorldRot;
        private Vector3 _chickenLoadWorldPos;
        private Quaternion _chickenLoadWorldRot;
        private Vector3 _brothVolumeBaseLocalPos;
        private Vector3 _brothVolumeBaseLocalScale;
        private Vector3 _brothSurfaceBaseLocalPos;
        private Vector3 _brothSurfaceBaseLocalScale;
        private MaterialPropertyBlock _indicatorMpb;
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorIdLegacy = Shader.PropertyToID("_Color");

        public ChickenStockStateV2 State => _state;
        public bool IsCooking => _isCooking;
        public bool IsStockReady => _isStockReady;
        public bool IsBusy => _isBusy;
        public Infuser infuser;
        public bool IsFaucetOpen => _faucetOpen;
        public Transform Hen => wholeChicken.Find("Hen");
        private Bounds? fittedWell;
        public float LidTravel => lidPivot ? Mathf.Clamp01(Quaternion.Angle(lidPivot.localRotation,
            Quaternion.Euler(lidOpenLocalEuler))/45f) : 0;
        public void FitWell(Bounds cavity,Vector3 chicken,Vector3 spice)
        {
            fittedWell=cavity;
            chickenLoadTarget.position=_chickenLoadWorldPos=chicken;
            basketRestAnchor.position=spice;
            lidMoveDuration=1.65f;
        }
        public bool IsLidClosed => _lidClosed;
        public float WaterProgress => _waterProgress;
        public float CookDuration => cookDuration;
        public float CookElapsed => _cookElapsed;
        public float CookingProgress => _cookingProgress;
        public float TargetTemperatureCelsius => targetTemperatureCelsius;
        public string LastErrorMessage => _lastErrorMessage;
        public bool HasActiveError => _errorMessageTimer > 0f && !string.IsNullOrEmpty(_lastErrorMessage);
        public ChickenBrothVisualController BrothVisual => brothVisual;

        public event Action<ChickenStockStateV2> OnStateChanged;
        public event Action OnStockReady;
        public event Action OnTrainingReset;
        public event Action<float> OnCookingProgressChanged;

        private void Awake()
        {
            EnsureTankWaterVisuals();
            CacheTransforms();
            ApplyInitialVisuals();
            SetState(ChickenStockStateV2.Empty, force: true);
        }

        /// <summary>
        /// 确保槽内有独立、可见的蓄水 Volume/Surface。
        /// 不再依赖可能被压扁的灰盒缩放；优先按 Floor/Surface Anchor 的世界高度驱动。
        /// </summary>
        private void EnsureTankWaterVisuals()
        {
            if (waterSurfaceAnchor == null)
            {
                var go = GameObject.Find("WaterSurfaceAnchor");
                if (go != null) waterSurfaceAnchor = go.transform;
            }

            if (waterFloorAnchor == null)
            {
                var flow = GameObject.Find("WaterFlowTarget");
                if (flow != null) waterFloorAnchor = flow.transform;
                else
                {
                    var floor = GameObject.Find("CookingTank_FloorHole_Patch");
                    if (floor != null) waterFloorAnchor = floor.transform;
                }
            }

            if (clearWaterVolumeMaterial == null)
            {
                clearWaterVolumeMaterial = Resources.Load<Material>("M_HotWater_Volume");
            }

            // Resources.Load may fail for Assets/Art path; try UnityEditor only in editor via FindAssets fallback later in scene wiring.
            Transform waterRoot = transform.Find("StockTankWater");
            if (waterRoot == null)
            {
                var rootGo = new GameObject("StockTankWater");
                rootGo.transform.SetParent(transform, false);
                waterRoot = rootGo.transform;
            }

            // World placement for tank cavity center — 用 Renderer/Collider Bounds，
            // 因为灰盒 Floor patch 的 Transform 可能在设备原点，真正槽底在 bounds 上。
            if (waterSurfaceAnchor != null)
            {
                ResolveWaterVerticalRange(out float botY, out float topY, out Vector3 center);
                filledVolumeScaleY = Mathf.Max(0.05f, topY - botY);
                volumeFilledLocalPosition = center;
                surfaceFilledLocalPosition = new Vector3(center.x, topY, center.z);
                filledSurfaceLocalY = topY;
                emptySurfaceLocalY = botY + 0.01f;
            }

            if (brothVolume == null || brothVolume.localScale.y < 0.01f || brothVolume.parent != waterRoot)
            {
                Transform volT = waterRoot.Find("StockTankWaterVolume");
                if (volT == null)
                {
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = "StockTankWaterVolume";
                    var volCol = cube.GetComponent<Collider>();
                    if (volCol != null)
                    {
                        if (Application.isPlaying) Destroy(volCol);
                        else DestroyImmediate(volCol);
                    }

                    cube.transform.SetParent(waterRoot, true);
                    volT = cube.transform;
                }

                volT.position = volumeFilledLocalPosition;
                volT.rotation = Quaternion.identity;
                volT.localScale = new Vector3(filledVolumeScaleXZ.x, filledVolumeScaleY, filledVolumeScaleXZ.y);
                ApplyClearWaterMaterial(volT.GetComponent<Renderer>(), isSurface: false);
                brothVolume = volT;
                if (brothVisual != null)
                {
                    brothVisual.ConfigureRenderers(volT.GetComponent<Renderer>(), brothSurface != null ? brothSurface.GetComponent<Renderer>() : null);
                }
            }
            else
            {
                // Repair existing blockout transform if flattened
                brothVolume.localScale = new Vector3(
                    Mathf.Max(0.05f, filledVolumeScaleXZ.x),
                    Mathf.Max(0.05f, filledVolumeScaleY),
                    Mathf.Max(0.05f, filledVolumeScaleXZ.y));
                brothVolume.position = volumeFilledLocalPosition;
            }

            if (brothSurface == null || brothSurface.localScale.x < 0.01f || brothSurface.localScale.z < 0.01f || brothSurface.parent != waterRoot)
            {
                Transform surfT = waterRoot.Find("StockTankWaterSurface");
                if (surfT == null)
                {
                    var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    cyl.name = "StockTankWaterSurface";
                    var surfCol = cyl.GetComponent<Collider>();
                    if (surfCol != null)
                    {
                        if (Application.isPlaying) Destroy(surfCol);
                        else DestroyImmediate(surfCol);
                    }

                    cyl.transform.SetParent(waterRoot, true);
                    surfT = cyl.transform;
                }

                surfT.position = surfaceFilledLocalPosition;
                surfT.rotation = Quaternion.identity;
                surfT.localScale = new Vector3(filledSurfaceScaleXZ.x, surfaceThickness, filledSurfaceScaleXZ.y);
                ApplyClearWaterMaterial(surfT.GetComponent<Renderer>(), isSurface: true);
                brothSurface = surfT;
                if (brothVisual != null)
                {
                    brothVisual.ConfigureRenderers(brothVolume != null ? brothVolume.GetComponent<Renderer>() : null, surfT.GetComponent<Renderer>());
                }
            }
            else
            {
                brothSurface.localScale = new Vector3(
                    Mathf.Max(0.05f, filledSurfaceScaleXZ.x),
                    Mathf.Max(0.002f, surfaceThickness),
                    Mathf.Max(0.05f, filledSurfaceScaleXZ.y));
                brothSurface.position = surfaceFilledLocalPosition;
            }

            // Hide old flattened blockouts so they don't confuse diagnostics
            var oldVol = GameObject.Find("ChickenBrothVolume_Blockout");
            var oldSurf = GameObject.Find("ChickenBrothSurface_Blockout");
            if (oldVol != null && brothVolume != null && oldVol.transform != brothVolume) oldVol.SetActive(false);
            if (oldSurf != null && brothSurface != null && oldSurf.transform != brothSurface) oldSurf.SetActive(false);
        }

        private void ApplyClearWaterMaterial(Renderer rend, bool isSurface)
        {
            if (rend == null) return;
            Material src = isSurface ? clearWaterSurfaceMaterial : clearWaterVolumeMaterial;
            if (src != null)
            {
                rend.sharedMaterial = src;
                return;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            var mat = new Material(shader);
            Color c = new Color(0.72f, 0.86f, 0.94f, isSurface ? 0.55f : 0.40f);
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3000;
            rend.material = mat;
        }

        /// <summary>
        /// 用机身左右前后钣金内壁估算真实槽腔，避免只跟过小的 CookingTank_Collider 对不齐。
        /// </summary>
        private bool TryResolveVisualTankCavity(out Bounds cavity)
        {
            cavity = default;
            var machine = GameObject.Find("ChickenBrothMachine");
            if (machine == null) return false;

            Renderer left = null, right = null, front = null, back = null;
            var rends = machine.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                switch (rends[i].name)
                {
                    case "part_13": left = rends[i]; break;
                    case "part_19": right = rends[i]; break;
                    case "part_16": front = rends[i]; break;
                    case "part_17": back = rends[i]; break;
                }
            }

            if (left == null || right == null || front == null || back == null) return false;

            // 轻微内缩：贴合槽壁；提篮镂空框浸在水里属于正常，不再为躲框而缩小水面
            const float inset = 0.008f;
            // 使用四面槽壁的实际边界，兼容整台设备绕 Y 轴旋转后的朝向。
            var walls = new[] { left.bounds, right.bounds, front.bounds, back.bounds };
            System.Array.Sort(walls, (a,b) => a.center.x.CompareTo(b.center.x));
            float minX = walls[0].max.x + inset, maxX = walls[3].min.x - inset;
            System.Array.Sort(walls, (a,b) => a.center.z.CompareTo(b.center.z));
            float minZ = walls[0].max.z + inset, maxZ = walls[3].min.z - inset;
            if (maxX <= minX + 0.05f || maxZ <= minZ + 0.05f) return false;

            var tankGo = GameObject.Find("CookingTank_Collider");
            var tankCol = tankGo != null ? tankGo.GetComponent<Collider>() : null;
            float minY = tankCol != null ? tankCol.bounds.min.y + 0.005f : 0.54f;

            // 尽量顶到槽口内侧（顶盖 rim / WaterSurfaceAnchor），看起来像蓄满
            float maxY = minY + 0.22f;
            Renderer rim = null;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i].name == "part_2") { rim = rends[i]; break; }
            }

            if (rim != null) maxY = Mathf.Max(maxY, rim.bounds.min.y - 0.015f);
            if (waterSurfaceAnchor != null) maxY = Mathf.Max(maxY, waterSurfaceAnchor.position.y + 0.04f);
            if (tankCol != null) maxY = Mathf.Min(maxY, tankCol.bounds.max.y + 0.02f);
            if (maxY < minY + 0.22f) maxY = minY + 0.22f;

            Vector3 center = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, (minZ + maxZ) * 0.5f);
            Vector3 size = new Vector3(maxX - minX, maxY - minY, maxZ - minZ);
            cavity = new Bounds(center, size);
            return true;
        }

        private void ResolveWaterVerticalRange(out float bottomY, out float topY, out Vector3 center)
        {
            if (TryResolveVisualTankCavity(out Bounds cavity))
            {
                bottomY = cavity.min.y;
                topY = cavity.max.y;
                center = cavity.center;
                return;
            }

            topY = waterSurfaceAnchor != null ? waterSurfaceAnchor.position.y : surfaceFilledLocalPosition.y;
            bottomY = topY - Mathf.Max(0.05f, filledVolumeScaleY);
            if (waterFloorAnchor != null)
            {
                float floorY = waterFloorAnchor.position.y;
                var floorRend = waterFloorAnchor.GetComponentInChildren<Renderer>();
                if (floorRend != null) floorY = floorRend.bounds.max.y;
                var floorCol = waterFloorAnchor.GetComponentInChildren<Collider>();
                if (floorCol != null) floorY = Mathf.Max(floorY, floorCol.bounds.max.y);
                if (floorY > 0.2f) bottomY = Mathf.Min(floorY + 0.005f, topY - 0.05f);
            }

            var tankGo = GameObject.Find("CookingTank_Collider");
            Collider tankCol = tankGo != null ? tankGo.GetComponent<Collider>() : null;
            float cx = waterSurfaceAnchor != null ? waterSurfaceAnchor.position.x : volumeFilledLocalPosition.x;
            float cz = waterSurfaceAnchor != null ? waterSurfaceAnchor.position.z : volumeFilledLocalPosition.z;
            if (tankCol != null)
            {
                cx = tankCol.bounds.center.x;
                cz = tankCol.bounds.center.z;
                bottomY = Mathf.Max(bottomY, tankCol.bounds.min.y + 0.02f);
                float desiredTop = tankCol.bounds.max.y - 0.03f;
                if (waterSurfaceAnchor != null)
                {
                    desiredTop = Mathf.Max(desiredTop, waterSurfaceAnchor.position.y);
                    desiredTop = Mathf.Min(desiredTop, tankCol.bounds.max.y - 0.02f);
                }

                topY = desiredTop;
                if (topY < bottomY + 0.16f) topY = bottomY + 0.16f;
            }

            float h = Mathf.Max(0.16f, topY - bottomY);
            center = new Vector3(cx, bottomY + h * 0.5f, cz);
        }

        private void Update()
        {
            if (_errorMessageTimer > 0f)
            {
                _errorMessageTimer -= Time.deltaTime;
                if (_errorMessageTimer <= 0f) _lastErrorMessage = string.Empty;
            }

            if (_faucetOpen && _state < ChickenStockStateV2.WaterFilled)
            {
                float speed = 1f / Mathf.Max(0.1f, waterFillDuration);
                _waterProgress = Mathf.MoveTowards(_waterProgress, 1f, Time.deltaTime * speed);
                ApplyWaterLevel(_waterProgress);
                if (_waterProgress >= 0.999f)
                {
                    _waterProgress = 1f;
                    ApplyWaterLevel(1f);
                    SetFaucetVisual(false);
                    _faucetOpen = false;
                    brothVisual?.ApplyFreshWater();
                    TryAdvanceTo(ChickenStockStateV2.WaterFilled);
                }
            }

            if (_state == ChickenStockStateV2.Cooking)
            {
                _cookElapsed += Time.deltaTime;
                float p = Mathf.Clamp01(_cookElapsed / Mathf.Max(0.1f, cookDuration));
                SetCookingProgress(p);
                if (_cookElapsed >= cookDuration)
                {
                    _cookElapsed = cookDuration;
                    SetCookingProgress(1f);
                    CompleteCooking();
                }
            }
        }

        public string GetStepHintText()=>GetStepHintText(true);

        internal string GetStepHintText(bool includeError)
        {
            if (includeError && HasActiveError) return _lastErrorMessage;

            switch (_state)
            {
                case ChickenStockStateV2.Empty:
                    return _faucetOpen ? $"正在加水 {WaterProgress:P0}" : "开店备汤：打开鸡汤机水龙头";
                case ChickenStockStateV2.WaterFilled:
                    return TrayClosed ? "打开整鸡备料盒" : "将整鸡放入汤槽";
                case ChickenStockStateV2.ChickenLoaded:
                    return infuser ? infuser.Hint : "装入姜、蒜和大葱";
                case ChickenStockStateV2.AromaticsPrepared:
                    return "将合盖的香料盒浸入水中";
                case ChickenStockStateV2.AromaticsPlaced:
                    return "按控制面板开机";
                case ChickenStockStateV2.PowerOn:
                    return "选择小火模式";
                case ChickenStockStateV2.SimmerModeSelected:
                    return "按控制面板开始熬制";
                case ChickenStockStateV2.Cooking:
                    return $"正在熬制鸡汤：{Mathf.RoundToInt(_cookingProgress * 100f)}%";
                case ChickenStockStateV2.StockReady:
                    return "鸡汤已完成";
                default:
                    return string.Empty;
            }
        }

        public event Action<string> OperationRejected;
        public event Action<string> EquipmentUsed;

        public void ShowError(string message)
        {
            OperationRejected?.Invoke(message);
            _lastErrorMessage = message;
            _errorMessageTimer = errorMessageDuration;
        }

        [SerializeField] private Transform prepLid;
        private bool trayOpen;
        public bool TrayClosed => prepLid && !trayOpen;

        public void OpenPrepTray()
        {
            if (!_isBusy && TrayClosed && _state == ChickenStockStateV2.WaterFilled)
                StartTrackedRoutine(OpenTrayRoutine());
        }

        private IEnumerator OpenTrayRoutine()
        {
            _isBusy = true;
            yield return TurnPrepLid(true);
            _isBusy = false;
            _activeRoutine = null;
        }

        private IEnumerator TurnPrepLid(bool open)
        {
            for (float t = 0; t < 1; t += Time.deltaTime / .36f)
            {
                prepLid.localRotation = Quaternion.Euler(-90 * Mathf.SmoothStep(0, 1, open ? t : 1 - t), 0, 0);
                yield return null;
            }
            prepLid.localRotation = Quaternion.Euler(open ? -90 : 0, 0, 0);
            trayOpen = open;
            EquipmentUsed?.Invoke(open?"打开备料盒":"合上备料盒");
        }

        public bool TryLoadChicken()
        {
            if (_isBusy) return false;
            if (_state != ChickenStockStateV2.WaterFilled)
            {
                ShowError(_state >= ChickenStockStateV2.ChickenLoaded ? "整鸡已放入" : "请先加水");
                return false;
            }

            StartTrackedRoutine(LoadChickenRoutine());
            return true;
        }

        public bool TryPrepareAromatics()
        {
            if (_isBusy) return false;
            if (_state < ChickenStockStateV2.ChickenLoaded)
            {
                ShowError("请先放入整鸡");
                return false;
            }

            if (_state != ChickenStockStateV2.ChickenLoaded)
            {
                ShowError(_state >= ChickenStockStateV2.AromaticsPrepared ? "香料已装入" : "请先装入香料");
                return false;
            }

            if (aromaticsIngredientSet != null) aromaticsIngredientSet.SetActive(true);
            TryAdvanceTo(ChickenStockStateV2.AromaticsPrepared);
            return true;
        }

        public bool TryPlaceBasket()
        {
            if (_isBusy) return false;
            if (_state < ChickenStockStateV2.AromaticsPrepared)
            {
                ShowError(_state < ChickenStockStateV2.ChickenLoaded ? "请先放入整鸡" : "请先装入香料");
                return false;
            }

            if (_state != ChickenStockStateV2.AromaticsPrepared)
            {
                ShowError("香料篮已放入");
                return false;
            }

            StartTrackedRoutine(PlaceBasketRoutine());
            return true;
        }

        /// <summary>V2 流程禁止提起香料篮。</summary>
        public bool TryLiftBasket()
        {
            ShowError("请保持香料篮在汤槽中");
            return false;
        }

        public bool TryToggleFaucet()
        {
            if (_isBusy) return false;

            if (_state != ChickenStockStateV2.Empty) return false;

            if (_faucetOpen)
            {
                _faucetOpen = false;
                EquipmentUsed?.Invoke("关闭鸡汤机水龙头");
                SetFaucetVisual(false);
                return true;
            }

            _faucetOpen = true;
            EquipmentUsed?.Invoke("打开鸡汤机水龙头");
            SetFaucetVisual(true);
            // 注水过程中保持清水视觉
            if (_waterProgress <= 0.001f)
            {
                brothVisual?.SetWaterVisible(true);
                brothVisual?.ApplyFreshWater();
            }

            return true;
        }

        public bool TryToggleLid()
        {
            if (_isBusy) return false;

            if (_state == ChickenStockStateV2.Cooking)
            {
                ShowError("请等待熬煮完成");
                return false;
            }

            if (_state < ChickenStockStateV2.AromaticsPlaced)
            {
                ShowError("请先加水、放鸡并浸入香料盒");
                return false;
            }

            if (_lidClosed)
            {
                if (_state == ChickenStockStateV2.StockReady ||
                    _state == ChickenStockStateV2.AromaticsPlaced ||
                    _state == ChickenStockStateV2.PowerOn ||
                    _state == ChickenStockStateV2.SimmerModeSelected)
                {
                    // 开机/选模式阶段已关盖则允许保持；完成后可打开检查
                    if (_state == ChickenStockStateV2.StockReady)
                    {
                        StartTrackedRoutine(MoveLidRoutine(close: false));
                        return true;
                    }

                    ShowError("锅盖已关闭");
                    return false;
                }
            }

            StartTrackedRoutine(MoveLidRoutine(close: !_lidClosed));
            return true;
        }

        public bool TryPowerOn()
        {
            if (_isBusy) return false;
            if (_state < ChickenStockStateV2.AromaticsPlaced)
            {
                if (_state == ChickenStockStateV2.Empty) ShowError("请先加水");
                else if (_state < ChickenStockStateV2.ChickenLoaded) ShowError("请先放入整鸡");
                else if (_state < ChickenStockStateV2.AromaticsPrepared) ShowError("请先装入香料");
                else if (_state < ChickenStockStateV2.AromaticsPlaced) ShowError("请先放入香料篮");
                else ShowError("请先加水、放鸡并浸入香料盒");
                return false;
            }

            if (_state != ChickenStockStateV2.AromaticsPlaced)
            {
                ShowError(_state > ChickenStockStateV2.AromaticsPlaced ? "已经开机" : "请先加水");
                return false;
            }

            SetPowerIndicator(true);
            SetHeatIndicator(false);
            SetPanelText($"开机  {targetTemperatureCelsius:0}C");
            TryAdvanceTo(ChickenStockStateV2.PowerOn);
            return true;
        }

        public bool TrySelectSimmerMode()
        {
            if (_isBusy) return false;
            if (_state < ChickenStockStateV2.PowerOn)
            {
                ShowError(_state < ChickenStockStateV2.WaterFilled ? "请先加水" : "请先开机");
                return false;
            }

            if (_state != ChickenStockStateV2.PowerOn)
            {
                ShowError(_state > ChickenStockStateV2.PowerOn ? "已选择小火模式" : "请先开机");
                return false;
            }

            SetPanelText($"小火  {targetTemperatureCelsius:0}C");
            TryAdvanceTo(ChickenStockStateV2.SimmerModeSelected);
            return true;
        }

        public bool TryStartCooking()
        {
            if (_isBusy) return false;

            if (_state == ChickenStockStateV2.Cooking)
            {
                ShowError("正在熬煮中");
                return false;
            }

            if (_state >= ChickenStockStateV2.StockReady)
            {
                ShowError("鸡汤已经完成");
                return false;
            }

            if (_state < ChickenStockStateV2.ChickenLoaded) { ShowError("请先放入整鸡"); return false; }
            if (_state < ChickenStockStateV2.AromaticsPrepared) { ShowError("请先装入香料"); return false; }
            if (_state < ChickenStockStateV2.AromaticsPlaced) { ShowError("请先放入香料篮"); return false; }
            if (_state < ChickenStockStateV2.WaterFilled) { ShowError("请先加水"); return false; }
            if (_state < ChickenStockStateV2.PowerOn) { ShowError("请先开机"); return false; }
            if (_state < ChickenStockStateV2.SimmerModeSelected) { ShowError("请先选择小火模式"); return false; }

            // 面板一键开始：若盖未关，先自动关盖再进入熬煮（避免卡在 Close Lid First）
            if (!_lidClosed)
            {
                StartTrackedRoutine(CloseLidThenStartCookingRoutine());
                return true;
            }

            BeginCookingNow();
            return true;
        }

        private void BeginCookingNow()
        {
            _cookElapsed = 0f;
            _completionFired = false;
            _isCooking = true;
            SetCookingProgress(0f);
            SetHeatIndicator(true);
            SetPanelText($"加热中  {targetTemperatureCelsius:0}C");
            TryAdvanceTo(ChickenStockStateV2.Cooking);
        }

        private IEnumerator CloseLidThenStartCookingRoutine()
        {
            _isBusy = true;
            if (lidPivot != null)
            {
                Quaternion start = lidPivot.localRotation;
                Quaternion end = Quaternion.Euler(lidClosedLocalEuler);
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / Mathf.Max(0.05f, lidMoveDuration);
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                    lidPivot.localRotation = Quaternion.Slerp(start, end, e);
                    yield return null;
                }

                lidPivot.localRotation = end;
            }

            _lidClosed = true;
            _isBusy = false;
            _activeRoutine = null;
            BeginCookingNow();
        }

        public void ResetTraining()
        {
            trayOpen = false;
            if (prepLid) prepLid.localRotation = Quaternion.identity;
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            if (_indicatorMpb == null || (wholeChicken != null && chickenLoadTarget != null && _chickenLoadWorldPos == Vector3.zero))
            {
                CacheTransforms();
            }

            _isBusy = false;
            _isCooking = false;
            _isStockReady = false;
            _faucetOpen = false;
            _lidClosed = false;
            _completionFired = false;
            _waterProgress = 0f;
            _cookElapsed = 0f;
            _cookingProgress = 0f;
            _lastErrorMessage = string.Empty;
            _errorMessageTimer = 0f;

            SetFaucetVisual(false);
            SetPowerIndicator(false);
            SetHeatIndicator(false);
            SetPanelText(string.Empty);
            ApplyWaterLevel(0f);
            brothVisual?.ResetVisuals();

            if (aromaticsIngredientSet != null) aromaticsIngredientSet.SetActive(false);

            if (wholeChicken != null)
            {
                wholeChicken.SetPositionAndRotation(_chickenStagingWorldPos, _chickenStagingWorldRot);
                wholeChicken.gameObject.SetActive(false);
            }

            // 初始香料篮在抬起位等待装入后放入；完成后保持浸泡，仅 Reset 时回到抬起位
            if (aromaticsBasketRoot != null && basketLiftTarget != null)
            {
                aromaticsBasketRoot.position = basketLiftTarget.position;
                aromaticsBasketRoot.rotation = basketLiftTarget.rotation;
            }

            if (lidPivot != null)
            {
                lidPivot.localRotation = Quaternion.Euler(lidOpenLocalEuler);
            }

            SetState(ChickenStockStateV2.Empty, force: true);
            OnTrainingReset?.Invoke();
        }

        private void CompleteCooking()
        {
            if (_completionFired) return;
            _completionFired = true;
            _isCooking = false;
            _isStockReady = true;
            SetCookingProgress(1f);
            brothVisual?.ApplyStockReady();
            SetHeatIndicator(false);
            SetPowerIndicator(true);
            SetPanelText("完成");
            SetState(ChickenStockStateV2.StockReady);
            OnStockReady?.Invoke();
            onStockReadyUnity?.Invoke();
        }

        /// <summary>
        /// 联调/自动化：跳过熬煮，直接标记 StockReady，供汤底工位读取真实 IsStockReady。
        /// 正式培训流程请走完整烹饪；本方法不替代门店工艺。
        /// </summary>
        public void DebugForceStockReady()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            _isBusy = false;
            _isCooking = false;
            _completionFired = false;
            ApplyWaterLevel(1f);
            CompleteCooking();
        }

        private void SetCookingProgress(float progress01)
        {
            progress01 = Mathf.Clamp01(progress01);
            if (Mathf.Abs(progress01 - _cookingProgress) < 0.00005f) return;
            _cookingProgress = progress01;
            brothVisual?.ApplyCookingProgress(_cookingProgress);
            OnCookingProgressChanged?.Invoke(_cookingProgress);
        }

        // 先垂直提离备料盒，再越过槽沿。香料盒绕开水龙头。
        private static Vector3 CarryAboveRim(Vector3 start, Vector3 end, float t, float height, float detour)
        {
            float travel = Mathf.InverseLerp(.27f, .68f, t);
            Vector3 pose = Vector3.Lerp(start, end, travel);
            pose.x -= detour * Mathf.Sin(Mathf.PI * travel);
            pose.y = t < .27f ? Mathf.Lerp(start.y, height, t / .27f)
                : Mathf.Lerp(height, end.y, Mathf.InverseLerp(.68f, 1f, t));
            return pose;
        }

        private IEnumerator LoadChickenRoutine()
        {
            _isBusy = true;
            if (TrayClosed) yield return TurnPrepLid(true);
            if (wholeChicken != null)
            {
                wholeChicken.gameObject.SetActive(true);
                Vector3 startPos = wholeChicken.position;
                Quaternion startRot = wholeChicken.rotation;
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / Mathf.Max(0.05f, chickenMoveDuration);
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                    wholeChicken.SetPositionAndRotation(
                        CarryAboveRim(startPos, _chickenLoadWorldPos, e, 1.196f, 0f),
                        Quaternion.Slerp(startRot, _chickenLoadWorldRot, e));
                    yield return null;
                }

                wholeChicken.SetPositionAndRotation(_chickenLoadWorldPos, _chickenLoadWorldRot);
            }

            if (prepLid && trayOpen) yield return TurnPrepLid(false);
            TryAdvanceTo(ChickenStockStateV2.ChickenLoaded);
            _isBusy = false;
            _activeRoutine = null;
        }

        private IEnumerator PlaceBasketRoutine()
        {
            _isBusy = true;
            if (aromaticsBasketRoot != null && basketRestAnchor != null)
            {
                Vector3 start = aromaticsBasketRoot.position;
                Quaternion startRot = aromaticsBasketRoot.rotation;
                Vector3 end = basketRestAnchor.position;
                Quaternion endRot = basketRestAnchor.rotation;
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / Mathf.Max(0.05f, basketMoveDuration);
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                    aromaticsBasketRoot.SetPositionAndRotation(
                        CarryAboveRim(start, end, e, 1.193f, .104f),
                        Quaternion.Slerp(startRot, endRot, e));
                    yield return null;
                }

                aromaticsBasketRoot.SetPositionAndRotation(end, endRot);
            }

            TryAdvanceTo(ChickenStockStateV2.AromaticsPlaced);
            _isBusy = false;
            _activeRoutine = null;
        }

        private IEnumerator MoveLidRoutine(bool close)
        {
            _isBusy = true;
            if (lidPivot != null)
            {
                Quaternion start = lidPivot.localRotation;
                Quaternion end = Quaternion.Euler(close ? lidClosedLocalEuler : lidOpenLocalEuler);
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / Mathf.Max(0.05f, lidMoveDuration);
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                    lidPivot.localRotation = Quaternion.Slerp(start, end, e);
                    yield return null;
                }

                lidPivot.localRotation = end;
            }

            _lidClosed = close;
            EquipmentUsed?.Invoke(close?"合上盖板":"取下盖板");
            _isBusy = false;
            _activeRoutine = null;
        }

        private void TryAdvanceTo(ChickenStockStateV2 next)
        {
            if (next == _state) return;
            if ((int)next != (int)_state + 1) return;
            SetState(next);
        }

        private void SetState(ChickenStockStateV2 next, bool force = false)
        {
            if (!force && next == _state) return;
            _state = next;
            if (_state == ChickenStockStateV2.StockReady) _isStockReady = true;
            OnStateChanged?.Invoke(_state);
            onStateChangedUnity?.Invoke(_state);
        }

        private void StartTrackedRoutine(IEnumerator routine)
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(routine);
        }

        private void CacheTransforms()
        {
            if (wholeChicken != null)
            {
                _chickenLoadWorldPos = chickenLoadTarget != null ? chickenLoadTarget.position : wholeChicken.position;
                _chickenLoadWorldRot = chickenLoadTarget != null ? chickenLoadTarget.rotation : wholeChicken.rotation;
                if (chickenStagingPoint != null)
                {
                    _chickenStagingWorldPos = chickenStagingPoint.position;
                    _chickenStagingWorldRot = chickenStagingPoint.rotation;
                }
                else
                {
                    _chickenStagingWorldPos = _chickenLoadWorldPos + new Vector3(-0.55f, 0.05f, 0.25f);
                    _chickenStagingWorldRot = _chickenLoadWorldRot;
                }
            }

            if (brothVolume != null)
            {
                Vector3 scale = brothVolume.localScale;
                Vector3 pos = brothVolume.localPosition;

                // 若上次错误缓存把 XZ 写成 0，回退到 Inspector 中的满水位尺寸
                if (Mathf.Abs(scale.x) < 0.01f || Mathf.Abs(scale.z) < 0.01f)
                {
                    scale = new Vector3(filledVolumeScaleXZ.x, Mathf.Max(scale.y, filledVolumeScaleY), filledVolumeScaleXZ.y);
                    pos = volumeFilledLocalPosition;
                    brothVolume.localScale = scale;
                    brothVolume.localPosition = pos;
                }
                else
                {
                    filledVolumeScaleXZ = new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
                    if (Mathf.Abs(pos.x) > 0.01f || Mathf.Abs(pos.z) > 0.01f)
                    {
                        volumeFilledLocalPosition = new Vector3(pos.x, pos.y, pos.z);
                    }
                }

                _brothVolumeBaseLocalPos = volumeFilledLocalPosition;
                _brothVolumeBaseLocalScale = new Vector3(filledVolumeScaleXZ.x, Mathf.Max(filledVolumeScaleY, 0.01f), filledVolumeScaleXZ.y);
                if (filledVolumeScaleY <= 0.001f)
                {
                    filledVolumeScaleY = Mathf.Max(0.01f, Mathf.Abs(scale.y));
                    _brothVolumeBaseLocalScale.y = filledVolumeScaleY;
                }
            }

            if (brothSurface != null)
            {
                Vector3 scale = brothSurface.localScale;
                Vector3 pos = brothSurface.localPosition;

                if (Mathf.Abs(scale.x) < 0.01f || Mathf.Abs(scale.z) < 0.01f)
                {
                    scale = new Vector3(filledSurfaceScaleXZ.x, Mathf.Max(surfaceThickness, 0.001f), filledSurfaceScaleXZ.y);
                    pos = surfaceFilledLocalPosition;
                    brothSurface.localScale = scale;
                    brothSurface.localPosition = pos;
                }
                else
                {
                    filledSurfaceScaleXZ = new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
                    if (Mathf.Abs(pos.x) > 0.01f || Mathf.Abs(pos.z) > 0.01f)
                    {
                        surfaceFilledLocalPosition = new Vector3(pos.x, filledSurfaceLocalY > 0.01f ? filledSurfaceLocalY : pos.y, pos.z);
                    }
                }

                _brothSurfaceBaseLocalPos = surfaceFilledLocalPosition;
                _brothSurfaceBaseLocalScale = new Vector3(
                    filledSurfaceScaleXZ.x,
                    Mathf.Max(surfaceThickness, 0.001f),
                    filledSurfaceScaleXZ.y);

                if (Mathf.Abs(filledSurfaceLocalY - emptySurfaceLocalY) < 0.0001f)
                {
                    filledSurfaceLocalY = _brothSurfaceBaseLocalPos.y;
                    emptySurfaceLocalY = filledSurfaceLocalY - 0.06f;
                }
            }

            _indicatorMpb = new MaterialPropertyBlock();
        }

        private void ApplyInitialVisuals()
        {
            if (aromaticsIngredientSet != null) aromaticsIngredientSet.SetActive(false);
            if (wholeChicken != null)
            {
                wholeChicken.SetPositionAndRotation(_chickenStagingWorldPos, _chickenStagingWorldRot);
                wholeChicken.gameObject.SetActive(false);
            }

            if (aromaticsBasketRoot != null && basketLiftTarget != null)
            {
                aromaticsBasketRoot.position = basketLiftTarget.position;
                aromaticsBasketRoot.rotation = basketLiftTarget.rotation;
            }

            if (lidPivot != null) lidPivot.localRotation = Quaternion.Euler(lidOpenLocalEuler);
            ApplyWaterLevel(0f);
            SetFaucetVisual(false);
            SetPowerIndicator(false);
            SetHeatIndicator(false);
            SetPanelText(string.Empty);
            brothVisual?.ResetVisuals();
        }

        private void ApplyWaterLevel(float progress01)
        {
            progress01 = Mathf.Clamp01(progress01);
            // 水龙头开着时即使水位极低也保持可见，避免“有水流却看起来完全没水”
            bool visible = progress01 > 0.001f || _faucetOpen;

            float xzX = Mathf.Max(0.05f, filledVolumeScaleXZ.x);
            float xzZ = Mathf.Max(0.05f, filledVolumeScaleXZ.y);
            float fullH = Mathf.Max(0.05f, filledVolumeScaleY);
            float emptyH = Mathf.Clamp(emptyVolumeScaleY, 0.02f, fullH * 0.35f);

            Vector3 fullCenter = volumeFilledLocalPosition;
            float bottomY = fullCenter.y - fullH * 0.5f;
            float topY = fullCenter.y + fullH * 0.5f;
            if (fittedWell is Bounds well)
            {
                bottomY=well.min.y;
                fullH=well.size.y;
                fullCenter=well.center;
                xzX=well.size.x;
                xzZ=well.size.z;
            }
            else if (useWorldSpaceWaterAnchors)
            {
                if (TryResolveVisualTankCavity(out Bounds cavity))
                {
                    bottomY = cavity.min.y;
                    topY = cavity.max.y;
                    fullCenter = cavity.center;
                    // 限制在内胆，而非整机外壳。防止液体从水龙头底座或盖板后面穿出。
                    var basin = GameObject.Find("CookingTank");
                    var liner = basin ? basin.transform.Find("part_10")?.GetComponent<MeshRenderer>() : null;
                    if (liner && liner.bounds.size.z > .4f)
                    {
                        fullCenter.x = liner.bounds.center.x;
                        fullCenter.z = liner.bounds.center.z - .055f;
                        bottomY = liner.bounds.min.y + .006f;
                        topY = liner.bounds.max.y - .046f;
                    }
                    fullH = Mathf.Max(.08f, topY - bottomY);
                    xzX = Mathf.Clamp(cavity.size.x,.20f,.398f);
                    xzZ = Mathf.Clamp(cavity.size.z,.20f,.566f);
                }
                else
                {
                    ResolveWaterVerticalRange(out bottomY, out topY, out fullCenter);
                    fullH = Mathf.Max(0.16f, topY - bottomY);
                    var tankGo = GameObject.Find("CookingTank_Collider");
                    var col = tankGo != null ? tankGo.GetComponent<Collider>() : null;
                    if (col != null)
                    {
                        xzX = Mathf.Max(0.2f, col.bounds.size.x * 0.96f);
                        xzZ = Mathf.Max(0.2f, col.bounds.size.z * 0.96f);
                        fullCenter.x = col.bounds.center.x;
                        fullCenter.z = col.bounds.center.z;
                        bottomY = col.bounds.min.y + 0.012f;
                        topY = Mathf.Max(bottomY + 0.16f, col.bounds.max.y - 0.025f);
                        fullH = Mathf.Max(0.16f, topY - bottomY);
                    }
                }
            }

            if (brothVolume != null)
            {
                if (brothVolume.gameObject.activeSelf != visible) brothVolume.gameObject.SetActive(visible);
                float yScale = Mathf.Lerp(emptyH, fullH, progress01);
                float yCenter = bottomY + yScale * 0.5f;
                brothVolume.position = new Vector3(fullCenter.x, yCenter, fullCenter.z);
                brothVolume.rotation = Quaternion.identity;
                brothVolume.localScale = new Vector3(xzX, yScale, xzZ);
            }

            if (brothSurface != null)
            {
                if (brothSurface.gameObject.activeSelf != visible) brothSurface.gameObject.SetActive(visible);
                float y = bottomY + Mathf.Lerp(emptyH, fullH, progress01);
                float thickness = Mathf.Max(0.008f, surfaceThickness);
                brothSurface.position = new Vector3(fullCenter.x, y, fullCenter.z);
                brothSurface.rotation = Quaternion.identity;
                brothSurface.localScale = new Vector3(
                    Mathf.Max(0.05f, xzX * 1.01f),
                    thickness,
                    Mathf.Max(0.05f, xzZ * 1.01f));
            }

            if (visible && brothVisual != null)
            {
                brothVisual.SetWaterVisible(true);
                if (_state <= ChickenStockStateV2.SimmerModeSelected && !_isCooking)
                {
                    brothVisual.ApplyFreshWater();
                }

                brothVisual.SnapEffectsToSurface(brothSurface != null ? brothSurface.position : fullCenter);
            }
            else if (!visible)
            {
                brothVisual?.SetWaterVisible(false);
            }
        }

        private void SetFaucetVisual(bool active)
        {
            if (waterStreamVisual != null) waterStreamVisual.SetActive(active);
            if (waterStreamParticles != null)
            {
                if (active) waterStreamParticles.Play();
                else waterStreamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void SetPowerIndicator(bool on) => SetIndicator(powerIndicatorRenderer, on ? powerOnColor : indicatorOffColor);
        private void SetHeatIndicator(bool on) => SetIndicator(heatIndicatorRenderer, on ? heatOnColor : indicatorOffColor);

        private void SetIndicator(Renderer rend, Color c)
        {
            if (rend == null) return;
            if (_indicatorMpb == null) _indicatorMpb = new MaterialPropertyBlock();
            rend.GetPropertyBlock(_indicatorMpb);
            _indicatorMpb.SetColor(ColorId, c);
            _indicatorMpb.SetColor(ColorIdLegacy, c);
            rend.SetPropertyBlock(_indicatorMpb);
        }

        private void SetPanelText(string text)
        {
            if (panelDisplay == null) return;
            if (panelDisplay.displayRoot != null)
            {
                bool on = !string.IsNullOrEmpty(text);
                if (panelDisplay.displayRoot.activeSelf != on) panelDisplay.displayRoot.SetActive(on);
            }

            if (panelDisplay.statusText != null) panelDisplay.statusText.text = text ?? string.Empty;
        }
    }
}
