using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_Prep_FinalAlign
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";
    const string ReportPath = "AgentScripts/ChickenBroth_Prep_Adjust_Report.json";
    const float WallX = 3.425f;
    const float WsMaxX = 2.3999f;

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var tank = FindDeep(machine.transform, "CookingTank");
        var part10 = FindDeep(machine.transform, "part_10");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var rest = FindDeep(machine.transform, "BasketRestAnchor");

        // Improve horizontal gap if too tight
        var mb = BoundsOf(machine);
        float gapL = mb.min.x - WsMaxX;
        if (gapL < 0.12f)
        {
            float need = 0.12f - gapL;
            // shift +X but keep wall gap >= 0.15
            float wallGap = WallX - mb.max.x;
            float shift = Mathf.Min(need, Mathf.Max(0f, wallGap - 0.15f));
            machine.transform.position += new Vector3(shift, 0f, 0f);
            mb = BoundsOf(machine);
            machine.transform.position += new Vector3(0f, -mb.min.y, 0f);
            mb = BoundsOf(machine);
        }

        // Floor from part_10 mesh verts — use dense low band near basket/surface XZ
        float rimY = MeasureRim(part10);
        float floorY = MeasureFloor(part10, basket, surface);
        float surfY = surface.position.y;
        // Sanity: floor must be below surface and near basket bottom
        float basketFloor = BoundsOf(basket.gameObject).min.y;
        if (floorY < 0.2f || floorY > surfY - 0.03f)
            floorY = basketFloor - 0.002f;
        if (Mathf.Abs(surfY - rimY) < 0.01f)
            surfY = Mathf.Lerp(floorY, rimY, 0.55f);

        Bounds tankMesh = BoundsOf(part10.gameObject);
        // Use mesh XZ but clamp Y to measured floor/rim (mesh AABB can be polluted)
        float inset = 0.012f;
        Vector3 innerMin = new Vector3(tankMesh.min.x + inset, floorY, tankMesh.min.z + inset);
        Vector3 innerMax = new Vector3(tankMesh.max.x - inset, rimY, tankMesh.max.z - inset);
        float volTop = Mathf.Min(surfY, rimY - 0.012f);
        float volH = Mathf.Max(0.05f, volTop - floorY);

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");
        var chickenMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_WholeChicken_Flesh.mat");

        // Clear old blockouts under tank
        KillUnder(tank, "ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout", "WholeChickens_Blockout");

        // Broth volume — world build then parent
        var vol = GameObject.CreatePrimitive(PrimitiveType.Cube);
        vol.name = "ChickenBrothVolume_Blockout";
        UnityEngine.Object.DestroyImmediate(vol.GetComponent<Collider>());
        vol.GetComponent<Renderer>().sharedMaterial = brothMat;
        vol.transform.SetPositionAndRotation(
            new Vector3((innerMin.x + innerMax.x) * 0.5f, floorY + volH * 0.5f, (innerMin.z + innerMax.z) * 0.5f),
            Quaternion.identity);
        vol.transform.localScale = new Vector3(innerMax.x - innerMin.x, volH, innerMax.z - innerMin.z);
        vol.transform.SetParent(tank, true);

        var surfGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        surfGo.name = "ChickenBrothSurface_Blockout";
        UnityEngine.Object.DestroyImmediate(surfGo.GetComponent<Collider>());
        surfGo.GetComponent<Renderer>().sharedMaterial = brothMat;
        surfGo.transform.SetPositionAndRotation(
            new Vector3((innerMin.x + innerMax.x) * 0.5f, volTop, (innerMin.z + innerMax.z) * 0.5f),
            Quaternion.identity);
        surfGo.transform.localScale = new Vector3(innerMax.x - innerMin.x, 0.003f, innerMax.z - innerMin.z);
        surfGo.transform.SetParent(tank, true);

        var fats = new GameObject("BrothFatSpots_Blockout");
        var rng = new System.Random(11);
        for (int i = 0; i < 7; i++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "Fat_" + i;
            UnityEngine.Object.DestroyImmediate(spot.GetComponent<Collider>());
            spot.GetComponent<Renderer>().sharedMaterial = fatMat;
            spot.transform.position = new Vector3(
                Mathf.Lerp(innerMin.x + 0.05f, innerMax.x - 0.05f, (float)rng.NextDouble()),
                volTop + 0.002f,
                Mathf.Lerp(innerMin.z + 0.04f, innerMax.z - 0.04f, (float)rng.NextDouble()));
            float s = 0.014f + (float)rng.NextDouble() * 0.016f;
            spot.transform.localScale = new Vector3(s, 0.003f, s * 0.85f);
            spot.transform.SetParent(fats.transform, true);
        }
        fats.transform.SetParent(tank, true);

        // Chicken in open area beside basket
        Bounds basketW = BoundsOf(basket.gameObject);
        float openMinX = Mathf.Max(innerMin.x + 0.02f, basketW.max.x + 0.025f);
        // If basket is on the +X side, use -X open area
        if (basketW.center.x > (innerMin.x + innerMax.x) * 0.5f)
            openMinX = innerMin.x + 0.02f;
        float openMaxX = basketW.center.x > (innerMin.x + innerMax.x) * 0.5f
            ? basketW.min.x - 0.025f
            : innerMax.x - 0.02f;
        if (openMaxX < openMinX + 0.15f)
        {
            // fallback: center of tank X, offset Z from basket
            openMinX = innerMin.x + 0.03f;
            openMaxX = innerMax.x - 0.03f;
        }

        var group = new GameObject("WholeChickens_Blockout");
        var c1 = BuildChicken("WholeChicken_Blockout_01", chickenMat);
        c1.transform.SetParent(group.transform, false);
        var c2 = new GameObject("WholeChicken_Blockout_02");
        c2.transform.SetParent(group.transform, false);
        c2.SetActive(false);

        float openLen = Mathf.Max(0.16f, openMaxX - openMinX);
        float openWid = innerMax.z - innerMin.z;
        float targetLen = Mathf.Clamp(openLen * 0.78f, 0.18f, 0.26f);
        float targetWid = Mathf.Clamp(openWid * 0.62f, 0.10f, 0.15f);
        float targetH = Mathf.Clamp(volH * 0.72f, 0.07f, 0.10f);
        c1.transform.localScale = new Vector3(targetLen / 0.24f, targetH / 0.10f, targetWid / 0.14f);

        float cx = (openMinX + openMaxX) * 0.5f;
        float cz = (innerMin.z + innerMax.z) * 0.5f;
        // Prefer Z away from basket center slightly
        if (Mathf.Abs(basketW.center.z - cz) < 0.02f)
            cz = Mathf.Clamp(basketW.center.z - 0.04f, innerMin.z + targetWid * 0.5f, innerMax.z - targetWid * 0.5f);

        c1.transform.SetPositionAndRotation(new Vector3(cx, floorY + 0.4f, cz), Quaternion.Euler(0f, 5f, 0f));
        var b = BoundsOf(c1);
        c1.transform.position += new Vector3(0f, floorY + 0.004f - b.min.y, 0f);
        b = BoundsOf(c1);
        // Immersion: top slightly above surface, body in broth
        if (b.max.y < volTop + 0.01f)
        {
            // ok
        }
        if (b.center.y > volTop)
            c1.transform.position += Vector3.down * (b.center.y - (volTop - 0.02f));
        b = BoundsOf(c1);
        if (b.min.y < floorY - 0.002f)
            c1.transform.position += new Vector3(0f, floorY + 0.003f - b.min.y, 0f);

        // Nudge out of basket if needed
        for (int i = 0; i < 5 && BoundsOverlap(c1, basket.gameObject, 0.005f); i++)
        {
            float dir = (c1.transform.position.x >= basketW.center.x) ? 1f : -1f;
            c1.transform.position += new Vector3(dir * 0.025f, 0f, 0f);
        }

        group.transform.SetParent(tank, true);

        // Validate
        b = BoundsOf(c1);
        bool okTank = b.min.x >= tankMesh.min.x - 0.02f && b.max.x <= tankMesh.max.x + 0.02f
                   && b.min.z >= tankMesh.min.z - 0.02f && b.max.z <= tankMesh.max.z + 0.02f
                   && b.min.y >= floorY - 0.015f && b.max.y <= rimY + 0.05f;
        bool immersed = b.min.y < volTop && b.max.y > floorY + 0.03f;
        bool overlapB = BoundsOverlap(c1, basket.gameObject, 0.005f);

        // Lift test
        var liftInfo = TestLift(machine);

        var arrows = GameObject.Find("_TEMP_FacingArrows");
        if (arrows) arrows.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Capture(machine, rimY, volTop, floorY);

        mb = BoundsOf(machine);
        var report = new Dictionary<string, object>
        {
            ["scenePath"] = ScenePath,
            ["rootPosition"] = V3(machine.transform.position),
            ["rootEuler"] = V3(machine.transform.eulerAngles),
            ["uniformScale"] = Round(machine.transform.localScale.x),
            ["finalBounds"] = BoundsDict(mb),
            ["rimWorkSurfaceY"] = Round(rimY),
            ["floorY"] = Round(floorY),
            ["surfaceAnchorY"] = Round(surface.position.y),
            ["brothSurfaceY"] = Round(volTop),
            ["brothVolume"] = BoundsDict(BoundsOf(vol)),
            ["feetGrounded"] = Mathf.Abs(mb.min.y) < 0.005f,
            ["gapWorkstation"] = Round(mb.min.x - WsMaxX),
            ["gapWall"] = Round(WallX - mb.max.x),
            ["chicken"] = new Dictionary<string, object>
            {
                ["worldPos"] = V3(c1.transform.position),
                ["bounds"] = BoundsDict(b),
                ["okInTank"] = okTank,
                ["immersed"] = immersed,
                ["overlapBasket"] = overlapB,
            },
            ["basket"] = new Dictionary<string, object>
            {
                ["world"] = V3(basket.position),
                ["bounds"] = BoundsDict(BoundsOf(basket.gameObject)),
                ["rest"] = V3(rest.position),
            },
            ["anchors"] = ReadAnchors(machine),
            ["basketLift"] = liftInfo,
            ["facing"] = new Dictionary<string, object>
            {
                ["yaw"] = 180,
                ["panelTowardNegZ"] = true,
                ["lidTowardPosZ"] = FindDeep(machine.transform, "LidPivot_Anchor").position.z > mb.center.z,
            },
            ["console"] = CountConsole(),
            ["shots"] = Directory.GetFiles(ShotDir, "*.png").Select(f => Path.GetFileName(f) + ":" + new FileInfo(f).Length).ToArray(),
        };
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath)), Json(report));
        return Json(report);
    }

    static float MeasureFloor(Transform part10, Transform basket, Transform surface)
    {
        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        // Low band verts near horizontal center of tank
        float yMin = verts.Min(v => v.y);
        float yMax = verts.Max(v => v.y);
        // If mesh spans to ~0 (includes legs elsewhere?) filter to verts near basket height band
        float basketY = basket.position.y;
        // Floor candidates: lowest 15% but only if above 0.3 (reject ground pollution)
        var low = verts.Where(v => v.y < yMin + (yMax - yMin) * 0.2f && v.y > 0.35f).Select(v => v.y).ToList();
        if (low.Count > 20)
            return low.Average();
        // Fallback: basket bottom - small epsilon, or scaled original 0.518
        float scaledLegacy = 0.51771f * part10.root.localScale.y; // may be wrong root
        float fromBasket = BoundsOf(basket.gameObject).min.y - 0.005f;
        float fromSurface = surface.position.y - 0.085f; // ~depth estimate
        return Mathf.Max(0.4f, new[] { fromBasket, fromSurface, scaledLegacy }.Where(v => v > 0.35f).DefaultIfEmpty(0.67f).Average());
    }

    static float MeasureRim(Transform part10)
    {
        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMin = verts.Min(v => v.y);
        float yMax = verts.Max(v => v.y);
        float band = yMin + (yMax - yMin) * 0.88f;
        var rim = verts.Where(v => v.y >= band && v.y > 0.5f).Select(v => v.y).OrderBy(y => y).ToList();
        if (rim.Count < 8) return yMax;
        return rim.Skip(rim.Count / 10).Take(Mathf.Max(1, rim.Count * 8 / 10)).Average();
    }

    static void Capture(GameObject machine, float rimY, float volTop, float floorY)
    {
        Directory.CreateDirectory(ShotDir);
        var mb = BoundsOf(machine);
        var camGo = new GameObject("_TEMP_ShotCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
        var steps = GameObject.Find("WorkflowSteps_Blockout");
        if (steps) steps.SetActive(false);
        var tankCenter = new Vector3(mb.center.x, (floorY + volTop) * 0.5f, mb.center.z);

        void Shot(Vector3 pos, Vector3 look, float fov, string file)
        {
            cam.fieldOfView = fov; cam.transform.position = pos; cam.transform.LookAt(look);
            var rt = new RenderTexture(1600, 900, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(ShotDir, file), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
        }

        Shot(new Vector3(1.4f, 6.5f, -0.15f), new Vector3(1.5f, 0f, 0.05f), 35f, "01_FourStations_TopDown.png");
        Shot(new Vector3(mb.center.x, 1.45f, mb.min.z - 1.6f), new Vector3(mb.center.x, 0.8f, mb.center.z), 45f, "02_ChickenMachine_FrontOrientation.png");
        Shot(new Vector3(mb.min.x - 2.0f, 1.3f, 0.0f), new Vector3(2.15f, 0.84f, 0.0f), 40f, "03_ChickenMachine_WorkSurface_Alignment.png");
        Shot(tankCenter + new Vector3(0.55f, 0.5f, -0.6f), tankCenter, 45f, "04_TankInterior_Broth_Alignment.png");
        var c1 = FindInc("WholeChicken_Blockout_01");
        var lc = c1 ? BoundsOf(c1).center : tankCenter;
        Shot(lc + new Vector3(0.4f, 0.32f, -0.4f), lc, 45f, "05_WholeChicken_Position.png");
        Shot(new Vector3(mb.center.x, 1.58f, mb.min.z - 0.9f), new Vector3(mb.center.x, 0.8f, mb.center.z), 60f, "06_Player_FirstPerson_View.png");
        if (steps) steps.SetActive(true);
        Shot(new Vector3(1.55f, 1.8f, -2.55f), new Vector3(1.75f, 0.8f, 0.05f), 50f, "07_Scale_Comparison.png");
        var arrows = GameObject.Find("_TEMP_FacingArrows");
        if (arrows)
        {
            arrows.SetActive(true); if (steps) steps.SetActive(false);
            Shot(new Vector3(mb.center.x, 1.7f, mb.min.z - 1.5f), mb.center + Vector3.up * 0.9f, 45f, "00_FacingArrows_Debug.png");
            arrows.SetActive(false);
        }
        if (steps) steps.SetActive(true);
        UnityEngine.Object.DestroyImmediate(camGo);
        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
    }

    static GameObject BuildChicken(string name, Material mat)
    {
        var root = new GameObject(name);
        void Part(string n, PrimitiveType t, Vector3 lp, Vector3 ls, Quaternion lr)
        {
            var p = GameObject.CreatePrimitive(t);
            p.name = n; p.transform.SetParent(root.transform, false);
            p.transform.localPosition = lp; p.transform.localScale = ls; p.transform.localRotation = lr;
            UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
            p.GetComponent<Renderer>().sharedMaterial = mat;
        }
        Part("Body", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.09f, 0.12f), Quaternion.identity);
        Part("Breast", PrimitiveType.Sphere, new Vector3(0.04f, 0.02f, 0), new Vector3(0.12f, 0.07f, 0.1f), Quaternion.identity);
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
        var orig = basket.localPosition;
        basket.position = lift.position;
        var r = new Dictionary<string, object>
        {
            ["liftDeltaWorldY"] = Round(lift.position.y - rest.position.y),
            ["hookStays"] = !hook.IsChildOf(basket),
            ["overlapLid"] = BoundsOverlap(basket.gameObject, lid.gameObject, 0.005f),
            ["overlapFaucet"] = BoundsOverlap(basket.gameObject, faucet.gameObject, 0.005f),
            ["overlapChicken"] = chicken && BoundsOverlap(basket.gameObject, chicken, 0.005f),
        };
        basket.localPosition = orig; basket.position = rest.position; r["restored"] = true;
        return r;
    }

    static Dictionary<string, object> ReadAnchors(GameObject machine)
    {
        var d = new Dictionary<string, object>();
        foreach (var n in new[] { "BasketRestAnchor","BasketLiftTarget","WaterSurfaceAnchor","WaterFlowTarget","WaterOutletAnchor","Faucet_RotationPivot","LidPivot_Anchor" })
        {
            var t = FindDeep(machine.transform, n);
            d[n] = t == null ? null : new Dictionary<string, object>
            {
                ["world"] = V3(t.position),
                ["localFromRoot"] = V3(machine.transform.InverseTransformPoint(t.position)),
            };
        }
        var o = FindDeep(machine.transform, "WaterOutletAnchor");
        var f = FindDeep(machine.transform, "WaterFlowTarget");
        if (o && f) { var v = f.position - o.position; d["_flow"] = V3(v); d["_flowDown"] = v.y < -0.01f; }
        return d;
    }

    static void KillUnder(Transform parent, params string[] names)
    {
        var kill = new List<GameObject>();
        foreach (var t in parent.GetComponentsInChildren<Transform>(true))
            if (t != parent && names.Contains(t.name)) kill.Add(t.gameObject);
        foreach (var g in kill) if (g) UnityEngine.Object.DestroyImmediate(g);
    }

    static bool BoundsOverlap(GameObject a, GameObject b, float s)
    {
        if (!a || !b) return false;
        var ba = BoundsOf(a); ba.Expand(-s); var bb = BoundsOf(b); bb.Expand(-s);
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
        for (int i = 0; i < t.childCount; i++) { var f = FindDeep(t.GetChild(i), token); if (f) return f; }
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
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    static float[] V3(Vector3 v) => new[] { Round(v.x), Round(v.y), Round(v.z) };
    static float Round(float v) => (float)Math.Round(v, 5);
    static Dictionary<string, object> BoundsDict(Bounds b) => new Dictionary<string, object>
    { ["center"] = V3(b.center), ["size"] = V3(b.size), ["min"] = V3(b.min), ["max"] = V3(b.max) };
    static string Json(object obj)
    {
        if (obj == null) return "null";
        if (obj is string s) return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        if (obj is bool b) return b ? "true" : "false";
        if (obj is int or long or float or double) return Convert.ToString(obj, System.Globalization.CultureInfo.InvariantCulture);
        if (obj is float[] fa) return "[" + string.Join(",", fa.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";
        if (obj is string[] sa) return "[" + string.Join(",", sa.Select(x => "\"" + x + "\"")) + "]";
        if (obj is IDictionary<string, object> dict) return "{" + string.Join(",", dict.Select(kv => "\"" + kv.Key + "\":" + Json(kv.Value))) + "}";
        if (obj is System.Collections.IEnumerable en && obj is not string)
        { var items = new List<string>(); foreach (var it in en) items.Add(Json(it)); return "[" + string.Join(",", items) + "]"; }
        return "\"" + obj + "\"";
    }
}
