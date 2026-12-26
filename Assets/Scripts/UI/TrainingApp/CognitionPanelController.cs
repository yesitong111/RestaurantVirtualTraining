using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 食材/设备认知面板：分类按钮、条目列表、中文说明、现有 Prefab 预览。
    /// 挂在 Panel_IngredientKnowledge 或 TrainingUI 根上，运行时自建子 UI。
    /// </summary>
    public class CognitionPanelController : MonoBehaviour
    {
        [SerializeField] private CognitionCatalog catalog;
        [SerializeField] private Transform knowledgeCard;
        [SerializeField] private TMP_FontAsset chineseFont;
        [SerializeField] private float previewYawSpeed = 35f;

        private readonly List<CognitionEntry> _entries = new List<CognitionEntry>();
        private CognitionCategory _category = CognitionCategory.Ingredient;
        private int _selectedIndex;

        private RectTransform _rootUi;
        private TMP_Text _title;
        private TMP_Text _detail;
        private Transform _itemButtonRoot;
        private RawImage _previewImage;
        private Button _tabIngredient;
        private Button _tabEquipment;
        private readonly List<Button> _itemButtons = new List<Button>();

        private RenderTexture _rt;
        private Camera _previewCam;
        private Transform _previewPivot;
        private GameObject _previewInstance;
        private bool _built;
        private readonly HashSet<CognitionEntry> viewed = new HashSet<CognitionEntry>();
        public int ViewedCount => viewed.Count;
        public int EntryCount => _entries.Count;

        private void Awake()
        {
            EnsureCatalog();
            TryResolveFont();
        }

        private void OnEnable()
        {
            viewed.Clear();
            EnsureCatalog();
            EnsureUi();
            SelectCategory(CognitionCategory.Ingredient, force: true);
        }

        private void OnDisable()
        {
            ClearPreviewInstance();
        }

        private void OnDestroy()
        {
            ClearPreviewInstance();
            if (_previewCam != null)
            {
                Destroy(_previewCam.gameObject);
                _previewCam = null;
            }

            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
                _rt = null;
            }
        }

        private void Update()
        {
            if (_previewPivot != null && _previewInstance != null)
                _previewPivot.Rotate(0f, previewYawSpeed * Time.unscaledDeltaTime, 0f, Space.World);
        }

        private void EnsureCatalog()
        {
            _entries.Clear();
            if (catalog != null && catalog.entries != null && catalog.entries.Count > 0)
                _entries.AddRange(catalog.entries);
            else
                _entries.AddRange(CognitionCatalog.CreateDefaultEntries());

            ResolvePrefabRefs();
        }

        private void ResolvePrefabRefs()
        {
#if UNITY_EDITOR
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.previewPrefab != null) continue;
                if (string.IsNullOrEmpty(e.prefabAssetPath)) continue;
                e.previewPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(e.prefabAssetPath);
            }
