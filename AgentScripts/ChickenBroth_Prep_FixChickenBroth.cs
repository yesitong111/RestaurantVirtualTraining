using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Fix chicken + broth alignment after yaw/scale using world-space anchors,
/// then re-parent into CookingTank without breaking world pose.
/// Scene instance only.
/// </summary>
public static class ChickenBroth_Prep_FixChickenBroth
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";
    const string ReportPath = "AgentScripts/ChickenBroth_Prep_Adjust_Report.json";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var tank = FindDeep(machine.transform, "CookingTank");
        var part10 = FindDeep(machine.transform, "part_10");
        var floorPatch = FindDeep(machine.transform, "CookingTank_FloorHole_Patch");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var rimMean = MeasureRim(machine);

        Bounds tankW = BoundsOf(part10.gameObject);
        Bounds basketW = BoundsOf(basket.gameObject);
        float floorY = floorPatch != null ? floorPatch.position.y : tankW.min.y;
        float surfY = surface.position.y;
        float rimY = rimMean;

        // --- Rebuild broth in WORLD then parent, preserving world ---
        DestroyNamedUnder(tank, "ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout");
        DestroyNamedUnder(null, "ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout");

        // Inner footprint: tank bounds inset, exclude nothing for volume (basket sits in broth)
        float inset = 0.012f;
        Vector3 innerMin = new Vector3(tankW.min.x + inset, floorY, tankW.min.z + inset);
        Vector3 innerMax = new Vector3(tankW.max.x - inset, rimY, tankW.max.z - inset);
        // Keep volume below rim / at surface
        float volTop = Mathf.Min(surfY, rimY - 0.01f);
        float volH = Mathf.Max(0.04f, volTop - floorY);

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");
        var chickenMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_WholeChicken_Flesh.mat");

        var vol = GameObject.CreatePrimitive(PrimitiveType.Cube);
        vol.name = "ChickenBrothVolume_Blockout";
        UnityEngine.Object.DestroyImmediate(vol.GetComponent<Collider>());
        vol.GetComponent<Renderer>().sharedMaterial = brothMat;
        vol.transform.position = new Vector3(
            (innerMin.x + innerMax.x) * 0.5f,
            floorY + volH * 0.5f,
            (innerMin.z + innerMax.z) * 0.5f);
        vol.transform.rotation = Quaternion.identity;
        vol.transform.localScale = new Vector3(innerMax.x - innerMin.x, volH, innerMax.z - innerMin.z);
        // Parent preserving world
        vol.transform.SetParent(tank, true);

        var surf = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        surf.name = "ChickenBrothSurface_Blockout";
        UnityEngine.Object.DestroyImmediate(surf.GetComponent<Collider>());
        surf.GetComponent<Renderer>().sharedMaterial = brothMat;
        float diaX = innerMax.x - innerMin.x;
        float diaZ = innerMax.z - innerMin.z;
        surf.transform.position = new Vector3((innerMin.x + innerMax.x) * 0.5f, volTop, (innerMin.z + innerMax.z) * 0.5f);
        surf.transform.rotation = Quaternion.identity;
        // cylinder default height 2, radius 0.5
        surf.transform.localScale = new Vector3(diaX, 0.003f, diaZ);
        surf.transform.SetParent(tank, true);

        var fats = new GameObject("BrothFatSpots_Blockout");
        fats.transform.SetParent(tank, false);
        var rng = new System.Random(3);
        for (int i = 0; i < 7; i++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "Fat_" + i;
            UnityEngine.Object.DestroyImmediate(spot.GetComponent<Collider>());
            spot.GetComponent<Renderer>().sharedMaterial = fatMat;
            float fx = Mathf.Lerp(innerMin.x + 0.04f, innerMax.x - 0.04f, (float)rng.NextDouble());
            float fz = Mathf.Lerp(innerMin.z + 0.04f, innerMax.z - 0.04f, (float)rng.NextDouble());
            spot.transform.position = new Vector3(fx, volTop + 0.002f, fz);
            float s = 0.015f + (float)rng.NextDouble() * 0.018f;
            spot.transform.localScale = new Vector3(s, 0.003f, s * 0.8f);
            spot.transform.SetParent(fats.transform, true);
        }

        // --- Rebuild chicken ---
        DestroyNamedUnder(tank, "WholeChickens_Blockout");
        var old = GameObject.Find("WholeChickens_Blockout");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var group = new GameObject("WholeChickens_Blockout");
        // Build in world first
        var c1 = BuildChicken("WholeChicken_Blockout_01", chickenMat);
        c1.transform.SetParent(group.transform, false);

        // Size ~ fit open area beside basket
        float openMinX = Mathf.Max(innerMin.x, basketW.max.x + 0.02f);
        float openMaxX = innerMax.x;
        float openMinZ = innerMin.z;
        float openMaxZ = innerMax.z;
        float openLen = openMaxX - openMinX;
        float openWid = openMaxZ - openMinZ;

        float targetLen = Mathf.Clamp(openLen * 0.72f, 0.18f, 0.26f);
        float targetWid = Mathf.Clamp(openWid * 0.70f, 0.10f, 0.16f);
        float targetH = Mathf.Clamp((volTop - floorY) * 0.75f, 0.07f, 0.10f);
        c1.transform.localScale = new Vector3(targetLen / 0.24f, targetH / 0.10f, targetWid / 0.14f);

        // Center of open region, long axis along X
        float cx = (openMinX + openMaxX) * 0.5f;
        float cz = (openMinZ + openMaxZ) * 0.5f;
        c1.transform.position = new Vector3(cx, floorY + 0.3f, cz);
        c1.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        // Settle on floor
        var b = BoundsOf(c1);
        c1.transform.position += new Vector3(0f, floorY + 0.004f - b.min.y, 0f);
        // Ensure immersion: center below surface
        b = BoundsOf(c1);
        if (b.center.y > volTop)
            c1.transform.position += new Vector3(0f, (volTop - 0.025f) - b.center.y, 0f);
        b = BoundsOf(c1);
        if (b.min.y < floorY - 0.002f)
            c1.transform.position += new Vector3(0f, floorY + 0.003f - b.min.y, 0f);

        var c2 = new GameObject("WholeChicken_Blockout_02");
        c2.transform.SetParent(group.transform, false);
        c2.SetActive(false);

        // Parent group to tank preserving world
        group.transform.SetParent(tank, true);

        // Validate
        b = BoundsOf(c1);
        bool inTankX = b.min.x >= tankW.min.x - 0.01f && b.max.x <= tankW.max.x + 0.01f;
        bool inTankZ = b.min.z >= tankW.min.z - 0.01f && b.max.z <= tankW.max.z + 0.01f;
        bool onFloor = b.min.y >= floorY - 0.01f && b.min.y <= floorY + 0.03f;
        bool immersed = b.min.y < volTop && b.max.y > floorY + 0.02f;
        bool overlapBasket = BoundsOverlap(c1, basket.gameObject, 0.006f);

        // Gap check / slight nudge away from basket if overlap
        if (overlapBasket)
        {
            c1.transform.position += new Vector3(0.04f, 0f, 0f);
            b = BoundsOf(c1);
            overlapBasket = BoundsOverlap(c1, basket.gameObject, 0.006f);
        }

        // Lift retest
        var lift = TestLift(machine);

        // Hide arrows
        var arrows = GameObject.Find("_TEMP_FacingArrows");
        if (arrows != null) arrows.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Recapture key shots
        Recapture(machine, rimY, volTop);

        var mb = BoundsOf(machine);
        var report = new Dictionary<string, object>
        {
            ["scenePath"] = ScenePath,
            ["rootPosition"] = V3(machine.transform.position),
            ["rootEuler"] = V3(machine.transform.eulerAngles),
            ["rootScale"] = V3(machine.transform.localScale),
            ["finalBounds"] = BoundsDict(mb),
            ["rimY"] = Round(rimY),
            ["floorY"] = Round(floorY),
            ["surfaceY"] = Round(surfY),
            ["volTop"] = Round(volTop),
            ["feetGrounded"] = Mathf.Abs(mb.min.y) < 0.005f,
            ["gapWorkstation"] = Round(mb.min.x - 2.3999f),
            ["gapWall"] = Round(3.425f - mb.max.x),
            ["broth"] = new Dictionary<string, object>
            {
                ["volumeWorld"] = BoundsDict(BoundsOf(vol)),
                ["surfaceWorldY"] = Round(surf.transform.position.y),
                ["parent"] = vol.transform.parent.name,
            },
            ["chicken"] = new Dictionary<string, object>
            {
                ["worldPos"] = V3(c1.transform.position),
                ["worldBounds"] = BoundsDict(b),
                ["inTankXZ"] = inTankX && inTankZ,
                ["onFloor"] = onFloor,
                ["immersed"] = immersed,
                ["overlapBasket"] = overlapBasket,
                ["parent"] = c1.transform.parent.parent.name, // CookingTank
            },
            ["basket"] = new Dictionary<string, object>
            {
                ["world"] = V3(basket.position),
                ["bounds"] = BoundsDict(basketW),
            },
            ["anchors"] = ReadAnchors(machine),
            ["basketLift"] = lift,
            ["console"] = CountConsole(),
        };
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath)), Json(report));
        return Json(report);
    }

    static void Recapture(GameObject machine, float rimY, float volTop)
    {
        Directory.CreateDirectory(ShotDir);
        var mb = BoundsOf(machine);
        var camGo = new GameObject("_TEMP_ShotCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 60f;
        var tankCenter = new Vector3(mb.center.x, volTop - 0.05f, mb.center.z);
        var steps = GameObject.Find("WorkflowSteps_Blockout");
        if (steps) steps.SetActive(false);

        Shot(cam, new Vector3(1.4f, 6.5f, -0.2f), new Vector3(1.4f, 0f, 0.05f), 35f, "01_FourStations_TopDown.png");
        Shot(cam, new Vector3(mb.center.x, 1.4f, mb.min.z - 1.55f), new Vector3(mb.center.x, 0.75f, mb.center.z), 45f, "02_ChickenMachine_FrontOrientation.png");
        Shot(cam, new Vector3(mb.min.x - 1.9f, 1.25f, 0.0f), new Vector3(2.2f, 0.84f, 0.0f), 40f, "03_ChickenMachine_WorkSurface_Alignment.png");
        Shot(cam, tankCenter + new Vector3(0.5f, 0.45f, -0.55f), tankCenter, 45f, "04_TankInterior_Broth_Alignment.png");
        var c1 = FindInc("WholeChicken_Blockout_01");
        var lc = c1 != null ? BoundsOf(c1).center : tankCenter;
        Shot(cam, lc + new Vector3(0.35f, 0.28f, -0.35f), lc, 45f, "05_WholeChicken_Position.png");
        Shot(cam, new Vector3(mb.center.x, 1.55f, mb.min.z - 0.85f), new Vector3(mb.center.x, 0.78f, mb.center.z), 60f, "06_Player_FirstPerson_View.png");
        if (steps) steps.SetActive(true);
        Shot(cam, new Vector3(1.5f, 1.75f, -2.5f), new Vector3(1.7f, 0.75f, 0.05f), 50f, "07_Scale_Comparison.png");

        // debug arrows
        var arrows = GameObject.Find("_TEMP_FacingArrows");
        if (arrows != null)
        {
            arrows.SetActive(true);
            if (steps) steps.SetActive(false);
            Shot(cam, new Vector3(mb.center.x, 1.7f, mb.min.z - 1.5f), mb.center + Vector3.up * 0.8f, 45f, "00_FacingArrows_Debug.png");
            arrows.SetActive(false);
        }
        if (steps) steps.SetActive(true);
        UnityEngine.Object.DestroyImmediate(camGo);
        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
    }

    static void Shot(Camera cam, Vector3 pos, Vector3 look, float fov, string file)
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
        File.WriteAllBytes(Path.Combine(ShotDir, file), tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
    }

    static GameObject BuildChicken(string name, Material mat)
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
        return root;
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
        basket.position = lift.position;
        var r = new Dictionary<string, object>
        {
            ["liftDeltaWorldY"] = Round(lift.position.y - rest.position.y),
            ["hookStays"] = !hook.IsChildOf(basket),
            ["overlapLid"] = BoundsOverlap(basket.gameObject, lid.gameObject, 0.005f),
            ["overlapFaucet"] = BoundsOverlap(basket.gameObject, faucet.gameObject, 0.005f),
            ["overlapChicken"] = chicken != null && BoundsOverlap(basket.gameObject, chicken, 0.005f),
        };
        basket.localPosition = orig;
        basket.position = rest.position;
        r["restored"] = true;
        return r;
    }

    static Dictionary<string, object> ReadAnchors(GameObject machine)
    {
        var dict = new Dictionary<string, object>();
        foreach (var n in new[]
        {
            "BasketRestAnchor","BasketLiftTarget","WaterSurfaceAnchor","WaterFlowTarget",
            "WaterOutletAnchor","Faucet_RotationPivot","LidPivot_Anchor"
        })
        {
            var t = FindDeep(machine.transform, n);
            dict[n] = t == null ? null : new Dictionary<string, object>
            {
                ["world"] = V3(t.position),
                ["localFromRoot"] = V3(machine.transform.InverseTransformPoint(t.position)),
            };
        }
        var o = FindDeep(machine.transform, "WaterOutletAnchor");
        var f = FindDeep(machine.transform, "WaterFlowTarget");
        if (o != null && f != null)
        {
            var d = f.position - o.position;
            dict["_flow"] = V3(d);
            dict["_flowDown"] = d.y < -0.01f;
        }
        return dict;
    }

    static float MeasureRim(GameObject machine)
    {
        var part10 = FindDeep(machine.transform, "part_10");
        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMax = verts.Max(v => v.y);
        float yMin = verts.Min(v => v.y);
        float band = yMin + (yMax - yMin) * 0.88f;
        var rim = verts.Where(v => v.y >= band).Select(v => v.y).OrderBy(y => y).ToList();
        return rim.Skip(rim.Count / 10).Take(rim.Count * 8 / 10).Average();
    }

    static void DestroyNamedUnder(Transform parent, params string[] names)
    {
        if (parent == null)
        {
            foreach (var n in names)
            {
                var go = GameObject.Find(n);
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
            return;
        }
        var toKill = new System.Collections.Generic.List<GameObject>();
        foreach (var t in parent.GetComponentsInChildren<Transform>(true))
        {
            if (t == null || t == parent) continue;
            string nm = t.name;
            if (names.Any(n => nm == n))
                toKill.Add(t.gameObject);
        }
        foreach (var go in toKill)
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
    }

    static bool BoundsOverlap(GameObject a, GameObject b, float shrink)
    {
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
            object[] a = { 0, 0, 0 }; m.Invoke(null, a);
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
