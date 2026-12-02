using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Chicken broth preparation gray-box blockout.
/// Only edits ChickenBrothPreparationPrototype.unity.
/// Does NOT modify ChickenBrothMachine.prefab, other prefabs, scripts, or Project Settings.
/// All new content lives under _TEMP_ChickenBroth_Blockout.
/// </summary>
public static class ChickenBroth_PrepBlockout_Build
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparationPrototype.unity";
    const string PrefabPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.prefab";
    const string MatDir = "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Blockout";
    const string ReportPath = "AgentScripts/ChickenBroth_PrepBlockout_Report.json";

    public static string All()
    {
        AssetDatabase.Refresh();
        Directory.CreateDirectory(ShotDir);
        EnsureFolder(MatDir);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Clean previous temp root if re-run
        var old = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var oldMachine = GameObject.Find("ChickenBrothMachine");
        if (oldMachine != null) UnityEngine.Object.DestroyImmediate(oldMachine);

        var tempRoot = new GameObject("_TEMP_ChickenBroth_Blockout");

        // --- Place machine instance (scene-only) ---
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var machine = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        machine.name = "ChickenBrothMachine";
        // Prefer gap from workstation (maxX≈2.40) and wall (~3.425)
        // Machine local minX=-0.291, maxX=0.3035 → place so left clears 2.40 by ≥0.12m
        float placeX = 2.82f; // left edge ≈ 2.529, gap≈0.13m; right≈3.124, wall gap≈0.30m
        float placeZ = 0.04f;
        machine.transform.position = new Vector3(placeX, 0f, placeZ);
        machine.transform.rotation = Quaternion.identity; // front/control panel faces -Z toward player
        machine.transform.SetParent(null); // keep as scene root sibling; blockout children under temp

        // Parent a reference marker under temp (not the machine itself — machine stays independent root
        // but user asked all NEW graybox under temp. Machine is the prefab instance placement.
        // Keep machine as root for clarity with other stations; put helper under temp.

        var measure = MeasureTankInterior(machine);
        RefinePlacementIfNeeded(machine, measure);
        // re-measure after any placement tweak
        measure = MeasureTankInterior(machine);

        var mats = CreateTempMaterials();
        var chickens = PlaceChickens(tempRoot, machine, measure, mats);
        var aromatics = PlaceAromatics(tempRoot, machine, mats);
        var broth = PlaceBroth(tempRoot, machine, measure, mats);
        var steps = PlaceStepMarkers(tempRoot, machine);
        var lift = TestBasketLift(machine, aromatics.root);
        // Restore basket after test
        RestoreBasket(machine);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var report = new Dictionary<string, object>
        {
            ["scenePath"] = ScenePath,
            ["machine"] = MachineInfo(machine),
            ["tank"] = measure,
            ["chickens"] = chickens,
            ["aromatics"] = aromatics.data,
            ["broth"] = broth,
            ["steps"] = steps,
            ["basketLift"] = lift,
            ["notes"] = new[]
            {
                "ChickenBrothMachine prefab asset was not modified.",
                "All graybox content under _TEMP_ChickenBroth_Blockout (except machine instance root).",
                "Tank depth from part_10 mesh is shallow (~0.14m); chicken blockouts sized to fit."
            }
        };
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath)), Json(report));
        return Json(report);
    }

    static void RefinePlacementIfNeeded(GameObject machine, Dictionary<string, object> measure)
    {
        var mb = BoundsOf(machine);
        // Ensure feet on ground
        if (Mathf.Abs(mb.min.y) > 0.005f)
            machine.transform.position += new Vector3(0f, -mb.min.y, 0f);

        // Workstation max X ≈ 2.40; keep ≥0.10m gap
        float gapLeft = mb.min.x - 2.40f;
        if (gapLeft < 0.10f)
            machine.transform.position += new Vector3(0.10f - gapLeft, 0f, 0f);

        // Wall at ~3.425
        mb = BoundsOf(machine);
        float gapRight = 3.425f - mb.max.x;
        if (gapRight < 0.08f)
            machine.transform.position += new Vector3(-(0.08f - gapRight), 0f, 0f);
    }

    static Dictionary<string, object> MeasureTankInterior(GameObject machine)
    {
        var tank = FindDeep(machine.transform, "CookingTank");
        var part10 = FindDeep(machine.transform, "part_10");
        var floorPatch = FindDeep(machine.transform, "CookingTank_FloorHole_Patch");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var basketMesh = FindDeep(machine.transform, "AromaticsBasket_Mesh");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var flow = FindDeep(machine.transform, "WaterFlowTarget");
        var rest = FindDeep(machine.transform, "BasketRestAnchor");
        var lift = FindDeep(machine.transform, "BasketLiftTarget");

        // Outer bounds of tank mesh (includes walls + perforated rear)
        Bounds outer = BoundsOf(part10 != null ? part10.gameObject : tank.gameObject);

        // Estimate wall thickness / interior by sampling mesh vertices of part_10
        // Find cavity: vertices near floor (lowest band) and rim (highest band)
        float floorY = floorPatch != null ? floorPatch.position.y : outer.min.y;
        float rimY = outer.max.y;

        Mesh mesh = null;
        Transform meshXf = null;
        if (part10 != null)
        {
            var mf = part10.GetComponent<MeshFilter>();
            if (mf != null) { mesh = mf.sharedMesh; meshXf = part10; }
        }

        float innerMinX = outer.min.x, innerMaxX = outer.max.x;
        float innerMinZ = outer.min.z, innerMaxZ = outer.max.z;
        float wallThickX = 0.02f, wallThickZ = 0.02f;

        if (mesh != null)
        {
            var verts = mesh.vertices;
            // Convert to world
            var world = new List<Vector3>(verts.Length);
            for (int i = 0; i < verts.Length; i++)
                world.Add(meshXf.TransformPoint(verts[i]));

            // Floor band vertices (near lowest Y)
            float yMin = world.Min(v => v.y);
            float yMax = world.Max(v => v.y);
            floorY = yMin;
            rimY = yMax;

            // Inner cavity approximation: among verts near mid-height of tank walls,
            // find the inward-facing extents. Use floor-adjacent verts for floor footprint.
            var floorVerts = world.Where(v => v.y < yMin + 0.015f).ToList();
            if (floorVerts.Count > 20)
            {
                // Floor hole patch is the basket seat; main floor is larger.
                // Use percentiles to reject outlier rim lips
                floorVerts = floorVerts.OrderBy(v => v.x).ToList();
                innerMinX = Percentile(floorVerts.Select(v => v.x).OrderBy(x => x).ToList(), 0.05f);
                innerMaxX = Percentile(floorVerts.Select(v => v.x).OrderBy(x => x).ToList(), 0.95f);
                innerMinZ = Percentile(floorVerts.Select(v => v.z).OrderBy(z => z).ToList(), 0.05f);
                innerMaxZ = Percentile(floorVerts.Select(v => v.z).OrderBy(z => z).ToList(), 0.95f);
            }

            wallThickX = Mathf.Max(0.005f, ((outer.max.x - outer.min.x) - (innerMaxX - innerMinX)) * 0.5f);
            wallThickZ = Mathf.Max(0.005f, ((outer.max.z - outer.min.z) - (innerMaxZ - innerMinZ)) * 0.5f);
        }

        // Shrink slightly for "usable" clearance (avoid wall penetration)
        const float clear = 0.008f;
        float useMinX = innerMinX + clear;
        float useMaxX = innerMaxX - clear;
        float useMinZ = innerMinZ + clear;
        float useMaxZ = innerMaxZ - clear;
        float useFloorY = floorY + 0.002f;
        float useRimY = rimY - 0.005f;

        // Basket occupies left-rear of tank — chicken space excludes basket AABB with margin
        Bounds basketB = basket != null ? BoundsOf(basket.gameObject) : default;
        // Main chicken zone: prefer +X side of basket (basket is around x=-0.09 relative)
        float chickenMinX = Mathf.Max(useMinX, basketB.max.x + 0.015f);
        // Also allow area in front of basket if Z allows
        float chickenZoneMinX = useMinX;
        float chickenZoneMaxX = useMaxX;
        float chickenZoneMinZ = useMinZ;
        float chickenZoneMaxZ = useMaxZ;

        // Perforated tray is rear — keep chickens away from extreme rear tray if needed
        // Usable chicken volume height
        float usableH = Mathf.Max(0.05f, useRimY - useFloorY);
        float usableL = useMaxX - useMinX; // along X
        float usableW = useMaxZ - useMinZ; // along Z

        // Max chicken AABB that fits in remaining space beside basket
        float spaceRightOfBasket = useMaxX - (basketB.max.x + 0.02f);
        float spaceFullX = useMaxX - useMinX;
        float spaceZ = useMaxZ - useMinZ;

        var machineXf = machine.transform;
        Vector3 ToLocal(Vector3 w) => machineXf.InverseTransformPoint(w);

        return new Dictionary<string, object>
        {
            ["outerBounds"] = BoundsDict(outer),
            ["floorY_world"] = Round(floorY),
            ["rimY_world"] = Round(rimY),
            ["effectiveInnerLength_X"] = Round(usableL),
            ["effectiveInnerWidth_Z"] = Round(usableW),
            ["effectiveDepth_Y"] = Round(usableH),
            ["wallThickness_X"] = Round(wallThickX),
            ["wallThickness_Z"] = Round(wallThickZ),
            ["innerMin_world"] = V3(new Vector3(useMinX, useFloorY, useMinZ)),
            ["innerMax_world"] = V3(new Vector3(useMaxX, useRimY, useMaxZ)),
            ["innerMin_local"] = V3(ToLocal(new Vector3(useMinX, useFloorY, useMinZ))),
            ["innerMax_local"] = V3(ToLocal(new Vector3(useMaxX, useRimY, useMaxZ))),
            ["basketBounds"] = basket != null ? BoundsDict(basketB) : null,
            ["basketRest"] = rest != null ? AnchorDict(rest, machineXf) : null,
            ["basketLift"] = lift != null ? AnchorDict(lift, machineXf) : null,
            ["waterSurface"] = surface != null ? AnchorDict(surface, machineXf) : null,
            ["waterFlow"] = flow != null ? AnchorDict(flow, machineXf) : null,
            ["spaceRightOfBasket_X"] = Round(spaceRightOfBasket),
            ["spaceFull_X"] = Round(spaceFullX),
            ["space_Z"] = Round(spaceZ),
            ["maxChickenAABB_one"] = V3(new Vector3(
                Mathf.Min(0.28f, spaceFullX * 0.55f),
                Mathf.Min(0.10f, usableH * 0.85f),
                Mathf.Min(0.16f, spaceZ * 0.70f))),
            ["waterSurfaceY"] = surface != null ? Round(surface.position.y) : Round((floorY + rimY) * 0.5f),
            ["waterMinY"] = Round(floorY + 0.02f),
            ["waterMaxY"] = Round(rimY - 0.01f),
            ["surfaceAnchorReasonable"] = surface != null && surface.position.y > floorY + 0.02f && surface.position.y < rimY - 0.005f,
        };
    }

    static Dictionary<string, Material> CreateTempMaterials()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        var dict = new Dictionary<string, Material>();

        dict["chicken"] = GetOrCreateMat(MatDir + "/M_TEMP_WholeChicken_Flesh.mat", lit, m =>
        {
            StripMaps(m);
            m.SetColor("_BaseColor", new Color(0.92f, 0.78f, 0.70f)); // pale flesh
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.35f);
        });

        dict["ginger"] = GetOrCreateMat(MatDir + "/M_TEMP_Ginger.mat", lit, m =>
        {
            StripMaps(m);
            m.SetColor("_BaseColor", new Color(0.85f, 0.72f, 0.35f));
            m.SetFloat("_Smoothness", 0.25f);
        });

        dict["garlic"] = GetOrCreateMat(MatDir + "/M_TEMP_Garlic.mat", lit, m =>
        {
            StripMaps(m);
            m.SetColor("_BaseColor", new Color(0.93f, 0.90f, 0.78f));
            m.SetFloat("_Smoothness", 0.3f);
        });

        dict["onion"] = GetOrCreateMat(MatDir + "/M_TEMP_SpringOnion.mat", lit, m =>
        {
            StripMaps(m);
            m.SetColor("_BaseColor", new Color(0.55f, 0.78f, 0.40f));
            m.SetFloat("_Smoothness", 0.3f);
        });

        dict["broth"] = GetOrCreateMat(MatDir + "/M_TEMP_ChickenBroth.mat", lit, m =>
        {
            StripMaps(m);
            // Pale golden broth, slightly translucent feel via color (opaque-ish, not water-blue)
            m.SetColor("_BaseColor", new Color(0.86f, 0.72f, 0.35f, 0.82f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.55f);
            // Transparent surface
            m.SetFloat("_Surface", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
        });

        dict["fat"] = GetOrCreateMat(MatDir + "/M_TEMP_BrothFatSpot.mat", lit, m =>
        {
            StripMaps(m);
            m.SetColor("_BaseColor", new Color(0.95f, 0.88f, 0.55f, 0.9f));
            m.SetFloat("_Smoothness", 0.7f);
            m.SetFloat("_Surface", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent + 1;
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
        });

        dict["label"] = GetOrCreateMat(MatDir + "/M_TEMP_StepLabel.mat", unlit, m =>
        {
            m.SetColor("_BaseColor", new Color(1f, 0.95f, 0.7f));
        });

        dict["dimBox"] = GetOrCreateMat(MatDir + "/M_TEMP_DimBox.mat", unlit, m =>
        {
            m.SetColor("_BaseColor", new Color(0.2f, 0.8f, 1f, 0.25f));
        });

        AssetDatabase.SaveAssets();
        return dict;
    }

    static Dictionary<string, object> PlaceChickens(GameObject tempRoot, GameObject machine, Dictionary<string, object> measure, Dictionary<string, Material> mats)
    {
        var group = new GameObject("WholeChickens_Blockout");
        group.transform.SetParent(tempRoot.transform, false);

        float floorY = (float)measure["floorY_world"];
        float rimY = (float)measure["rimY_world"];
        var innerMin = Arr((float[])measure["innerMin_world"]);
        var innerMax = Arr((float[])measure["innerMax_world"]);
        var basketB = measure["basketBounds"] as Dictionary<string, object>;
        var bMax = Arr((float[])((Dictionary<string, object>)basketB)["max"]);
        var bMin = Arr((float[])((Dictionary<string, object>)basketB)["min"]);

        // Suggested chicken size fitting shallow tank
        float bodyLen = 0.22f;   // along X (body length)
        float bodyWid = 0.12f;   // along Z
        float bodyH = 0.09f;     // height — must stay under rim and mostly under broth

        // Position chicken 1 in main open area (right of basket / center-right of tank)
        float c1x = Mathf.Clamp((innerMin.x + innerMax.x) * 0.55f, bMax.x + 0.04f + bodyLen * 0.5f, innerMax.x - bodyLen * 0.5f - 0.01f);
        float c1z = (innerMin.z + innerMax.z) * 0.45f;
        float c1y = floorY + bodyH * 0.48f;

        var chicken1 = BuildWholeChicken("WholeChicken_Blockout_01", mats["chicken"]);
        chicken1.transform.SetParent(group.transform, false);
        chicken1.transform.position = new Vector3(c1x, c1y, c1z);
        // Slight rotation for natural resting pose
        chicken1.transform.rotation = Quaternion.Euler(0f, -20f, 0f);
        ScaleChickenToFit(chicken1, bodyLen, bodyWid, bodyH);

        bool oneFits = !PenetratesWalls(chicken1, innerMin, innerMax, floorY, rimY)
                       && !OverlapsBasket(chicken1, bMin, bMax);

        // Try second chicken — left-front or behind first if space
        float c2x = c1x - bodyLen * 0.85f;
        float c2z = c1z + bodyWid * 0.55f;
        // Keep out of basket
        if (c2x - bodyLen * 0.5f < bMax.x + 0.02f)
            c2x = bMax.x + 0.02f + bodyLen * 0.5f;
        float c2y = floorY + bodyH * 0.48f;

        var chicken2 = BuildWholeChicken("WholeChicken_Blockout_02", mats["chicken"]);
        chicken2.transform.SetParent(group.transform, false);
        chicken2.transform.position = new Vector3(c2x, c2y, c2z);
        chicken2.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
        ScaleChickenToFit(chicken2, bodyLen * 0.95f, bodyWid * 0.95f, bodyH * 0.95f);

        bool twoFits = oneFits
                       && !PenetratesWalls(chicken2, innerMin, innerMax, floorY, rimY)
                       && !OverlapsBasket(chicken2, bMin, bMax)
                       && !BoundsOverlap(chicken1, chicken2, 0.008f);

        // If two don't fit without overlap/penetration, disable second and report
        if (!twoFits)
        {
            // Try alternate placement: stack laterally along Z only if width allows
            c2x = c1x;
            c2z = c1z - bodyWid * 0.95f;
            chicken2.transform.position = new Vector3(c2x, c2y, c2z);
            chicken2.transform.rotation = Quaternion.Euler(0f, 160f, 0f);
            twoFits = oneFits
                      && !PenetratesWalls(chicken2, innerMin, innerMax, floorY, rimY)
                      && !OverlapsBasket(chicken2, bMin, bMax)
                      && !BoundsOverlap(chicken1, chicken2, 0.008f);
        }

        if (!twoFits)
        {
            chicken2.SetActive(false);
        }

        // Dimension visualization box (temp)
        var dim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dim.name = "TankInterior_DimBox";
        dim.transform.SetParent(tempRoot.transform, false);
        UnityEngine.Object.DestroyImmediate(dim.GetComponent<Collider>());
        var dimSize = new Vector3(innerMax.x - innerMin.x, rimY - floorY, innerMax.z - innerMin.z);
        dim.transform.position = new Vector3((innerMin.x + innerMax.x) * 0.5f, (floorY + rimY) * 0.5f, (innerMin.z + innerMax.z) * 0.5f);
        dim.transform.localScale = dimSize;
        var dr = dim.GetComponent<Renderer>();
        dr.sharedMaterial = mats["dimBox"];
        // Make wire-like by scaling thin — keep as translucent volume
        SetTransparentUnlit(dr.sharedMaterial, new Color(0.15f, 0.75f, 1f, 0.12f));

        return new Dictionary<string, object>
        {
            ["oneFits"] = oneFits,
            ["twoFits"] = twoFits,
            ["chicken1"] = ObjInfo(chicken1),
            ["chicken2"] = ObjInfo(chicken2),
            ["chicken2Active"] = chicken2.activeSelf,
            ["suggestedSize"] = V3(new Vector3(bodyLen, bodyH, bodyWid)),
            ["recommendedFinalChicken"] = "Length 0.20–0.24m, width 0.10–0.13m, height 0.08–0.10m (lie flat); tank depth ≈0.14m limits upright birds.",
        };
    }

    static GameObject BuildWholeChicken(string name, Material mat)
    {
        var root = new GameObject(name);

        // Body (elongated ellipsoid via scaled sphere)
        var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(0.22f, 0.09f, 0.12f);
        body.transform.localPosition = Vector3.zero;
        UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().sharedMaterial = mat;

        // Breast (slightly raised front)
        var breast = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        breast.name = "Breast";
        breast.transform.SetParent(root.transform, false);
        breast.transform.localScale = new Vector3(0.12f, 0.07f, 0.10f);
        breast.transform.localPosition = new Vector3(0.04f, 0.02f, 0f);
        UnityEngine.Object.DestroyImmediate(breast.GetComponent<Collider>());
        breast.GetComponent<Renderer>().sharedMaterial = mat;

        // Wings
        for (int side = -1; side <= 1; side += 2)
        {
            var wing = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            wing.name = side < 0 ? "Wing_L" : "Wing_R";
            wing.transform.SetParent(root.transform, false);
            wing.transform.localScale = new Vector3(0.035f, 0.04f, 0.02f);
            wing.transform.localRotation = Quaternion.Euler(0f, 0f, side * 55f);
            wing.transform.localPosition = new Vector3(0.01f, 0.01f, side * 0.07f);
            UnityEngine.Object.DestroyImmediate(wing.GetComponent<Collider>());
            wing.GetComponent<Renderer>().sharedMaterial = mat;
        }

        // Legs
        for (int side = -1; side <= 1; side += 2)
        {
            var thigh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            thigh.name = side < 0 ? "Thigh_L" : "Thigh_R";
            thigh.transform.SetParent(root.transform, false);
            thigh.transform.localScale = new Vector3(0.03f, 0.045f, 0.03f);
            thigh.transform.localRotation = Quaternion.Euler(25f, side * 15f, side * 20f);
            thigh.transform.localPosition = new Vector3(-0.07f, -0.01f, side * 0.035f);
            UnityEngine.Object.DestroyImmediate(thigh.GetComponent<Collider>());
            thigh.GetComponent<Renderer>().sharedMaterial = mat;

            var drum = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            drum.name = side < 0 ? "Drumstick_L" : "Drumstick_R";
            drum.transform.SetParent(root.transform, false);
            drum.transform.localScale = new Vector3(0.02f, 0.035f, 0.02f);
            drum.transform.localRotation = Quaternion.Euler(40f, side * 10f, 0f);
            drum.transform.localPosition = new Vector3(-0.11f, -0.025f, side * 0.04f);
            UnityEngine.Object.DestroyImmediate(drum.GetComponent<Collider>());
            drum.GetComponent<Renderer>().sharedMaterial = mat;
        }

        // Simple collider for overlap tests
        var box = root.AddComponent<BoxCollider>();
        box.size = new Vector3(0.24f, 0.10f, 0.14f);
        box.center = new Vector3(-0.01f, 0f, 0f);
        box.isTrigger = true;

        return root;
    }

    static void ScaleChickenToFit(GameObject chicken, float len, float wid, float h)
    {
        // Base authoring size ≈ 0.24 x 0.10 x 0.14
        chicken.transform.localScale = new Vector3(len / 0.24f, h / 0.10f, wid / 0.14f);
    }

    class AromaticsResult
    {
        public Transform root;
        public Dictionary<string, object> data;
    }

    static AromaticsResult PlaceAromatics(GameObject tempRoot, GameObject machine, Dictionary<string, Material> mats)
    {
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var basketMesh = FindDeep(machine.transform, "AromaticsBasket_Mesh");
        Bounds bb = BoundsOf(basketMesh != null ? basketMesh.gameObject : basket.gameObject);

        // Parent under basket so they move with lift — scene override only, not prefab asset
        var set = new GameObject("AromaticsIngredientSet_Blockout");
        set.transform.SetParent(basket, false);
        set.transform.localPosition = Vector3.zero;
        set.transform.localRotation = Quaternion.identity;

        // Also keep a locator under temp root for hierarchy visibility
        var locator = new GameObject("AromaticsIngredientSet_Locator");
        locator.transform.SetParent(tempRoot.transform, false);

        // Ingredients packed inside basket cylinder (~0.12 diameter, ~0.10 tall)
        var ginger = BuildGinger(mats["ginger"]);
        ginger.transform.SetParent(set.transform, false);
        ginger.transform.localPosition = new Vector3(0.015f, 0.01f, 0.01f);

        var garlic = BuildGarlic(mats["garlic"]);
        garlic.transform.SetParent(set.transform, false);
        garlic.transform.localPosition = new Vector3(-0.02f, 0.005f, -0.015f);

        var onion = BuildSpringOnion(mats["onion"]);
        onion.transform.SetParent(set.transform, false);
        onion.transform.localPosition = new Vector3(0.0f, 0.02f, -0.005f);

        // Record that set is parented to basket (prefab instance override in scene)
        PrefabUtility.RecordPrefabInstancePropertyModifications(basket.gameObject);

        return new AromaticsResult
        {
            root = set.transform,
            data = new Dictionary<string, object>
            {
                ["parent"] = basket.name,
                ["worldPos"] = V3(set.transform.position),
                ["basketBounds"] = BoundsDict(bb),
                ["ingredients"] = new[] { "Ginger", "Garlic", "SpringOnion" },
                ["note"] = "Parented to AromaticsBasket_Root as scene instance override only; prefab asset unchanged."
            }
        };
    }

    static GameObject BuildGinger(Material mat)
    {
        var root = new GameObject("Ginger");
        for (int i = 0; i < 3; i++)
        {
            var slice = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            slice.name = "GingerSlice_" + i;
            slice.transform.SetParent(root.transform, false);
            slice.transform.localScale = new Vector3(0.028f, 0.004f, 0.028f);
            slice.transform.localPosition = new Vector3(i * 0.01f - 0.01f, i * 0.006f, i * 0.005f);
            slice.transform.localRotation = Quaternion.Euler(90f, 15f * i, 0f);
            UnityEngine.Object.DestroyImmediate(slice.GetComponent<Collider>());
            slice.GetComponent<Renderer>().sharedMaterial = mat;
        }
        return root;
    }

    static GameObject BuildGarlic(Material mat)
    {
        var root = new GameObject("Garlic");
        for (int i = 0; i < 4; i++)
        {
            var clove = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            clove.name = "Clove_" + i;
            clove.transform.SetParent(root.transform, false);
            float a = i * Mathf.PI * 0.5f;
            clove.transform.localScale = new Vector3(0.018f, 0.022f, 0.016f);
            clove.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.012f, 0.005f, Mathf.Sin(a) * 0.012f);
            UnityEngine.Object.DestroyImmediate(clove.GetComponent<Collider>());
            clove.GetComponent<Renderer>().sharedMaterial = mat;
        }
        return root;
    }

    static GameObject BuildSpringOnion(Material mat)
    {
        var root = new GameObject("SpringOnion");
        for (int i = 0; i < 3; i++)
        {
            var stalk = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            stalk.name = "Stalk_" + i;
            stalk.transform.SetParent(root.transform, false);
            stalk.transform.localScale = new Vector3(0.008f, 0.035f, 0.008f);
            stalk.transform.localPosition = new Vector3(i * 0.01f - 0.01f, 0.01f, i * 0.004f);
            stalk.transform.localRotation = Quaternion.Euler(10f, 20f * i, 5f);
            UnityEngine.Object.DestroyImmediate(stalk.GetComponent<Collider>());
            stalk.GetComponent<Renderer>().sharedMaterial = mat;
        }
        return root;
    }

    static Dictionary<string, object> PlaceBroth(GameObject tempRoot, GameObject machine, Dictionary<string, object> measure, Dictionary<string, Material> mats)
    {
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        float floorY = (float)measure["floorY_world"];
        float rimY = (float)measure["rimY_world"];
        float surfaceY = surface != null ? surface.position.y : (float)measure["waterSurfaceY"];
        var innerMin = Arr((float[])measure["innerMin_world"]);
        var innerMax = Arr((float[])measure["innerMax_world"]);

        bool surfaceOk = (bool)measure["surfaceAnchorReasonable"];
        // Volume from floor to surface
        float volH = Mathf.Max(0.03f, surfaceY - floorY);
        var volume = GameObject.CreatePrimitive(PrimitiveType.Cube);
        volume.name = "ChickenBrothVolume_Blockout";
        volume.transform.SetParent(tempRoot.transform, false);
        UnityEngine.Object.DestroyImmediate(volume.GetComponent<Collider>());
        float inset = 0.012f;
        volume.transform.position = new Vector3(
            (innerMin.x + innerMax.x) * 0.5f,
            floorY + volH * 0.5f,
            (innerMin.z + innerMax.z) * 0.5f);
        volume.transform.localScale = new Vector3(
            (innerMax.x - innerMin.x) - inset * 2f,
            volH,
            (innerMax.z - innerMin.z) - inset * 2f);
        volume.GetComponent<Renderer>().sharedMaterial = mats["broth"];

        // Surface plane slightly above volume top
        var surf = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        surf.name = "ChickenBrothSurface_Blockout";
        surf.transform.SetParent(tempRoot.transform, false);
        UnityEngine.Object.DestroyImmediate(surf.GetComponent<Collider>());
        surf.transform.position = new Vector3(
            (innerMin.x + innerMax.x) * 0.5f,
            surfaceY,
            (innerMin.z + innerMax.z) * 0.5f);
        // Flatten cylinder into disc matching tank footprint roughly
        float sx = ((innerMax.x - innerMin.x) - inset * 2f) * 0.5f;
        float sz = ((innerMax.z - innerMin.z) - inset * 2f) * 0.5f;
        surf.transform.localScale = new Vector3(sx * 2f / 0.5f * 0.5f, 0.002f, sz * 2f / 0.5f * 0.5f);
        // Unity cylinder default radius 0.5, height 2 → scale Y tiny
        surf.transform.localScale = new Vector3(sx / 0.5f, 0.0015f, sz / 0.5f);
        surf.GetComponent<Renderer>().sharedMaterial = mats["broth"];

        // Fat spots
        var fatRoot = new GameObject("BrothFatSpots_Blockout");
        fatRoot.transform.SetParent(tempRoot.transform, false);
        var rng = new System.Random(42);
        for (int i = 0; i < 8; i++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "FatSpot_" + i;
            spot.transform.SetParent(fatRoot.transform, false);
            UnityEngine.Object.DestroyImmediate(spot.GetComponent<Collider>());
            float fx = Mathf.Lerp(innerMin.x + 0.03f, innerMax.x - 0.03f, (float)rng.NextDouble());
            float fz = Mathf.Lerp(innerMin.z + 0.03f, innerMax.z - 0.03f, (float)rng.NextDouble());
            spot.transform.position = new Vector3(fx, surfaceY + 0.0015f, fz);
            float s = 0.015f + (float)rng.NextDouble() * 0.02f;
            spot.transform.localScale = new Vector3(s, 0.003f, s * 0.8f);
            spot.GetComponent<Renderer>().sharedMaterial = mats["fat"];
        }

        return new Dictionary<string, object>
        {
            ["surfaceY"] = Round(surfaceY),
            ["floorY"] = Round(floorY),
            ["rimY"] = Round(rimY),
            ["volumeHeight"] = Round(volH),
            ["surfaceAnchorUsed"] = surface != null,
            ["surfaceAnchorReasonable"] = surfaceOk,
            ["surfaceAnchorWorld"] = surface != null ? V3(surface.position) : null,
            ["recommendedSurfaceY"] = Round(surfaceY),
            ["color"] = "pale golden #DBB859-ish, translucent URP Lit",
        };
    }

    static string[] PlaceStepMarkers(GameObject tempRoot, GameObject machine)
    {
        var steps = new[]
        {
            "1. ADD 1–2 WHOLE CHICKENS",
            "2. ADD AROMATICS TO BASKET",
            "3. PLACE BASKET INTO STOCK",
            "4. ADD WATER (optional / configurable)",
            "5. CLOSE LID",
            "6. START SIMMERING",
            "7. CHICKEN STOCK READY",
        };

        var board = new GameObject("WorkflowSteps_Blockout");
        board.transform.SetParent(tempRoot.transform, false);
        var mb = BoundsOf(machine);
        board.transform.position = new Vector3(mb.center.x, mb.max.y + 0.35f, mb.min.z - 0.15f);

        // Prefer TextMeshPro if available
        for (int i = 0; i < steps.Length; i++)
        {
            var go = new GameObject("Step_" + (i + 1));
            go.transform.SetParent(board.transform, false);
            go.transform.localPosition = new Vector3(0f, -i * 0.07f, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 1.8f;
            tmp.color = new Color(1f, 0.95f, 0.75f);
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.rectTransform.sizeDelta = new Vector2(2.2f, 0.08f);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // face -Z / player
        }

        return steps;
    }

    static Dictionary<string, object> TestBasketLift(GameObject machine, Transform aromaticsSet)
    {
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var rest = FindDeep(machine.transform, "BasketRestAnchor");
        var lift = FindDeep(machine.transform, "BasketLiftTarget");
        var hook = FindDeep(machine.transform, "DetachableHook");
        var lid = FindDeep(machine.transform, "LidAssembly");
        var faucet = FindDeep(machine.transform, "FaucetAssembly");
        var tank = FindDeep(machine.transform, "CookingTank");
        var chickens = GameObject.Find("WholeChickens_Blockout");

        Vector3 origLocal = basket.localPosition;
        Vector3 origWorld = basket.position;

        // Move to lift
        basket.position = lift.position;

        bool Overlap(Transform a, GameObject b)
        {
            if (a == null || b == null) return false;
            return BoundsOverlap(a.gameObject, b, 0.005f);
        }

        var result = new Dictionary<string, object>
        {
            ["restToBasketDistBefore"] = Round(Vector3.Distance(origWorld, rest.position)),
            ["liftAlignDist"] = Round(Vector3.Distance(basket.position, lift.position)),
            ["liftDeltaY"] = Round(lift.position.y - rest.position.y),
            ["aromaticsMovedWithBasket"] = aromaticsSet != null && aromaticsSet.IsChildOf(basket),
            ["hookStaysOnTray"] = hook != null && !hook.IsChildOf(basket),
            ["hookParent"] = hook != null ? hook.parent.name : null,
            ["overlapLid"] = OverlapsRenderers(basket, lid),
            ["overlapFaucet"] = OverlapsRenderers(basket, faucet),
            ["overlapTankWalls"] = OverlapsRenderers(basket, tank), // may soft-contact floor — interpretive
            ["overlapChickens"] = chickens != null && BoundsOverlap(basket.gameObject, chickens, 0.005f),
            ["lidOpenObstructsLift"] = false, // filled below
        };

        // Lid obstruction: if basket lifted AABB intersects lid
        result["lidOpenObstructsLift"] = result["overlapLid"];

        // Restore immediately after recording (caller also restores)
        basket.localPosition = origLocal;
        result["restored"] = true;
        return result;
    }

    static void RestoreBasket(GameObject machine)
    {
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var rest = FindDeep(machine.transform, "BasketRestAnchor");
        if (basket != null && rest != null)
            basket.position = rest.position;
    }

    // ---- helpers ----

    static Dictionary<string, object> MachineInfo(GameObject machine)
    {
        var b = BoundsOf(machine);
        return new Dictionary<string, object>
        {
            ["worldPosition"] = V3(machine.transform.position),
            ["worldEuler"] = V3(machine.transform.eulerAngles),
            ["bounds"] = BoundsDict(b),
            ["facing"] = "identity rotation; control panel / front toward -Z (player)",
        };
    }

    static bool PenetratesWalls(GameObject go, Vector3 innerMin, Vector3 innerMax, float floorY, float rimY)
    {
        var b = BoundsOf(go);
        return b.min.x < innerMin.x - 0.002f || b.max.x > innerMax.x + 0.002f
            || b.min.z < innerMin.z - 0.002f || b.max.z > innerMax.z + 0.002f
            || b.min.y < floorY - 0.005f || b.max.y > rimY + 0.01f;
    }

    static bool OverlapsBasket(GameObject go, Vector3 bMin, Vector3 bMax)
    {
        var b = BoundsOf(go);
        var basket = new Bounds();
        basket.SetMinMax(bMin, bMax);
        basket.Expand(-0.005f);
        return b.Intersects(basket);
    }

    static bool BoundsOverlap(GameObject a, GameObject b, float shrink)
    {
        var ba = BoundsOf(a); ba.Expand(-shrink);
        var bb = BoundsOf(b); bb.Expand(-shrink);
        return ba.Intersects(bb);
    }

    static bool OverlapsRenderers(Transform a, Transform b)
    {
        if (a == null || b == null) return false;
        return BoundsOverlap(a.gameObject, b.gameObject, 0.005f);
    }

    static Dictionary<string, object> ObjInfo(GameObject go)
    {
        var b = BoundsOf(go);
        return new Dictionary<string, object>
        {
            ["name"] = go.name,
            ["active"] = go.activeSelf,
            ["worldPos"] = V3(go.transform.position),
            ["worldEuler"] = V3(go.transform.eulerAngles),
            ["bounds"] = BoundsDict(b),
        };
    }

    static Dictionary<string, object> AnchorDict(Transform t, Transform root)
    {
        return new Dictionary<string, object>
        {
            ["name"] = t.name,
            ["world"] = V3(t.position),
            ["localFromMachine"] = V3(root.InverseTransformPoint(t.position)),
        };
    }

    static Dictionary<string, object> BoundsDict(Bounds b) => new Dictionary<string, object>
    {
        ["center"] = V3(b.center),
        ["size"] = V3(b.size),
        ["min"] = V3(b.min),
        ["max"] = V3(b.max),
    };

    static Material GetOrCreateMat(string path, Shader shader, Action<Material> setup)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else mat.shader = shader;
        setup(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void StripMaps(Material m)
    {
        m.SetTexture("_BaseMap", null);
        m.SetTexture("_MetallicGlossMap", null);
        m.SetTexture("_BumpMap", null);
        m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.DisableKeyword("_NORMALMAP");
        m.SetFloat("_Metallic", 0f);
    }

    static void SetTransparentUnlit(Material m, Color c)
    {
        m.SetColor("_BaseColor", c);
    }

    static Transform FindDeep(Transform t, string token)
    {
        if (t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var f = FindDeep(t.GetChild(i), token);
            if (f != null) return f;
        }
        return null;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0)
        {
            var c = go.GetComponentInChildren<Collider>();
            if (c != null) return c.bounds;
            return new Bounds(go.transform.position, Vector3.one * 0.01f);
        }
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static float Percentile(List<float> sorted, float p)
    {
        if (sorted.Count == 0) return 0;
        float idx = (sorted.Count - 1) * p;
        int i = Mathf.FloorToInt(idx);
        float f = idx - i;
        if (i + 1 < sorted.Count) return Mathf.Lerp(sorted[i], sorted[i + 1], f);
        return sorted[i];
    }

    static Vector3 Arr(float[] a) => new Vector3(a[0], a[1], a[2]);
    static float[] V3(Vector3 v) => new[] { Round(v.x), Round(v.y), Round(v.z) };
    static float Round(float v) => (float)Math.Round(v, 5);

    static void EnsureFolder(string assetPath)
    {
        assetPath = assetPath.Replace('\\', '/');
        if (AssetDatabase.IsValidFolder(assetPath)) return;
        var parts = assetPath.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    static string Json(object obj)
    {
        if (obj == null) return "null";
        if (obj is string s) return "\"" + Esc(s) + "\"";
        if (obj is bool b) return b ? "true" : "false";
        if (obj is int or long or float or double)
            return Convert.ToString(obj, System.Globalization.CultureInfo.InvariantCulture);
        if (obj is float[] fa)
            return "[" + string.Join(",", fa.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";
        if (obj is string[] sa)
            return "[" + string.Join(",", sa.Select(x => "\"" + Esc(x) + "\"")) + "]";
        if (obj is IDictionary<string, object> dict)
            return "{" + string.Join(",", dict.Select(kv => "\"" + Esc(kv.Key) + "\":" + Json(kv.Value))) + "}";
        if (obj is System.Collections.IEnumerable en && obj is not string)
        {
            var items = new List<string>();
            foreach (var it in en) items.Add(Json(it));
            return "[" + string.Join(",", items) + "]";
        }
        return "\"" + Esc(obj.ToString()) + "\"";
    }

    static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");
}
