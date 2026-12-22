#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// P4：Skybox/环境光/Probe、碰撞与交互范围粗修；不改培训状态机。
    /// </summary>
    public static class StoreP4AcceptanceApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";

        [MenuItem("RestaurantVirtualTraining/Store/P4 Acceptance Polish")]
        public static void ApplyFromMenu()
        {
            var msg = Apply();
            Debug.Log(msg);
            EditorUtility.DisplayDialog("P4 Acceptance", msg, "OK");
        }

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("P4 Acceptance Polish");
            report.AppendLine(TuneEnvironmentLighting());
            report.AppendLine(EnsureReflectionProbes());
            report.AppendLine(FixInteractionRanges());
            report.AppendLine(AuditKeyColliders());
            report.AppendLine(SoftenHotCeilingLights());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string TuneEnvironmentLighting()
        {
            // Keep Default-Skybox; shift ambient toward warm indoor fill (no new licensed skybox asset).
            RenderSettings.skybox = RenderSettings.skybox; // retain
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.58f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.40f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.20f, 0.18f);
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.reflectionIntensity = 0.9f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = false;
            return "env: Trilight ambient + reflectionIntensity 0.9 (Default-Skybox retained)";
        }

        static string EnsureReflectionProbes()
        {
            int n = 0;
            n += EnsureProbe("ReflectionProbe_Kitchen", new Vector3(1.2f, 1.5f, -0.6f), new Vector3(8f, 3.2f, 5.5f), 1.0f);
            n += EnsureProbe("ReflectionProbe_Entrance", new Vector3(0.2f, 1.55f, -3.2f), new Vector3(6f, 3.2f, 5f), 0.85f);
            n += EnsureProbe("ReflectionProbe_FOH", new Vector3(1.8f, 1.45f, -2.4f), new Vector3(5.5f, 3.0f, 4.5f), 0.9f);

            foreach (var p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include))
            {
                if (p.mode == ReflectionProbeMode.Realtime)
                {
                    p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                    p.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                    p.boxProjection = true;
                    p.RenderProbe();
                }
            }

            return "probes: ensured Kitchen/Entrance/FOH + RenderProbe x" + n;
        }

        static int EnsureProbe(string name, Vector3 pos, Vector3 size, float intensity)
        {
            ReflectionProbe probe = null;
            foreach (var p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include))
            {
                if (p.name == name) { probe = p; break; }
            }

            if (probe == null)
            {
                var go = new GameObject(name);
                go.transform.position = pos;
                probe = go.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Realtime;
            }

            probe.transform.position = pos;
            probe.size = size;
            probe.intensity = intensity;
            probe.boxProjection = true;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            EditorUtility.SetDirty(probe);
            return 1;
        }

        static string FixInteractionRanges()
        {
            var sb = new StringBuilder();
            var ic = Object.FindAnyObjectByType<InteractionController>();
            if (ic != null)
            {
                var so = new SerializedObject(ic);
                var dist = so.FindProperty("interactionDistance");
                if (dist != null)
                {
                    float before = dist.floatValue;
                    // Stations sit ~1–2 m; 2.8 keeps FP usable without long-range cheating.
                    dist.floatValue = Mathf.Max(before, 2.8f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    sb.Append("interactionDistance ").Append(before).Append("→").Append(dist.floatValue).Append("; ");
                }
            }
            else sb.Append("InteractionController missing; ");

            int baskets = 0;
            foreach (var b in Object.FindObjectsByType<NoodleBasketInteractable>(FindObjectsInactive.Include))
            {
                var box = b.GetComponent<BoxCollider>();
                if (box == null) box = b.GetComponentInChildren<BoxCollider>();
                if (box == null) continue;
                // Was ~0.05³ — enlarge trigger only (logic unchanged).
                box.isTrigger = true;
                box.size = new Vector3(0.14f, 0.22f, 0.14f);
                box.center = Vector3.zero;
                EditorUtility.SetDirty(box);
                baskets++;
            }
            sb.Append("basket triggers enlarged x").Append(baskets).Append("; ");

            // Ladle grab collider: ensure trigger child exists and is usable
            var ladleGrab = GameObject.Find("BrothLadle_Grab3D");
            if (ladleGrab != null)
            {
                var col = ladleGrab.GetComponent<Collider>();
                if (col is BoxCollider lb)
                {
                    lb.size = Vector3.Max(lb.size, new Vector3(0.18f, 0.12f, 0.35f));
                    EditorUtility.SetDirty(lb);
                    sb.Append("ladle grab box grown; ");
                }
            }

            return sb.ToString().TrimEnd(' ', ';');
        }

        static string AuditKeyColliders()
        {
            var sb = new StringBuilder("colliders: ");
            // KE renderers off but colliders must stay (P0 contract)
            var ke = GameObject.Find("KitchenEnvironment");
            if (ke != null)
            {
                int en = 0;
                foreach (var c in ke.GetComponentsInChildren<Collider>(true))
                    if (c.enabled) en++;
                sb.Append("KE colsEn=").Append(en).Append("; ");
            }

            var serving = GameObject.Find("ServingCounter");
            if (serving != null)
            {
                var col = serving.GetComponent<Collider>();
                var rend = serving.GetComponent<Renderer>();
                sb.Append("ServingCounter col=").Append(col != null && col.enabled)
                    .Append(" rendOff=").Append(rend == null || !rend.enabled).Append("; ");
            }

            var shell = GameObject.Find("StoreShell_Unique_V02");
            if (shell != null)
            {
                int en = 0;
                foreach (var c in shell.GetComponentsInChildren<Collider>(true))
                    if (c.enabled) en++;
                sb.Append("UniqueShell colsEn=").Append(en);
            }

            return sb.ToString();
        }

        static string SoftenHotCeilingLights()
        {
            int n = 0;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (light.type != LightType.Point) continue;
                if (light.transform.position.y < 2.4f) continue;
                // Cap harsh ceiling points that blow ceiling specular (P2 residual)
                if (light.intensity > 2.2f)
                {
                    light.intensity = Mathf.Min(light.intensity, 1.85f);
                    n++;
                    EditorUtility.SetDirty(light);
                }
                if (light.range > 6f)
                {
                    light.range = Mathf.Min(light.range, 5.5f);
                    EditorUtility.SetDirty(light);
                }
            }
            return "ceiling lights softened x" + n;
        }
    }
}
#endif
