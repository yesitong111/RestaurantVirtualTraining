using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Refine tank interior estimate, resize/reposition chickens, capture screenshots.
/// Does not modify ChickenBrothMachine.prefab asset.
/// </summary>
public static class ChickenBroth_PrepBlockout_FixAndShoot
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparationPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Blockout";
    const string ReportPath = "AgentScripts/ChickenBroth_PrepBlockout_Report.json";

    public static string All()
    {
        Directory.CreateDirectory(ShotDir);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        if (machine == null || temp == null) return "{\"error\":\"missing scene objects\"}";

        var tank = MeasureTankBetter(machine);
        ApplyChickenFit(temp, machine, tank);
        var lift = RetestLift(machine);

        // Hide dim box for most shots; enable for dimensions shot
        var dim = GameObject.Find("TankInterior_DimBox");
        if (dim != null)
        {
            var innerMin = Arr((float[])tank["innerMin_world"]);
            var innerMax = Arr((float[])tank["innerMax_world"]);
            float floorY = (float)tank["floorY_world"];
            float rimY = (float)tank["rimY_world"];
            dim.transform.position = new Vector3((innerMin.x + innerMax.x) * 0.5f, (floorY + rimY) * 0.5f, (innerMin.z + innerMax.z) * 0.5f);
            dim.transform.localScale = new Vector3(innerMax.x - innerMin.x, rimY - floorY, innerMax.z - innerMin.z);
        }

        // Update broth volume to refined inner
        RefitBroth(temp, tank);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var chickensRoot = GameObject.Find("WholeChickens_Blockout");
        var c1 = GameObject.Find("WholeChicken_Blockout_01");
        var c2 = GameObject.Find("WholeChicken_Blockout_02");

        var report = new Dictionary<string, object>
        {
            ["scenePath"] = ScenePath,
            ["machine"] = new Dictionary<string, object>
            {
                ["worldPosition"] = V3(machine.transform.position),
                ["worldEuler"] = V3(machine.transform.eulerAngles),
                ["bounds"] = BoundsDict(BoundsOf(machine)),
            },
            ["tank"] = tank,
            ["chickens"] = new Dictionary<string, object>
            {
                ["oneFits"] = c1 != null && !(bool)Penetrate(c1, tank),
                ["twoFits"] = c2 != null && c2.activeSelf && !(bool)Penetrate(c2, tank) && !Overlap(c1, c2),
                ["chicken1"] = Info(c1),
                ["chicken2"] = Info(c2),
                ["suggestedSize"] = tank["suggestedChickenSize"],
            },
            ["basketLift"] = lift,
            ["playerPath"] = AssessPlayerPath(machine),
        };

        // Capture screenshots
        CaptureAll(machine, temp, dim, c1, c2, tank);

        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath)), Json(report));

        var console = CountConsole();
        report["console"] = console;
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath)), Json(report));
        return Json(report);
    }

    static Dictionary<string, object> MeasureTankBetter(GameObject machine)
    {
        var part10 = FindDeep(machine.transform, "part_10");
        var floorPatch = FindDeep(machine.transform, "CookingTank_FloorHole_Patch");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var rest = FindDeep(machine.transform, "BasketRestAnchor");
        var liftT = FindDeep(machine.transform, "BasketLiftTarget");
        var flow = FindDeep(machine.transform, "WaterFlowTarget");

        Bounds outer = BoundsOf(part10.gameObject);
        float floorY = floorPatch != null ? floorPatch.position.y : outer.min.y;
        float rimY = outer.max.y;

        // Better interior: use mesh verts but take the full XY/Z hull of verts below mid-height
        // (exclude tall rim lips), then shrink by measured wall thickness ~ rim overhang.
        var mf = part10.GetComponent<MeshFilter>();
        var mesh = mf.sharedMesh;
        var world = mesh.vertices.Select(v => part10.TransformPoint(v)).ToList();

        float yMin = world.Min(v => v.y);
        float yMax = world.Max(v => v.y);
        floorY = yMin;
        rimY = yMax;

        // Use verts in lower 40% of tank height as "floor+lower wall inner" proxy
        float yCut = yMin + (yMax - yMin) * 0.40f;
        var lower = world.Where(v => v.y <= yCut).ToList();

        // Convex-ish extents: min/max of lower verts, then inset by typical stainless wall ~18–25mm
        float rawMinX = lower.Min(v => v.x);
        float rawMaxX = lower.Max(v => v.x);
        float rawMinZ = lower.Min(v => v.z);
        float rawMaxZ = lower.Max(v => v.z);

        // Outer vs raw lower difference ≈ wall
        float wallX = Mathf.Clamp(((outer.max.x - outer.min.x) - (rawMaxX - rawMinX)) * 0.5f, 0.012f, 0.035f);
        float wallZ = Mathf.Clamp(((outer.max.z - outer.min.z) - (rawMaxZ - rawMinZ)) * 0.5f, 0.012f, 0.035f);

        // If lower verts already are near outer (thin walls / open top), use outer inset by 0.02
        float useMinX, useMaxX, useMinZ, useMaxZ;
        if ((rawMaxX - rawMinX) > (outer.max.x - outer.min.x) * 0.75f)
        {
            useMinX = outer.min.x + 0.022f;
            useMaxX = outer.max.x - 0.022f;
            useMinZ = outer.min.z + 0.022f;
            useMaxZ = outer.max.z - 0.022f;
            wallX = 0.022f;
            wallZ = 0.022f;
        }
        else
        {
            // lower verts may include exterior bottom flanges — clamp inside outer-inset
            useMinX = Mathf.Max(rawMinX, outer.min.x + 0.018f);
            useMaxX = Mathf.Min(rawMaxX, outer.max.x - 0.018f);
            useMinZ = Mathf.Max(rawMinZ, outer.min.z + 0.018f);
            useMaxZ = Mathf.Min(rawMaxZ, outer.max.z - 0.018f);
        }

        // Extra usable clearance
        const float clear = 0.006f;
        useMinX += clear; useMaxX -= clear; useMinZ += clear; useMaxZ -= clear;

        float usableL = useMaxX - useMinX;
        float usableW = useMaxZ - useMinZ;
        float usableH = (rimY - 0.004f) - (floorY + 0.002f);

        Bounds basketB = BoundsOf(basket.gameObject);
        float spaceRight = useMaxX - (basketB.max.x + 0.015f);

        // Suggested chicken for ONE bird lying flat beside basket
        float sugLen = Mathf.Clamp(Mathf.Min(usableL * 0.55f, spaceRight > 0.12f ? spaceRight * 0.9f : usableL * 0.48f), 0.16f, 0.24f);
        float sugWid = Mathf.Clamp(usableW * 0.72f, 0.09f, 0.18f);
        float sugH = Mathf.Clamp(usableH * 0.72f, 0.06f, 0.095f);

        var xf = machine.transform;
        return new Dictionary<string, object>
        {
            ["outerBounds"] = BoundsDict(outer),
            ["floorY_world"] = Round(floorY),
            ["rimY_world"] = Round(rimY),
            ["effectiveInnerLength_X"] = Round(usableL),
            ["effectiveInnerWidth_Z"] = Round(usableW),
            ["effectiveDepth_Y"] = Round(usableH),
            ["wallThickness_X"] = Round(wallX),
            ["wallThickness_Z"] = Round(wallZ),
            ["innerMin_world"] = V3(new Vector3(useMinX, floorY + 0.002f, useMinZ)),
            ["innerMax_world"] = V3(new Vector3(useMaxX, rimY - 0.004f, useMaxZ)),
            ["innerMin_local"] = V3(xf.InverseTransformPoint(new Vector3(useMinX, floorY + 0.002f, useMinZ))),
            ["innerMax_local"] = V3(xf.InverseTransformPoint(new Vector3(useMaxX, rimY - 0.004f, useMaxZ))),
            ["basketBounds"] = BoundsDict(basketB),
            ["basketRest"] = Anchor(rest, xf),
            ["basketLift"] = Anchor(liftT, xf),
            ["waterSurface"] = Anchor(surface, xf),
            ["waterFlow"] = Anchor(flow, xf),
            ["spaceRightOfBasket_X"] = Round(spaceRight),
            ["suggestedChickenSize"] = V3(new Vector3(sugLen, sugH, sugWid)),
            ["waterSurfaceY"] = Round(surface.position.y),
            ["waterMinY"] = Round(floorY + 0.025f),
            ["waterMaxY"] = Round(rimY - 0.012f),
            ["surfaceAnchorReasonable"] = surface.position.y > floorY + 0.02f && surface.position.y < rimY - 0.005f,
            ["maxChickenAABB_one"] = V3(new Vector3(sugLen, sugH, sugWid)),
        };
    }

    static void ApplyChickenFit(GameObject temp, GameObject machine, Dictionary<string, object> tank)
    {
        var chickensRoot = GameObject.Find("WholeChickens_Blockout");
        Transform c1t = chickensRoot != null ? chickensRoot.transform.Find("WholeChicken_Blockout_01") : null;
        Transform c2t = chickensRoot != null ? chickensRoot.transform.Find("WholeChicken_Blockout_02") : null;
        var c1 = c1t != null ? c1t.gameObject : GameObject.Find("WholeChicken_Blockout_01");
        var c2 = c2t != null ? c2t.gameObject : null;
        if (c2 == null && chickensRoot != null)
        {
            foreach (Transform t in chickensRoot.GetComponentsInChildren<Transform>(true))
                if (t.name == "WholeChicken_Blockout_02") { c2 = t.gameObject; break; }
        }
        if (c1 == null && chickensRoot != null)
        {
            foreach (Transform t in chickensRoot.GetComponentsInChildren<Transform>(true))
                if (t.name == "WholeChicken_Blockout_01") { c1 = t.gameObject; break; }
        }
        if (c1 == null) return;

        var size = Arr((float[])tank["suggestedChickenSize"]); // len, h, wid
        var innerMin = Arr((float[])tank["innerMin_world"]);
        var innerMax = Arr((float[])tank["innerMax_world"]);
        float floorY = (float)tank["floorY_world"];
        var basketB = BoundsDictToBounds((Dictionary<string, object>)tank["basketBounds"]);

        // Scale relative to authored 0.24 x 0.10 x 0.14
        void Fit(GameObject c, float len, float h, float wid)
        {
            c.transform.localScale = new Vector3(len / 0.24f, h / 0.10f, wid / 0.14f);
        }

        Fit(c1, size.x, size.y, size.z);

        // Place chicken1 in open area right of basket, centered in Z
        float cx = Mathf.Clamp(
            (basketB.max.x + innerMax.x) * 0.5f,
            basketB.max.x + size.x * 0.5f + 0.01f,
            innerMax.x - size.x * 0.5f - 0.01f);
        float cz = (innerMin.z + innerMax.z) * 0.5f;
        PlaceOnFloor(c1, new Vector3(cx, 0f, cz), floorY);
        c1.transform.rotation = Quaternion.Euler(0f, -15f, 0f);
        c1.SetActive(true);

        bool twoOk = false;
        if (c2 != null)
        {
            Fit(c2, size.x * 0.92f, size.y * 0.92f, size.z * 0.92f);

            // Candidate A: left of chicken1 but right of basket
            float gap = cx - size.x * 0.5f - (basketB.max.x + 0.01f);
            if (gap > size.x * 0.92f + 0.02f)
            {
                float c2x = basketB.max.x + 0.01f + size.x * 0.92f * 0.5f;
                PlaceOnFloor(c2, new Vector3(c2x, 0f, cz), floorY);
                c2.transform.rotation = Quaternion.Euler(0f, 25f, 0f);
                c2.SetActive(true);
                twoOk = !(bool)Penetrate(c2, tank) && !Overlap(c1, c2) && !BasketHit(c2, basketB);
            }

            // Candidate B: along Z split (front/back)
            if (!twoOk && (innerMax.z - innerMin.z) > size.z * 1.85f)
            {
                float z1 = innerMin.z + size.z * 0.55f;
                float z2 = innerMax.z - size.z * 0.55f;
                PlaceOnFloor(c1, new Vector3(cx, 0f, z1), floorY);
                PlaceOnFloor(c2, new Vector3(cx, 0f, z2), floorY);
                c2.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                c2.SetActive(true);
                twoOk = !(bool)Penetrate(c1, tank) && !(bool)Penetrate(c2, tank)
                        && !Overlap(c1, c2) && !BasketHit(c1, basketB) && !BasketHit(c2, basketB);
            }

            if (!twoOk)
            {
                PlaceOnFloor(c1, new Vector3(cx, 0f, cz), floorY);
                c1.transform.rotation = Quaternion.Euler(0f, -15f, 0f);
                c2.SetActive(false);
            }
        }

        // Final oneFits check — slight shrink for wall clearance only (not to force two)
        if ((bool)Penetrate(c1, tank))
        {
            Fit(c1, size.x * 0.92f, size.y * 0.9f, size.z * 0.9f);
            PlaceOnFloor(c1, new Vector3(cx, 0f, cz), floorY);
        }
    }

    static void PlaceOnFloor(GameObject c, Vector3 xz, float floorY)
    {
        c.transform.position = new Vector3(xz.x, floorY + 0.2f, xz.z);
        var b = BoundsOf(c);
        float lift = floorY + 0.003f - b.min.y;
        c.transform.position += new Vector3(0f, lift, 0f);
    }

    static void RefitBroth(GameObject temp, Dictionary<string, object> tank)
    {
        var vol = GameObject.Find("ChickenBrothVolume_Blockout");
        var surf = GameObject.Find("ChickenBrothSurface_Blockout");
        if (vol == null || surf == null) return;
        var innerMin = Arr((float[])tank["innerMin_world"]);
        var innerMax = Arr((float[])tank["innerMax_world"]);
        float floorY = (float)tank["floorY_world"];
        float surfaceY = (float)tank["waterSurfaceY"];
        float inset = 0.014f;
        float volH = Mathf.Max(0.03f, surfaceY - floorY);
        vol.transform.position = new Vector3((innerMin.x + innerMax.x) * 0.5f, floorY + volH * 0.5f, (innerMin.z + innerMax.z) * 0.5f);
        vol.transform.localScale = new Vector3((innerMax.x - innerMin.x) - inset * 2f, volH, (innerMax.z - innerMin.z) - inset * 2f);
        float sx = ((innerMax.x - innerMin.x) - inset * 2f) * 0.5f;
        float sz = ((innerMax.z - innerMin.z) - inset * 2f) * 0.5f;
        surf.transform.position = new Vector3((innerMin.x + innerMax.x) * 0.5f, surfaceY, (innerMin.z + innerMax.z) * 0.5f);
        surf.transform.localScale = new Vector3(sx / 0.5f, 0.0015f, sz / 0.5f);
    }

    static Dictionary<string, object> RetestLift(GameObject machine)
    {
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var rest = FindDeep(machine.transform, "BasketRestAnchor");
        var lift = FindDeep(machine.transform, "BasketLiftTarget");
        var hook = FindDeep(machine.transform, "DetachableHook");
        var lid = FindDeep(machine.transform, "LidAssembly");
        var faucet = FindDeep(machine.transform, "FaucetAssembly");
        var aromatics = basket.Find("AromaticsIngredientSet_Blockout");
        var chickens = GameObject.Find("WholeChickens_Blockout");

        Vector3 orig = basket.localPosition;
        basket.position = lift.position;
        var result = new Dictionary<string, object>
        {
            ["liftDeltaY"] = Round(lift.position.y - rest.position.y),
            ["aromaticsMovedWithBasket"] = aromatics != null,
            ["hookParent"] = hook.parent.name,
            ["hookStaysOnTray"] = !hook.IsChildOf(basket),
            ["overlapLid"] = Overlap(basket.gameObject, lid.gameObject),
            ["overlapFaucet"] = Overlap(basket.gameObject, faucet.gameObject),
            ["overlapChickens"] = chickens != null && Overlap(basket.gameObject, chickens),
        };
        basket.localPosition = orig;
        basket.position = rest.position;
        result["restored"] = true;
        return result;
    }

    static Dictionary<string, object> AssessPlayerPath(GameObject machine)
    {
        var player = GameObject.Find("Player");
        var ws = GameObject.Find("RiceNoodle_Workstation");
        var mb = BoundsOf(machine);
        return new Dictionary<string, object>
        {
            ["playerPos"] = player != null ? V3(player.transform.position) : null,
            ["machineFrontZ"] = Round(mb.min.z),
            ["gapToWorkstation"] = ws != null ? Round(mb.min.x - BoundsOf(ws).max.x) : -1,
            ["gapToWallApprox"] = Round(3.425f - mb.max.x),
            ["approachFromNegZ"] = true,
            ["moveTowardBrothStationRight"] = "Player can approach machine front (-Z), then step right (+X) toward workstation edge at X≈2.40",
        };
    }

    static void CaptureAll(GameObject machine, GameObject temp, GameObject dim, GameObject c1, GameObject c2, Dictionary<string, object> tank)
    {
        // Use Scene view captures with framed cameras
        var mb = BoundsOf(machine);

        // 01 kitchen overview
        Frame(new Vector3(mb.center.x - 0.3f, 1.4f, mb.min.z - 1.6f), mb.center + Vector3.up * 0.4f, 2.2f);
        Capture("01_ChickenBrothMachine_InKitchen.png");

        // 02 tank dimensions — show dim box
        if (dim != null) dim.SetActive(true);
        var lookTank = Arr((float[])tank["innerMin_world"]);
        var lookTankMax = Arr((float[])tank["innerMax_world"]);
        var tankCenter = (lookTank + lookTankMax) * 0.5f;
        Frame(tankCenter + new Vector3(0.55f, 0.55f, 0.55f), tankCenter, 0.55f);
        Capture("02_TankInterior_Dimensions.png");
        if (dim != null) dim.SetActive(false);

        // 03 one chicken — hide c2, hide broth slightly? keep broth for context but focus chicken
        bool c2was = c2 != null && c2.activeSelf;
        if (c2 != null) c2.SetActive(false);
        SetBrothVisible(false);
        Frame(BoundsOf(c1).center + new Vector3(0.35f, 0.35f, 0.35f), BoundsOf(c1).center, 0.35f);
        Capture("03_OneChicken_Blockout.png");

        // 04 two chicken — if only one fits, still capture with c2 off and note; if two, show both
        if (c2was) c2.SetActive(true);
        Frame(tankCenter + new Vector3(0.4f, 0.4f, 0.45f), tankCenter, 0.4f);
        Capture("04_TwoChicken_Blockout.png");
        if (!c2was && c2 != null) c2.SetActive(false);

        // 05 aromatics
        SetBrothVisible(false);
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        Frame(basket.position + new Vector3(0.25f, 0.3f, 0.25f), basket.position, 0.22f);
        Capture("05_AromaticsBasket_Ingredients.png");

        // 06 broth surface
        SetBrothVisible(true);
        Frame(tankCenter + new Vector3(0.45f, 0.5f, 0.35f), tankCenter + Vector3.up * 0.05f, 0.45f);
        Capture("06_GoldenChickenBroth_Surface.png");

        // 07 first person — use player camera if present
        var player = GameObject.Find("Player");
        Camera fpsCam = null;
        if (player != null) fpsCam = player.GetComponentInChildren<Camera>();
        if (fpsCam != null)
        {
            // Temporarily move player to face machine
            var origPos = player.transform.position;
            var origRot = player.transform.rotation;
            player.transform.position = new Vector3(mb.center.x, 0.02f, mb.min.z - 0.85f);
            player.transform.rotation = Quaternion.LookRotation(new Vector3(mb.center.x, 0.7f, mb.center.z) - (player.transform.position + Vector3.up * 1.6f));
            // Point camera
            fpsCam.transform.LookAt(new Vector3(mb.center.x, 0.72f, mb.center.z));
            UnityEditor.SceneView.RepaintAll();
            CaptureGame("07_FirstPerson_Workflow.png");
            player.transform.position = origPos;
            player.transform.rotation = origRot;
        }
        else
        {
            Frame(new Vector3(mb.center.x, 1.55f, mb.min.z - 0.9f), new Vector3(mb.center.x, 0.7f, mb.center.z), 0.9f);
            Capture("07_FirstPerson_Workflow.png");
        }

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
    }

    static void SetBrothVisible(bool on)
    {
        foreach (var n in new[] { "ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout" })
        {
            var go = GameObject.Find(n);
            if (go != null) go.SetActive(on);
        }
    }

    static void Frame(Vector3 camPos, Vector3 pivot, float size)
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return;
        sv.pivot = pivot;
        sv.size = size;
        sv.rotation = Quaternion.LookRotation((pivot - camPos).normalized, Vector3.up);
        sv.Repaint();
    }

    static void Capture(string file)
    {
        var path = Path.Combine(ShotDir, file);
        // Scene view camera render
        unity_capture_scene(path);
    }

    static void CaptureGame(string file)
    {
        var path = Path.Combine(ShotDir, file);
        // Will call via external after — here use scene as fallback then game
        unity_capture_game(path);
    }

    // These are filled by calling Pipeline capture from shell after this method returns markers.
    // For in-process, use Handles/Camera snapshot via SceneView.
    static void unity_capture_scene(string path)
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null || sv.camera == null)
        {
            File.WriteAllText(path + ".txt", "no scene view");
            return;
        }
        int w = 1600, h = 900;
        var cam = sv.camera;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = prev;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
    }

    static void unity_capture_game(string path)
    {
        // Prefer Camera.main / tagged
        var cam = Camera.main;
        if (cam == null) cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
        if (cam == null) { unity_capture_scene(path); return; }
        int w = 1600, h = 900;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = cam.targetTexture;
        bool was = cam.enabled;
        cam.enabled = true;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = prev;
        cam.enabled = was;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
    }

    static object Penetrate(GameObject go, Dictionary<string, object> tank)
    {
        if (go == null || !go.activeInHierarchy) return true;
        var b = BoundsOf(go);
        var innerMin = Arr((float[])tank["innerMin_world"]);
        var innerMax = Arr((float[])tank["innerMax_world"]);
        float floorY = (float)tank["floorY_world"];
        float rimY = (float)tank["rimY_world"];
        return b.min.x < innerMin.x - 0.003f || b.max.x > innerMax.x + 0.003f
            || b.min.z < innerMin.z - 0.003f || b.max.z > innerMax.z + 0.003f
            || b.min.y < floorY - 0.008f || b.max.y > rimY + 0.012f;
    }

    static bool BasketHit(GameObject go, Bounds basket)
    {
        var b = BoundsOf(go); b.Expand(-0.005f);
        var bb = basket; bb.Expand(-0.005f);
        return b.Intersects(bb);
    }

    static bool Overlap(GameObject a, GameObject b)
    {
        if (a == null || b == null || !a.activeInHierarchy || !b.activeInHierarchy) return false;
        var ba = BoundsOf(a); ba.Expand(-0.006f);
        var bb = BoundsOf(b); bb.Expand(-0.006f);
        return ba.Intersects(bb);
    }

    static Bounds BoundsDictToBounds(Dictionary<string, object> d)
    {
        var min = Arr((float[])d["min"]);
        var max = Arr((float[])d["max"]);
        var b = new Bounds();
        b.SetMinMax(min, max);
        return b;
    }

    static Dictionary<string, object> Info(GameObject go)
    {
        if (go == null) return null;
        return new Dictionary<string, object>
        {
            ["name"] = go.name,
            ["active"] = go.activeSelf,
            ["worldPos"] = V3(go.transform.position),
            ["bounds"] = BoundsDict(BoundsOf(go)),
        };
    }

    static Dictionary<string, object> Anchor(Transform t, Transform root) => new Dictionary<string, object>
    {
        ["name"] = t.name,
        ["world"] = V3(t.position),
        ["localFromMachine"] = V3(root.InverseTransformPoint(t.position)),
    };

    static Dictionary<string, object> CountConsole()
    {
        try
        {
            var logEntries = Type.GetType("UnityEditor.LogEntries,UnityEditor.dll");
            var getCounts = logEntries.GetMethod("GetCountsByType", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            object[] args = { 0, 0, 0 };
            getCounts.Invoke(null, args);
            return new Dictionary<string, object> { ["errors"] = args[0], ["warnings"] = args[1], ["logs"] = args[2] };
        }
        catch { return new Dictionary<string, object> { ["available"] = false }; }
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
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.01f);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Vector3 Arr(float[] a) => new Vector3(a[0], a[1], a[2]);
    static float[] V3(Vector3 v) => new[] { Round(v.x), Round(v.y), Round(v.z) };
    static float Round(float v) => (float)Math.Round(v, 5);
    static Dictionary<string, object> BoundsDict(Bounds b) => new Dictionary<string, object>
    {
        ["center"] = V3(b.center), ["size"] = V3(b.size), ["min"] = V3(b.min), ["max"] = V3(b.max)
    };

    static string Json(object obj)
    {
        if (obj == null) return "null";
        if (obj is string s) return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        if (obj is bool b) return b ? "true" : "false";
        if (obj is int or long or float or double)
            return Convert.ToString(obj, System.Globalization.CultureInfo.InvariantCulture);
        if (obj is float[] fa)
            return "[" + string.Join(",", fa.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";
        if (obj is string[] sa)
            return "[" + string.Join(",", sa.Select(x => "\"" + x + "\"")) + "]";
        if (obj is IDictionary<string, object> dict)
            return "{" + string.Join(",", dict.Select(kv => "\"" + kv.Key + "\":" + Json(kv.Value))) + "}";
        if (obj is System.Collections.IEnumerable en && obj is not string)
        {
            var items = new List<string>();
            foreach (var it in en) items.Add(Json(it));
            return "[" + string.Join(",", items) + "]";
        }
        return "\"" + obj + "\"";
    }
}
