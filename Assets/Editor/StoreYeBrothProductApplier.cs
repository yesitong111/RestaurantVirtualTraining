#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.UI.TrainingApp;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// 见青 broth 产品层：熟鸡块、香料盒铰链、料包撕口、锅内配菜/双碗变体、UGUI+TMP 操作面板。
    /// 表现物挂在 YeBroth_Presentation（受保护根外），仅禁用旧 MeshRenderer，不改 TRS/Collider/父子/FSM。
    /// </summary>
    public static class StoreYeBrothProductApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string DirYe = "Assets/Art/Models/Food/YeBroth";
        const string ChickenFbx = DirYe + "/CookedChickenChunks.fbx";
        const string AromaticFbx = DirYe + "/AromaticBox_Hinged.fbx";
        const string PackOrigFbx = DirYe + "/SeasoningSachet_Original.fbx";
        const string PackTomatoFbx = DirYe + "/SeasoningSachet_Tomato.fbx";
        const string PackSpicyFbx = DirYe + "/SeasoningSachet_Spicy.fbx";
        const string GreensFbx = DirYe + "/Topping_Greens.fbx";
        const string WoodEarFbx = DirYe + "/Topping_WoodEar.fbx";
        const string QuailEggFbx = DirYe + "/Topping_QuailEgg.fbx";
        const string TomatoFbx = DirYe + "/Topping_TomatoSlices.fbx";
        const string BeefFbx = DirYe + "/Meat_BeefSlices.fbx";
        const string BowlTomatoFbx = DirYe + "/NoodleBowl_Tomato.fbx";
        const string BowlChickenFbx = DirYe + "/NoodleBowl_Chicken.fbx";

        static readonly string[] ProtectedRoots =
        {
            "NoodleBoiler_AxisCorrected_TEST",
            "ServingBowl_Root",
            "ChickenBrothMachine",
            "BrothPot_Station",
            "BrothLadle_Station",
            "SeasoningPacks",
            "SharedToppingsStation",
            "MeatChoices",
            "WorkflowIntegration_Skeleton",
            "ChickenStock_GateSkeleton"
        };

        [MenuItem("RestaurantVirtualTraining/Store/Ye Broth Product Apply")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("YeBrothProduct");
            var before = CaptureProtected();

            var old = FindByName("YeBroth_Presentation");
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject("YeBroth_Presentation");
            root.transform.SetParent(null, false);

            report.AppendLine(ApplyChicken(root.transform));
            report.AppendLine(ApplyAromaticBox(root.transform));
            report.AppendLine(ApplySeasoningPacks(root.transform));
            report.AppendLine(ApplyPotAndShowcase(root.transform));
            report.AppendLine(ApplyProductPanel());
            report.AppendLine(EnsureStepVisibility(root.transform));

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string ApplyChicken(Transform root)
        {
            var whole = FindByName("WholeChicken_Blockout_01");
            if (whole != null) EnableRenderers(whole);

            // 锅内装鸡点（不跟 staging，避免穿侧板）
            var load = FindByName("ChickenLoadTarget");
            if (load == null) return "chicken: MISS ChickenLoadTarget";

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChickenFbx);
            if (prefab == null) return "chicken: MISS " + ChickenFbx;

            var holder = new GameObject("Visual_CookedChickenChunks");
            holder.transform.SetParent(root, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(holder.transform, false);
            inst.name = "CookedChickenChunks";
            StripColliders(holder);
            FitLocal(holder.transform, inst.transform, 0.16f);
            PaintYeBroth(holder.transform);

            var follow = holder.AddComponent<YeBrothFollowVisual>();
            // 跟随锅内装鸡点；显隐由 YeBrothStepVisibility 按状态门控，Empty 不提前出现
            follow.Configure(load.transform, new Vector3(0f, 0.015f, 0.02f), Vector3.zero, false, false);
            follow.SnapNow();
            holder.SetActive(false);
            return "chicken: cut chunks in pot at ChickenLoadTarget";
        }

        static string ApplyAromaticBox(Transform root)
        {
            var block = FindByName("AromaticsIngredientSet_Blockout");
            if (block != null) DisableRenderers(block);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AromaticFbx);
            if (prefab == null) return "aromatic: MISS " + AromaticFbx;

            // Follow basket root (always active) so the hinged box stays visible at the machine.
            var basket = FindByName("AromaticsBasket_Root");
            Transform followT = basket != null ? basket.transform : (block != null ? block.transform : null);
            if (followT == null) return "aromatic: MISS follow target";

            var holder = new GameObject("Visual_AromaticBox_Hinged");
            holder.transform.SetParent(root, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(holder.transform, false);
            inst.name = "AromaticBox_Hinged";
            StripColliders(holder);
            FitLocal(holder.transform, inst.transform, 0.18f);
            PaintYeBroth(holder.transform);
            EnlargeAromatics(holder.transform);

            var hinge = FindChildRecursive(holder.transform, "Lid_Hinge");
            if (hinge != null) hinge.localRotation = Quaternion.Euler(-110f, 0f, 0f);
            var presenter = holder.AddComponent<AromaticBoxHingePresenter>();
            var stock = Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            presenter.Configure(stock, hinge);

            var follow = holder.AddComponent<YeBrothFollowVisual>();
            // 放到鸡汤锅槽外侧台面，避免盒子坐进汤槽挡住鸡块
            var machine = FindByName("ChickenBrothMachine");
            Transform hideFollow = machine != null ? machine.transform : followT;
            // FBX 轴向：沿用此前篮筐 270/180，使盒口朝上、盖子铰链可掀
            follow.ConfigureWorldPose(hideFollow, new Vector3(2.48f, 1.130f, -0.48f), new Vector3(270f, 180f, 0f), false);
            follow.SnapNow();
            holder.SetActive(false);
            return "aromatic: hinged box on side counter + scallion/ginger/garlic";
        }

        static string ApplySeasoningPacks(Transform root)
        {
            var broth = Object.FindAnyObjectByType<BrothPreparationController>();
            int n = 0;
            n += WirePack(root, "SeasoningPack_Original", PackOrigFbx, BrothFlavorType.Original, broth);
            n += WirePack(root, "SeasoningPack_Tomato", PackTomatoFbx, BrothFlavorType.Tomato, broth);
            n += WirePack(root, "SeasoningPack_Spicy", PackSpicyFbx, BrothFlavorType.Spicy, broth);
            return "packs: tear presenters x" + n;
        }

        static int WirePack(Transform root, string packName, string fbxPath, BrothFlavorType flavor, BrothPreparationController broth)
        {
            var pack = FindByName(packName);
            if (pack == null) return 0;

            // hide old model renderers only
            foreach (var t in pack.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains("Model") || t.name.StartsWith("Visual_Seasoning"))
                    DisableRenderers(t.gameObject);
            }
            // also disable direct mesh children that look like blockout
            foreach (var r in pack.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.transform == pack.transform) continue;
                if (r.transform.parent != null && r.transform.parent.name == packName)
                    r.enabled = false;
                if (r.name.Contains("Model") || r.name.Contains("Visual_"))
                    r.enabled = false;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab == null) return 0;

            var holder = new GameObject("Visual_" + packName + "_Sachet");
            holder.transform.SetParent(root, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(holder.transform, false);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            StripColliders(holder);
            // 方便面酱包体量（约 12cm）
            FitLocal(holder.transform, inst.transform, 0.11f);
            PaintYeBroth(holder.transform);
            ApplyPackLabel(holder.transform, flavor);
            AttachPackCaption(holder.transform, flavor);

            var flap = FindChildRecursive(holder.transform, "TearFlap_Hinge");
            var contentRoot = FindChildRecursive(holder.transform, "Pack_Content");
            GameObject contentGo = contentRoot != null ? contentRoot.gameObject : null;
            if (contentGo == null)
            {
                contentGo = new GameObject("Pack_ContentReveal");
                contentGo.transform.SetParent(holder.transform, false);
                contentGo.SetActive(false);
            }
            else contentGo.SetActive(false);

            var tear = holder.AddComponent<SeasoningPackTearPresenter>();
            tear.Configure(flap, contentGo, broth);

            var follow = holder.AddComponent<YeBrothFollowVisual>();
            // 略抬高，避免贴进台面/设备
            // 标签朝向镜头（相机通常从 -Z 看向台面）
            follow.Configure(pack.transform, new Vector3(0f, 0.012f, 0f), new Vector3(-18f, 180f, 0f), false, false);
            follow.SnapNow();

            var interactable = pack.GetComponent<BrothSeasoningPackInteractable>();
            if (interactable != null)
            {
                var so = new SerializedObject(interactable);
                so.FindProperty("tearPresenter").objectReferenceValue = tear;
                if (so.FindProperty("controller") != null && so.FindProperty("controller").objectReferenceValue == null)
                    so.FindProperty("controller").objectReferenceValue = broth;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return 1;
        }

        static string ApplyPotAndShowcase(Transform root)
        {
            var potVis = Object.FindAnyObjectByType<BrothPotVisualController>();
            var potStation = FindByName("BrothPot_Station");
            Transform potAnchor = potStation != null ? potStation.transform : root;

            string[] hideNames =
            {
                "Topping_Greens", "Topping_Tomato", "Topping_QuailEgg", "Topping_WoodEar",
                "Visual_MeatSlice_Beef", "Visual_MeatSlice_Pork", "Visual_MeatSlice_Chicken",
                "Meat_Chicken"
            };
            foreach (var n in hideNames)
            {
                var go = FindByName(n);
                if (go != null) DisableRenderers(go);
            }

            var potRoot = new GameObject("Visual_PotIngredients");
            potRoot.transform.SetParent(root, false);
            var follow = potRoot.AddComponent<YeBrothFollowVisual>();
            follow.Configure(potAnchor, new Vector3(0f, 0.14f, 0f), Vector3.zero, false, false);
            follow.SnapNow();

            GameObject greens = SpawnYeFbx(potRoot.transform, GreensFbx, "Topping_Greens_Ye", new Vector3(-0.07f, 0.01f, 0.03f), 0.11f);
            if (greens != null) greens.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
            GameObject tomato = SpawnYeFbx(potRoot.transform, TomatoFbx, "Topping_Tomato_Ye", new Vector3(0.07f, 0.01f, 0.02f), 0.10f);
            if (tomato != null) tomato.transform.localRotation = Quaternion.Euler(90f, 18f, 0f);
            GameObject quail = SpawnYeFbx(potRoot.transform, QuailEggFbx, "Topping_QuailEgg_Ye", new Vector3(0.00f, 0.012f, -0.05f), 0.05f);
            GameObject wood = SpawnYeFbx(potRoot.transform, WoodEarFbx, "Topping_WoodEar_Ye", new Vector3(-0.03f, 0.012f, -0.04f), 0.10f);
            GameObject beef = SpawnYeFbx(potRoot.transform, BeefFbx, "Meat_Beef_Ye", new Vector3(0.04f, 0.014f, 0.05f), 0.08f);
            GameObject pork = MakeReadableTopping(potRoot.transform, "Meat_Pork_Ye", new Vector3(0.05f, 0.03f, 0.06f), new Color(0.85f, 0.55f, 0.50f), PrimitiveType.Cube, 0.06f);
            if (pork != null) pork.transform.localScale = new Vector3(0.07f, 0.015f, 0.045f);
            GameObject chicken = SpawnYeFbx(potRoot.transform, ChickenFbx, "Meat_Chicken_Ye", new Vector3(0.04f, 0.014f, 0.05f), 0.07f);

            foreach (var g in new[] { greens, tomato, quail, wood, beef, pork, chicken })
                if (g != null) g.SetActive(false);

            if (potVis != null)
            {
                var so = new SerializedObject(potVis);
                Assign(so, "greensVisual", greens);
                Assign(so, "tomatoVisual", tomato);
                Assign(so, "quailEggVisual", quail);
                Assign(so, "woodEarVisual", wood);
                Assign(so, "beefVisual", beef);
                Assign(so, "porkVisual", pork);
                Assign(so, "chickenVisual", chicken);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 成品展示碗默认隐藏，禁止钉在玻璃前常亮；落点跟随出餐碗锚点，仅作收纳
            var show = new GameObject("Visual_BowlVariants");
            show.transform.SetParent(root, false);
            var serving = FindByName("ServingBowl_Root");
            if (serving != null)
                show.transform.position = serving.transform.position + new Vector3(0.28f, 0.02f, -0.18f);
            else
                show.transform.position = new Vector3(0.80f, 0.86f, -0.26f);

            BuildBowlVariant(show.transform, "Bowl_TomatoBeef", new Vector3(-0.16f, 0f, 0f),
                new Color(0.78f, 0.28f, 0.18f, 0.92f), true, false);
            BuildBowlVariant(show.transform, "Bowl_ChickenStock", new Vector3(0.16f, 0f, 0f),
                new Color(0.82f, 0.62f, 0.28f, 0.85f), false, true);
            show.SetActive(false);

            return "pot+showcase: readable toppings + hidden bowl variants";
        }

        static GameObject MakeReadableTopping(Transform parent, string name, Vector3 localPos, Color c, PrimitiveType type, float size)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * size;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            SetColor(go, c);
            return go;
        }

        static void AttachPackCaption(Transform packRoot, BrothFlavorType flavor)
        {
            string text = flavor switch
            {
                BrothFlavorType.Tomato => "番茄",
                BrothFlavorType.Spicy => "土鸡",
                _ => "原味"
            };
            var existing = FindChildRecursive(packRoot, "Pack_Caption");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var go = new GameObject("Pack_Caption");
            go.transform.SetParent(packRoot, false);
            go.transform.localPosition = new Vector3(0f, 0.012f, -0.02f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = Vector3.one * 0.012f;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 22f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = flavor == BrothFlavorType.Tomato ? Color.white : new Color(0.15f, 0.1f, 0.05f);
            tmp.rectTransform.sizeDelta = new Vector2(8f, 3f);
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                if (t.font != null) { tmp.font = t.font; break; }
            }
        }

        static void ApplyPackLabel(Transform packRoot, BrothFlavorType flavor)
        {
            string texPath = flavor switch
            {
                BrothFlavorType.Tomato => "Assets/Art/Textures/Food/YeBroth/Label_Tomato.png",
                BrothFlavorType.Spicy => "Assets/Art/Textures/Food/YeBroth/Label_Chicken.png",
                _ => "Assets/Art/Textures/Food/YeBroth/Label_Original.png"
            };
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var label = FindChildRecursive(packRoot, "Pack_Label");
            if (label == null || tex == null) return;
            var r = label.GetComponent<Renderer>();
            if (r == null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader);
            m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
            r.sharedMaterial = m;
        }

        static void BuildBowlVariant(Transform parent, string name, Vector3 localPos, Color broth, bool beef, bool chicken)
        {
            string fbx = beef ? BowlTomatoFbx : BowlChickenFbx;
            var bowl = SpawnYeFbx(parent, fbx, name, localPos, 0.28f);
            if (bowl == null)
            {
                bowl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bowl.name = name;
                bowl.transform.SetParent(parent, false);
                bowl.transform.localPosition = localPos;
                bowl.transform.localScale = new Vector3(0.26f, 0.05f, 0.26f);
                Object.DestroyImmediate(bowl.GetComponent<Collider>());
                SetColor(bowl, new Color(0.94f, 0.94f, 0.92f));
            }

            var liquid = FindChildRecursive(bowl.transform, "Broth");
            if (liquid != null)
            {
                var lr = liquid.GetComponent<Renderer>();
                if (lr != null) SetColor(liquid.gameObject, broth);
            }

            var g = SpawnYeFbx(bowl.transform, GreensFbx, "Greens", new Vector3(-0.055f, 0.105f, 0.025f), 0.10f);
            if (g != null) g.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
            SpawnYeFbx(bowl.transform, WoodEarFbx, "WoodEar", new Vector3(0.05f, 0.105f, 0.02f), 0.09f);
            SpawnYeFbx(bowl.transform, QuailEggFbx, "QuailEgg", new Vector3(0.035f, 0.108f, -0.04f), 0.05f);
            var tom = SpawnYeFbx(bowl.transform, TomatoFbx, "TomatoSlices", new Vector3(-0.02f, 0.108f, -0.045f), 0.12f);
            if (tom != null) tom.transform.localRotation = Quaternion.Euler(90f, 12f, 0f);
            if (beef) SpawnYeFbx(bowl.transform, BeefFbx, "Beef", new Vector3(0.0f, 0.11f, 0.0f), 0.10f);
            if (chicken) SpawnYeFbx(bowl.transform, ChickenFbx, "Chicken", new Vector3(0.0f, 0.11f, 0.0f), 0.09f);
        }

        static void EnlargeAromatics(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Aromatic_Ginger") || t.name.StartsWith("Aromatic_Garlic"))
                    t.localScale *= 1.55f;
                if (t.name.StartsWith("Aromatic_Scallion"))
                    t.localScale *= 1.25f;
            }
        }

        static GameObject SpawnYeFbx(Transform parent, string path, string name, Vector3 localPos, float targetSize)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = Quaternion.identity;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(holder.transform, false);
            inst.name = name + "_Mesh";
            StripColliders(holder);
            FitLocal(holder.transform, inst.transform, targetSize);
            PaintYeBroth(holder.transform);
            return holder;
        }

        static string ApplyProductPanel()
        {
            var hud = FindByName("Panel_TrainingHud");
            if (hud == null) return "ui: MISS Panel_TrainingHud";

            var existing = FindByName("BrothStock_ProductPanel");
            if (existing != null) Object.DestroyImmediate(existing);

            var panel = new GameObject("BrothStock_ProductPanel", typeof(RectTransform));
            panel.transform.SetParent(hud.transform, false);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.02f, 0.42f);
            rt.anchorMax = new Vector2(0.34f, 0.88f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.10f, 0.12f, 0.78f);

            TMP_FontAsset font = null;
            foreach (var t in hud.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.font != null) { font = t.font; break; }
            }

            TMP_Text MakeText(string n, string content, float anchorYMax, float anchorYMin, float size, FontStyles style)
            {
                var go = new GameObject(n, typeof(RectTransform));
                go.transform.SetParent(panel.transform, false);
                var r = go.GetComponent<RectTransform>();
                r.anchorMin = new Vector2(0.05f, anchorYMin);
                r.anchorMax = new Vector2(0.95f, anchorYMax);
                r.offsetMin = Vector2.zero;
                r.offsetMax = Vector2.zero;
                var tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.text = content;
                tmp.fontSize = size;
                tmp.fontStyle = style;
                tmp.color = Color.white;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.alignment = TextAlignmentOptions.TopLeft;
                if (font != null) tmp.font = font;
                return tmp;
            }

            var title = MakeText("Title", "米线汤底工位", 0.94f, 0.84f, 26f, FontStyles.Bold);
            var station = MakeText("Station", "岗位：鸡汤熬制 · 待开始", 0.84f, 0.74f, 18f, FontStyles.Normal);
            var step = MakeText("Step", "步骤 1/9：放入整鸡（装鸡）", 0.74f, 0.58f, 18f, FontStyles.Normal);
            var detail = MakeText("Detail", "熬汤流程：切块熟鸡入锅 → 葱姜蒜香料盒 → 注水通电 → 文火熬制出汤", 0.58f, 0.28f, 15f, FontStyles.Normal);
            detail.color = new Color(0.85f, 0.88f, 0.9f, 1f);

            // progress
            var sliderGo = new GameObject("Progress", typeof(RectTransform));
            sliderGo.transform.SetParent(panel.transform, false);
            var srt = sliderGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.08f, 0.14f);
            srt.anchorMax = new Vector2(0.72f, 0.22f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            var slider = sliderGo.AddComponent<Slider>();
            var bgFill = new GameObject("Background", typeof(RectTransform));
            bgFill.transform.SetParent(sliderGo.transform, false);
            Stretch(bgFill.GetComponent<RectTransform>());
            var bgImg = bgFill.AddComponent<Image>();
            bgImg.color = new Color(0.2f, 0.22f, 0.25f, 0.9f);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>());
            var fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(fillArea.transform, false);
            Stretch(fill.GetComponent<RectTransform>());
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.95f, 0.72f, 0.28f, 1f);
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.targetGraphic = fillImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;

            var progressLabel = MakeText("ProgressLabel", "0%", 0.22f, 0.12f, 13f, FontStyles.Bold);
            var plRt = progressLabel.GetComponent<RectTransform>();
            plRt.anchorMin = new Vector2(0.74f, 0.12f);
            plRt.anchorMax = new Vector2(0.96f, 0.24f);

            // step dots
            var dotsRoot = new GameObject("StepDots", typeof(RectTransform));
            dotsRoot.transform.SetParent(panel.transform, false);
            var drt = dotsRoot.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.06f, 0.04f);
            drt.anchorMax = new Vector2(0.94f, 0.12f);
            drt.offsetMin = Vector2.zero;
            drt.offsetMax = Vector2.zero;
            var images = new Image[9];
            for (int i = 0; i < 9; i++)
            {
                var d = new GameObject("Dot_" + i, typeof(RectTransform));
                d.transform.SetParent(dotsRoot.transform, false);
                var dRt = d.GetComponent<RectTransform>();
                float x0 = i / 9f;
                float x1 = (i + 1) / 9f;
                dRt.anchorMin = new Vector2(x0 + 0.02f, 0.2f);
                dRt.anchorMax = new Vector2(x1 - 0.02f, 0.8f);
                dRt.offsetMin = Vector2.zero;
                dRt.offsetMax = Vector2.zero;
                images[i] = d.AddComponent<Image>();
                images[i].color = new Color(0.35f, 0.38f, 0.42f, 0.85f);
            }

            var ui = panel.AddComponent<BrothStockProductPanelUI>();
            var stock = Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            var broth = Object.FindAnyObjectByType<BrothPreparationController>();
            ui.Configure(stock, broth, title, station, step, detail, progressLabel, slider, images);

            return "ui: BrothStock_ProductPanel under Panel_TrainingHud (UGUI+TMP)";
        }

        static void Assign(SerializedObject so, string prop, Object value)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.objectReferenceValue = value;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        static GameObject SpawnIngredient(Transform parent, string prefabPath, string name, Vector3 localPos, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject go;
            if (prefab != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;
            StripColliders(go);
            return go;
        }

        static void SetColor(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            r.sharedMaterial = mat;
        }

        static void FitLocal(Transform holder, Transform inst, float targetSize)
        {
            inst.localPosition = Vector3.zero;
            inst.localRotation = Quaternion.identity;
            inst.localScale = Vector3.one;
            var rends = holder.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float max = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (max < 1e-4f) return;
            float s = targetSize / max;
            inst.localScale = Vector3.one * s;
        }

        static Material YeMat(string name, Color c, float smooth = 0.4f)
        {
            const string dir = "Assets/Art/Materials/Food/YeBroth";
            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials/Food/YeBroth"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Art/Materials/Food"))
                    AssetDatabase.CreateFolder("Assets/Art/Materials", "Food");
                AssetDatabase.CreateFolder("Assets/Art/Materials/Food", "YeBroth");
            }
            var path = dir + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = existing != null ? existing : new Material(shader);
            m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            if (existing == null) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static void PaintYeBroth(Transform root)
        {
            var chicken = YeMat("M_Ye_CookedChicken", new Color(0.78f, 0.58f, 0.32f), 0.35f);
            var skin = YeMat("M_Ye_ChickenSkin", new Color(0.86f, 0.70f, 0.42f), 0.32f);
            var box = YeMat("M_Ye_AromaticBox", new Color(0.55f, 0.42f, 0.28f), 0.45f);
            var lid = YeMat("M_Ye_AromaticLid", new Color(0.48f, 0.36f, 0.22f), 0.45f);
            var ginger = YeMat("M_Ye_Ginger", new Color(0.82f, 0.72f, 0.38f));
            var garlic = YeMat("M_Ye_Garlic", new Color(0.92f, 0.90f, 0.82f));
            var scallion = YeMat("M_Ye_Scallion", new Color(0.35f, 0.62f, 0.22f));
            var packO = YeMat("M_Ye_PackOriginal", new Color(0.92f, 0.78f, 0.35f));
            var packT = YeMat("M_Ye_PackTomato", new Color(0.85f, 0.28f, 0.22f));
            var packS = YeMat("M_Ye_PackSpicy", new Color(0.72f, 0.18f, 0.12f));
            var powder = YeMat("M_Ye_SeasonPowder", new Color(0.75f, 0.55f, 0.25f));
            var sauce = YeMat("M_Ye_SeasonSauce", new Color(0.35f, 0.18f, 0.08f), 0.5f);
            var inner = YeMat("M_Ye_PackInner", new Color(0.95f, 0.90f, 0.75f));

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var n = r.gameObject.name;
                Material m = box;
                if (n.Contains("Breast") || n.Contains("Bone") || n.Contains("Chunk_") || n.Contains("Drum") || n.Contains("Wing") || n.Contains("Knob") || n.Contains("Fat"))
                    m = n.Contains("Bone") || n.Contains("Knob") ? YeMat("M_Ye_ChickenBone", new Color(0.93f, 0.89f, 0.78f), 0.4f)
                        : (n.Contains("Breast") || n.Contains("Fat") ? chicken : skin);
                if (n.Contains("Lid")) m = lid;
                if (n.Contains("Ginger")) m = ginger;
                if (n.Contains("Garlic")) m = garlic;
                if (n.Contains("Scallion")) m = n.Contains("ScallionW") ? YeMat("M_Ye_ScallionWhite", new Color(0.90f, 0.94f, 0.84f)) : scallion;
                if (n.Contains("Leaf") || n.Contains("Greens")) m = YeMat("M_Ye_Greens", new Color(0.28f, 0.58f, 0.20f));
                if (n.Contains("Stem")) m = YeMat("M_Ye_GreensStem", new Color(0.55f, 0.72f, 0.32f));
                if (n.Contains("WoodEar")) m = YeMat("M_Ye_WoodEar", new Color(0.34f, 0.20f, 0.14f), 0.45f);
                if (n.Contains("QuailEgg") && !n.Contains("Speck")) m = YeMat("M_Ye_QuailEgg", new Color(0.95f, 0.91f, 0.78f), 0.35f);
                if (n.Contains("Speck")) m = YeMat("M_Ye_QuailSpeck", new Color(0.45f, 0.32f, 0.18f));
                if (n.Contains("TomatoSlice") && !n.Contains("Inner")) m = YeMat("M_Ye_Tomato", new Color(0.82f, 0.16f, 0.12f));
                if (n.Contains("TomatoSliceInner") || n.Contains("Inner") && n.Contains("Tomato")) m = YeMat("M_Ye_TomatoInner", new Color(0.90f, 0.38f, 0.28f));
                if (n.Contains("Beef")) m = YeMat("M_Ye_Beef", new Color(0.48f, 0.16f, 0.14f));
                if (n.Contains("NoodleBowl") || n.Contains("BowlCeramic")) m = YeMat("M_Ye_Bowl", new Color(0.93f, 0.92f, 0.88f), 0.28f);
                if (n == "Broth" && root.name.Contains("Tomato")) m = YeMat("M_Ye_BrothTomato", new Color(0.78f, 0.28f, 0.16f), 0.22f);
                if (n == "Broth" && root.name.Contains("Chicken")) m = YeMat("M_Ye_BrothChicken", new Color(0.82f, 0.62f, 0.28f), 0.22f);
                if (n.Contains("Powder") || n.Contains("Content")) m = powder;
                if (root.name.Contains("Tomato") && (n.Contains("Content") || n.Contains("Pack_"))) m = n.Contains("Content") ? sauce : packT;
                if (root.name.Contains("Spicy") && (n.Contains("Content") || n.Contains("Pack_") || n.Contains("Tear"))) m = n.Contains("Content") ? sauce : YeMat("M_Ye_PackChicken", new Color(0.95f, 0.82f, 0.40f));
                if (n.Contains("TearFlap") && root.name.Contains("Tomato")) m = packT;
                if (n.Contains("TearFlap") && root.name.Contains("Original")) m = packO;
                if (root.name.Contains("Original") && (n.Contains("Pack_") || n.Contains("Tear") || n.Contains("Label"))) m = n.Contains("Powder") ? powder : (n.Contains("Label") ? inner : packO);
                if (n.Contains("Label") || n.Contains("Inner")) m = n.Contains("Inner") && !n.Contains("Pack") ? box : inner;
                if (root.name.Contains("CookedChicken") || root.name.Contains("Meat_Chicken") || root.name == "Chicken")
                    m = n.Contains("Bone") || n.Contains("Knob") ? YeMat("M_Ye_ChickenBone", new Color(0.93f, 0.89f, 0.78f), 0.4f)
                        : (n.Contains("Breast") || n.Contains("Fat") ? chicken : skin);
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
        }

        static void DisableRenderers(GameObject go)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
        }

        static void EnableRenderers(GameObject go)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.enabled = true;
        }

        static string EnsureStepVisibility(Transform root)
        {
            var vis = root.GetComponent<YeBrothStepVisibility>();
            if (vis == null) vis = root.gameObject.AddComponent<YeBrothStepVisibility>();

            var prep = root.Find("ChickenPrepVisualAnchor");
            if (prep == null)
            {
                var prepGo = new GameObject("ChickenPrepVisualAnchor");
                prepGo.transform.SetParent(root, false);
                prep = prepGo.transform;
            }

            // 切配备料台，玩家通道可见；不改锁定 ChickenStagingPoint。
            prep.position = new Vector3(2.18f, 1.057f, -0.36f);
            prep.rotation = Quaternion.Euler(0f, 180f, 0f);

            var bowls = FindByName("Visual_BowlVariants");
            var serving = FindByName("ServingBowl_Root");
            if (bowls != null)
            {
                if (serving != null)
                    bowls.transform.position = serving.transform.position + new Vector3(0.28f, 0.02f, -0.18f);
                bowls.SetActive(false);
            }

            vis.Configure(
                Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>(),
                FindByName("WholeChicken_Blockout_01"),
                FindByName("Visual_CookedChickenChunks"),
                bowls,
                FindByName("Visual_AromaticBox_Hinged"),
                FindByName("ChickenStagingPoint") != null ? FindByName("ChickenStagingPoint").transform : null,
                FindByName("ChickenLoadTarget") != null ? FindByName("ChickenLoadTarget").transform : null,
                prep);
            return "visibility: YeBrothStepVisibility wired";
        }

        static void StripColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
        }

        static Transform FindChildRecursive(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindChildRecursive(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        static GameObject FindByName(string n)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == n) return t.gameObject;
            return null;
        }

        static Dictionary<string, string> CaptureProtected()
        {
            var map = new Dictionary<string, string>();
            foreach (var name in ProtectedRoots)
            {
                var go = FindByName(name);
                if (go == null) { map[name] = "MISSING"; continue; }
                var t = go.transform;
                var rends = go.GetComponentsInChildren<Renderer>(true);
                var cols = go.GetComponentsInChildren<Collider>(true);
                Bounds b = new Bounds(t.position, Vector3.zero);
                bool has = false;
                foreach (var r in rends) { if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); }
                foreach (var c in cols) { if (!has) { b = c.bounds; has = true; } else b.Encapsulate(c.bounds); }
                map[name] = string.Format(CultureInfo.InvariantCulture,
                    "lp={0:F4},{1:F4},{2:F4}|le={3:F4},{4:F4},{5:F4}|ls={6:F4},{7:F4},{8:F4}|wp={9:F4},{10:F4},{11:F4}|we={12:F4},{13:F4},{14:F4}|ly={15:F4},{16:F4},{17:F4}|bmin={18:F4},{19:F4},{20:F4}|bmax={21:F4},{22:F4},{23:F4}|cols={24}|parent={25}",
                    t.localPosition.x, t.localPosition.y, t.localPosition.z,
                    t.localEulerAngles.x, t.localEulerAngles.y, t.localEulerAngles.z,
                    t.localScale.x, t.localScale.y, t.localScale.z,
                    t.position.x, t.position.y, t.position.z,
                    t.eulerAngles.x, t.eulerAngles.y, t.eulerAngles.z,
                    t.lossyScale.x, t.lossyScale.y, t.lossyScale.z,
                    has ? b.min.x : 0, has ? b.min.y : 0, has ? b.min.z : 0,
                    has ? b.max.x : 0, has ? b.max.y : 0, has ? b.max.z : 0,
                    cols.Length,
                    t.parent != null ? t.parent.name : "-");
            }
            return map;
        }

        static string CompareProtected(Dictionary<string, string> before, Dictionary<string, string> after)
        {
            var sb = new StringBuilder("protected-diff: ");
            int fail = 0;
            foreach (var kv in before)
            {
                after.TryGetValue(kv.Key, out var a);
                if (kv.Value != a) { fail++; sb.Append(kv.Key).Append(" CHANGED; "); }
            }
            if (fail == 0) sb.Append("ALL_UNCHANGED_OK");
            else sb.Append("FAIL_COUNT=").Append(fail);
            var path = Path.GetFullPath(Path.Combine(Application.dataPath,
                "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostYeBroth_Verify.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
