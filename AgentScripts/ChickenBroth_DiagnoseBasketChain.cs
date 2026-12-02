using System.Linq;
using UnityEngine;
using UnityEditor;

public static class ChickenBroth_DiagnoseBasketChain
{
    public static object All()
    {
        object V(Vector3 v) => new[] {
            Mathf.Round(v.x * 1e5f) / 1e5f,
            Mathf.Round(v.y * 1e5f) / 1e5f,
            Mathf.Round(v.z * 1e5f) / 1e5f
        };

        var machine = GameObject.Find("ChickenBrothMachine");
        Transform FindDeep(Transform t, string token)
        {
            if (t.name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindDeep(t.GetChild(i), token);
                if (f != null) return f;
            }
            return null;
        }

        Bounds B(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        var basket = FindDeep(machine.transform, "AromaticsBasket_Mesh");
        var chain = FindDeep(machine.transform, "ChainAssembly");
        var hook = FindDeep(machine.transform, "DetachableHook");
        var rim = FindDeep(machine.transform, "CookingTank_LeftRim_Patch");
        var part10 = FindDeep(machine.transform, "part_10");
        var vol = GameObject.Find("ChickenBrothVolume_Blockout");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");

        object MeshInfo(Transform t)
        {
            if (t == null) return null;
            var mf = t.GetComponent<MeshFilter>();
            var r = t.GetComponent<Renderer>();
            Mesh m = mf != null ? mf.sharedMesh : null;
            var mats = r != null ? r.sharedMaterials.Select(x => x != null ? x.name : "null").ToArray() : new string[0];
            return new
            {
                name = t.name,
                path = string.Join("/", t.GetComponentsInParent<Transform>(true).Reverse().Select(x => x.name)),
                pos = V(t.position),
                localPos = V(t.localPosition),
                euler = V(t.eulerAngles),
                scale = V(t.lossyScale),
                bounds = new { min = V(B(t.gameObject).min), max = V(B(t.gameObject).max), size = V(B(t.gameObject).size), center = V(B(t.gameObject).center) },
                verts = m != null ? m.vertexCount : 0,
                tris = m != null ? m.triangles.Length / 3 : 0,
                hasUV = m != null && m.uv != null && m.uv.Length == m.vertexCount && m.uv.Length > 0,
                uvCount = m != null && m.uv != null ? m.uv.Length : 0,
                subMeshes = m != null ? m.subMeshCount : 0,
                materials = mats,
                active = t.gameObject.activeInHierarchy
            };
        }

        // Gap between chain top and hook / rim
        Bounds? cb = chain != null ? B(chain.gameObject) : (Bounds?)null;
        Bounds? hb = hook != null ? B(hook.gameObject) : (Bounds?)null;
        float? gapChainToHook = null;
        if (cb.HasValue && hb.HasValue)
        {
            // distance between closest points approx via centers of facing extents
            gapChainToHook = Vector3.Distance(cb.Value.ClosestPoint(hb.Value.center), hb.Value.ClosestPoint(cb.Value.center));
        }

        // Mouth from part_10 rim verts
        object mouth = null;
        float floorY = 0, rimY = 0;
        if (part10 != null)
        {
            var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
                .Select(v => part10.TransformPoint(v)).ToList();
            float yMin = verts.Min(v => v.y), yMax = verts.Max(v => v.y), ySpan = yMax - yMin;
            float rimBand = yMin + ySpan * 0.88f;
            var rimVerts = verts.Where(v => v.y >= rimBand).ToList();
            rimY = rimVerts.Select(v => v.y).OrderBy(y => y).Skip(rimVerts.Count / 10)
                .Take(Mathf.Max(1, rimVerts.Count * 8 / 10)).Average();
            var floorCandidates = verts.Where(v => v.y > 0.45f && v.y < yMin + ySpan * 0.35f).ToList();
            floorY = floorCandidates.Count > 30 ? floorCandidates.Select(v => v.y).Average() : B(basket.gameObject).min.y;
            mouth = new
            {
                minX = rimVerts.Min(v => v.x), maxX = rimVerts.Max(v => v.x),
                minZ = rimVerts.Min(v => v.z), maxZ = rimVerts.Max(v => v.z),
                floorY, rimY
            };
        }

        return new
        {
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
            basket = MeshInfo(basket),
            chain = MeshInfo(chain),
            hook = MeshInfo(hook),
            rimPatch = MeshInfo(rim),
            gapChainToHook,
            chainMaxY = cb.HasValue ? cb.Value.max.y : (float?)null,
            hookMinY = hb.HasValue ? hb.Value.min.y : (float?)null,
            mouth,
            surface = surface != null ? V(surface.position) : null,
            currentVol = vol != null ? new { min = V(B(vol).min), max = V(B(vol).max), size = V(B(vol).size), center = V(B(vol).center) } : null,
            alphaTexExists = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Textures/Kitchen/ChickenBrothMachine/ChickenBroth_BasketFineMesh_Alpha.png") != null
        };
    }
}