#endif
        }

        private void TryResolveFont()
        {
            if (chineseFont != null) return;
            var tmps = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < tmps.Length; i++)
            {
                if (tmps[i] != null && tmps[i].font != null)
                {
                    chineseFont = tmps[i].font;
                    break;
                }
            }
        }

        private void EnsureUi()
        {
            if (_built) return;

            if (knowledgeCard == null)
            {
                var card = transform.Find("KnowledgeCard");
                if (card == null)
                {
                    var panel = GameObject.Find("Panel_IngredientKnowledge");
                    if (panel != null) card = panel.transform.Find("KnowledgeCard");
                }

                knowledgeCard = card != null ? card : transform;
            }

            // 隐藏旧静态正文，避免叠字
            var oldBody = knowledgeCard.Find("Body");
            if (oldBody != null) oldBody.gameObject.SetActive(false);

            _title = knowledgeCard.Find("Title")?.GetComponent<TMP_Text>();
            if (_title != null) _title.text = "食材与设备认知";

            _rootUi = CreateRect("CognitionRuntimeRoot", knowledgeCard as RectTransform ?? knowledgeCard.GetComponent<RectTransform>(),
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.86f));

            var tabBar = CreateRect("TabBar", _rootUi, new Vector2(0f, 0.9f), new Vector2(1f, 1f));
            _tabIngredient = CreateTextButton(tabBar, "Tab_Ingredient", "食材", new Vector2(0f, 0f), new Vector2(0.48f, 1f),
                () => SelectCategory(CognitionCategory.Ingredient));
            _tabEquipment = CreateTextButton(tabBar, "Tab_Equipment", "设备", new Vector2(0.52f, 0f), new Vector2(1f, 1f),
                () => SelectCategory(CognitionCategory.Equipment));

            var listArea = CreateRect("ItemList", _rootUi, new Vector2(0f, 0f), new Vector2(0.34f, 0.88f));
            var listBg = listArea.gameObject.AddComponent<Image>();
            listBg.color = new Color(0.08f, 0.1f, 0.12f, 0.85f);
            _itemButtonRoot = listArea;

            var previewArea = CreateRect("PreviewArea", _rootUi, new Vector2(0.36f, 0.42f), new Vector2(1f, 0.88f));
            var previewBg = previewArea.gameObject.AddComponent<Image>();
            previewBg.color = new Color(0.05f, 0.07f, 0.09f, 0.9f);
            _previewImage = new GameObject("PreviewRaw", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage))
                .GetComponent<RawImage>();
            var previewRt = _previewImage.rectTransform;
            previewRt.SetParent(previewArea, false);
            Stretch(previewRt, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            _previewImage.color = Color.white;

            var detailArea = CreateRect("DetailArea", _rootUi, new Vector2(0.36f, 0f), new Vector2(1f, 0.4f));
            _detail = CreateTmp(detailArea, "DetailText", 18f, TextAlignmentOptions.TopLeft);
            Stretch(_detail.rectTransform, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f));
            _detail.color = new Color(0.82f, 0.88f, 0.92f, 1f);
            _detail.enableWordWrapping = true;
            _detail.overflowMode = TextOverflowModes.Overflow;

            EnsurePreviewCamera();
            _built = true;
        }

        private void EnsurePreviewCamera()
        {
            if (_previewCam != null) return;
            _rt = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            _rt.Create();
            if (_previewImage != null) _previewImage.texture = _rt;

            var camGo = new GameObject("CognitionPreviewCamera");
            DontDestroyOnLoad(camGo);
            camGo.hideFlags = HideFlags.HideAndDontSave;
            camGo.transform.position = new Vector3(250f, 80f, 250f);
            _previewCam = camGo.AddComponent<Camera>();
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = new Color(0.12f, 0.14f, 0.16f, 1f);
            _previewCam.orthographic = false;
            _previewCam.fieldOfView = 35f;
            _previewCam.nearClipPlane = 0.05f;
            _previewCam.farClipPlane = 20f;
            _previewCam.targetTexture = _rt;
            _previewCam.depth = -100;
            _previewCam.cullingMask = ~0;
            _previewCam.enabled = true;

            var pivotGo = new GameObject("CognitionPreviewPivot");
            pivotGo.hideFlags = HideFlags.HideAndDontSave;
            pivotGo.transform.SetParent(camGo.transform, false);
            pivotGo.transform.localPosition = new Vector3(0f, 0f, 2.2f);
            _previewPivot = pivotGo.transform;
        }

        private void SelectCategory(CognitionCategory category, bool force = false)
        {
            if (!force && _category == category && _itemButtons.Count > 0)
                return;
            _category = category;
            RebuildItemButtons();
            HighlightTabs();
            SelectItem(0);
        }

        private void HighlightTabs()
        {
            SetTabVisual(_tabIngredient, _category == CognitionCategory.Ingredient);
            SetTabVisual(_tabEquipment, _category == CognitionCategory.Equipment);
        }

        private static void SetTabVisual(Button button, bool on)
        {
            if (button == null) return;
            var img = button.GetComponent<Image>();
            if (img != null)
                img.color = on ? new Color(0.22f, 0.45f, 0.55f, 1f) : new Color(0.16f, 0.2f, 0.24f, 1f);
        }

        private void RebuildItemButtons()
        {
            for (int i = _itemButtonRoot.childCount - 1; i >= 0; i--)
                Destroy(_itemButtonRoot.GetChild(i).gameObject);
            _itemButtons.Clear();

            var filtered = new List<CognitionEntry>();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].category == _category)
                    filtered.Add(_entries[i]);
            }

            float rowH = 1f / Mathf.Max(1, filtered.Count);
            for (int i = 0; i < filtered.Count; i++)
            {
                int captured = i;
                float yMax = 1f - i * rowH;
                float yMin = 1f - (i + 1) * rowH;
                var btn = CreateTextButton(_itemButtonRoot as RectTransform, "Item_" + filtered[i].id,
                    filtered[i].displayName, new Vector2(0.02f, yMin + 0.01f), new Vector2(0.98f, yMax - 0.01f),
                    () => SelectItem(captured));
                _itemButtons.Add(btn);
            }

            // stash filtered onto buttons via name order — SelectItem uses filtered by rebuild
            _filteredCache = filtered;
        }

        private List<CognitionEntry> _filteredCache = new List<CognitionEntry>();

        private void SelectItem(int index)
        {
            if (_filteredCache == null || _filteredCache.Count == 0)
            {
                if (_detail != null) _detail.text = "暂无条目。";
                ClearPreviewInstance();
                return;
            }

            _selectedIndex = Mathf.Clamp(index, 0, _filteredCache.Count - 1);
            var entry = _filteredCache[_selectedIndex];
            viewed.Add(entry);
            if (_title) _title.text = $"食材与设备认知  {ViewedCount}/{EntryCount}";
            if (_detail != null)
            {
                _detail.text =
                    $"【{entry.displayName}】\n\n{entry.description}\n\n操作提示：\n{entry.usageHint}";
            }

            for (int i = 0; i < _itemButtons.Count; i++)
                SetTabVisual(_itemButtons[i], i == _selectedIndex);

            ShowPreview(entry);
        }

        private void ShowPreview(CognitionEntry entry)
        {
            ClearPreviewInstance();
            EnsurePreviewCamera();
            if (entry == null || entry.previewPrefab == null)
            {
                if (_previewImage != null) _previewImage.enabled = entry?.previewPrefab != null;
                // 设备无 Prefab：显示占位立方体
                if (entry != null && entry.category == CognitionCategory.Equipment)
                {
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = "EquipmentPlaceholder";
                    cube.transform.SetParent(_previewPivot, false);
                    cube.transform.localPosition = Vector3.zero;
                    cube.transform.localScale = Vector3.one * 0.55f;
                    var col = cube.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    _previewInstance = cube;
                    FramePreview();
                    if (_previewImage != null) _previewImage.enabled = true;
                }
                else if (_previewImage != null)
                {
                    _previewImage.enabled = false;
                }

                return;
            }

            _previewInstance = Instantiate(entry.previewPrefab, _previewPivot);
            _previewInstance.name = "Preview_" + entry.id;
            _previewInstance.hideFlags = HideFlags.DontSave;
            StripGameplay(_previewInstance);
            FramePreview();
            if (_previewImage != null) _previewImage.enabled = true;
        }

        private void FramePreview()
        {
            if (_previewInstance == null || _previewCam == null) return;
            _previewInstance.transform.localPosition = Vector3.zero;
            _previewInstance.transform.localRotation = Quaternion.identity;

            var renderers = _previewInstance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                _previewInstance.transform.localScale = Vector3.one;
                return;
            }

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float size = Mathf.Max(0.05f, b.extents.magnitude);
            float scale = 0.9f / size;
            _previewInstance.transform.localScale = Vector3.one * scale;
            // 重新居中到 pivot
            renderers = _previewInstance.GetComponentsInChildren<Renderer>();
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            Vector3 worldCenter = b.center;
            Vector3 delta = _previewPivot.position - worldCenter;
            _previewInstance.transform.position += delta;
            _previewCam.transform.LookAt(_previewPivot.position);
        }

        private static void StripGameplay(GameObject go)
        {
            var behaviours = go.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] == null) continue;
                // 保留渲染相关；去掉交互/训练逻辑
                var t = behaviours[i].GetType();
                if (t.Namespace != null && t.Namespace.StartsWith("RestaurantVirtualTraining"))
                    Destroy(behaviours[i]);
            }

            var cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Destroy(cols[i]);
            var rbs = go.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rbs.Length; i++) Destroy(rbs[i]);
        }

        private void ClearPreviewInstance()
        {
            if (_previewInstance != null)
            {
                Destroy(_previewInstance);
                _previewInstance = null;
            }
        }

        private RectTransform CreateRect(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Stretch(rt, anchorMin, anchorMax);
            return rt;
        }

        private static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.anchoredPosition = Vector2.zero;
        }

        private Button CreateTextButton(RectTransform parent, string name, string label, Vector2 min, Vector2 max,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Stretch(rt, min, max);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.16f, 0.2f, 0.24f, 1f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            var text = CreateTmp(rt, "Label", 18f, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.9f));
            text.text = label;
            text.raycastTarget = false;
            return btn;
        }

        private TMP_Text CreateTmp(Transform parent, string name, float size, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var tmp = go.GetComponent<TextMeshProUGUI>();
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            if (chineseFont != null) tmp.font = chineseFont;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
