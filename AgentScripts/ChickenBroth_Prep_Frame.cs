using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ChickenBroth_Prep_Frame
{
    public static string Frame(string mode)
    {
        var machine = GameObject.Find("ChickenBrothMachine");
        if (machine == null) return "no machine";
        var mb = BoundsOf(machine);
        var dim = GameObject.Find("TankInterior_DimBox");
        var c1 = FindInc("WholeChicken_Blockout_01");
        var c2 = FindInc("WholeChicken_Blockout_02");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var tankCenter = new Vector3(mb.center.x + 0.04f, 0.58f, mb.center.z + 0.05f);

        SetBroth(true);
        if (dim != null) dim.SetActive(false);
        if (c1 != null) c1.SetActive(true);
        if (c2 != null) c2.SetActive(false);

        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return "no scene view";

        switch (mode)
        {
            case "01":
                // Kitchen overview from player-ish angle
                sv.pivot = mb.center + Vector3.up * 0.35f;
                sv.rotation = Quaternion.Euler(25f, -35f, 0f);
                sv.size = 2.4f;
                break;
            case "02":
                if (dim != null) dim.SetActive(true);
                SetBroth(false);
                sv.pivot = tankCenter;
                sv.rotation = Quaternion.Euler(50f, -40f, 0f);
                sv.size = 0.55f;
                break;
            case "03":
                SetBroth(false);
                if (c2 != null) c2.SetActive(false);
                sv.pivot = c1 != null ? BoundsOf(c1).center : tankCenter;
                sv.rotation = Quaternion.Euler(45f, -30f, 0f);
                sv.size = 0.32f;
                break;
            case "04":
                SetBroth(false);
                // Show honest two-chicken attempt: keep c2 inactive, show empty space note via framing whole tank
                if (c2 != null) c2.SetActive(false);
                sv.pivot = tankCenter;
                sv.rotation = Quaternion.Euler(55f, -25f, 0f);
                sv.size = 0.42f;
                break;
            case "05":
                SetBroth(false);
                sv.pivot = basket.position;
                sv.rotation = Quaternion.Euler(50f, 40f, 0f);
                sv.size = 0.2f;
                break;
            case "06":
                SetBroth(true);
                sv.pivot = tankCenter + Vector3.up * 0.02f;
                sv.rotation = Quaternion.Euler(55f, -35f, 0f);
                sv.size = 0.45f;
                break;
            case "07":
                SetBroth(true);
                // First-person style: eye height looking into tank
                sv.pivot = new Vector3(mb.center.x, 0.72f, mb.center.z);
                sv.rotation = Quaternion.Euler(18f, 5f, 0f);
                sv.size = 0.85f;
                // Also pose player
                var player = GameObject.Find("Player");
                if (player != null)
                {
                    player.transform.position = new Vector3(mb.center.x, 0.02f, mb.min.z - 0.9f);
                    var cam = player.GetComponentInChildren<Camera>();
                    if (cam != null)
                        cam.transform.LookAt(new Vector3(mb.center.x, 0.7f, mb.center.z));
                }
                break;
            case "restore":
                SetBroth(true);
                if (dim != null) dim.SetActive(false);
                if (c1 != null) c1.SetActive(true);
                if (c2 != null) c2.SetActive(false);
                var p = GameObject.Find("Player");
                if (p != null) p.transform.position = new Vector3(0f, 0.02f, -0.95f);
                break;
        }
        sv.Repaint();
        return mode + "_framed";
    }

    static void SetBroth(bool on)
    {
        foreach (var n in new[] { "ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout" })
        {
            var go = GameObject.Find(n);
            // Find inactive under temp
            if (go == null)
            {
                var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
                if (temp != null)
                {
                    foreach (Transform t in temp.GetComponentsInChildren<Transform>(true))
                        if (t.name == n) { go = t.gameObject; break; }
                }
            }
            if (go != null) go.SetActive(on);
        }
    }

    static GameObject FindInc(string name)
    {
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        if (temp == null) return GameObject.Find(name);
        foreach (Transform t in temp.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t.gameObject;
        return null;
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
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
