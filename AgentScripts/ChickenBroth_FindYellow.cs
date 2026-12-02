using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

public static class ChickenBroth_FindYellow
{
    public static object All()
    {
        object V(Vector3 v) => new[] {
            Mathf.Round(v.x * 100000f) / 100000f,
            Mathf.Round(v.y * 100000f) / 100000f,
            Mathf.Round(v.z * 100000f) / 100000f
        };

        var renders = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
        var yellowish = renders.Where(r =>
        {
            var m = r.sharedMaterial;
            if (m == null || !m.HasProperty("_BaseColor")) return false;
            var c = m.GetColor("_BaseColor");
            return c.r > 0.7f && c.g > 0.55f && c.b < 0.35f;
        }).Select(r => new
        {
            name = r.name,
            go = r.gameObject.name,
            path = string.Join("/", r.transform.GetComponentsInParent<Transform>(true).Reverse().Select(x => x.name)),
            pos = V(r.transform.position),
            localPos = V(r.transform.localPosition),
            euler = V(r.transform.eulerAngles),
            scale = V(r.transform.lossyScale),
            localScale = V(r.transform.localScale),
            bounds = new { min = V(r.bounds.min), max = V(r.bounds.max), size = V(r.bounds.size), center = V(r.bounds.center) },
            color = r.sharedMaterial.GetColor("_BaseColor").ToString()
        }).ToArray();

        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        object children = null;
        if (temp != null)
        {
            children = temp.GetComponentsInChildren<Transform>(true)
                .Select(t => new
                {
                    name = t.name,
                    pos = V(t.position),
                    localPos = V(t.localPosition),
                    euler = V(t.eulerAngles),
                    scale = V(t.lossyScale),
                    localScale = V(t.localScale)
                }).ToArray();
        }

        var names = new[] { "Broth", "Chicken", "Aromatic", "Volume", "Blockout", "Yellow" };
        var named = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Where(t => names.Any(n => t.name.IndexOf(n, System.StringComparison.OrdinalIgnoreCase) >= 0))
            .Select(t => new { t.name, path = string.Join("/", t.GetComponentsInParent<Transform>(true).Reverse().Select(x => x.name)) })
            .ToArray();

        // Also check active scene path
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

        return new
        {
            scene = scene.path,
            yellowCount = yellowish.Length,
            yellow = yellowish,
            tempChildren = children,
            namedHits = named
        };
    }
}
