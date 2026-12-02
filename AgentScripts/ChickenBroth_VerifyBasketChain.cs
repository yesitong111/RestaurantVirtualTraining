using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ChickenBroth_VerifyBasketChain
{
    public static object All()
    {
        object V(Vector3 v) => new[] {
            Mathf.Round(v.x*1e4f)/1e4f, Mathf.Round(v.y*1e4f)/1e4f, Mathf.Round(v.z*1e4f)/1e4f
        };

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

        var machine = GameObject.Find("ChickenBrothMachine");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Mesh");
        var chain = FindDeep(machine.transform, "ChainAssembly");
        var hook = FindDeep(machine.transform, "DetachableHook");

        var bmf = basket.GetComponent<MeshFilter>().sharedMesh;
        var cmf = chain.GetComponent<MeshFilter>().sharedMesh;
        var br = basket.GetComponent<Renderer>();
        var mats = br.sharedMaterials.Select(m => m != null ? m.name : "null").ToArray();
        var mat0 = br.sharedMaterials.Length > 1 ? br.sharedMaterials[1] : br.sharedMaterials[0];

        // Connected components on chain mesh in world space
        var verts = cmf.vertices;
        var tris = cmf.triangles;
        var adj = Enumerable.Range(0, verts.Length).Select(_ => new System.Collections.Generic.List<int>()).ToArray();
        for (int i = 0; i < tris.Length; i += 3)
        {
            int a = tris[i], b = tris[i + 1], c = tris[i + 2];
            adj[a].Add(b); adj[a].Add(c);
            adj[b].Add(a); adj[b].Add(c);
            adj[c].Add(a); adj[c].Add(b);
        }
        var visited = new bool[verts.Length];
        var centers = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < verts.Length; i++)
        {
            if (visited[i]) continue;
            var stack = new System.Collections.Generic.Stack<int>();
            stack.Push(i); visited[i] = true;
            var sum = Vector3.zero; int count = 0;
            while (stack.Count > 0)
            {
                int cur = stack.Pop();
                sum += chain.TransformPoint(verts[cur]);
                count++;
                foreach (var n in adj[cur])
                    if (!visited[n]) { visited[n] = true; stack.Push(n); }
            }
            centers.Add(sum / count);
        }
        centers = centers.OrderBy(c => c.y).ThenBy(c => c.z).ToList();
        float maxGap = 0f;
        for (int i = 0; i < centers.Count - 1; i++)
        {
            // approximate gap via center distance (links ~2cm)
            float d = Vector3.Distance(centers[i], centers[i + 1]);
            if (d > maxGap) maxGap = d;
        }

        var cb = chain.GetComponent<Renderer>().bounds;
        var hb = hook.GetComponent<Renderer>().bounds;

        return new
        {
            basketVerts = bmf.vertexCount,
            basketTris = bmf.triangles.Length / 3,
            basketUV = bmf.uv.Length,
            basketMats = mats,
            fineMeshAlphaClip = mat0 != null && mat0.IsKeywordEnabled("_ALPHATEST_ON"),
            fineMeshHasMap = mat0 != null && mat0.GetTexture("_BaseMap") != null,
            fineMeshCull = mat0 != null && mat0.HasProperty("_Cull") ? mat0.GetFloat("_Cull") : -1f,
            chainVerts = cmf.vertexCount,
            chainTris = cmf.triangles.Length / 3,
            chainComponents = centers.Count,
            chainMaxCenterGap = Mathf.Round(maxGap * 1000f) / 1000f,
            chainBounds = new { min = V(cb.min), max = V(cb.max) },
            hookBounds = new { min = V(hb.min), max = V(hb.max) },
            gapChainHook = Mathf.Round(Vector3.Distance(cb.ClosestPoint(hb.center), hb.ClosestPoint(cb.center)) * 1000f) / 1000f
        };
    }
}
