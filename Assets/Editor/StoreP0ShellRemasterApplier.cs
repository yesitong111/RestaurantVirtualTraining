#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// P0 / V0.2.0: unique visual shell, narrow-long bay, open-kitchen glass+counter,
    /// FOH banquette line. Keeps KitchenEnvironment colliders; does not rewrite state machines.
    /// </summary>
    public static class StoreP0ShellRemasterApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string UniqueRootName = "StoreShell_Unique_V02";
        const string MatFolder = "Assets/Art/Materials/StoreShell_T48";

        [MenuItem("RestaurantVirtualTraining/Store/P0 Apply Unique Shell Remaster V0.2")]
        public static void ApplyFromMenu()
        {
            var msg = Apply();
            Debug.Log(msg);
            EditorUtility.DisplayDialog("P0 Shell Remaster", msg, "OK");
        }

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var report = new StringBuilder();
            report.AppendLine("P0 UniqueShell V0.2");

            var storeRoot = GameObject.Find("StoreRestore_Root");
            if (storeRoot == null)
            {
                storeRoot = new GameObject("StoreRestore_Root");
                report.AppendLine("WARN created StoreRestore_Root");
            }

            var shellT48 = GameObject.Find("StoreShell_T48");
            if (shellT48 == null)
            {
                shellT48 = new GameObject("StoreShell_T48");
                shellT48.transform.SetParent(storeRoot.transform, false);
            }

            // Idempotent: rebuild unique shell
            var old = shellT48.transform.Find(UniqueRootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var unique = new GameObject(UniqueRootName);
            unique.transform.SetParent(shellT48.transform, false);

            var floorMat = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles.mat");
            var ceilingMat = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Ceiling_Interior.mat");
            var wallWhite = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WhiteTiles.mat");
            var wallWood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            var metal = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");
            var counterWood = LoadMat($"{MatFolder}/Mat_CounterWoodFace.mat") ?? LoadMat($"{MatFolder}/Mat_CounterCreamTone.mat");
            var counterSteel = LoadMat($"{MatFolder}/Mat_CounterSteelTone.mat") ?? metal;
            var glass = LoadMat($"{MatFolder}/Mat_DoorGlass.mat");
            var frameMat = LoadMat($"{MatFolder}/Mat_DoorFrame.mat") ?? metal;

            // Narrow-long envelope (depth > width). Frontage ~5.6m, depth ~9.0m.
            // X: -2.70 .. +2.90 ; Z: -3.20 .. +5.80 ; Y: 0 .. 3.05
            const float xMin = -2.70f, xMax = 2.90f;
            const float zMin = -3.20f, zMax = 5.80f;
            const float yFloor = 0f, yCeil = 3.05f;
            const float wallT = 0.12f;
            float width = xMax - xMin;
            float depth = zMax - zMin;
            float cx = (xMin + xMax) * 0.5f;
            float cz = (zMin + zMax) * 0.5f;

            var envelope = new GameObject("Envelope");
            envelope.transform.SetParent(unique.transform, false);

            // Floor + ceiling (visual + collider — player may leave old KE footprint)
            CreateBox(envelope.transform, "Floor_Unique",
                new Vector3(cx, yFloor - 0.05f, cz),
                new Vector3(width, 0.10f, depth), floorMat, withCollider: true);
            CreateBox(envelope.transform, "Ceiling_Unique",
                new Vector3(cx, yCeil + 0.05f, cz),
                new Vector3(width, 0.10f, depth), ceilingMat, withCollider: false);

            // Exterior walls
            CreateBox(envelope.transform, "Wall_Left",
                new Vector3(xMin, 1.50f, cz),
                new Vector3(wallT, 3.00f, depth), wallWhite, withCollider: true);
            CreateBox(envelope.transform, "Wall_Right",
                new Vector3(xMax, 1.50f, cz),
                new Vector3(wallT, 3.00f, depth), wallWood, withCollider: true);
            CreateBox(envelope.transform, "Wall_Back",
                new Vector3(cx, 1.50f, zMax),
                new Vector3(width, 3.00f, wallT), wallWhite, withCollider: true);

            // Front wall with door gap (~1.48m at x≈0.20)
            const float doorX = 0.20f;
            const float doorHalf = 0.74f;
            float frontLeftW = (doorX - doorHalf) - xMin;
            float frontRightW = xMax - (doorX + doorHalf);
            CreateBox(envelope.transform, "Wall_Front_Left",
                new Vector3(xMin + frontLeftW * 0.5f, 1.50f, zMin),
                new Vector3(frontLeftW, 3.00f, wallT), wallWood, withCollider: true);
            CreateBox(envelope.transform, "Wall_Front_Right",
                new Vector3(xMax - frontRightW * 0.5f, 1.50f, zMin),
                new Vector3(frontRightW, 3.00f, wallT), wallWood, withCollider: true);
            CreateBox(envelope.transform, "Wall_Front_DoorHeader",
                new Vector3(doorX, 2.70f, zMin),
                new Vector3(doorHalf * 2f, 0.70f, wallT), wallWhite, withCollider: true);

            report.AppendLine($"envelope W={width:F2} D={depth:F2} (D>W={depth > width})");

            // Open kitchen partition: lower solid counter + upper framed glass (not photo wall)
            // Counter faces aisle; along Z near service line X≈-1.15
            var partition = new GameObject("OpenKitchen_Partition");
            partition.transform.SetParent(unique.transform, false);
            const float partX = -1.15f;
            const float partZ0 = -2.70f;
            const float partZ1 = 1.60f;
            float partLen = partZ1 - partZ0;
            float partCz = (partZ0 + partZ1) * 0.5f;

            // Lower solid cabinet (tile/wood face toward aisle)
            CreateBox(partition.transform, "CounterBase",
                new Vector3(partX, 0.45f, partCz),
                new Vector3(0.55f, 0.90f, partLen), counterWood, withCollider: true);
            CreateBox(partition.transform, "CounterTop",
                new Vector3(partX + 0.05f, 0.92f, partCz),
                new Vector3(0.62f, 0.06f, partLen + 0.04f), counterSteel, withCollider: true);

            // Upper glass panes with frames (true geometry, world positions)
            int paneCount = 5;
            float paneH = 1.35f;
            float paneY = 0.95f + paneH * 0.5f;
            float panePitch = partLen / paneCount;
            for (int i = 0; i < paneCount; i++)
            {
                float pz = partZ0 + panePitch * (i + 0.5f);
                var paneRoot = new GameObject($"GlassPane_{i}");
                paneRoot.transform.SetParent(partition.transform, false);
                paneRoot.transform.position = new Vector3(partX, paneY, pz);

                float fw = 0.04f;
                CreateBox(paneRoot.transform, "Frame_L", new Vector3(partX, paneY, pz - panePitch * 0.48f),
                    new Vector3(0.06f, paneH + 0.08f, fw), frameMat, false);
                CreateBox(paneRoot.transform, "Frame_R", new Vector3(partX, paneY, pz + panePitch * 0.48f),
                    new Vector3(0.06f, paneH + 0.08f, fw), frameMat, false);
                CreateBox(paneRoot.transform, "Frame_T", new Vector3(partX, paneY + paneH * 0.5f, pz),
                    new Vector3(0.06f, fw, panePitch * 0.96f), frameMat, false);
                CreateBox(paneRoot.transform, "Frame_B", new Vector3(partX, paneY - paneH * 0.5f, pz),
                    new Vector3(0.06f, fw, panePitch * 0.96f), frameMat, false);
                CreateBox(paneRoot.transform, "Glass", new Vector3(partX, paneY, pz),
                    new Vector3(0.02f, paneH - 0.04f, panePitch * 0.88f), glass, false);
            }
            // Header beam above glass
            CreateBox(partition.transform, "GlassHeader",
                new Vector3(partX, 2.40f, partCz),
                new Vector3(0.12f, 0.12f, partLen + 0.08f), frameMat, false);
            report.AppendLine($"openKitchen panes={paneCount} len={partLen:F2}");

            // Reposition entrance doors to new front wall if present
            var doors = GameObject.Find("EntranceDoors");
            if (doors != null)
            {
                doors.transform.position = new Vector3(doorX, 0f, zMin);
                report.AppendLine("doors -> new front");
            }

            // Move lightboxes onto counter back wall (left), facing aisle (+X)
            RelayoutLightboxes(partX - 0.28f, partZ0 + 0.35f, partZ1 - 0.35f, report);

            // Hide teaching shell renderers (KEEP colliders)
            int hidden = HideKitchenEnvironmentRenderers();
            report.AppendLine($"KE renderers hidden={hidden} (colliders kept)");

            // Hide ServingCounter cube mesh (keep collider for interactions)
            var serving = GameObject.Find("ServingCounter");
            if (serving != null)
            {
                foreach (var r in serving.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
                report.AppendLine("ServingCounter renderers off (collider kept)");
            }

            // Hide duplicate graybox-looking NB visual boxes if any oversized cubes under BOH ramen kit
            int masked = MaskDuplicateGrayboxEquipment();
            report.AppendLine($"graybox mask={masked}");

            // FOH: continuous banquette on right wall + tables along depth
            int foh = RelayoutFohDining(xMax, zMin, report);
            report.AppendLine($"foh relayout moves={foh}");

            // Place a few ceiling lamps along depth (prefab)
            int lamps = PlaceCeilingLamps(unique.transform, cx, zMin, zMax);
            report.AppendLine($"ceiling lamps={lamps}");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static void RelayoutLightboxes(float x, float z0, float z1, StringBuilder report)
        {
            var root = GameObject.Find("MenuLightboxes");
            if (root == null) return;
            var boxes = new List<Transform>();
            foreach (Transform c in root.transform)
            {
                if (c.name.StartsWith("Lightbox_")) boxes.Add(c);
            }
            boxes.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (boxes.Count == 0) return;
            float span = z1 - z0;
            float step = span / boxes.Count;
            for (int i = 0; i < boxes.Count; i++)
            {
                var t = boxes[i];
                t.position = new Vector3(x, 1.95f, z0 + step * (i + 0.5f));
                t.rotation = Quaternion.Euler(0f, 90f, 0f); // face +X (aisle)
            }
            var slogan = root.transform.Find("SloganStrip");
            if (slogan != null)
            {
                slogan.position = new Vector3(x + 0.02f, 1.35f, (z0 + z1) * 0.5f);
                slogan.rotation = Quaternion.Euler(0f, 90f, 0f);
                slogan.localScale = new Vector3(Mathf.Abs(span) * 0.92f, 0.22f, 1f);
            }
            report.AppendLine($"lightboxes={boxes.Count} on counter wall x={x:F2}");
        }

        static int RelayoutFohDining(float rightWallX, float zMin, StringBuilder report)
        {
            var foh = GameObject.Find("Z_FOH_Dining");
            if (foh == null) return 0;

            // Banquette continuous against right wall — front bay only (avoid ChickenBroth @ z≈0)
            float banquetteX = rightWallX - 0.28f;
            float[] banquetteZ = { -2.95f, -2.45f, -1.95f, -1.45f };
            int moves = 0;
            int bi = 0;
            var banquettePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Art/Models/Store/Furniture/StoreBanquette_WoodModule.prefab");
            var stoolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Art/Models/Store/Furniture/StoreStool_WoodCushion.prefab");

            foreach (Transform c in foh.transform)
            {
                if (!c.name.StartsWith("FOH_Banquette_")) continue;
                if (bi >= banquetteZ.Length)
                {
                    c.gameObject.SetActive(false);
                    moves++;
                    continue;
                }
                c.gameObject.SetActive(true);
                c.position = new Vector3(banquetteX, 0f, banquetteZ[bi]);
                c.rotation = Quaternion.Euler(0f, -90f, 0f); // face aisle (-X)
                bi++;
                moves++;
            }

            while (bi < banquetteZ.Length && banquettePrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(banquettePrefab, foh.transform);
                inst.name = $"FOH_Banquette_{bi + 1}";
                inst.transform.position = new Vector3(banquetteX, 0f, banquetteZ[bi]);
                inst.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                bi++;
                moves++;
            }

            // Tables: single/double along aisle side of banquette (front bay)
            float tableX = banquetteX - 0.85f;
            float[] tableZ = { -2.70f, -2.00f, -1.30f };
            int ti = 0;
            foreach (Transform c in foh.transform)
            {
                if (!c.name.StartsWith("FOH_Table_")) continue;
                if (ti >= tableZ.Length)
                {
                    // Hide extras rather than leave in wrong place
                    c.gameObject.SetActive(false);
                    moves++;
                    continue;
                }
                c.position = new Vector3(tableX, 0f, tableZ[ti]);
                c.rotation = Quaternion.identity;
                c.gameObject.SetActive(true);
                ti++;
                moves++;
            }

            // Stools: pair per table on aisle side
            // Collect and reassign
            var stools = new List<Transform>();
            foreach (Transform c in foh.transform)
            {
                if (c.name.StartsWith("FOH_Stool_")) stools.Add(c);
            }
            int si = 0;
            for (int t = 0; t < tableZ.Length; t++)
            {
                float tz = tableZ[t];
                Vector3[] stoolPos =
                {
                    new Vector3(tableX - 0.45f, 0f, tz),
                    new Vector3(tableX + 0.15f, 0f, tz - 0.40f)
                };
                for (int k = 0; k < 2; k++)
                {
                    Transform stool;
                    if (si < stools.Count)
                    {
                        stool = stools[si++];
                        stool.gameObject.SetActive(true);
                    }
                    else if (stoolPrefab != null)
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(stoolPrefab, foh.transform);
                        go.name = $"FOH_Stool_T{t + 1}_{(k == 0 ? "A" : "B")}";
                        stool = go.transform;
                    }
                    else break;
                    stool.position = stoolPos[k];
                    stool.rotation = Quaternion.Euler(0f, k == 0 ? 90f : 0f, 0f);
                    moves++;
                }
            }
            while (si < stools.Count)
            {
                stools[si++].gameObject.SetActive(false);
                moves++;
            }

            report.AppendLine($"banquette modules={bi} tables={tableZ.Length}");
            return moves;
        }

        static int PlaceCeilingLamps(Transform unique, float cx, float zMin, float zMax)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Art/Models/Store/Lighting/StoreCeilingLamp_Modern.prefab");
            if (prefab == null) return 0;
            var root = new GameObject("CeilingLamps_V02");
            root.transform.SetParent(unique, false);
            float[] zs = { -2.4f, -1.0f, 0.6f, 2.2f, 3.8f };
            float[] xs = { -1.6f, 0.4f, 1.8f };
            int n = 0;
            foreach (var z in zs)
            {
                if (z < zMin + 0.5f || z > zMax - 0.5f) continue;
                foreach (var x in xs)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                    go.name = $"Lamp_{n}";
                    go.transform.position = new Vector3(x, 2.95f, z);
                    n++;
                }
            }
            return n;
        }

        static int HideKitchenEnvironmentRenderers()
        {
            var ke = GameObject.Find("KitchenEnvironment");
            if (ke == null) return 0;
            int n = 0;
            foreach (var r in ke.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                // Keep lights' cookie etc.; only mesh/skinned
                if (r is MeshRenderer || r is SkinnedMeshRenderer)
                {
                    r.enabled = false;
                    n++;
                }
            }
            return n;
        }

        static int MaskDuplicateGrayboxEquipment()
        {
            int n = 0;
            // Hide inactive-prone wrong fridge already handled; mask oversized cube "NB_Box" style under BOH if present
            var boh = GameObject.Find("Z_BOH_T47");
            if (boh == null) return 0;
            foreach (var r in boh.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "Cube") continue;
                var ls = r.transform.lossyScale;
                // Large featureless cubes that look like graybox duplicates
                if (ls.x > 1.2f || ls.y > 1.2f || ls.z > 1.2f)
                {
                    // Don't hide fridge glass etc. — only unnamed / Box / Blockout
                    var nm = r.gameObject.name;
                    if (nm.Contains("Box") || nm.Contains("Blockout") || nm.Contains("Placeholder") || nm.StartsWith("Cube"))
                    {
                        r.enabled = false;
                        n++;
                    }
                }
            }
            return n;
        }

        static GameObject CreateBox(Transform parent, string name, Vector3 worldPos, Vector3 scale, Material mat, bool withCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;
            if (!withCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            var ren = go.GetComponent<Renderer>();
            if (ren != null && mat != null) ren.sharedMaterial = mat;
            return go;
        }

        static Material LoadMat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);
    }
}
#endif
