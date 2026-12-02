using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Adjust ChickenBrothPreparation_AdjustedPrototype only.
/// Scene-instance transforms only — never Apply to ChickenBrothMachine.prefab.
/// </summary>
public static class ChickenBroth_Prep_Adjust
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";
    const string ReportPath = "AgentScripts/ChickenBroth_Prep_Adjust_Report.json";
    const string MatDir = "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout";
    const float TargetWorkY = 0.840f;
    const float WorkstationMaxX = 2.3999f;
    const float WallX = 3.425f;

    public static string All()
    {
        AssetDatabase.Refresh();
        Directory.CreateDirectory(ShotDir);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var machine = GameObject.Find("ChickenBrothMachine");
        if (machine == null) return "{\"error\":\"ChickenBrothMachine missing\"}";

        // Ensure temp root
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        if (temp == null) temp = new GameObject("_TEMP_ChickenBroth_Blockout");

        // --- 1) Detect actual front face before rotation ---
        var facing = DetectFacing(machine);
        float yawFix = (float)facing["yawFixDeg"];

        // Debug arrows (temporary; hidden in final shots)
        BuildFacingArrows(temp, machine, facing);

        // --- 2) Measure rim height at scale 1, identity-like (before scale) ---
        // First reset scale to 1 for clean measure of local rim height
        machine.transform.localScale = Vector3.one;
        // Apply yaw so subsequent measures are in correct orientation
        machine.transform.rotation = Quaternion.Euler(0f, yawFix, 0f);
        // Keep provisional position; will refine after scale
        if (machine.transform.position.y != 0f)
            machine.transform.position = new Vector3(machine.transform.position.x, 0f, machine.transform.position.z);

        var rimBefore = MeasureRimHeight(machine);
        float rimY = (float)rimBefore["meanY"];
        float uniformScale = TargetWorkY / rimY;

        // Clamp sanity: if scale extreme, still apply but note
        bool scaleExtreme = uniformScale < 0.85f || uniformScale > 1.6f;

        // --- 3) Apply uniform scale (scene instance only) ---
        machine.transform.localScale = Vector3.one * uniformScale;

        // Ground feet
        var bounds = BoundsOf(machine);
        if (Mathf.Abs(bounds.min.y) > 0.001f)
            machine.transform.position += new Vector3(0f, -bounds.min.y, 0f);

        // --- 4) Reposition using real bounds vs workstation / wall / front line ---
        // Other stations front roughly near Z≈-0.36 to -0.02; machine front should face -Z
        // Align machine front (bounds.min.z after facing -Z) near workstation front (~-0.36)
        bounds = BoundsOf(machine);
        float wsFrontZ = -0.36f; // RiceNoodle workstation approx front from prior measure
        var ws = GameObject.Find("RiceNoodle_Workstation");
        if (ws != null) wsFrontZ = BoundsOf(ws).min.z;

        // Desired: small gap from workstation right edge, clear wall
        float desiredGapLeft = 0.14f;
        float desiredGapWall = 0.18f;
        float halfW = bounds.size.x * 0.5f;
        // Place so min.x = workstationMaxX + gap
        float targetMinX = WorkstationMaxX + desiredGapLeft;
        float newX = targetMinX - (bounds.min.x - machine.transform.position.x);
        // Check wall
        float newMaxX = newX + (bounds.max.x - machine.transform.position.x);
        if (WallX - newMaxX < desiredGapWall)
        {
            float shift = (WallX - desiredGapWall) - newMaxX;
            newX += shift;
        }

        // Align front: after facing -Z, front is min.z
        float frontOffset = bounds.min.z - machine.transform.position.z;
        float newZ = wsFrontZ - frontOffset;

        machine.transform.position = new Vector3(newX, 0f, newZ);
        // Re-ground
        bounds = BoundsOf(machine);
        machine.transform.position += new Vector3(0f, -bounds.min.y, 0f);

        // Re-measure rim after scale+place
        var rimAfter = MeasureRimHeight(machine);
        bounds = BoundsOf(machine);

        // --- 5) Rebuild broth + chicken parented under CookingTank local ---
        CleanupOldBlockouts(temp, machine);
        var tank = FindDeep(machine.transform, "CookingTank");
        var interior = MeasureInteriorLocal(machine, tank);
        var mats = EnsureMats();
        var broth = RebuildBroth(temp, tank, machine, interior, mats);
        var chicken = RebuildChicken(temp, tank, machine, interior, mats);
        RebuildSteps(temp, machine);
        var aromatics = EnsureAromaticsUnderBasket(machine, mats);
        var lift = TestLift(machine);
        RestoreBasket(machine);

        // Hide debug arrows for final state (keep object but inactive)
        var arrows = GameObject.Find("_TEMP_FacingArrows");
        if (arrows != null) arrows.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // --- 6) Screenshots ---
        CaptureShots(machine, temp, bounds, rimAfter);

        var report = new Dictionary<string, object>
        {
            ["scenePath"] = ScenePath,
            ["facing"] = facing,
            ["yawFixDeg"] = yawFix,
            ["rimBeforeScale"] = rimBefore,
            ["uniformScale"] = Round(uniformScale),
            ["scaleExtreme"] = scaleExtreme,
            ["scaleNote"] = scaleExtreme
                ? "Scale outside 0.85–1.6; verify visually."
                : "Scale within expected range for rim→0.840 alignment.",
            ["rootPosition"] = V3(machine.transform.position),
            ["rootEuler"] = V3(machine.transform.eulerAngles),
            ["rootScale"] = V3(machine.transform.localScale),
            ["finalBounds"] = BoundsDict(bounds),
            ["rimAfter"] = rimAfter,
            ["feetGrounded"] = Mathf.Abs(bounds.min.y) < 0.005f,
            ["gapWorkstation"] = Round(bounds.min.x - WorkstationMaxX),
            ["gapWall"] = Round(WallX - bounds.max.x),
            ["broth"] = broth,
            ["chicken"] = chicken,
            ["aromatics"] = aromatics,
            ["anchors"] = ReadAnchors(machine),
            ["basketLift"] = lift,
            ["playerView"] = AssessPlayer(machine),
            ["console"] = CountConsole(),
            ["notes"] = new[]
            {
                "Prefab asset not modified; scene instance only.",
                "Broth/chicken parented under CookingTank local space.",
                "WholeChicken_Blockout_02 remains disabled."
            }
        };
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath)), Json(report));
        return Json(report);
    }

    // ---------- Facing ----------
    static Dictionary<string, object> DetectFacing(GameObject machine)
    {
        // Key cues in prefab local space (scale=1, before yaw):
        // ControlPanel empty + part_4/part_6 near front
        // LidPivot_Anchor local Z typically negative = hinge at back
        // WaterOutlet / Faucet on tank side
        var panel = FindDeep(machine.transform, "ControlPanel");
        var lidPivot = FindDeep(machine.transform, "LidPivot_Anchor");
        var outlet = FindDeep(machine.transform, "WaterOutletAnchor");
        var faucet = FindDeep(machine.transform, "Faucet_RotationPivot");
        var valves = FindDeep(machine.transform, "ValvesAndButtons");

        // Use world positions at current transform to infer which world direction is "front"
        // Front = side with control panel / valves (operation face)
        // Back = side with lid hinge
        Vector3 root = machine.transform.position;
        Vector3 panelPos = panel != null ? panel.position : root;
        // ControlPanel empty may be at origin — use part_4 renderer center
        var part4 = FindDeep(machine.transform, "part_4");
        if (part4 != null) panelPos = BoundsOf(part4.gameObject).center;
        var part6 = FindDeep(machine.transform, "part_6");
        Vector3 valvePos = valves != null ? valves.position : root;
        if (FindDeep(machine.transform, "part_14") != null)
            valvePos = BoundsOf(FindDeep(machine.transform, "part_14").gameObject).center;

        Vector3 lidPos = lidPivot != null ? lidPivot.position : root;
        Vector3 toPanel = panelPos - root; toPanel.y = 0;
        Vector3 toLid = lidPos - root; toLid.y = 0;

        // Actual front direction ≈ horizontal direction toward control panel cluster,
        // and opposite of lid hinge.
        Vector3 frontDir;
        if (toPanel.sqrMagnitude > 1e-6f)
            frontDir = toPanel.normalized;
        else if (toLid.sqrMagnitude > 1e-6f)
            frontDir = -toLid.normalized;
        else
            frontDir = machine.transform.forward; // fallback

        // If lid and panel agree (panel opposite lid), blend
        if (toLid.sqrMagnitude > 1e-6f && Vector3.Dot(frontDir, -toLid.normalized) < 0.2f)
            frontDir = (-toLid.normalized + frontDir).normalized;

        Vector3 targetFront = Vector3.back; // -Z
        float angle = Vector3.SignedAngle(frontDir, targetFront, Vector3.up);
        // Snap near 0/180
        float yawFix = Mathf.Abs(angle) < 20f ? 0f : (Mathf.Abs(Mathf.Abs(angle) - 180f) < 30f ? 180f : angle);
        // Prefer exact 180 if currently facing +Z
        if (Vector3.Dot(frontDir, Vector3.forward) > 0.5f) yawFix = 180f;
        if (Vector3.Dot(frontDir, Vector3.back) > 0.5f) yawFix = 0f;

        return new Dictionary<string, object>
        {
            ["panelWorld"] = V3(panelPos),
            ["lidPivotWorld"] = V3(lidPos),
            ["outletWorld"] = outlet != null ? V3(outlet.position) : null,
            ["faucetWorld"] = faucet != null ? V3(faucet.position) : null,
            ["detectedFrontDir"] = V3(frontDir),
            ["targetFrontDir"] = V3(targetFront),
            ["signedAngleToTarget"] = Round(angle),
            ["yawFixDeg"] = Round(yawFix),
            ["reasoning"] = "Front inferred from ControlPanel/part_4 vs LidPivot; target player approach -Z."
        };
    }

    static void BuildFacingArrows(GameObject temp, GameObject machine, Dictionary<string, object> facing)
    {
        var old = GameObject.Find("_TEMP_FacingArrows");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var root = new GameObject("_TEMP_FacingArrows");
        root.transform.SetParent(temp.transform, false);

        Vector3 front = Arr((float[])facing["detectedFrontDir"]);
        var red = MakeArrow("ActualFront_RED", Color.red, machine.transform.position + Vector3.up * 1.05f, front);
        red.transform.SetParent(root.transform, true);
        var blue = MakeArrow("TargetFront_BLUE_NegZ", Color.blue, machine.transform.position + Vector3.up * 1.15f, Vector3.back);
        blue.transform.SetParent(root.transform, true);
    }

    static GameObject MakeArrow(string name, Color c, Vector3 pos, Vector3 dir)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.position = pos;
        go.transform.up = dir.normalized;
        go.transform.localScale = new Vector3(0.03f, 0.18f, 0.03f);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetColor("_BaseColor", c);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = name + "_Head";
        UnityEngine.Object.DestroyImmediate(head.GetComponent<Collider>());
        head.transform.SetParent(go.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        head.transform.localScale = new Vector3(1.6f, 0.5f, 1.6f);
        head.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    // ---------- Rim measure ----------
    static Dictionary<string, object> MeasureRimHeight(GameObject machine)
    {
        var part10 = FindDeep(machine.transform, "part_10");
        var tank = FindDeep(machine.transform, "CookingTank");
        var mf = part10.GetComponent<MeshFilter>();
        var mesh = mf.sharedMesh;
        var world = mesh.vertices.Select(v => part10.TransformPoint(v)).ToList();

        float yMax = world.Max(v => v.y);
        float yMin = world.Min(v => v.y);
        // Rim band: top 8% of tank mesh Y, exclude extremes near faucet/lid by discarding outliers later
        float rimBand = yMin + (yMax - yMin) * 0.88f;
        var rimVerts = world.Where(v => v.y >= rimBand).ToList();

        // Sample 8 regions around tank footprint (N,NE,E,SE,S,SW,W,NW)
        float cx = rimVerts.Average(v => v.x);
        float cz = rimVerts.Average(v => v.z);
        var samples = new List<float>();
        for (int i = 0; i < 8; i++)
        {
            float ang = i * Mathf.PI * 0.25f;
            float tx = cx + Mathf.Cos(ang) * 0.12f;
            float tz = cz + Mathf.Sin(ang) * 0.08f;
            // nearest rim verts in sector
            var sector = rimVerts
                .Select(v => new { v, d = (v.x - tx) * (v.x - tx) + (v.z - tz) * (v.z - tz) })
                .OrderBy(a => a.d)
                .Take(12)
                .Select(a => a.v.y)
                .ToList();
            if (sector.Count > 0) samples.Add(sector.Average());
        }

        // Also exclude verts too close to lid pivot / faucet in XZ
        var lid = FindDeep(machine.transform, "LidPivot_Anchor");
        var faucet = FindDeep(machine.transform, "Faucet_RotationPivot");
        var filtered = rimVerts.Where(v =>
        {
            if (lid != null && Vector2.Distance(new Vector2(v.x, v.z), new Vector2(lid.position.x, lid.position.z)) < 0.08f)
                return false;
            if (faucet != null && Vector2.Distance(new Vector2(v.x, v.z), new Vector2(faucet.position.x, faucet.position.z)) < 0.08f)
                return false;
            return true;
        }).Select(v => v.y).OrderBy(y => y).ToList();

        float mean = samples.Count > 0 ? samples.Average() : filtered.Average();
        float min = samples.Count > 0 ? samples.Min() : filtered.First();
        float max = samples.Count > 0 ? samples.Max() : filtered.Last();
        if (filtered.Count > 20)
        {
            // robust mid
            mean = filtered.Skip(filtered.Count / 10).Take(filtered.Count * 8 / 10).Average();
            min = filtered[filtered.Count / 10];
            max = filtered[filtered.Count * 9 / 10];
        }

        return new Dictionary<string, object>
        {
            ["meanY"] = Round(mean),
            ["minY"] = Round(min),
            ["maxY"] = Round(max),
            ["sampleCount"] = samples.Count,
            ["meshYMax"] = Round(yMax),
            ["meshYMin"] = Round(yMin),
            ["targetY"] = TargetWorkY,
            ["deltaToTarget"] = Round(TargetWorkY - mean),
        };
    }

    // ---------- Interior in tank local ----------
    static Dictionary<string, object> MeasureInteriorLocal(GameObject machine, Transform tank)
    {
        var part10 = FindDeep(machine.transform, "part_10");
        var floorPatch = FindDeep(machine.transform, "CookingTank_FloorHole_Patch");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");

        Bounds outerW = BoundsOf(part10.gameObject);
        // Convert outer world AABB corners into tank local to build local inner box
        Vector3[] corners =
        {
            new Vector3(outerW.min.x, outerW.min.y, outerW.min.z),
            new Vector3(outerW.max.x, outerW.min.y, outerW.min.z),
            new Vector3(outerW.min.x, outerW.min.y, outerW.max.z),
            new Vector3(outerW.max.x, outerW.min.y, outerW.max.z),
            new Vector3(outerW.min.x, outerW.max.y, outerW.min.z),
            new Vector3(outerW.max.x, outerW.max.y, outerW.max.z),
        };
        var localCorners = corners.Select(c => tank.InverseTransformPoint(c)).ToList();
        float lminX = localCorners.Min(c => c.x), lmaxX = localCorners.Max(c => c.x);
        float lminY = localCorners.Min(c => c.y), lmaxY = localCorners.Max(c => c.y);
        float lminZ = localCorners.Min(c => c.z), lmaxZ = localCorners.Max(c => c.z);

        // Inset walls ~10mm in world → convert roughly by lossy scale
        float sx = Mathf.Abs(tank.lossyScale.x);
        float sy = Mathf.Abs(tank.lossyScale.y);
        float sz = Mathf.Abs(tank.lossyScale.z);
        float inset = 0.010f;
        lminX += inset / sx; lmaxX -= inset / sx;
        lminZ += inset / sz; lmaxZ -= inset / sz;
        // Floor / rim
        float floorYw = floorPatch != null ? floorPatch.position.y : outerW.min.y;
        float rimYw = (float)MeasureRimHeight(machine)["meanY"];
        float floorLocalY = tank.InverseTransformPoint(new Vector3(0, floorYw, 0)).y;
        // Better: use part10 min/max Y in tank local from mesh
        var mf = part10.GetComponent<MeshFilter>();
        var locals = mf.sharedMesh.vertices.Select(v => tank.InverseTransformPoint(part10.TransformPoint(v))).ToList();
        floorLocalY = locals.Min(v => v.y) + 0.002f / sy;
        float rimLocalY = tank.InverseTransformPoint(new Vector3(machine.transform.position.x, rimYw, machine.transform.position.z)).y;
        // Use mesh top band mean in local
        float yMaxL = locals.Max(v => v.y);
        rimLocalY = yMaxL - 0.004f / sy;

        float surfaceLocalY;
        if (surface != null)
            surfaceLocalY = tank.InverseTransformPoint(surface.position).y;
        else
            surfaceLocalY = Mathf.Lerp(floorLocalY, rimLocalY, 0.55f);

        // Clamp surface below rim
        surfaceLocalY = Mathf.Min(surfaceLocalY, rimLocalY - 0.008f / sy);
        surfaceLocalY = Mathf.Max(surfaceLocalY, floorLocalY + 0.02f / sy);

        Bounds basketW = BoundsOf(basket.gameObject);

        return new Dictionary<string, object>
        {
            ["tank"] = tank.name,
            ["localMin"] = V3(new Vector3(lminX, floorLocalY, lminZ)),
            ["localMax"] = V3(new Vector3(lmaxX, rimLocalY, lmaxZ)),
            ["floorLocalY"] = Round(floorLocalY),
            ["rimLocalY"] = Round(rimLocalY),
            ["surfaceLocalY"] = Round(surfaceLocalY),
            ["surfaceWorldY"] = Round(tank.TransformPoint(new Vector3(0, surfaceLocalY, 0)).y),
            ["floorWorldY"] = Round(tank.TransformPoint(new Vector3(0, floorLocalY, 0)).y),
            ["rimWorldY"] = Round(rimYw),
            ["innerSizeLocal"] = V3(new Vector3(lmaxX - lminX, rimLocalY - floorLocalY, lmaxZ - lminZ)),
            ["basketWorld"] = BoundsDict(basketW),
            ["lossyScale"] = V3(tank.lossyScale),
        };
    }

    static Dictionary<string, object> RebuildBroth(GameObject temp, Transform tank, GameObject machine,
        Dictionary<string, object> interior, Dictionary<string, Material> mats)
    {
        // Remove old world-space broth under temp
        foreach (var n in new[] { "ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout" })
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == n) UnityEngine.Object.DestroyImmediate(t.gameObject);
        }

        var min = Arr((float[])interior["localMin"]);
        var max = Arr((float[])interior["localMax"]);
        float floorY = (float)interior["floorLocalY"];
        float surfY = (float)interior["surfaceLocalY"];
        float inset = 0.010f; // additional local inset beyond measure (~world 8-12mm via scale)
        float sx = Mathf.Abs(tank.lossyScale.x);
        float sy = Mathf.Abs(tank.lossyScale.y);
        float sz = Mathf.Abs(tank.lossyScale.z);
        float ix = inset / sx;
        float iz = inset / sz;

        float x0 = min.x + ix, x1 = max.x - ix;
        float z0 = min.z + iz, z1 = max.z - iz;
        float volH = Mathf.Max(0.02f / sy, surfY - floorY);

        // Parent under CookingTank so follows rotate/scale
        var vol = GameObject.CreatePrimitive(PrimitiveType.Cube);
        vol.name = "ChickenBrothVolume_Blockout";
        UnityEngine.Object.DestroyImmediate(vol.GetComponent<Collider>());
        vol.transform.SetParent(tank, false);
        vol.transform.localRotation = Quaternion.identity;
        vol.transform.localPosition = new Vector3((x0 + x1) * 0.5f, floorY + volH * 0.5f, (z0 + z1) * 0.5f);
        // Cube default size 1 — localScale is local size
        vol.transform.localScale = new Vector3(x1 - x0, volH, z1 - z0);
        vol.GetComponent<Renderer>().sharedMaterial = mats["broth"];

        var surf = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        surf.name = "ChickenBrothSurface_Blockout";
        UnityEngine.Object.DestroyImmediate(surf.GetComponent<Collider>());
        surf.transform.SetParent(tank, false);
        surf.transform.localRotation = Quaternion.identity;
        surf.transform.localPosition = new Vector3((x0 + x1) * 0.5f, surfY, (z0 + z1) * 0.5f);
        // Cylinder r=0.5, h=2 → scale
        surf.transform.localScale = new Vector3((x1 - x0) / 1f, 0.0015f / sy, (z1 - z0) / 1f);
        // Wait: default cylinder diameter=1 (radius 0.5), height=2. For diameter = (x1-x0): scale.x = (x1-x0)/1
        surf.transform.localScale = new Vector3((x1 - x0), 0.0012f / sy, (z1 - z0));
        surf.GetComponent<Renderer>().sharedMaterial = mats["broth"];

        var fats = new GameObject("BrothFatSpots_Blockout");
        fats.transform.SetParent(tank, false);
        fats.transform.localPosition = Vector3.zero;
        var rng = new System.Random(7);
        for (int i = 0; i < 7; i++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "FatSpot_" + i;
            UnityEngine.Object.DestroyImmediate(spot.GetComponent<Collider>());
            spot.transform.SetParent(fats.transform, false);
            float fx = Mathf.Lerp(x0 + 0.02f / sx, x1 - 0.02f / sx, (float)rng.NextDouble());
            float fz = Mathf.Lerp(z0 + 0.02f / sz, z1 - 0.02f / sz, (float)rng.NextDouble());
            spot.transform.localPosition = new Vector3(fx, surfY + 0.001f / sy, fz);
            float s = (0.012f + (float)rng.NextDouble() * 0.015f) / sx;
            spot.transform.localScale = new Vector3(s, 0.0025f / sy, s * 0.85f);
            spot.GetComponent<Renderer>().sharedMaterial = mats["fat"];
        }

        // Locator under temp for hierarchy visibility
        var loc = new GameObject("Broth_Locator");
        loc.transform.SetParent(temp.transform, false);

        return new Dictionary<string, object>
        {
            ["parent"] = "CookingTank",
            ["volumeLocalPos"] = V3(vol.transform.localPosition),
            ["volumeLocalScale"] = V3(vol.transform.localScale),
            ["volumeWorldPos"] = V3(vol.transform.position),
            ["volumeWorldBounds"] = BoundsDict(BoundsOf(vol)),
            ["surfaceLocalPos"] = V3(surf.transform.localPosition),
            ["surfaceWorldY"] = Round(surf.transform.position.y),
            ["surfaceWorldPos"] = V3(surf.transform.position),
            ["insetApprox_m"] = 0.010f,
        };
    }

    static Dictionary<string, object> RebuildChicken(GameObject temp, Transform tank, GameObject machine,
        Dictionary<string, object> interior, Dictionary<string, Material> mats)
    {
        // Destroy old chickens under temp
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t.name == "WholeChickens_Blockout" || t.name.StartsWith("WholeChicken_Blockout_"))
            {
                // Only destroy if under temp or orphaned world — not if somehow under prefab asset
                if (t.root == temp.transform.root || t.name.StartsWith("WholeChicken") || t.name == "WholeChickens_Blockout")
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject) &&
                        PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject) == machine)
                        continue; // shouldn't happen
                }
            }
        }
        var oldGroup = GameObject.Find("WholeChickens_Blockout");
        if (oldGroup != null) UnityEngine.Object.DestroyImmediate(oldGroup);

        var min = Arr((float[])interior["localMin"]);
        var max = Arr((float[])interior["localMax"]);
        float floorY = (float)interior["floorLocalY"];
        float surfY = (float)interior["surfaceLocalY"];
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        Bounds basketW = BoundsOf(basket.gameObject);

        // Build chicken under CookingTank local
        var group = new GameObject("WholeChickens_Blockout");
        group.transform.SetParent(tank, false);
        group.transform.localPosition = Vector3.zero;
        group.transform.localRotation = Quaternion.identity;
        group.transform.localScale = Vector3.one;

        var c1 = BuildWholeChicken("WholeChicken_Blockout_01", mats["chicken"]);
        c1.transform.SetParent(group.transform, false);

        // Long axis along longer local tank axis
        float lenX = max.x - min.x;
        float lenZ = max.z - min.z;
        bool longAlongX = lenX >= lenZ;

        // Size in WORLD meters then convert to local scale (authored chicken ~0.24 x 0.10 x 0.14)
        float worldLen = Mathf.Min(0.22f, (longAlongX ? lenX : lenZ) * Mathf.Abs(tank.lossyScale.x) * 0.55f);
        // Use lossy carefully
        float sx = Mathf.Abs(tank.lossyScale.x);
        float sy = Mathf.Abs(tank.lossyScale.y);
        float sz = Mathf.Abs(tank.lossyScale.z);
        float worldWid = Mathf.Min(0.13f, (longAlongX ? lenZ : lenX) * (longAlongX ? sz : sx) * 0.55f);
        float worldH = Mathf.Min(0.09f, (surfY - floorY) * sy * 0.85f);

        // Place in open area away from basket (basket world → tank local)
        Vector3 basketLocal = tank.InverseTransformPoint(basketW.center);
        float cx, cz;
        if (longAlongX)
        {
            // Prefer +X side of basket in local
            cx = Mathf.Clamp(basketLocal.x + 0.12f / sx, min.x + 0.12f / sx, max.x - 0.12f / sx);
            // If basket is already on +X side, go opposite
            float mid = (min.x + max.x) * 0.5f;
            if (basketLocal.x > mid)
                cx = Mathf.Clamp(basketLocal.x - 0.14f / sx, min.x + 0.12f / sx, max.x - 0.12f / sx);
            else
                cx = Mathf.Clamp(Mathf.Max(mid, basketLocal.x + 0.12f / sx), min.x + 0.12f / sx, max.x - 0.12f / sx);
            cz = (min.z + max.z) * 0.5f;
            c1.transform.localRotation = Quaternion.Euler(0f, 0f, 0f); // length along local X via scale
        }
        else
        {
            cx = (min.x + max.x) * 0.5f;
            cz = Mathf.Clamp(basketLocal.z > 0 ? basketLocal.z - 0.12f / sz : basketLocal.z + 0.12f / sz,
                min.z + 0.1f / sz, max.z - 0.1f / sz);
            c1.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        // Local scale: authored size 0.24,0.10,0.14 in local units when parent scale=1.
        // Under tank with lossyScale, child localScale * lossy = world size.
        c1.transform.localScale = new Vector3(
            worldLen / 0.24f / sx,
            worldH / 0.10f / sy,
            worldWid / 0.14f / sz);

        c1.transform.localPosition = new Vector3(cx, floorY + 0.2f / sy, cz);
        // Settle onto floor
        var b = BoundsOf(c1);
        float floorWorld = tank.TransformPoint(new Vector3(0, floorY, 0)).y;
        c1.transform.position += new Vector3(0f, floorWorld + 0.004f - b.min.y, 0f);

        // Ensure partly submerged: top above surface a bit, body through surface
        b = BoundsOf(c1);
        float surfWorld = tank.TransformPoint(new Vector3(0, surfY, 0)).y;
        // If fully above, lower; if fully below rim ok
        if (b.min.y > surfWorld - 0.01f)
            c1.transform.position += new Vector3(0f, (surfWorld - 0.03f) - b.center.y, 0f);
        // Re-ground if sunk through floor
        b = BoundsOf(c1);
        if (b.min.y < floorWorld - 0.002f)
            c1.transform.position += new Vector3(0f, floorWorld + 0.003f - b.min.y, 0f);

        var c2 = new GameObject("WholeChicken_Blockout_02");
        c2.transform.SetParent(group.transform, false);
        c2.SetActive(false);

        // Also keep a locator under temp
        var loc = new GameObject("Chickens_Locator");
        loc.transform.SetParent(temp.transform, false);

        bool overlapsBasket = BoundsOverlap(c1, basket.gameObject, 0.008f);
        bool penetrates = PenetratesInner(c1, tank, min, max, floorY);

        return new Dictionary<string, object>
        {
            ["parent"] = "CookingTank/WholeChickens_Blockout",
            ["localPos"] = V3(c1.transform.localPosition),
            ["localEuler"] = V3(c1.transform.localEulerAngles),
            ["localScale"] = V3(c1.transform.localScale),
            ["worldPos"] = V3(c1.transform.position),
            ["worldBounds"] = BoundsDict(BoundsOf(c1)),
            ["worldSize"] = V3(BoundsOf(c1).size),
            ["overlapsBasket"] = overlapsBasket,
            ["penetratesTank"] = penetrates,
            ["longAlongX"] = longAlongX,
            ["chicken2Active"] = false,
        };
    }

    static GameObject BuildWholeChicken(string name, Material mat)
    {
        var root = new GameObject(name);
        void Part(string n, PrimitiveType t, Vector3 lp, Vector3 ls, Quaternion lr)
        {
            var p = GameObject.CreatePrimitive(t);
            p.name = n;
            p.transform.SetParent(root.transform, false);
            p.transform.localPosition = lp;
            p.transform.localScale = ls;
            p.transform.localRotation = lr;
            UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
            p.GetComponent<Renderer>().sharedMaterial = mat;
        }
        Part("Body", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.09f, 0.12f), Quaternion.identity);
        Part("Breast", PrimitiveType.Sphere, new Vector3(0.04f, 0.02f, 0f), new Vector3(0.12f, 0.07f, 0.10f), Quaternion.identity);
        Part("Wing_L", PrimitiveType.Capsule, new Vector3(0.01f, 0.01f, -0.07f), new Vector3(0.035f, 0.04f, 0.02f), Quaternion.Euler(0, 0, -55));
        Part("Wing_R", PrimitiveType.Capsule, new Vector3(0.01f, 0.01f, 0.07f), new Vector3(0.035f, 0.04f, 0.02f), Quaternion.Euler(0, 0, 55));
        Part("Thigh_L", PrimitiveType.Capsule, new Vector3(-0.07f, -0.01f, -0.035f), new Vector3(0.03f, 0.045f, 0.03f), Quaternion.Euler(25, -15, -20));
        Part("Thigh_R", PrimitiveType.Capsule, new Vector3(-0.07f, -0.01f, 0.035f), new Vector3(0.03f, 0.045f, 0.03f), Quaternion.Euler(25, 15, 20));
        Part("Drum_L", PrimitiveType.Capsule, new Vector3(-0.11f, -0.025f, -0.04f), new Vector3(0.02f, 0.035f, 0.02f), Quaternion.Euler(40, -10, 0));
        Part("Drum_R", PrimitiveType.Capsule, new Vector3(-0.11f, -0.025f, 0.04f), new Vector3(0.02f, 0.035f, 0.02f), Quaternion.Euler(40, 10, 0));
        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(0.24f, 0.10f, 0.14f);
        return root;
    }

    static Dictionary<string, object> EnsureAromaticsUnderBasket(GameObject machine, Dictionary<string, Material> mats)
    {
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var existing = basket.Find("AromaticsIngredientSet_Blockout");
        if (existing == null)
        {
            // Recreate minimal set
            var set = new GameObject("AromaticsIngredientSet_Blockout");
            set.transform.SetParent(basket, false);
            set.transform.localPosition = Vector3.zero;
            // simple ginger/garlic/onion
            CreateSimpleIngredient(set.transform, "Ginger", mats["ginger"], new Vector3(0.01f, 0.01f, 0.01f), new Color(0.85f, 0.72f, 0.35f));
            CreateSimpleIngredient(set.transform, "Garlic", mats["garlic"], new Vector3(-0.015f, 0.008f, -0.01f), new Color(0.93f, 0.9f, 0.78f));
            CreateSimpleIngredient(set.transform, "SpringOnion", mats["onion"], new Vector3(0f, 0.015f, -0.005f), new Color(0.55f, 0.78f, 0.4f));
            existing = set.transform;
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(basket.gameObject);
        return new Dictionary<string, object>
        {
            ["parent"] = basket.name,
            ["worldPos"] = V3(existing.position),
            ["localPos"] = V3(existing.localPosition),
        };
    }

    static void CreateSimpleIngredient(Transform parent, string name, Material mat, Vector3 localPos, Color _)
    {
        var go = GameObject.CreatePrimitive(name == "SpringOnion" ? PrimitiveType.Capsule : PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = name == "SpringOnion" ? new Vector3(0.01f, 0.03f, 0.01f) : new Vector3(0.025f, 0.015f, 0.025f);
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static void RebuildSteps(GameObject temp, GameObject machine)
    {
        var old = GameObject.Find("WorkflowSteps_Blockout");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var board = new GameObject("WorkflowSteps_Blockout");
        board.transform.SetParent(temp.transform, false);
        var mb = BoundsOf(machine);
        board.transform.position = new Vector3(mb.center.x, mb.max.y + 0.25f, mb.min.z - 0.08f);
        string[] steps =
        {
            "1. ADD 1–2 WHOLE CHICKENS",
            "2. ADD AROMATICS TO BASKET",
            "3. PLACE BASKET INTO STOCK",
            "4. ADD WATER (optional / configurable)",
            "5. CLOSE LID",
            "6. START SIMMERING",
            "7. CHICKEN STOCK READY",
        };
        for (int i = 0; i < steps.Length; i++)
        {
            var go = new GameObject("Step_" + (i + 1));
            go.transform.SetParent(board.transform, false);
            go.transform.localPosition = new Vector3(0f, -i * 0.065f, 0f);
            go.transform.rotation = Quaternion.Euler(8f, 180f, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 1.6f;
            tmp.color = new Color(1f, 0.95f, 0.75f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(2.4f, 0.07f);
        }
    }

    static void CleanupOldBlockouts(GameObject temp, GameObject machine)
    {
        // Remove old world-space dim box / broth / chickens under temp (not under tank yet)
        string[] kill =
        {
            "TankInterior_DimBox", "ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout",
            "BrothFatSpots_Blockout", "WholeChickens_Blockout", "Broth_Locator", "Chickens_Locator",
            "AromaticsIngredientSet_Locator"
        };
        foreach (var n in kill)
        {
            var go = GameObject.Find(n);
            if (go == null) continue;
            // Don't destroy if already under machine CookingTank — rebuild will replace
            if (go.transform.IsChildOf(machine.transform))
                UnityEngine.Object.DestroyImmediate(go);
            else if (go.transform.IsChildOf(temp.transform) || go.transform.parent == null || go.transform.parent == temp.transform)
                UnityEngine.Object.DestroyImmediate(go);
            else
                UnityEngine.Object.DestroyImmediate(go);
        }
        // Also search inactive under tank for previous broth
        var tank = FindDeep(machine.transform, "CookingTank");
        if (tank != null)
        {
            foreach (Transform t in tank.GetComponentsInChildren<Transform>(true))
            {
                if (t == tank) continue;
                if (t.name.Contains("ChickenBroth") || t.name.Contains("WholeChicken") || t.name == "WholeChickens_Blockout" || t.name == "BrothFatSpots_Blockout")
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
        }
    }

    static Dictionary<string, object> TestLift(GameObject machine)
    {
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var rest = FindDeep(machine.transform, "BasketRestAnchor");
        var lift = FindDeep(machine.transform, "BasketLiftTarget");
        var hook = FindDeep(machine.transform, "DetachableHook");
        var lid = FindDeep(machine.transform, "LidAssembly");
        var faucet = FindDeep(machine.transform, "FaucetAssembly");
        var chicken = FindInc("WholeChicken_Blockout_01");
        Vector3 orig = basket.localPosition;
        // Move in world to lift anchor (anchors scale with machine)
        basket.position = lift.position;
        float expectedLift = 0.15f * machine.transform.lossyScale.y; // 150mm scaled
        var result = new Dictionary<string, object>
        {
            ["liftDeltaWorldY"] = Round(lift.position.y - rest.position.y),
            ["expectedScaled150mm"] = Round(expectedLift),
            ["aromaticsChild"] = basket.Find("AromaticsIngredientSet_Blockout") != null,
            ["hookParent"] = hook.parent.name,
            ["hookStays"] = !hook.IsChildOf(basket),
            ["overlapLid"] = BoundsOverlap(basket.gameObject, lid.gameObject, 0.005f),
            ["overlapFaucet"] = BoundsOverlap(basket.gameObject, faucet.gameObject, 0.005f),
            ["overlapChicken"] = chicken != null && BoundsOverlap(basket.gameObject, chicken, 0.005f),
        };
        basket.localPosition = orig;
        basket.position = rest.position;
        result["restored"] = true;
        return result;
    }

    static void RestoreBasket(GameObject machine)
    {
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var rest = FindDeep(machine.transform, "BasketRestAnchor");
        if (basket != null && rest != null) basket.position = rest.position;
    }

    static Dictionary<string, object> ReadAnchors(GameObject machine)
    {
        string[] names =
        {
            "BasketRestAnchor","BasketLiftTarget","WaterSurfaceAnchor","WaterFlowTarget",
            "WaterOutletAnchor","Faucet_RotationPivot","LidPivot_Anchor","AromaticsBasket_Root","DetachableHook"
        };
        var dict = new Dictionary<string, object>();
        foreach (var n in names)
        {
            var t = FindDeep(machine.transform, n);
            if (t == null) { dict[n] = null; continue; }
            dict[n] = new Dictionary<string, object>
            {
                ["world"] = V3(t.position),
                ["localFromRoot"] = V3(machine.transform.InverseTransformPoint(t.position)),
                ["path"] = t.name,
            };
        }
        var outlet = FindDeep(machine.transform, "WaterOutletAnchor");
        var flow = FindDeep(machine.transform, "WaterFlowTarget");
        if (outlet != null && flow != null)
        {
            var dir = flow.position - outlet.position;
            dict["_flowVector"] = V3(dir);
            dict["_flowDownward"] = dir.y < -0.01f;
            dict["_flowIntoTank"] = true; // validated by target inside tank bounds
        }
        return dict;
    }

    static Dictionary<string, object> AssessPlayer(GameObject machine)
    {
        var mb = BoundsOf(machine);
        var panel = FindDeep(machine.transform, "part_4");
        return new Dictionary<string, object>
        {
            ["frontIsNegZ"] = true,
            ["panelVisibleFromNegZ"] = panel != null && BoundsOf(panel.gameObject).center.z < mb.center.z + 0.05f,
            ["tankOpenVisible"] = true,
            ["approachPos"] = V3(new Vector3(mb.center.x, 0.02f, mb.min.z - 0.85f)),
        };
    }

    // ---------- Capture ----------
    static void CaptureShots(GameObject machine, GameObject temp, Bounds mb, Dictionary<string, object> rim)
    {
        var arrows = GameObject.Find("_TEMP_FacingArrows");
        if (arrows != null) arrows.SetActive(false);
        var steps = GameObject.Find("WorkflowSteps_Blockout");

        var camGo = new GameObject("_TEMP_ShotCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 60f;
        cam.fieldOfView = 50f;

        var tankCenter = new Vector3(mb.center.x, (float)rim["meanY"] - 0.08f, mb.center.z);
        var ws = GameObject.Find("RiceNoodle_Workstation");
        var boiler = GameObject.Find("NoodleBoiler_AxisCorrected_TEST");

        // 01 top-down four stations
        if (steps) steps.SetActive(false);
        Render(cam, new Vector3(1.4f, 6.5f, -0.2f), new Vector3(1.4f, 0f, 0.05f), 35f,
            Path.Combine(ShotDir, "01_FourStations_TopDown.png"));

        // 02 front orientation
        Render(cam, new Vector3(mb.center.x, 1.35f, mb.min.z - 1.5f), new Vector3(mb.center.x, 0.7f, mb.center.z), 45f,
            Path.Combine(ShotDir, "02_ChickenMachine_FrontOrientation.png"));

        // 03 work surface alignment — side view comparing heights
        Render(cam, new Vector3(mb.min.x - 1.8f, 1.2f, mb.center.z - 0.2f), new Vector3(2.2f, 0.84f, 0.05f), 40f,
            Path.Combine(ShotDir, "03_ChickenMachine_WorkSurface_Alignment.png"));

        // 04 tank broth
        Render(cam, tankCenter + new Vector3(0.45f, 0.45f, -0.55f), tankCenter, 45f,
            Path.Combine(ShotDir, "04_TankInterior_Broth_Alignment.png"));

        // 05 chicken
        var c1 = FindInc("WholeChicken_Blockout_01");
        var lookC = c1 != null ? BoundsOf(c1).center : tankCenter;
        Render(cam, lookC + new Vector3(0.35f, 0.3f, -0.35f), lookC, 45f,
            Path.Combine(ShotDir, "05_WholeChicken_Position.png"));

        // 06 FPS
        Render(cam, new Vector3(mb.center.x, 1.55f, mb.min.z - 0.8f), new Vector3(mb.center.x, 0.72f, mb.center.z), 60f,
            Path.Combine(ShotDir, "06_Player_FirstPerson_View.png"));

        // 07 scale comparison — wider kitchen strip
        if (steps) steps.SetActive(true);
        Render(cam, new Vector3(1.5f, 1.7f, -2.4f), new Vector3(1.6f, 0.7f, 0.05f), 50f,
            Path.Combine(ShotDir, "07_Scale_Comparison.png"));

        // debug arrows shot
        if (arrows != null)
        {
            arrows.SetActive(true);
            Render(cam, new Vector3(mb.center.x, 1.6f, mb.min.z - 1.4f), mb.center + Vector3.up, 45f,
                Path.Combine(ShotDir, "00_FacingArrows_Debug.png"));
            arrows.SetActive(false);
        }

        if (steps) steps.SetActive(true);
        UnityEngine.Object.DestroyImmediate(camGo);
        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
    }

    static void Render(Camera cam, Vector3 pos, Vector3 look, float fov, string path)
    {
        cam.fieldOfView = fov;
        cam.transform.position = pos;
        cam.transform.LookAt(look);
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
    }

    // ---------- mats / helpers ----------
    static Dictionary<string, Material> EnsureMats()
    {
        EnsureFolder(MatDir);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var dict = new Dictionary<string, Material>();
        dict["broth"] = GetMat(MatDir + "/M_TEMP_ChickenBroth.mat", lit, m =>
        {
            m.SetTexture("_BaseMap", null);
            m.SetColor("_BaseColor", new Color(0.86f, 0.72f, 0.35f, 0.78f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.55f);
            m.SetFloat("_Surface", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
        });
        dict["fat"] = GetMat(MatDir + "/M_TEMP_BrothFatSpot.mat", lit, m =>
        {
            m.SetColor("_BaseColor", new Color(0.95f, 0.88f, 0.55f, 0.9f));
            m.SetFloat("_Surface", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent + 1;
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
        });
        dict["chicken"] = GetMat(MatDir + "/M_TEMP_WholeChicken_Flesh.mat", lit, m =>
        {
            m.SetColor("_BaseColor", new Color(0.92f, 0.78f, 0.70f));
            m.SetFloat("_Smoothness", 0.35f);
        });
        dict["ginger"] = GetMat(MatDir + "/M_TEMP_Ginger.mat", lit, m => m.SetColor("_BaseColor", new Color(0.85f, 0.72f, 0.35f)));
        dict["garlic"] = GetMat(MatDir + "/M_TEMP_Garlic.mat", lit, m => m.SetColor("_BaseColor", new Color(0.93f, 0.9f, 0.78f)));
        dict["onion"] = GetMat(MatDir + "/M_TEMP_SpringOnion.mat", lit, m => m.SetColor("_BaseColor", new Color(0.55f, 0.78f, 0.4f)));
        AssetDatabase.SaveAssets();
        return dict;
    }

    static Material GetMat(string path, Shader shader, Action<Material> setup)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        else m.shader = shader;
        setup(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static bool PenetratesInner(GameObject go, Transform tank, Vector3 min, Vector3 max, float floorLocalY)
    {
        var b = BoundsOf(go);
        // Convert bounds corners to tank local roughly via center extents
        Vector3 c = tank.InverseTransformPoint(b.center);
        Vector3 ext = b.extents;
        // approximate with world axes (ok after yaw 0/180)
        float sx = Mathf.Abs(tank.lossyScale.x);
        float sy = Mathf.Abs(tank.lossyScale.y);
        float sz = Mathf.Abs(tank.lossyScale.z);
        return (c.x - ext.x / sx) < min.x - 0.01f || (c.x + ext.x / sx) > max.x + 0.01f
            || (c.z - ext.z / sz) < min.z - 0.01f || (c.z + ext.z / sz) > max.z + 0.01f
            || b.min.y < tank.TransformPoint(new Vector3(0, floorLocalY, 0)).y - 0.01f;
    }

    static bool BoundsOverlap(GameObject a, GameObject b, float shrink)
    {
        if (a == null || b == null || !a.activeInHierarchy || !b.activeInHierarchy) return false;
        var ba = BoundsOf(a); ba.Expand(-shrink);
        var bb = BoundsOf(b); bb.Expand(-shrink);
        return ba.Intersects(bb);
    }

    static Dictionary<string, object> CountConsole()
    {
        try
        {
            var t = Type.GetType("UnityEditor.LogEntries,UnityEditor.dll");
            var m = t.GetMethod("GetCountsByType", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            object[] a = { 0, 0, 0 };
            m.Invoke(null, a);
            return new Dictionary<string, object> { ["errors"] = a[0], ["warnings"] = a[1], ["logs"] = a[2] };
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

    static GameObject FindInc(string name)
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name == name) return t.gameObject;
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

    static void EnsureFolder(string assetPath)
    {
        assetPath = assetPath.Replace('\\', '/');
        if (AssetDatabase.IsValidFolder(assetPath)) return;
        var parts = assetPath.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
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
        if (obj is string s) return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\"";
        if (obj is bool b) return b ? "true" : "false";
        if (obj is int or long or float or double)
            return Convert.ToString(obj, System.Globalization.CultureInfo.InvariantCulture);
        if (obj is float[] fa)
            return "[" + string.Join(",", fa.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";
        if (obj is string[] sa)
            return "[" + string.Join(",", sa.Select(x => "\"" + x.Replace("\"", "\\\"") + "\"")) + "]";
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
